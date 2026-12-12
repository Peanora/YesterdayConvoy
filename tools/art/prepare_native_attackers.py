"""Package original Arknights native Unity VFX prefabs (ParticleSystem/Mesh/Animator/Trail/Line/Shader)
for ALL 50 active attacker units & summons into Resources/NativeAttackers, directly from the local
Windows PC Arknights client (reusing NativeDefenders shared bundles and keeping Windows-native DXT/BC7
textures uncompressed/re-transcoded cleanly to avoid bloat).
"""
from pathlib import Path
import argparse, copy, hashlib, json, re, shutil, sys, uuid

PROJECT = Path(r'E:/珍贵资料/昨日圆车')
SOURCE = Path(r'E:/珍贵资料/昨日圆车_美术预览/2026-11-05_泥岩原作技能-v1')
BOSS_ROOT = Path(r'E:/珍贵资料/昨日圆车_美术预览/2026-11-11_26位Boss原作整备-v1/native-fx')
AK_WIN = Path(r'E:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/StreamingAssets/AB/Windows')
AK_PER = Path(r'E:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/PersistentData/Bundles')
SPEC_JSON = Path(r'E:/珍贵资料/昨日圆车_美术预览/2026-12-12_全怪物原作特效重构预览/full_50_monster_vfx_spec.json')

sys.path[:0] = [str(SOURCE / 'tools-python'), str(SOURCE / 'external-tools'), str(BOSS_ROOT)]
import aklz4, UnityPy, fx
from UnityPy.enums import BuildTarget, TextureFormat
from acquire_actors import cabmap

# Texture formats natively supported by Windows D3D11 without ASTC/ETC2 software transcoding
WIN_NATIVE_TEX_FORMATS = {
    int(TextureFormat.Alpha8),
    int(TextureFormat.RGB24),
    int(TextureFormat.RGBA32),
    int(TextureFormat.ARGB32),
    int(TextureFormat.BGRA32),
    int(TextureFormat.R8),
    int(TextureFormat.RG16),
    int(TextureFormat.R16),
    int(TextureFormat.DXT1),
    int(TextureFormat.DXT5),
    int(TextureFormat.BC4),
    int(TextureFormat.BC5),
    int(TextureFormat.BC6H),
    int(TextureFormat.BC7),
    int(TextureFormat.RGBAHalf),
    int(TextureFormat.RGBAFloat),
    int(TextureFormat.RHalf),
    int(TextureFormat.RGHalf),
}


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


def logical_key(root: Path, p: Path) -> str:
    rel = p.relative_to(root).as_posix().lower()
    return re.sub(r'\.[0-9a-f]{6}\.ab$', '.ab', rel)


def classify_role_slots(m: dict, available_keys: set, prefab_info: dict) -> dict:
    """Build deterministic semantic bindings for a monster from its verified original Arknights FX prefabs."""
    keys = [x['key'] for x in m['fxList'] if x['key'] in available_keys]
    # Filter out utility placeholders that should not play as attack/skill bursts
    filtered = [
        k for k in keys
        if k not in ('common_empty', 'common_invisible', 'common_disarm_icon', 'common_invincible_01', 'common_invincible_03')
        and not k.startswith('trap_')
        and not k.startswith('screen_')
        and not k.startswith('map_')
    ]
    spec_keys = [k for k in filtered if not k.startswith('common_')]
    pool = spec_keys if spec_keys else filtered

    def pick_all(preds, limit=3, exclude=None):
        out = []
        ex = set(exclude or ())
        for pred in preds:
            for k in pool:
                if k in ex or k in out:
                    continue
                if pred(k):
                    out.append(k)
                    if len(out) >= limit:
                        return out
        return out

    # LineRenderer continuous beams (e.g. M31 flamethrower)
    line_beams = [k for k in pool if prefab_info.get(k, {}).get('lines', 0) > 0]

    # Separate attack vs skill vs aura vs phase vs death
    death = pick_all([
        lambda k: '_die' in k or 'die_' in k or 'death' in k,
    ], limit=2)

    phase_start = pick_all([
        lambda k: ('reborn' in k or 'revive' in k or 'phase' in k) and 'loop' not in k and 'buff' not in k and 'trail' not in k and 'die' not in k,
    ], limit=2, exclude=death)

    aura = pick_all([
        lambda k: ('buff' in k or 'loop' in k or 'idle' in k or 'aura' in k) and 'hit' not in k and 'die' not in k and 'skill_0' not in k,
        lambda k: 'buff' in k and 'hit' not in k and 'die' not in k,
    ], limit=2, exclude=death)

    attack_trail = pick_all([
        lambda k: 'attack' in k and ('trail' in k or 'proj' in k or 'bullet' in k),
        lambda k: 'trail' in k and 'skill' not in k and 'reborn' not in k,
    ], limit=2, exclude=death + line_beams)

    attack_start = pick_all([
        lambda k: 'attack' in k and 'start' in k and 'trail' not in k,
        lambda k: 'attack' in k and 'hit' not in k and 'trail' not in k and 'weapon' not in k,
    ], limit=2, exclude=death + line_beams + attack_trail)

    attack_hit = pick_all([
        lambda k: 'attack' in k and ('hit' in k or 'explode' in k),
        lambda k: ('_hit' in k or 'hit_' in k) and 'skill' not in k and 'die' not in k,
    ], limit=2, exclude=death)

    skill_trail = pick_all([
        lambda k: 'skill' in k and ('trail' in k or 'proj' in k or 'bullet' in k),
        lambda k: ('trail' in k or 'proj' in k) and k not in attack_trail,
    ], limit=2, exclude=death + line_beams)

    skill_range = pick_all([
        lambda k: 'skill' in k and ('range' in k or 'ground' in k or 'area' in k or 'zone' in k),
        lambda k: ('range' in k or 'ground' in k) and 'die' not in k,
    ], limit=2, exclude=death + aura)

    skill_start = pick_all([
        lambda k: 'skill' in k and ('start' in k or 'cast' in k) and 'range' not in k and 'trail' not in k,
        lambda k: 'skill' in k and 'hit' not in k and 'buff' not in k and 'range' not in k and 'trail' not in k,
    ], limit=3, exclude=death + line_beams + skill_trail + skill_range)

    skill_hit = pick_all([
        lambda k: 'skill' in k and ('hit' in k or 'explode' in k or 'burst' in k or 'blast' in k),
        lambda k: ('hit' in k or 'explode' in k or 'swallow' in k) and k not in attack_hit and 'die' not in k,
    ], limit=3, exclude=death)

    # Smart fallbacks so EVERY monster has crisp attack & skill feedback from its real original prefabs
    if not attack_hit and filtered:
        fb = [k for k in filtered if 'hit' in k and 'die' not in k]
        attack_hit = fb[:1] if fb else (skill_hit[:1] if skill_hit else pool[:1])
    if not skill_hit:
        skill_hit = attack_hit[:1]
    if not skill_start and attack_start:
        skill_start = attack_start[:1]
    if not skill_trail and attack_trail:
        skill_trail = attack_trail[:1]

    return {
        'artId': m['artId'],
        'uid': m['uid'],
        'task': m.get('task') or m['artId'],
        'name': m['name'],
        'model': m['model'],
        'attackStart': attack_start,
        'attackTrail': attack_trail,
        'attackHit': attack_hit,
        'skillStart': skill_start,
        'skillTrail': skill_trail,
        'skillHit': skill_hit,
        'skillRange': skill_range,
        'aura': aura,
        'phaseStart': phase_start,
        'death': death,
        'lineBeams': line_beams,
    }


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument('--all50', action='store_true', default=True, help='Package all 50 active monsters and summons')
    args = ap.parse_args()

    shaders_dir = PROJECT / 'Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders/Shaders'
    ported_shaders = {p.stem for p in shaders_dir.glob('*.shader')}
    builtin_ok = {
        'Legacy Shaders/Particles/Alpha Blended Premultiply',
        'Particles/Standard Unlit',
        'Sprites/Default',
        'Legacy Shaders/Particles/Additive',
        'Legacy Shaders/Particles/Alpha Blended',
        'Unlit/Transparent',
        'Unlit/Texture',
        'Standard',
        'Mobile/Particles/Additive',
        'Mobile/Particles/Alpha Blended',
        'Hidden/InternalErrorShader',
    }
    print(f'Loaded {len(ported_shaders)} ported Torappu shaders from NativeDefenders/Shaders.', flush=True)

    # Existing NativeDefenders bundles we can share by stable source-byte ID (0 extra bytes!)
    def_manifest = json.loads((PROJECT / 'Assets/Data/ArtCatalogs/NativeDefenders/manifest.json').read_text('utf-8'))
    existing_def_bundles = {b['id']: b for b in def_manifest['bundles']}

    # Index local Windows PC Arknights client bundles (PersistentData overrides StreamingAssets)
    pc_bundle_map = {}
    for p in AK_WIN.rglob('*.ab'):
        pc_bundle_map[logical_key(AK_WIN, p)] = p
    for p in AK_PER.rglob('*.ab'):
        pc_bundle_map[logical_key(AK_PER, p)] = p
    print(f'Indexed {len(pc_bundle_map)} official PC client bundles.', flush=True)

    # Load verified 50-monster original VFX spec
    spec = json.loads(SPEC_JSON.read_text('utf-8'))
    prefab_bundle_paths = spec.get('prefabBundlePaths', {})

    # Build CAB map prioritizing PC client shared FX/shader bundles, falling back to existing mobile cab-map
    cab = {}
    old_cab = json.loads((SOURCE / 'cab-map.json').read_text('utf-8'))
    for ck, cp in old_cab.items():
        if Path(cp).is_file():
            cab[ck.lower()] = cp
    for ck, cp in cabmap().items():
        if Path(cp).is_file():
            cab[ck.lower()] = cp

    # Scan PC client shared bundles + all root bundles for CABs (PC overrides mobile so DXT/BC7 & latest prefabs win!)
    root_bundle_set = sorted({bp for bp in prefab_bundle_paths.values() if bp and Path(bp).is_file()})
    pc_shared = [
        str(pc_bundle_map[k]) for k in pc_bundle_map
        if k == '[uc]shaders.ab'
        or k.startswith('refs/fx/')
        or k.startswith('arts/effects/')
        or k in ('battle/prefabs/effects/common.ab', 'battle/[pack]common.ab')
    ]
    print(f'Scanning {len(root_bundle_set)} root bundles + {len(pc_shared)} PC shared FX bundles for CABs...', flush=True)
    for bp_str in root_bundle_set + pc_shared:
        try:
            ue_scan = UnityPy.load(bp_str)
            for bundle in ue_scan.files.values():
                if hasattr(bundle, 'files'):
                    for fn in bundle.files:
                        cab[fn.lower()] = bp_str
        except Exception:
            pass

    # Also build shader PathID -> name map directly from PC [uc]shaders.ab for rock-solid shader resolution
    pc_shader_names = {}
    if '[uc]shaders.ab' in pc_bundle_map:
        s_ue = UnityPy.load(str(pc_bundle_map['[uc]shaders.ab']))
        for bf in s_ue.files.values():
            if hasattr(bf, 'files'):
                for sub in bf.files.values():
                    for pid, obj in sub.objects.items():
                        if obj.type.name == 'Shader':
                            try:
                                st = obj.read_typetree()
                                nm = st.get('m_Name') or st.get('m_ParsedForm', {}).get('m_Name', '')
                                if nm:
                                    pc_shader_names[pid] = nm
                            except Exception:
                                pass

    env = fx.AssetEnv(SOURCE, cab)

    # Collect EVERY monster's original FX keys, normalized under attacker/<artId>/<prefabName>
    # Also retain attacker/<task>/<prefabName> alias if artId != task (e.g. M14 -> B18, M20 -> B17, TALULAH_TRIAL -> B16)
    rows = {}
    prefab_to_source = {}
    for m in spec['monsters']:
        art_id = m['artId']
        # Load duration/loop hints from BossRosterFx if present
        clip_hints = {}
        if m.get('task'):
            br_mf = PROJECT / f'Assets/Data/ArtCatalogs/BossRosterFx/{m["task"]}/manifest.json'
            if br_mf.exists():
                for c in json.loads(br_mf.read_text('utf-8')).get('clips', []):
                    clip_hints[c['key'].lower()] = (bool(c.get('loop', False)), float(c.get('duration', 3.0)))

        for fx_item in m['fxList']:
            raw = fx_item['key'].lower()
            bp = prefab_bundle_paths.get(raw)
            if not bp or not Path(bp).is_file():
                continue
            loop_h, dur_h = clip_hints.get(raw, (False, 3.0))
            if any(w in raw for w in ('loop', 'buff', 'idle', 'aura', 'range')):
                loop_h = True
            key = f'attacker/{art_id}/{raw}'
            rows[key] = dict(
                key=key,
                artId=art_id,
                sourcePrefab=raw,
                loop=loop_h,
                duration=dur_h,
            )
            prefab_to_source[raw] = Path(bp)

    print(f'Collected {len(rows)} monster-FX entries across {len(prefab_to_source)} unique prefabs.', flush=True)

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
    missing_cabs = set()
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
                missing_cabs.add(k)
                continue
            dep_path = Path(env.cabs[k])
            for dep in list(env.load(str(dep_path))):
                stack.append(dep)
    if missing_cabs:
        print(f'WARNING: {len(missing_cabs)} external CABs unresolved: {sorted(missing_cabs)[:8]}', flush=True)

    art_root = PROJECT / 'Assets/Art/VFX/Attackers/Native/Resources/NativeAttackers'
    bundles_out = art_root / 'Bundles'
    cat_root = PROJECT / 'Assets/Data/ArtCatalogs/NativeAttackers'
    ensure_asset_folder(bundles_out)
    ensure_asset_folder(cat_root)

    # Clean stale old bundles before writing fresh complete 50-monster bundle set
    # Also scan NativeDefenders bundles by internal CAB name + PathIDs to avoid ANY Unity
    # "AssetBundle 'Memory' can't be loaded because another AssetBundle with the same files is already loaded"
    # collisions:
    #   - If NativeDefenders already has the CAB with >= all PathIDs, reuse that NativeDefenders bundle directly!
    #   - If our newer PC bundle has extra PathIDs for a colliding CAB, remap the CAB deterministically
    #     (CAB-<md5>) in bundle.files, SerializedFile.name, m_StreamData.path, and all SerializedFile.externals!
    def_cab_map = {}  # cab_lower -> (def_bid, set_of_pids)
    for db in def_manifest['bundles']:
        db_path = PROJECT / 'Assets/Art/VFX/Defenders/Native/Resources' / (db['resource'] + '.bytes')
        if not db_path.is_file():
            continue
        due = UnityPy.load(str(db_path))
        d_cabs = [k.lower() for k in due.cabs.keys() if not k.lower().endswith('.ress') and not k.lower().endswith('.resource')]
        d_pids = {(o.assets_file.name.lower(), o.path_id) for o in due.objects}
        for c in d_cabs:
            def_cab_map[c] = (db['id'], d_pids)

    source_ids = {}
    cab_rename = {}  # old_cab_lower -> new_cab_name (exact 36-char CAB-<32hex>)
    reused_by_cab = {}  # src -> def_bid
    for src in sorted(env.loaded):
        raw_bytes = Path(src).read_bytes()
        default_bid = 'b_' + sha(raw_bytes)[:24]
        s_cabs = [sf.name.lower() for sf in env.loaded[src]]
        s_pids = {(sf.name.lower(), o.path_id) for sf in env.loaded[src] for o in sf.objects.values()}
        if default_bid in existing_def_bundles:
            source_ids[src] = default_bid
            reused_by_cab[src] = default_bid
            continue
        # Check if every CAB in this bundle is already covered with identical/superset PathIDs in NativeDefenders
        if s_cabs and all(c in def_cab_map for c in s_cabs):
            def_bids = {def_cab_map[c][0] for c in s_cabs}
            if len(def_bids) == 1:
                dbid = next(iter(def_bids))
                dpids = def_cab_map[s_cabs[0]][1]
                if s_pids <= dpids:
                    source_ids[src] = dbid
                    reused_by_cab[src] = dbid
                    continue
        # Otherwise, keep as NativeAttackers bundle; remap any CAB that collides with NativeDefenders
        source_ids[src] = default_bid
        for c in s_cabs:
            if c in def_cab_map and c not in cab_rename:
                cab_rename[c] = 'CAB-' + hashlib.md5(('atk:' + c).encode('utf-8')).hexdigest()

    print(
        f'CAB dedup plan: reuse_from_defenders={len(reused_by_cab)}, '
        f'remap_superset_cabs={len(cab_rename)}, total_loaded={len(env.loaded)}',
        flush=True,
    )

    keep_bundle_ids = {source_ids[s] for s in env.loaded if s not in reused_by_cab}
    for old_b in list(bundles_out.glob('b_*.bytes')):
        if old_b.stem not in keep_bundle_ids:
            old_b.unlink()
            old_meta = Path(str(old_b) + '.meta')
            if old_meta.exists():
                old_meta.unlink()

    bundles = []
    transcodes = []
    reused_count = 0
    created_count = 0
    kept_existing_count = 0

    def remap_cab_str(text: str) -> str:
        if not text or not cab_rename:
            return text
        low = text.lower()
        for old_c, new_c in cab_rename.items():
            if old_c in low:
                text = re.sub(re.escape(old_c), new_c, text, flags=re.IGNORECASE)
                low = text.lower()
        return text

    for src in sorted(env.loaded):
        path = Path(src)
        bid = source_ids[src]
        source_hash = sha(path.read_bytes())

        if src in reused_by_cab:
            reused = existing_def_bundles[bid]
            bundles.append(dict(
                id=bid,
                resource=reused['resource'],
                sha256=reused['sha256'],
                bytes=reused['bytes'],
                dependencies=sorted(reused.get('dependencies', [])),
            ))
            transcodes.append(dict(
                id=bid,
                source=str(path),
                sourceSHA256=source_hash,
                reusedFromNativeDefenders=True,
            ))
            reused_count += 1
            continue

        dependencies = set()
        for sf in env.loaded[src]:
            for e in sf.externals:
                k = e.path.split('/')[-1].lower()
                if k in env.cabs:
                    dep = source_ids.get(str(Path(env.cabs[k])))
                    if dep and dep != bid:
                        dependencies.add(dep)

        dest = bundles_out / (bid + '.bytes')
        is_pc_win = str(AK_WIN).lower() in str(path).lower() or str(AK_PER).lower() in str(path).lower()

        ue = UnityPy.load(src)
        transcoded_textures = 0
        kept_win_textures = 0
        removed_mono_refs = 0
        stripped_mb_by_sf = {}  # id(sf) -> set of stripped MonoBehaviour path_ids
        remapped_streams = 0
        remapped_externals = 0

        for obj in ue.objects:
            if obj.type.name == 'Texture2D':
                data = obj.read()
                oldfmt = int(data.m_TextureFormat)
                if is_pc_win and oldfmt in WIN_NATIVE_TEX_FORMATS:
                    # Native Windows DXT1/DXT5/BC7/RGBA32 — keep native GPU format (4x smaller, zero loss!)
                    kept_win_textures += 1
                    # Still rewrite m_StreamData.path if this bundle's CAB was remapped
                    if cab_rename:
                        tree = obj.read_typetree()
                        sd = tree.get('m_StreamData')
                        if isinstance(sd, dict) and sd.get('path'):
                            new_p = remap_cab_str(sd['path'])
                            if new_p != sd['path']:
                                wanted = copy.deepcopy(tree)
                                wanted['m_StreamData']['path'] = new_p
                                obj.save_typetree(wanted)
                                remapped_streams += 1
                else:
                    try:
                        img = data.image.convert('RGBA')
                        data.set_image(img, target_format=TextureFormat.RGBA32, mipmap_count=1)
                        data.save()
                        transcoded_textures += 1
                    except Exception:
                        pass
            elif obj.type.name in ('Mesh', 'AudioClip') and cab_rename:
                try:
                    tree = obj.read_typetree()
                    changed_s = False
                    wanted = None
                    sd = tree.get('m_StreamData')
                    if isinstance(sd, dict) and sd.get('path'):
                        new_p = remap_cab_str(sd['path'])
                        if new_p != sd['path']:
                            wanted = copy.deepcopy(tree)
                            wanted['m_StreamData']['path'] = new_p
                            changed_s = True
                    res = tree.get('m_Resource')
                    if isinstance(res, dict) and res.get('m_Source'):
                        new_p = remap_cab_str(res['m_Source'])
                        if new_p != res['m_Source']:
                            if wanted is None:
                                wanted = copy.deepcopy(tree)
                            wanted['m_Resource']['m_Source'] = new_p
                            changed_s = True
                    if changed_s and wanted is not None:
                        obj.save_typetree(wanted)
                        remapped_streams += 1
                except Exception:
                    pass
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
                            stripped_mb_by_sf.setdefault(id(obj.assets_file), set()).add(pid)
                            continue
                    keep.append(entry)
                if dropped:
                    wanted = copy.deepcopy(tree)
                    wanted['m_Component'] = keep
                    obj.save_typetree(wanted)
                    removed_mono_refs += dropped

        # Purge stripped MonoBehaviours from AssetBundle.m_PreloadTable & sf.objects so Unity
        # never logs "GameObject '...' does not reference component MonoBehaviour. Fixing."
        for bundle in ue.files.values():
            for sf in bundle.files.values():
                if not hasattr(sf, 'objects'):
                    continue
                mb_pids = stripped_mb_by_sf.get(id(sf))
                if not mb_pids:
                    continue
                for o in list(sf.objects.values()):
                    if o.type.name == 'AssetBundle':
                        t = copy.deepcopy(o.read_typetree())
                        old_pt = t.get('m_PreloadTable', [])
                        new_pt = []
                        slice_cache = {}
                        new_container = []
                        for ck, info in t.get('m_Container', []):
                            asset_ref = info.get('asset', {})
                            if asset_ref.get('m_FileID', 0) == 0 and asset_ref.get('m_PathID', 0) in mb_pids:
                                continue
                            oidx = info['preloadIndex']
                            osz = info['preloadSize']
                            cache_key = (oidx, osz)
                            if cache_key in slice_cache:
                                nidx, nsz = slice_cache[cache_key]
                            else:
                                sl = [
                                    x for x in old_pt[oidx:oidx + osz]
                                    if not (x.get('m_FileID', 0) == 0 and x.get('m_PathID', 0) in mb_pids)
                                ]
                                nidx, nsz = len(new_pt), len(sl)
                                new_pt.extend(sl)
                                slice_cache[cache_key] = (nidx, nsz)
                            info['preloadIndex'] = nidx
                            info['preloadSize'] = nsz
                            new_container.append((ck, info))
                        t['m_PreloadTable'] = new_pt
                        t['m_Container'] = new_container
                        o.save_typetree(t)
                for pid in mb_pids:
                    sf.objects.pop(pid, None)
                sf.mark_changed()

        for bundle in ue.files.values():
            if cab_rename and hasattr(bundle, 'files'):
                new_files = {}
                for fn, sf in bundle.files.items():
                    new_fn = remap_cab_str(fn)
                    if hasattr(sf, 'name') and sf.name:
                        new_sf_name = remap_cab_str(sf.name)
                        if new_sf_name != sf.name:
                            sf.name = new_sf_name
                            if hasattr(sf, 'mark_changed'):
                                sf.mark_changed()
                    if hasattr(sf, 'externals'):
                        for ext in sf.externals:
                            new_ep = remap_cab_str(ext.path)
                            if new_ep != ext.path:
                                ext.path = new_ep
                                remapped_externals += 1
                                if hasattr(sf, 'mark_changed'):
                                    sf.mark_changed()
                    new_files[new_fn] = sf
                bundle.files = new_files
            for sf in bundle.files.values():
                if hasattr(sf, '_m_target_platform'):
                    sf._m_target_platform = 19
                    sf.target_platform = BuildTarget.StandaloneWindows64
                    sf.mark_changed()
            dest.write_bytes(bundle.save('lz4'))

        ensure_meta(dest)
        out_bytes = dest.read_bytes()
        if len(out_bytes) >= 95_000_000:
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
            keptWindowsNativeTextures=kept_win_textures,
            transcodedTextures=transcoded_textures,
            removedMonoBehaviourReferences=removed_mono_refs,
            reusedFromNativeDefenders=False,
        ))
        created_count += 1
        print(f'NEW_BUNDLE {bid} {len(out_bytes)//1024} KB (winTex={kept_win_textures}, rgba={transcoded_textures}, mono={removed_mono_refs}) {path.name}', flush=True)

    # Extract typed prefab metadata ONCE per unique sourcePrefab, then map to all monster keys!
    parsed_prefab_cache = {}  # raw -> (nodes, renderers, info_dict)
    skipped_prefabs = {}

    for raw in sorted(prefab_to_source):
        root = prefabs.get(raw)
        if root is None or raw not in assets:
            skipped_prefabs[raw] = 'missing_in_bundle'
            continue
        nodes = []
        renderers = []
        info = {'lines': 0, 'trails': 0, 'ps': 0, 'mesh': 0}
        unsupported = None

        def walk(go, indices, path):
            nonlocal unsupported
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
                    try:
                        _, kind = env.script(obj)
                        fields = {k: v for k, v in env.tt(obj).items() if k not in ['m_GameObject', 'm_Script', 'm_Name']}
                    except Exception:
                        continue
                    node['scripts'].append(dict(type=kind, fields=json.dumps(fields, ensure_ascii=False, separators=(',', ':'))))
                    if kind == 'FxDelay':
                        node['delay'] = float(fields.get('_delayTime', 0))
                    elif (kind == 'FxUVTweener' or kind == 'FxUVTweenerAdvance' and not fields.get('extraMapSettings')) and fields.get('m_Enabled', 1):
                        node['uv'].append(fields)
                    elif kind in ['ParticleEffect', 'ProjectileEffect']:
                        node.update(
                            delayToPlay=float(fields.get('_delayToPlay', 0)),
                            delayToFinish=float(fields.get('_delayToFinish', 0)),
                            isLoop=bool(fields.get('_isLoop', 0)),
                        )
                elif obj.type.name.endswith('Renderer'):
                    if obj.type.name == 'LineRenderer': info['lines'] += 1
                    elif obj.type.name == 'TrailRenderer': info['trails'] += 1
                    elif obj.type.name == 'ParticleSystemRenderer': info['ps'] += 1
                    elif obj.type.name == 'MeshRenderer': info['mesh'] += 1
                    rd = env.tt(obj)
                    mats = []
                    for ref in rd.get('m_Materials', []):
                        sf, mo = env.resolve(obj.assets_file, ref)
                        if mo is None:
                            mats.append(None)
                            continue
                        mt = env.tt(mo)
                        sh_ref = mt.get('m_Shader', {})
                        _, so = env.resolve(mo.assets_file, sh_ref)
                        shader = ''
                        if so is not None:
                            st = env.tt(so)
                            shader = st.get('m_Name') or st.get('m_ParsedForm', {}).get('m_Name', '')
                        if not shader:
                            shader = pc_shader_names.get(sh_ref.get('m_PathID', 0), '?')
                        if shader.startswith('Torappu/'):
                            tok = shader_token(shader)
                            if tok in ported_shaders:
                                res_shader = 'NativeDefenders/Shaders/' + tok
                            elif shader == 'Torappu/Particles-L2D/Disturb/Disturb(CustomData)':
                                res_shader = 'NativeDefenders/Shaders/DisturbDisturbCustomData'
                            elif 'Additive' in shader or 'Add' in shader:
                                res_shader = 'NativeDefenders/Shaders/Additive'
                            else:
                                res_shader = 'NativeDefenders/Shaders/AlphaBlend'
                                print(f'  SHADER_FALLBACK {raw}: {shader} -> AlphaBlend', flush=True)
                        elif shader in builtin_ok:
                            res_shader = ''
                        else:
                            # Safe fallback for rare legacy shaders (e.g. Custom/Particles)
                            res_shader = 'NativeDefenders/Shaders/Additive' if 'add' in shader.lower() else 'NativeDefenders/Shaders/AlphaBlend'
                            print(f'  SHADER_FALLBACK {raw}: {shader} -> {res_shader}', flush=True)

                        props = mt.get('m_SavedProperties', {})
                        name = mt.get('m_Name', '')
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
        parsed_prefab_cache[raw] = (nodes, renderers, info)

    effects = []
    available_raw = set(parsed_prefab_cache.keys())
    prefab_info_map = {k: v[2] for k, v in parsed_prefab_cache.items()}

    for c in sorted(rows.values(), key=lambda x: x['key']):
        raw = c['sourcePrefab']
        if raw not in parsed_prefab_cache:
            continue
        nodes, renderers, _ = parsed_prefab_cache[raw]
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

    # Generate unified 50-monster semantic bindings manifest!
    binding_entries = [classify_role_slots(m, available_raw, prefab_info_map) for m in spec['monsters']]
    bindings_doc = dict(version=1, monsters=binding_entries)

    catalog = dict(version=1, bundles=bundles, effects=effects)
    dump(cat_root / 'manifest.json', catalog)
    ensure_meta(cat_root / 'manifest.json')
    shutil.copyfile(cat_root / 'manifest.json', art_root / 'Catalog.bytes')
    ensure_meta(art_root / 'Catalog.bytes')

    dump(cat_root / 'bindings.json', bindings_doc)
    ensure_meta(cat_root / 'bindings.json')
    shutil.copyfile(cat_root / 'bindings.json', art_root / 'Bindings.bytes')
    ensure_meta(art_root / 'Bindings.bytes')

    total_new_bytes = sum(t.get('bytes', 0) for t in transcodes if not t.get('reusedFromNativeDefenders'))
    sources_doc = dict(
        date='2026-12-12',
        status='PREPARED_ALL_50_NATIVE_ATTACKERS',
        rights='Original proprietary Hypergryph media from local PC Arknights client. Local integration does not grant open redistribution permission.',
        scope='Full 50 active attackers & summons (47 playable cards + 3 summons) native Unity ParticleSystem/Mesh/Animator/Trail/Line/Torappu-Shader VFX package.',
        monsterCount=len(binding_entries),
        uniquePrefabs=len(parsed_prefab_cache),
        effectEntries=len(effects),
        reusedBundles=reused_count,
        newBundles=created_count + kept_existing_count,
        newBundlesTotalBytes=total_new_bytes,
        skippedPrefabs=skipped_prefabs,
        bundles=transcodes,
    )
    dump(cat_root / 'sources.json', sources_doc)
    ensure_meta(cat_root / 'sources.json')

    print(
        f'ALL_50_NATIVE_ATTACKERS_READY monsters={len(binding_entries)} uniquePrefabs={len(parsed_prefab_cache)} '
        f'effectEntries={len(effects)} reusedBundles={reused_count} newBundles={created_count + kept_existing_count} '
        f'totalMB={total_new_bytes / 1024 / 1024:.2f} MB skipped={len(skipped_prefabs)}',
        flush=True,
    )


if __name__ == '__main__':
    main()
