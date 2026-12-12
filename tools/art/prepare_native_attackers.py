"""Package original Arknights native Unity VFX prefabs (ParticleSystem/Mesh/Animator/Trail/Shader)
for selected attacker units into Resources/NativeAttackers, reusing existing NativeDefenders shared bundles.
"""
from pathlib import Path
import argparse, copy, hashlib, json, re, shutil, sys, uuid

PROJECT = Path(r'E:/珍贵资料/昨日圆车')
SOURCE = Path(r'E:/珍贵资料/昨日圆车_美术预览/2026-11-05_泥岩原作技能-v1')
BOSS_ROOT = Path(r'E:/珍贵资料/昨日圆车_美术预览/2026-11-11_26位Boss原作整备-v1/native-fx')

sys.path[:0] = [str(SOURCE / 'tools-python'), str(SOURCE / 'external-tools'), str(BOSS_ROOT)]
import aklz4, UnityPy, fx
from UnityPy.enums import BuildTarget, TextureFormat
from acquire_actors import cabmap


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def dump(path: Path, data) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def ensure_meta(path: Path, folder: bool = False) -> None:
    meta = Path(str(path) + '.meta')
    if not meta.exists():
        meta.write_text(
            'fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n' + ('folderAsset: yes\n' if folder else ''),
            encoding='utf-8',
        )


def ensure_asset_folder(path: Path) -> None:
    path.mkdir(parents=True, exist_ok=True)
    cur = path
    while cur != PROJECT / 'Assets':
        ensure_meta(cur, True)
        cur = cur.parent


def shader_token(shader: str) -> str:
    return re.sub(r'[^A-Za-z0-9_]', '', shader.removeprefix('Torappu/Particles/'))


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument('--tasks', default='B08,B25,B26', help='Comma-separated BossRoster task ids')
    args = ap.parse_args()
    tasks = [t.strip() for t in args.tasks.split(',') if t.strip()]

    shaders_dir = PROJECT / 'Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders/Shaders'
    ported_shaders = {p.stem for p in shaders_dir.glob('*.shader')}
    builtin_ok = {'Legacy Shaders/Particles/Alpha Blended Premultiply', 'Particles/Standard Unlit'}

    # Existing NativeDefenders bundles we can share by stable source-byte ID without duplicating disk bytes
    def_manifest = json.loads((PROJECT / 'Assets/Data/ArtCatalogs/NativeDefenders/manifest.json').read_text('utf-8'))
    existing_bundles = {b['id']: b for b in def_manifest['bundles']}

    fx_index = json.loads((BOSS_ROOT / 'FX-CONTAINER-INDEX.json').read_text('utf-8'))
    cab = json.loads((SOURCE / 'cab-map.json').read_text('utf-8'))
    cab.update(cabmap())
    nc_path = BOSS_ROOT / 'native-cache' / 'bundles.json'
    if nc_path.is_file():
        for b in json.loads(nc_path.read_text('utf-8')).get('bundles', []):
            sp = Path(b['source'])
            if not sp.is_file():
                continue
            try:
                ue_scan = UnityPy.load(str(sp))
                for bundle in ue_scan.files.values():
                    if hasattr(bundle, 'files'):
                        for fn in bundle.files:
                            cab.setdefault(fn.lower(), str(sp))
            except Exception:
                pass
    env = fx.AssetEnv(SOURCE, cab)

    # Collect target clips for each requested attacker task
    rows = {}
    prefab_to_source = {}
    for task in tasks:
        mf_path = PROJECT / f'Assets/Data/ArtCatalogs/BossRosterFx/{task}/manifest.json'
        mf = json.loads(mf_path.read_text('utf-8'))
        for clip in mf['clips']:
            raw = clip['key']
            ab = fx_index.get(raw)
            if not ab or not Path(ab).is_file():
                print(f'SKIP_MISSING_SOURCE {task}/{raw}', flush=True)
                continue
            key = f'attacker/{task}/{raw}'
            rows[key] = dict(
                key=key,
                task=task,
                sourcePrefab=raw,
                loop=bool(clip.get('loop', False)),
                duration=float(clip.get('duration', 3.0)),
            )
            prefab_to_source[raw.lower()] = Path(ab)

    # Load all root bundles and gather prefab assets
    prefabs = {}
    assets = {}
    for path in sorted(set(prefab_to_source.values())):
        env.load(str(path))
        for k, obj in env.prefabs(str(path)).items():
            prefabs[k.lower()] = obj
        for sf in env.loaded[str(path)]:
            for asset in sf.container:
                if asset.endswith('.prefab'):
                    assets[asset.rsplit('/', 1)[-1][:-7].lower()] = asset

    # Transitive dependency closure across CAB externals
    stack = [sf for group in env.loaded.values() for sf in group]
    visited = set()
    while stack:
        sf = stack.pop()
        if id(sf) in visited:
            continue
        visited.add(id(sf))
        for e in sf.externals:
            k = e.path.split('/')[-1].lower()
            if 'unity default' in k or 'unity_builtin' in k:
                continue
            if k not in env.cabs:
                raise RuntimeError('Missing source CAB: ' + k)
            dep_path = Path(env.cabs[k])
            for dep in list(env.load(str(dep_path))):
                stack.append(dep)

    art_root = PROJECT / 'Assets/Art/VFX/Attackers/Native/Resources/NativeAttackers'
    bundles_out = art_root / 'Bundles'
    cat_root = PROJECT / 'Assets/Data/ArtCatalogs/NativeAttackers'
    ensure_asset_folder(bundles_out)
    ensure_asset_folder(cat_root)

    # Stable IDs derived strictly from original source bytes
    source_ids = {}
    for src in sorted(env.loaded):
        raw_bytes = Path(src).read_bytes()
        source_ids[src] = 'b_' + sha(raw_bytes)[:24]

    bundles = []
    transcodes = []
    reused_count = 0
    created_count = 0

    for src in sorted(env.loaded):
        path = Path(src)
        bid = source_ids[src]
        source_hash = sha(path.read_bytes())

        dependencies = set()
        for sf in env.loaded[src]:
            for e in sf.externals:
                k = e.path.split('/')[-1].lower()
                if k in env.cabs:
                    dep = source_ids.get(str(Path(env.cabs[k])))
                    if dep and dep != bid:
                        dependencies.add(dep)

        if bid in existing_bundles:
            # Reuse the already-installed NativeDefenders bundle directly (0 extra bytes!)
            reused = existing_bundles[bid]
            bundles.append(dict(
                id=bid,
                resource=reused['resource'],
                sha256=reused['sha256'],
                bytes=reused['bytes'],
                dependencies=sorted(set(reused.get('dependencies', [])) | dependencies),
            ))
            transcodes.append(dict(
                id=bid,
                source=str(path),
                sourceSHA256=source_hash,
                reusedFromNativeDefenders=True,
            ))
            reused_count += 1
            print(f'REUSE_SHARED_BUNDLE {bid} {path.name}', flush=True)
            continue

        ue = UnityPy.load(src)
        changed_textures = []
        removed_mono_refs = 0

        for obj in ue.objects:
            if obj.type.name == 'Texture2D':
                data = obj.read()
                img = data.image.convert('RGBA')
                decoded = img.tobytes()
                oldfmt = int(data.m_TextureFormat)
                oldmip = getattr(data, 'm_MipCount', 1)
                data.set_image(img, target_format=TextureFormat.RGBA32, mipmap_count=1)
                data.save()
                if data.image.convert('RGBA').tobytes() != decoded:
                    raise RuntimeError('Decoded texture pixel mismatch: ' + data.m_Name)
                changed_textures.append(dict(
                    name=data.m_Name,
                    pathID=obj.path_id,
                    oldFormat=oldfmt,
                    newFormat=4,
                    mipCountBefore=oldmip,
                    mipCountAfter=1,
                    width=img.width,
                    height=img.height,
                    decodedRGBA_SHA256=sha(decoded),
                ))
            elif obj.type.name == 'GameObject':
                tree = obj.read_typetree()
                old_comps = tree.get('m_Component', [])
                keep = []
                dropped = 0
                for entry in old_comps:
                    ref = entry.get('component', {})
                    pid = ref.get('m_PathID', 0)
                    fid = ref.get('m_FileID', 0)
                    if pid and fid == 0:
                        comp = obj.assets_file.objects.get(pid)
                        if comp is not None and comp.type.value == 114:
                            dropped += 1
                            continue
                    keep.append(entry)
                if dropped:
                    wanted = copy.deepcopy(tree)
                    wanted['m_Component'] = keep
                    obj.save_typetree(wanted)
                    removed_mono_refs += dropped

        dest = bundles_out / (bid + '.bytes')
        for bundle in ue.files.values():
            for sf in bundle.files.values():
                if hasattr(sf, '_m_target_platform'):
                    sf._m_target_platform = 19
                    sf.target_platform = BuildTarget.StandaloneWindows64
                    sf.mark_changed()
            dest.write_bytes(bundle.save('lz4'))

        ensure_meta(dest)
        out_bytes = dest.read_bytes()
        if len(out_bytes) >= 100_000_000:
            raise RuntimeError(f'Bundle exceeds Git size limit: {dest} ({len(out_bytes)} bytes)')

        bundles.append(dict(
            id=bid,
            resource='NativeAttackers/Bundles/' + bid,
            sha256=sha(out_bytes),
            bytes=len(out_bytes),
            dependencies=sorted(dependencies),
        ))
        transcodes.append(dict(
            id=bid,
            source=str(path),
            sourceSHA256=source_hash,
            convertedSHA256=sha(out_bytes),
            bytes=len(out_bytes),
            decodedTextures=len(changed_textures),
            removedMonoBehaviourReferences=removed_mono_refs,
            reusedFromNativeDefenders=False,
        ))
        created_count += 1
        print(f'NEW_BUNDLE_READY {bid} {len(out_bytes)} bytes ({len(changed_textures)} tex, {removed_mono_refs} mono stripped) {path.name}', flush=True)

    # Extract typed prefab metadata (nodes, renderers, serialized material properties, scripts)
    effects = []
    for c in sorted(rows.values(), key=lambda x: x['key']):
        raw = c['sourcePrefab'].lower()
        root = prefabs.get(raw)
        if root is None:
            raise RuntimeError('Missing original prefab: ' + raw)
        nodes = []
        renderers = []

        def walk(go, indices, path):
            gd = env.tt(go)
            node = dict(
                indices=indices,
                path=path,
                active=bool(gd.get('m_IsActive', 1)),
                delay=-1,
                delayToPlay=0,
                delayToFinish=0,
                isLoop=False,
                uv=[],
                scripts=[],
                transformPathId=0,
            )
            for comp in gd.get('m_Component', []):
                _, obj = env.resolve(go.assets_file, comp.get('component'))
                if obj is None:
                    continue
                if obj.type.name == 'Transform':
                    node['transformPathId'] = obj.path_id
                elif obj.type.name == 'MonoBehaviour':
                    _, kind = env.script(obj)
                    fields = {k: v for k, v in env.tt(obj).items() if k not in ['m_GameObject', 'm_Script', 'm_Name']}
                    node['scripts'].append(dict(type=kind, fields=json.dumps(fields, ensure_ascii=False, separators=(',', ':'))))
                    if kind == 'FxDelay':
                        node['delay'] = float(fields['_delayTime'])
                    elif (kind == 'FxUVTweener' or kind == 'FxUVTweenerAdvance' and not fields.get('extraMapSettings')) and fields.get('m_Enabled', 1):
                        node['uv'].append(fields)
                    elif kind in ['ParticleEffect', 'ProjectileEffect']:
                        node.update(
                            delayToPlay=float(fields.get('_delayToPlay', 0)),
                            delayToFinish=float(fields.get('_delayToFinish', 0)),
                            isLoop=bool(fields.get('_isLoop', 0)),
                        )
                elif obj.type.name.endswith('Renderer'):
                    rd = env.tt(obj)
                    mats = []
                    for ref in rd.get('m_Materials', []):
                        sf, mo = env.resolve(obj.assets_file, ref)
                        if mo is None:
                            mats.append(None)
                            continue
                        mt = env.tt(mo)
                        _, so = env.resolve(mo.assets_file, mt['m_Shader'])
                        st = env.tt(so)
                        shader = st.get('m_Name') or st.get('m_ParsedForm', {}).get('m_Name', '?')
                        if shader.startswith('Torappu/'):
                            tok = shader_token(shader)
                            if tok not in ported_shaders:
                                raise RuntimeError(f'Unsupported Torappu shader in {c["key"]}: {shader} ({tok})')
                            res_shader = 'NativeDefenders/Shaders/' + tok
                        elif shader in builtin_ok:
                            res_shader = ''
                        else:
                            raise RuntimeError(f'Unsupported shader in {c["key"]}: {shader}')
                        props = mt['m_SavedProperties']
                        name = mt['m_Name']
                        sourceid = sf.name + '/' + str(mo.path_id)
                        keywords = mt.get('m_ValidKeywords') or mt.get('m_ShaderKeywords') or []
                        keywords = keywords.split() if isinstance(keywords, str) else keywords
                        mats.append(dict(
                            sourceId=sourceid,
                            name=name,
                            shader=shader,
                            resourceShader=res_shader,
                            renderQueue=int(mt.get('m_CustomRenderQueue', -1)),
                            keywords=keywords,
                            floats=[dict(name=k, value=v) for k, v in props.get('m_Floats', [])] + [dict(name=k, value=v) for k, v in props.get('m_Ints', [])],
                            colors=[dict(name=k, value=v) for k, v in props.get('m_Colors', [])],
                            textures=[dict(name=k, scale=v['m_Scale'], offset=v['m_Offset']) for k, v in props.get('m_TexEnvs', [])],
                        ))
                    renderers.append(dict(
                        indices=indices,
                        path=path,
                        kind=obj.type.name,
                        sortingOrder=int(rd.get('m_SortingOrder', 0)),
                        materials=mats,
                    ))
            nodes.append(node)
            for i, child in enumerate(fx.go_children(env, go)):
                walk(child, indices + [i], path + '/' + env.tt(child).get('m_Name', '?'))

        walk(root, [], raw)
        actual = prefab_to_source[raw]
        bundleid = source_ids[str(actual)]
        effects.append(dict(
            key=c['key'],
            bundle=bundleid,
            asset=assets[raw],
            sourcePrefab=raw,
            loop=bool(c['loop']),
            duration=float(c['duration']),
            nodes=nodes,
            renderers=renderers,
        ))

    catalog = dict(version=1, bundles=bundles, effects=effects)
    dump(cat_root / 'manifest.json', catalog)
    ensure_meta(cat_root / 'manifest.json')
    shutil.copyfile(cat_root / 'manifest.json', art_root / 'Catalog.bytes')
    ensure_meta(art_root / 'Catalog.bytes')

    sources_doc = dict(
        date='2026-12-12',
        status='PREPARED_NATIVE_ATTACKER_PROTOTYPES',
        rights='Original proprietary Hypergryph media. Local integration does not grant open redistribution permission.',
        scope=f'Native Unity ParticleSystem/Mesh/Animator/Shader VFX prototypes for attackers: {", ".join(tasks)}. Shared dependency bundles reused from NativeDefenders.',
        tasks=tasks,
        effectCount=len(effects),
        reusedBundles=reused_count,
        newBundles=created_count,
        newBundlesTotalBytes=sum(t.get('bytes', 0) for t in transcodes if not t.get('reusedFromNativeDefenders')),
        bundles=transcodes,
    )
    dump(cat_root / 'sources.json', sources_doc)
    ensure_meta(cat_root / 'sources.json')

    print(
        f'NATIVE_ATTACKERS_PREPARED tasks={tasks} effects={len(effects)} '
        f'reused={reused_count} new={created_count} newBytes={sources_doc["newBundlesTotalBytes"]}',
        flush=True,
    )


if __name__ == '__main__':
    main()
