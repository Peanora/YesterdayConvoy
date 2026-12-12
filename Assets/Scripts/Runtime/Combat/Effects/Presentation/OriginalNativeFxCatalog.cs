using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    internal struct OriginalNativeFxPose
    {
        public Vector3 Position,Scale,Direction;
        public Quaternion BasisRotation;
        public bool FlipX;
        public int? FormationSortingOrder;
        public OriginalNativeFxPose(Vector3 position,Quaternion basisRotation,Vector3 direction,bool flipX=false,Vector3 scale=default)
        {Position=position;BasisRotation=basisRotation;Direction=direction;FlipX=flipX;Scale=scale==default?Vector3.one:scale;FormationSortingOrder=null;}
    }
    internal readonly struct OriginalNativeFxPathPoint
    {
        public readonly Vector3 Position,Direction;public readonly double At;public readonly bool Turn;
        public OriginalNativeFxPathPoint(Vector3 position,double at,Vector3 direction=default,bool turn=false){Position=position;At=at;Direction=direction;Turn=turn;}
    }
    internal struct OriginalNativeFxPlacement
    {
        public bool HasParticleDriver,HasProjectileDriver,HoldByOwner,UseBodyRotation,IsLoop,HasFollowMountPoint,KeepOriginRotation,FollowScale,FollowScaleSign,UsePlaybackSpeed,OverwriteHeight;
        public int SpawnLocation,RotateType,MountPoint;
        public float HeightOffset,ScaleMultiplier,LimitedPlaybackSpeed,MaxLifetime;
        public string BackEffect;
    }
    internal static class OriginalNativeFxCatalog
    {
        [Serializable] internal sealed class Manifest {public int version;public Bundle[] bundles;public Effect[] effects;}
        [Serializable] internal sealed class Bundle {public string id,resource,sha256;public long bytes;public string[] dependencies;}
        [Serializable] internal sealed class Effect {public string key,bundle,asset,sourcePrefab;public bool loop;public float duration;public Node[] nodes;public Renderer[] renderers;}
        [Serializable] internal sealed class Node {public int[] indices;public long transformPathId;public string path;public bool active,isLoop;public float delay=-1,delayToPlay,delayToFinish;public UV[] uv;public Script[] scripts;}
        [Serializable] internal sealed class Script {public string type,fields;}
        [Serializable] internal sealed class UV {public int keepInitOffset,protectMainUV,useSecondMap,protectSecondUV;public float xspeed,yspeed,secondXSpeed,secondYSpeed;public string secondMapName;}
        [Serializable] internal sealed class Renderer {public int[] indices;public string path,kind;public int sortingOrder;public Material[] materials;}
        [Serializable] internal sealed class Material {public string sourceId,name,shader,resourceShader;public int renderQueue=-1;public string[] keywords;public Float[] floats;public Colour[] colors;public Texture[] textures;}
        [Serializable] internal sealed class Float {public string name;public float value;}
        [Serializable] internal sealed class Colour {public string name;public Color value;}
        [Serializable] internal sealed class Texture {public string name;public Vector2 scale,offset;}
        [Serializable] internal sealed class Reference {public int m_FileID;public long m_PathID;}
        [Serializable] internal sealed class Particle
        {
            public int _spawnLocation,_rotateType,_mainDir,_leftIsDefault,_useBodyRotation,_holdByOwner,_isLoop,_usePlaybackSpeed,_overwriteHeight;
            public float _heightOffset,_delayToPlay,_delayToFinish,_limitedPlaybackSpeed=2,_maxLifetime=-1;
            public Reference _rotationY,_rotationZ,_flipZ,_bodyTransofrm;
            public SubDelay[] _subFXDelayConfigs;
        }
        [Serializable] internal sealed class SubDelay {public Reference transform;public float delayTime;}
        [Serializable] internal sealed class BackSwitcher {public string _backEffect;}
        [Serializable] internal sealed class Mount {public int _mountPointType,_keepOriginRotation,_followScale,_followScaleSign;public float _scaleMultiplier=1;}
        [Serializable] internal sealed class AttackerBindingsManifest {public int version;public AttackerBinding[] monsters;}
        [Serializable] internal sealed class AttackerBinding
        {
            public string artId,uid,task,name,model;
            public string[] attackStart,attackTrail,attackHit,skillStart,skillTrail,skillHit,skillRange,aura,phaseStart,death,lineBeams;
        }
        static readonly Dictionary<string,Effect> effects=new Dictionary<string,Effect>(StringComparer.Ordinal);
        static readonly Dictionary<string,Bundle> sources=new Dictionary<string,Bundle>(StringComparer.Ordinal);
        static readonly Dictionary<string,AssetBundle> loaded=new Dictionary<string,AssetBundle>(StringComparer.Ordinal);
        static readonly Dictionary<string,GameObject> prefabs=new Dictionary<string,GameObject>(StringComparer.Ordinal);
        static readonly Dictionary<string,AttackerBinding> attackerBindings=new Dictionary<string,AttackerBinding>(StringComparer.Ordinal);
        static readonly HashSet<string> loadingBundles=new HashSet<string>(StringComparer.Ordinal);
        static readonly HashSet<string> loadingPrefabs=new HashSet<string>(StringComparer.Ordinal);
        static bool read;
        static void Read()
        {
            if(read)return;
            LoadCatalogResource("NativeDefenders/Catalog", required: false);
            LoadCatalogResource("NativeAttackers/Catalog", required: false);
            LoadAttackerBindings("NativeAttackers/Bindings");
            read=true;
        }
        static void LoadAttackerBindings(string resourcePath)
        {
            var text=Resources.Load<TextAsset>(resourcePath);
            if(text==null)return;
            var data=JsonUtility.FromJson<AttackerBindingsManifest>(text.text);
            Resources.UnloadAsset(text);
            if(data?.monsters==null)return;
            foreach(var m in data.monsters)
            {
                if(m==null||string.IsNullOrEmpty(m.artId))continue;
                attackerBindings[m.artId]=m;
            }
        }
        static void LoadCatalogResource(string resourcePath, bool required)
        {
            var text=Resources.Load<TextAsset>(resourcePath);
            if(text==null)
            {
                if(required)throw new FileNotFoundException("Missing original native effect catalog: "+resourcePath);
                return;
            }
            var data=JsonUtility.FromJson<Manifest>(text.text);Resources.UnloadAsset(text);
            if(data==null||data.version!=1||data.effects==null||data.bundles==null)throw new InvalidDataException("Invalid original native effect catalog: "+resourcePath);
            foreach(var b in data.bundles)
            {
                if(string.IsNullOrEmpty(b.id)||string.IsNullOrEmpty(b.resource)||b.resource.Contains("..")||b.resource.Contains("\\"))
                    throw new InvalidDataException("Invalid native bundle record.");
                if(!sources.ContainsKey(b.id))sources.Add(b.id,b);
            }
            foreach(var e in data.effects)
            {
                bool validPrefix=e!=null&&!string.IsNullOrEmpty(e.key)&&(e.key.StartsWith("defender/",StringComparison.Ordinal)&&!e.key.StartsWith("defender/D27/",StringComparison.Ordinal)||e.key.StartsWith("attacker/",StringComparison.Ordinal));
                if(!validPrefix||effects.ContainsKey(e.key)||!sources.ContainsKey(e.bundle)||string.IsNullOrEmpty(e.asset))
                    throw new InvalidDataException("Invalid native effect record: "+e?.key);
                // JsonUtility can materialize a JSON null array element as an
                // empty class. Restore that original empty material slot before
                // any schema check, expansion or shader/texture restoration.
                foreach(var renderer in e.renderers??Array.Empty<Renderer>())
                    for(int slot=0;slot<(renderer.materials?.Length??0);slot++)
                    {
                        var m=renderer.materials[slot];
                        if(m!=null&&m.sourceId==null&&m.name==null&&m.shader==null&&m.resourceShader==null&&m.keywords==null&&m.floats==null&&m.colors==null&&m.textures==null)renderer.materials[slot]=null;
                    }
                effects.Add(e.key,e);
            }
        }
        internal static bool Supports(string key){Read();return key!=null&&effects.ContainsKey(key);}
        internal static IEnumerable<string> KeysFor(string artId)
        {
            Read();
            string prefix="defender/"+artId+"/";
            return effects.Keys.Where(key=>key.StartsWith(prefix,StringComparison.Ordinal));
        }
        internal static bool HasAttacker(string artId)
        {
            Read();
            if(string.IsNullOrEmpty(artId))return false;
            if(attackerBindings.ContainsKey(artId))return true;
            string prefix="attacker/"+artId+"/";
            return effects.Keys.Any(k=>k.StartsWith(prefix,StringComparison.Ordinal));
        }
        internal static bool TryGetAttackerBindings(string artId,out AttackerBinding binding)
        {
            Read();
            binding=null;
            return !string.IsNullOrEmpty(artId)&&attackerBindings.TryGetValue(artId,out binding);
        }
        internal static IReadOnlyCollection<string> AllAttackerArtIds
        {
            get { Read(); return attackerBindings.Keys; }
        }
        internal static IEnumerable<string> KeysForAttacker(string artId)
        {
            Read();
            if(string.IsNullOrEmpty(artId))return Array.Empty<string>();
            string prefix="attacker/"+artId+"/";
            return effects.Keys.Where(key=>key.StartsWith(prefix,StringComparison.Ordinal));
        }
        internal static bool TryGetPlacement(string key,out OriginalNativeFxPlacement placement)
        {
            placement=default;Read();if(key==null||!effects.TryGetValue(key,out var effect))return false;
            placement.IsLoop=effect.loop;placement.ScaleMultiplier=1;
            foreach(var node in effect.nodes??Array.Empty<Node>())foreach(var script in node.scripts??Array.Empty<Script>())
            {
                if(script.type=="ParticleEffect")
                {
                    var p=JsonUtility.FromJson<Particle>(script.fields);placement.HasParticleDriver=true;placement.SpawnLocation=p._spawnLocation;placement.RotateType=p._rotateType;placement.HoldByOwner=p._holdByOwner!=0;placement.UseBodyRotation=p._useBodyRotation!=0;placement.IsLoop=p._isLoop!=0;placement.HeightOffset=p._heightOffset;placement.OverwriteHeight=p._overwriteHeight!=0;placement.UsePlaybackSpeed=p._usePlaybackSpeed!=0;placement.LimitedPlaybackSpeed=p._limitedPlaybackSpeed;placement.MaxLifetime=p._maxLifetime;
                }
                else if(script.type=="ProjectileEffect")placement.HasProjectileDriver=true;
                else if(script.type=="SwitchableBackEffect")placement.BackEffect=JsonUtility.FromJson<BackSwitcher>(script.fields)._backEffect;
                else if(script.type=="FollowMountPoint")
                {
                    var m=JsonUtility.FromJson<Mount>(script.fields);placement.HasFollowMountPoint=true;placement.MountPoint=m._mountPointType;placement.KeepOriginRotation=m._keepOriginRotation!=0;placement.FollowScale=m._followScale!=0;placement.FollowScaleSign=m._followScaleSign!=0;placement.ScaleMultiplier=m._scaleMultiplier;
                }
            }
            return true;
        }
        internal static IEnumerator Prepare(IEnumerable<string> keys)
        {
            Read();var requested=(keys??Array.Empty<string>()).Where(Supports).Distinct().Select(k=>effects[k]).ToArray();
            // Archived bundles are loaded before their platform material adapters run.
            // Keep their diagnostic messages in the Player log and out of the battle HUD.
            if(!Application.isEditor&&requested.Length>0)
            {
                Debug.developerConsoleEnabled=false;
                Debug.developerConsoleVisible=false;
            }
            var needed=new HashSet<string>(StringComparer.Ordinal);
            void Include(string id){if(!needed.Add(id))return;foreach(var dep in sources[id].dependencies??Array.Empty<string>())Include(dep);}
            foreach(var effect in requested)Include(effect.bundle);
            foreach(var id in needed)
            {
                while(loadingBundles.Contains(id))yield return null;
                if(loaded.ContainsKey(id))continue;
                loadingBundles.Add(id);
                try
                {
                    var source=sources[id];
                    var resource=Resources.LoadAsync<TextAsset>(source.resource);yield return resource;
                    var text=resource.asset as TextAsset;if(text==null)throw new FileNotFoundException("Missing original native bundle resource: "+source.resource);
                    var bytes=text.bytes;if(source.bytes>0&&bytes.LongLength!=source.bytes)throw new InvalidDataException("Original native bundle length mismatch: "+id);
                    var request=AssetBundle.LoadFromMemoryAsync(bytes);yield return request;Resources.UnloadAsset(text);
                    if(request.assetBundle==null)throw new InvalidDataException("Original native bundle load failed: "+id);
                    loaded.Add(id,request.assetBundle);
                }
                finally { loadingBundles.Remove(id); }
            }
            foreach(var effect in requested)
            {
                string identity=effect.bundle+"/"+effect.asset;
                while(loadingPrefabs.Contains(identity))yield return null;
                if(prefabs.ContainsKey(identity))continue;
                loadingPrefabs.Add(identity);
                try
                {
                    var request=loaded[effect.bundle].LoadAssetAsync<GameObject>(effect.asset);yield return request;
                    var prefab=request.asset as GameObject;if(prefab==null)throw new InvalidDataException("Missing original native prefab: "+effect.key);
                    prefabs.Add(identity,prefab);
                }
                finally { loadingPrefabs.Remove(identity); }
            }
        }
        internal static bool TryPrepared(string key,out Effect effect,out GameObject prefab)
        {
            Read();prefab=null;return effects.TryGetValue(key,out effect)&&prefabs.TryGetValue(effect.bundle+"/"+effect.asset,out prefab);
        }
        internal static Shader ShaderFor(Material material)
        {
            if(!string.IsNullOrEmpty(material.resourceShader))
            {
                var shader=Resources.Load<Shader>(material.resourceShader);if(shader!=null&&shader.isSupported)return shader;
                throw new InvalidDataException("Missing or unsupported original native shader adapter: "+material.shader+" -> "+material.resourceShader);
            }
            string builtin=material.shader=="Legacy Shaders/Particles/Alpha Blended Premultiply"?"BuiltinPremultiply":material.shader=="Particles/Standard Unlit"?"BuiltinStandardUnlit":null;
            var reference=builtin==null?null:Resources.Load<UnityEngine.Material>("NativeDefenders/Shaders/"+builtin);
            if(reference!=null&&reference.shader!=null&&reference.shader.isSupported)return reference.shader;
            if(!string.IsNullOrEmpty(material.shader))
            {
                var found=Shader.Find(material.shader);
                if(found!=null&&found.isSupported)return found;
            }
            string fallbackRes=material.shader!=null&&material.shader.IndexOf("Add",StringComparison.OrdinalIgnoreCase)>=0
                ?"NativeDefenders/Shaders/Additive":"NativeDefenders/Shaders/AlphaBlend";
            var fallback=Resources.Load<Shader>(fallbackRes);
            if(fallback!=null&&fallback.isSupported)return fallback;
            throw new InvalidDataException("Missing original native builtin shader reference: "+material.shader);
        }
    }
}
