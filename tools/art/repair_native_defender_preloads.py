"""Repair stale preload entries in the project's already packaged defender bundles.

Run with UnityPy 1.25.4. The default is a read-only audit. --apply writes only
verified bundles and their two catalog copies. No character or effect is removed.
"""
import argparse
import copy
import hashlib
import json
import re
from pathlib import Path

import UnityPy

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / 'Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders'
CATALOG = FOLDER / 'Catalog.bytes'
MANIFEST = ROOT / 'Assets/Data/ArtCatalogs/NativeDefenders/manifest.json'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def check(condition, message):
    if not condition:
        raise ValueError(message)


def detached_components(objects):
    # The archived effects use native particles and a game-side timing adapter.
    # The exporter removed script slots but some of the old dependency entries remained.
    for pid, obj in objects.items():
        if obj.type.name != 'MonoBehaviour':
            continue
        owner = obj.read_typetree()['m_GameObject']
        if owner['m_FileID'] or not owner['m_PathID']:
            continue
        go = objects[owner['m_PathID']]
        check(go.type.name == 'GameObject', f'Unexpected script owner {go.path_id}')
        entries = go.read_typetree()['m_Component']
        if not any(row['component'] == {'m_FileID': 0, 'm_PathID': pid} for row in entries):
            yield pid


def repaired_index(tree, detached):
    index = copy.deepcopy(tree)
    original = tree['m_PreloadTable']
    kept, offsets = [], [0]
    for ref in original:
        if ref['m_FileID'] or ref['m_PathID'] not in detached:
            kept.append(ref)
        offsets.append(len(kept))
    index['m_PreloadTable'] = kept
    # Shared and overlapping dependency ranges must keep their relative order.
    for entry in [index['m_MainAsset']] + [data for _, data in index['m_Container']]:
        start, count = entry['preloadIndex'], entry['preloadSize']
        if not count:
            continue
        check(0 <= start <= start + count <= len(original), 'Preload range outside table')
        entry['preloadIndex'] = offsets[start]
        entry['preloadSize'] = offsets[start + count] - offsets[start]
    return index


def payloads(bundle):
    # Include every serialized object, even detached scripts, and every external stream.
    fingerprints = {}
    for key, sf in bundle.files.items():
        if hasattr(sf, 'objects'):
            for pid, obj in sf.objects.items():
                if obj.type.name != 'AssetBundle':
                    fingerprints[key, pid, obj.type.name] = sha(obj.get_raw_data())
        else:
            fingerprints[key] = sha(sf.bytes)
    return fingerprints


def repair(source):
    env = UnityPy.load(source)
    check(len(env.files) == 1, 'Expected a single bundle')
    bundle = next(iter(env.files.values()))
    changes, count = {}, 0
    for key, sf in bundle.files.items():
        if not hasattr(sf, 'objects'):
            continue
        detached = set(detached_components(sf.objects))
        for pid, obj in sf.objects.items():
            if obj.type.name != 'AssetBundle':
                continue
            original = obj.read_typetree()
            index = repaired_index(original, detached)
            removed = len(original['m_PreloadTable']) - len(index['m_PreloadTable'])
            if removed:
                changes[key, pid] = index
                count += removed
    if not count:
        return None, 0, 0
    before = payloads(bundle)
    for (key, pid), index in changes.items():
        bundle.files[key].objects[pid].save_typetree(index)
    data = bundle.save(packer='original')
    check_env = UnityPy.load(data)
    saved = next(iter(check_env.files.values()))
    check(saved.files.keys() == bundle.files.keys(), 'Changed bundle inventory')
    check(payloads(saved) == before, 'An effect payload changed')
    for (key, pid), index in changes.items():
        actual = saved.files[key].objects[pid].read_typetree()
        check(actual == index, 'Unexpected metadata change')
    return data, count, len(before)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    base = CATALOG.read_bytes()
    check(MANIFEST.read_bytes() == base, 'Catalog copies differ')
    catalog = json.loads(base)
    direct = {e['bundle'] for e in catalog['effects']}
    updates = {}
    updated = base
    entries = 0
    for meta in catalog['bundles']:
        if meta['id'] not in direct:
            continue
        path = FOLDER.parent / (meta['resource'] + '.bytes')
        raw = path.read_bytes()
        check(len(raw) == meta['bytes'] and sha(raw) == meta['sha256'], f'Mismatched input {path}')
        data, removed, checks = repair(raw)
        if not removed:
            continue
        updates[path] = (meta['sha256'], data)
        entries += removed
        print(f"{path.stem}: {removed} stale entries, {checks} payloads identical", flush=True)
        # Preserve authored formatting, including floats and line endings.
        key = meta['sha256'].encode()
        size = str(meta['bytes']).encode()
        digest = sha(data).encode()
        pattern = rb'("sha256":\s*")' + key + rb'(",\s*"bytes":\s*)' + size + rb'\b'
        updated, matches = re.subn(pattern, lambda m: m[1] + digest + m[2] + str(len(data)).encode(), updated)
        check(matches == 1, 'Expected a unique catalog entry')
        meta.update(sha256=digest.decode(), bytes=len(data))
    check(catalog == json.loads(updated), 'Unexpected catalog change')
    print(f'{len(updates)}/{len(direct)} bundles, {entries} stale references')
    if not args.apply or not updates:
        return
    check(CATALOG.read_bytes() == MANIFEST.read_bytes() == base, 'Catalog changed during audit')
    for path, (digest, _) in updates.items():
        check(sha(path.read_bytes()) == digest, f'Concurrent edit at {path}')
    for path, (_, data) in updates.items():
        path.write_bytes(data)
    CATALOG.write_bytes(updated)
    MANIFEST.write_bytes(updated)


if __name__ == '__main__':
    main()
