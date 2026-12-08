using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Editor
{
    /// <summary>Saves true-3D modular scenery with hand-painted UV trim textures, normals, AO, and height fog.</summary>
    public static partial class FormationBackdropTools
    {
        const string Art = "Assets/Art/Environment/Formation/Backdrops";
        const string PrimitiveArt = "Assets/Art/Environment/Formation/PreviewMaps";
        const string RootName = "Painted surroundings";

        static readonly (FormationBattleMaps.Board Board, Action<Backdrop> Dress)[] Maps =
        {
            (FormationBattleMaps.Board.Canyon, Canyon),
            (FormationBattleMaps.Board.Street, Street),
            (FormationBattleMaps.Board.Hall, Hall),
            (FormationBattleMaps.Board.Ice, Ice),
            (FormationBattleMaps.Board.ElevatedInterchange, ElevatedInterchange),
            (FormationBattleMaps.Board.Saltworks, Saltworks),
            (FormationBattleMaps.Board.BasaltHeatExchange, BasaltHeatExchange),
            (FormationBattleMaps.Board.StormSubstation, StormSubstation),
            (FormationBattleMaps.Board.SubterraneanArchive, SubterraneanArchive),
            (FormationBattleMaps.Board.NightFreight, NightFreight),
        };

        [MenuItem("Yesterday Convoy/Formation Battle/Apply Approved Painted Surroundings")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save all scenes and exit Play before authoring the surroundings.");

            ConfigureBackdropTextureImporters();

            var originalScene = SceneManager.GetActiveScene();
            var opened = new List<Scene>();
            var changed = new List<FormationMapScene>();
            try
            {
                foreach (var (board, dress) in Maps)
                {
                    string path = FormationBattleMaps.ScenePath(board);
                    bool alreadyOpen = SceneManager.GetSceneByPath(path).isLoaded;
                    var map = FormationBattleTools.OpenMapForEditing(board);
                    if (!alreadyOpen)
                        opened.Add(map.gameObject.scene);
                    if (map.transform.Find(RootName) is Transform previous)
                        Object.DestroyImmediate(previous.gameObject);
                    var root = new GameObject(RootName);
                    SceneManager.MoveGameObjectToScene(root, map.gameObject.scene);
                    root.transform.SetParent(map.transform, false);

                    string stem = Path.GetFileNameWithoutExtension(path);
                    HideSupersededSurroundings(map, board);
                    dress(new Backdrop(root.transform, stem));
                    CheckFootprint(board, root);
                    changed.Add(map);
                }

                AssetDatabase.SaveAssets();
                foreach (var map in changed)
                {
                    var scene = map.gameObject.scene;
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                        throw new InvalidOperationException("Could not save " + scene.path);
                }
                Debug.Log("FORMATION_BACKDROP_AUTHOR_PASS: ten saved maps with independent, collider-free surroundings.");
            }
            finally
            {
                foreach (var scene in opened)
                    EditorSceneManager.CloseScene(scene, true);
                if (originalScene.IsValid() && originalScene.isLoaded)
                    SceneManager.SetActiveScene(originalScene);
            }
        }

        static void ConfigureBackdropTextureImporters()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Art });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool isNormal = path.EndsWith("_N.png", StringComparison.OrdinalIgnoreCase);
                bool dirty = false;
                if (isNormal && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    dirty = true;
                }
                else if (!isNormal && importer.textureType != TextureImporterType.Default)
                {
                    importer.textureType = TextureImporterType.Default;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
                if (importer.anisoLevel < 8) { importer.anisoLevel = 8; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
                if (importer.maxTextureSize < 1024) { importer.maxTextureSize = 1024; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }
        }

        static void HideSupersededSurroundings(FormationMapScene map, FormationBattleMaps.Board board)
        {
            switch (board)
            {
                case FormationBattleMaps.Board.Canyon:
                    var dressing = map.canyonScenery[1].transform;
                    HideNamed(dressing, name => name == "Native canyon wall" || name == "Native rear cliff" || name == "Native rear sand bank");
                    TintRiver(dressing);
                    break;
                case FormationBattleMaps.Board.Street:
                    HideNamed(map.terrain.transform.Find("Surroundings"), name =>
                        name == "S_outworld_building_115" || name == "S_outworld_building_116" ||
                        name == "S_outworld_floor_175");
                    break;
                case FormationBattleMaps.Board.Hall:
                    HideNamed(map.terrain.transform.Find("Surroundings"), name =>
                        name == "S_outworld_buliding_190" || name == "S_outworld_buliding_192" ||
                        name == "S_outworld_buliding_204" || name == "S_outworld_buliding_208");
                    HideNamed(map.terrain.transform.Find("Surroundings"),
                        name => name == "S_outworld_ground_147", minimumWidth: 20f);
                    break;
                case FormationBattleMaps.Board.Ice:
                    HideNamed(map.terrain.transform.Find("Surroundings"), name =>
                        name == "iceland2" || name == "mountain_rock88" || name == "mountain_rock94" ||
                        name == "mountain_rock97" || name == "mountain_rock99");
                    break;
                default:
                    var scenery = map.transform.Find("Surroundings");
                    if (scenery == null)
                        throw new InvalidOperationException("Missing legacy surroundings for " + board);
                    foreach (Transform part in scenery)
                        if (!RetainedStructure(board, part.name))
                            Hide(part);
                    break;
            }
        }

        static bool RetainedStructure(FormationBattleMaps.Board board, string name) => board switch
        {
            FormationBattleMaps.Board.ElevatedInterchange => name == "Station deck structure",
            FormationBattleMaps.Board.Saltworks => name == "Piers over the salt wash",
            FormationBattleMaps.Board.BasaltHeatExchange => name == "Low cooling channel below the deck edge",
            FormationBattleMaps.Board.SubterraneanArchive => name == "South channel",
            _ => false
        };

        static void HideNamed(Transform scope, Func<string, bool> matches, float minimumWidth = 0f)
        {
            if (scope == null)
                throw new InvalidOperationException("Missing the original backdrop group.");
            var pieces = scope.GetComponentsInChildren<Transform>(true)
                .Where(piece => matches(piece.name) && (minimumWidth <= 0f ||
                    piece.TryGetComponent<MeshRenderer>(out var renderer) && renderer.bounds.size.x > minimumWidth))
                .ToArray();
            if (pieces.Length == 0)
                throw new InvalidOperationException("No matching legacy backdrop objects in " + scope.name);
            foreach (var piece in pieces)
                Hide(piece);
        }

        static void Hide(Transform piece)
        {
            if (!piece.gameObject.activeSelf)
                return;
            piece.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece.gameObject);
        }

        static void TintRiver(Transform dressing)
        {
            var river = dressing.Find("Native canyon river").GetComponent<MeshRenderer>();
            string folder = Art + "/Canyon";
            string path = folder + "/Jade River.mat";
            var finish = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (finish == null)
            {
                finish = new Material(river.sharedMaterial);
                AssetDatabase.CreateAsset(finish, path);
            }
            finish.SetColor("_Tint", ColorFrom(0x1C6559));
            finish.SetFloat("_BackdropShade", .72f);
            EditorUtility.SetDirty(finish);
            river.sharedMaterial = finish;
        }

        static void CheckFootprint(FormationBattleMaps.Board board, GameObject root)
        {
            const float halfWidth = 10.97f;
            const float halfDepth = 3.97f;
            const float floor = .12f;
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0 || root.GetComponentInChildren<Collider>(true) != null)
                throw new InvalidOperationException("Incomplete scenery for " + board);
            foreach (var renderer in renderers)
            {
                var bounds = renderer.bounds;
                if (bounds.max.y > floor && bounds.min.x < halfWidth && bounds.max.x > -halfWidth &&
                    bounds.min.z < halfDepth && bounds.max.z > -halfDepth)
                    throw new InvalidOperationException($"{board} scenery '{renderer.name}' reaches into the board: {bounds}");
            }
            Debug.Log($"FORMATION_BACKDROP_STORED {board} {renderers.Length} renderers");
        }

        static Color ColorFrom(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        internal struct Atmosphere
        {
            public uint FogRgb;
            public float FogBottomY, FogTopY, FogStrength;
            public float AoBottomY, AoTopY, AoStrength;
            public float Wetness, PuddleScale;
            public uint PuddleRgb;
        }

        sealed class Backdrop
        {
            readonly Transform root;
            readonly string textures;
            readonly string materials;
            readonly Mesh cube = AssetDatabase.LoadAssetAtPath<Mesh>(PrimitiveArt + "/Box.asset");
            readonly Mesh cylinder = AssetDatabase.LoadAssetAtPath<Mesh>(PrimitiveArt + "/Cylinder.asset");
            readonly Shader standard = Shader.Find("Standard");
            readonly Shader painted = Shader.Find("YesterdayConvoy/Painted Surroundings");
            readonly Shader architecture = Shader.Find("YesterdayConvoy/Painted Architecture");
            Atmosphere atmosphere;

            public Backdrop(Transform root, string stem)
            {
                this.root = root;
                textures = Art + "/" + stem;
                materials = textures + "/Finishes";
                EnsureFolder(materials);
                if (cube == null || cylinder == null || standard == null || painted == null || architecture == null)
                    throw new InvalidOperationException("Missing scenery shaders or shared meshes.");
                atmosphere = new Atmosphere
                {
                    FogRgb = 0x808898, FogBottomY = -6f, FogTopY = -1f, FogStrength = 0f,
                    AoBottomY = -2.2f, AoTopY = 0.6f, AoStrength = 0.24f,
                    Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x7A94A8
                };
            }

            public void SetAtmosphere(Atmosphere value) => atmosphere = value;

            public void Box(string name, Vector3 center, Vector3 size, uint rgb, string skin = null, float yaw = 0f,
                string topSkin = null, uint topRgb = 0xFFFFFF, float worldScale = -1f, bool castShadow = false,
                float metallic = -1f, float gloss = -1f, float wetness = -1f) =>
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0), cube,
                    Finish(rgb, skin, false, topSkin, topRgb, worldScale, metallic, gloss, wetness), castShadow);

            public void BevelBox(string name, Vector3 center, Vector3 size, uint rgb, string skin, float yaw = 0f,
                string topSkin = null, uint topRgb = 0xFFFFFF, float worldScale = -1f, bool castShadow = true,
                float metallic = -1f, float gloss = -1f) =>
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0), SavedMesh("Beveled Box V2", BeveledBoxMesh),
                    Finish(rgb, skin, false, topSkin, topRgb, worldScale, metallic, gloss, 0f), castShadow);

            /// <summary>UV-mapped 3D box using Painted Architecture (hand-painted albedo + baked normal + optional warm window glow).</summary>
            public void ArchBox(string name, Vector3 center, Vector3 size, string skin, uint tintRgb = 0xFFFFFF,
                float tileX = 1f, float tileY = 1f, float yaw = 0f, bool castShadow = true,
                float metallic = 0.05f, float gloss = 0.22f, float glowThreshold = 1.2f, uint glowRgb = 0xFFCC77) =>
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0), SavedMesh("Arch Box UV", ArchBoxMesh),
                    ArchFinish(skin, tintRgb, tileX, tileY, metallic, gloss, glowThreshold, glowRgb), castShadow);

            /// <summary>UV-mapped 3D cylinder / pipe / silo using Painted Architecture.</summary>
            public void ArchCylinder(string name, Vector3 from, Vector3 to, float radius, string skin, uint tintRgb = 0xFFFFFF,
                float tileX = 1f, float tileY = 1f, float metallic = 0.35f, float gloss = 0.42f, bool castShadow = true)
            {
                Vector3 axis = to - from;
                Piece(name, (from + to) * .5f, new Vector3(radius * 2f, axis.magnitude * .5f, radius * 2f),
                    Quaternion.FromToRotation(Vector3.up, axis), cylinder,
                    ArchFinish(skin, tintRgb, tileX, tileY, metallic, gloss, 1.2f, 0x000000), castShadow);
            }

            public void Glow(string name, Vector3 center, Vector3 size, uint rgb, float yaw = 0f) =>
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0), cube, Finish(rgb, null, true), false);

            public void Tube(string name, Vector3 from, Vector3 to, float radius, uint rgb, string skin = null,
                float metallic = -1f, float gloss = -1f, bool castShadow = false)
            {
                Vector3 axis = to - from;
                Piece(name, (from + to) * .5f, new Vector3(radius * 2f, axis.magnitude * .5f, radius * 2f),
                    Quaternion.FromToRotation(Vector3.up, axis), cylinder,
                    Finish(rgb, skin, false, null, 0xFFFFFF, -1f, metallic, gloss, 0f), castShadow);
            }

            public void Rock(string name, Vector3 center, Vector3 size, uint rgb, string skin = "Stone", float yaw = 0f, int seed = 0,
                string topSkin = null, uint topRgb = 0xFFFFFF, float worldScale = -1f, bool castShadow = false)
            {
                int variant = (seed & int.MaxValue) % 6;
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0),
                    SavedMesh($"Stratified Bench V2 {variant + 1}", () => StrataBenchMesh(variant)),
                    Finish(rgb, skin, false, topSkin, topRgb, worldScale), castShadow);
            }

            public void HexColumn(string name, Vector3 center, Vector3 size, uint rgb, string skin = "Stone", float yaw = 0f, int seed = 0,
                string topSkin = null, uint topRgb = 0xFFFFFF, bool castShadow = true)
            {
                int variant = (seed & int.MaxValue) % 4;
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0),
                    SavedMesh($"Hex Basalt Column {variant + 1}", () => HexColumnMesh(variant)),
                    Finish(rgb, skin, false, topSkin, topRgb, .34f, 0.04f, 0.16f), castShadow);
            }

            public void CrystalSerac(string name, Vector3 center, Vector3 size, uint rgb, string skin = "Stone", float yaw = 0f, int seed = 0,
                string topSkin = null, uint topRgb = 0xFFFFFF, bool castShadow = true)
            {
                int variant = (seed & int.MaxValue) % 4;
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0),
                    SavedMesh($"Crystal Ice Serac {variant + 1}", () => CrystalSeracMesh(variant)),
                    Finish(rgb, skin, false, topSkin, topRgb, .28f, 0.06f, 0.44f), castShadow);
            }

            public void QuarryArc(string name, Vector3 center, float innerR, float outerR, float height,
                float startDeg, float endDeg, int segments, uint sideRgb, string sideSkin, uint topRgb, string topSkin,
                float worldScale = .22f, bool castShadow = true)
            {
                string key = $"QuarryArc_{Mathf.RoundToInt(innerR * 10)}_{Mathf.RoundToInt(outerR * 10)}_{Mathf.RoundToInt(startDeg)}_{Mathf.RoundToInt(endDeg)}_{segments}";
                var mesh = SavedMesh(key, () => CurvedTerraceArcMesh(innerR, outerR, startDeg, endDeg, segments));
                Piece(name, center, new Vector3(1f, height, 1f), Quaternion.identity, mesh,
                    Finish(sideRgb, sideSkin, false, topSkin, topRgb, worldScale), castShadow);
            }

            public void Gable(string name, Vector3 center, Vector3 size, uint rgb, string skin = "Roof", float yaw = 0f, bool castShadow = true) =>
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0), SavedMesh("Pitched Roof V2", RoofMesh),
                    skin == null ? Finish(rgb, null) : ArchFinish(skin, rgb, Mathf.Max(1f, size.x * 0.5f), Mathf.Max(1f, size.z * 0.5f), 0.06f, 0.18f, 1.2f, 0x000000),
                    castShadow);

            public void Arch(string name, Vector3 bottom, float width, float height, float depth, float masonry,
                uint rgb, string skin = "Wall", float yaw = 0f, bool castShadow = true)
            {
                int wall = Mathf.Clamp(Mathf.RoundToInt(masonry / width * 20), 2, 5);
                var mesh = SavedMesh($"Masonry Arch V2 {wall}", () => ArchMesh(wall * .05f));
                Piece(name, bottom, new Vector3(width, height, depth), Quaternion.Euler(0, yaw, 0), mesh,
                    Finish(rgb, skin, false, null, 0xFFFFFF, .32f), castShadow);
            }

            void Piece(string name, Vector3 center, Vector3 size, Quaternion rotation, Mesh mesh, Material material, bool castShadow)
            {
                if (Mathf.Min(size.x, size.y, size.z) <= 0f)
                    throw new ArgumentOutOfRangeException(nameof(size), $"Invalid size for {name}: {size}");
                var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(root, false);
                piece.transform.SetLocalPositionAndRotation(center, rotation);
                piece.transform.localScale = size;
                piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            Material ArchFinish(string skin, uint tintRgb, float tileX, float tileY,
                float metallic, float gloss, float glowThreshold, uint glowRgb)
            {
                string key = $"Arch_{skin}_{tintRgb:X6}_{Mathf.RoundToInt(tileX * 10)}x{Mathf.RoundToInt(tileY * 10)}_{Mathf.RoundToInt(glowThreshold * 10)}";
                string path = materials + "/" + key + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool created = material == null;
                if (created)
                    material = new Material(architecture) { name = key };
                else
                    material.shader = architecture;

                var texture = LoadSkinTexture(skin);
                material.SetColor("_Color", ColorFrom(tintRgb));
                material.SetTexture("_MainTex", texture);
                material.SetTextureScale("_MainTex", new Vector2(tileX, tileY));

                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}/{skin}_N.png");
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.SetTextureScale("_BumpMap", new Vector2(tileX, tileY));
                    material.SetFloat("_BumpScale", 0.92f);
                }
                else
                {
                    material.SetTexture("_BumpMap", null);
                    material.SetFloat("_BumpScale", 0f);
                }

                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Glossiness", gloss);
                material.SetFloat("_EmissionThreshold", glowThreshold);
                material.SetColor("_EmissionColor", ColorFrom(glowRgb) * 1.45f);
                ApplyAtmosphere(material, 0f);

                if (created) AssetDatabase.CreateAsset(material, path);
                else EditorUtility.SetDirty(material);
                return material;
            }

            Material Finish(uint rgb, string skin, bool glow = false, string topSkin = null, uint topRgb = 0xFFFFFF,
                float worldScale = -1f, float metallic = -1f, float gloss = -1f, float wetness = -1f)
            {
                string scaleTag = worldScale > 0 ? $"_s{Mathf.RoundToInt(worldScale * 100)}" : "";
                string topTag = !string.IsNullOrEmpty(topSkin) ? $"_t{topSkin}_{topRgb:X6}" : "";
                string wetTag = wetness > 0.01f ? $"_w{Mathf.RoundToInt(wetness * 100)}" : "";
                string finishName = $"{skin ?? (glow ? "Lamp" : "Solid")} {rgb:X6}{topTag}{scaleTag}{wetTag}";
                string path = materials + "/" + finishName + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool created = material == null;
                var targetShader = skin == null ? standard : painted;
                if (created)
                    material = new Material(targetShader) { name = finishName };
                else
                    material.shader = targetShader;

                var color = ColorFrom(rgb);
                material.SetColor("_Color", color);
                if (skin != null)
                {
                    var texture = LoadSkinTexture(skin);
                    material.SetTexture("_MainTex", texture);
                    float ws = worldScale > 0f ? worldScale : (skin == "Ground" ? .20f : .30f);
                    material.SetFloat("_WorldScale", ws);
                    material.SetFloat("_TopWorldScale", ws * .92f);
                    material.SetFloat("_Metallic", metallic >= 0f ? metallic : (skin == "Metal" ? .36f : .03f));
                    material.SetFloat("_Glossiness", gloss >= 0f ? gloss : (skin == "Metal" ? .38f : .16f));
                    material.SetFloat("_MacroStrength", skin == "Ground" ? .15f : .10f);
                    material.SetFloat("_ReliefStrength", skin == "Stone" ? .22f : .14f);

                    if (!string.IsNullOrEmpty(topSkin))
                    {
                        var topTex = LoadSkinTexture(topSkin);
                        material.SetTexture("_TopTex", topTex);
                        material.SetColor("_TopColor", ColorFrom(topRgb));
                        material.SetFloat("_UseTopTex", 1f);
                        material.SetFloat("_TopSharpness", 6.5f);
                    }
                    else
                    {
                        material.SetFloat("_UseTopTex", 0f);
                    }
                    ApplyAtmosphere(material, wetness >= 0f ? wetness : (skin == "Ground" ? atmosphere.Wetness : 0f));
                }
                else if (glow)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", color * 1.35f);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    material.SetFloat("_Glossiness", .25f);
                }
                else
                {
                    material.SetFloat("_Glossiness", gloss >= 0f ? gloss : .14f);
                    material.SetFloat("_Metallic", metallic >= 0f ? metallic : 0f);
                }

                if (created) AssetDatabase.CreateAsset(material, path);
                else EditorUtility.SetDirty(material);
                return material;
            }

            void ApplyAtmosphere(Material material, float wetness)
            {
                material.SetFloat("_AoBottomY", atmosphere.AoBottomY);
                material.SetFloat("_AoTopY", atmosphere.AoTopY);
                material.SetFloat("_AoStrength", atmosphere.AoStrength);
                material.SetColor("_FogColor", ColorFrom(atmosphere.FogRgb));
                material.SetFloat("_FogBottomY", atmosphere.FogBottomY);
                material.SetFloat("_FogTopY", atmosphere.FogTopY);
                material.SetFloat("_FogStrength", atmosphere.FogStrength);
                if (material.HasProperty("_Wetness"))
                {
                    material.SetFloat("_Wetness", wetness);
                    material.SetFloat("_PuddleScale", atmosphere.PuddleScale);
                    material.SetColor("_PuddleColor", ColorFrom(atmosphere.PuddleRgb));
                }
            }

            Texture2D LoadSkinTexture(string skin)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}/{skin}.png");
                if (texture == null)
                    throw new InvalidOperationException("Missing painted texture for " + textures + "/" + skin + ".png");
                return texture;
            }
        }

        static Mesh SavedMesh(string name, Func<Mesh> build)
        {
            string folder = Art + "/Geometry";
            EnsureFolder(folder);
            string path = folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            mesh = build();
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Clean architectural box with crisp per-face UVs (sides tile evenly, top/bottom map cleanly) + tangents.</summary>
        static Mesh ArchBoxMesh()
        {
            var f = new Faces();
            // Front (-Z)
            f.QuadUV(new Vector3(-.5f, -.5f, -.5f), new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, .5f, -.5f), new Vector3(-.5f, .5f, -.5f),
                Vector3.back, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            // Back (+Z)
            f.QuadUV(new Vector3(.5f, -.5f, .5f), new Vector3(-.5f, -.5f, .5f), new Vector3(-.5f, .5f, .5f), new Vector3(.5f, .5f, .5f),
                Vector3.forward, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            // Left (-X)
            f.QuadUV(new Vector3(-.5f, -.5f, .5f), new Vector3(-.5f, -.5f, -.5f), new Vector3(-.5f, .5f, -.5f), new Vector3(-.5f, .5f, .5f),
                Vector3.left, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            // Right (+X)
            f.QuadUV(new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, -.5f, .5f), new Vector3(.5f, .5f, .5f), new Vector3(.5f, .5f, -.5f),
                Vector3.right, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            // Top (+Y)
            f.QuadUV(new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f), new Vector3(.5f, .5f, .5f), new Vector3(-.5f, .5f, .5f),
                Vector3.up, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            // Bottom (-Y)
            f.QuadUV(new Vector3(-.5f, -.5f, .5f), new Vector3(.5f, -.5f, .5f), new Vector3(.5f, -.5f, -.5f), new Vector3(-.5f, -.5f, -.5f),
                Vector3.down, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            return f.ToMesh();
        }

        /// <summary>Subtle beveled top-edge architectural pier/block mesh so 3D sunlight catches top edges naturally.</summary>
        static Mesh BeveledBoxMesh()
        {
            const float b = .045f;
            var f = new Faces();
            Vector3[] bot = { new(-.5f, -.5f, -.5f), new(.5f, -.5f, -.5f), new(.5f, -.5f, .5f), new(-.5f, -.5f, .5f) };
            Vector3[] mid = { new(-.5f, .5f - b, -.5f), new(.5f, .5f - b, -.5f), new(.5f, .5f - b, .5f), new(-.5f, .5f - b, .5f) };
            Vector3[] top = { new(-.5f + b, .5f, -.5f + b), new(.5f - b, .5f, -.5f + b), new(.5f - b, .5f, .5f - b), new(-.5f + b, .5f, .5f - b) };
            Vector3[] dirs = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            for (int i = 0; i < 4; i++)
            {
                int n = (i + 1) % 4;
                f.QuadUV(bot[i], bot[n], mid[n], mid[i], dirs[i], new(0, 0), new(1, 0), new(1, .92f), new(0, .92f));
                f.QuadUV(mid[i], mid[n], top[n], top[i], (dirs[i] + Vector3.up).normalized, new(0, .92f), new(1, .92f), new(1, 1), new(0, 1));
            }
            f.QuadUV(top[0], top[1], top[2], top[3], Vector3.up, new(0, 0), new(1, 0), new(1, 1), new(0, 1));
            f.QuadUV(bot[3], bot[2], bot[1], bot[0], Vector3.down, new(0, 0), new(1, 0), new(1, 1), new(0, 1));
            return f.ToMesh();
        }

        /// <summary>Smoothly beveled stratified sedimentary cliff/bench block (replaces jagged blobby rock).</summary>
        static Mesh StrataBenchMesh(int seed)
        {
            const int count = 12;
            var random = new System.Random(719 + seed * 37);
            var rings = new Vector3[4, count];
            var radii = new[] { .50f, .49f, .45f, .40f };
            var levels = new[] { -.5f, -.05f, .38f, .50f };
            for (int i = 0; i < count; i++)
            {
                float angle = 2f * Mathf.PI * i / count;
                float organic = .93f + .13f * (float)random.NextDouble();
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int ring = 0; ring < levels.Length; ring++)
                {
                    float jitter = ring == 3 ? 0f : .035f * ((float)random.NextDouble() - .5f);
                    rings[ring, i] = radial * (radii[ring] * organic);
                    rings[ring, i].y = levels[ring] + jitter;
                }
            }

            var faces = new Faces();
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                float u0 = i / (float)count, u1 = (i + 1) / (float)count;
                faces.TriangleUV(Vector3.down * .5f, rings[0, i], rings[0, next], Vector3.down, new(.5f, .5f), new(u0, 0), new(u1, 0));
                var outward = rings[1, i] + rings[1, next];
                outward.y = 0;
                for (int ring = 0; ring < levels.Length - 1; ring++)
                {
                    float v0 = ring / 3f, v1 = (ring + 1) / 3f;
                    faces.QuadUV(rings[ring, i], rings[ring, next], rings[ring + 1, next], rings[ring + 1, i],
                        ring == 2 ? (outward.normalized + Vector3.up).normalized : outward,
                        new(u0, v0), new(u1, v0), new(u1, v1), new(u0, v1));
                }
                faces.TriangleUV(new Vector3(0f, .50f, 0f), rings[3, i], rings[3, next], Vector3.up,
                    new(.5f, .5f), new(.5f + rings[3, i].x, .5f + rings[3, i].z), new(.5f + rings[3, next].x, .5f + rings[3, next].z));
            }
            return faces.ToMesh();
        }

        /// <summary>Crisp 6-sided hexagonal columnar basalt prism with subtle top bevel.</summary>
        static Mesh HexColumnMesh(int seed)
        {
            const int sides = 6;
            var rnd = new System.Random(907 + seed * 53);
            var bot = new Vector3[sides];
            var shoulder = new Vector3[sides];
            var cap = new Vector3[sides];
            float tiltX = ((float)rnd.NextDouble() - .5f) * .06f;
            float tiltZ = ((float)rnd.NextDouble() - .5f) * .06f;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI / 3f + Mathf.PI / 6f;
                float r = .48f + ((float)rnd.NextDouble() - .5f) * .04f;
                var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                bot[i] = new Vector3(p.x * 1.03f, -.5f, p.z * 1.03f);
                shoulder[i] = new Vector3(p.x, .43f + p.x * tiltX + p.z * tiltZ, p.z);
                cap[i] = new Vector3(p.x * .88f, .50f + p.x * tiltX + p.z * tiltZ, p.z * .88f);
            }
            var f = new Faces();
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                var outN = (shoulder[i] + shoulder[n]); outN.y = 0;
                float u0 = i / 6f, u1 = (i + 1) / 6f;
                f.QuadUV(bot[i], bot[n], shoulder[n], shoulder[i], outN, new(u0, 0), new(u1, 0), new(u1, .9f), new(u0, .9f));
                f.QuadUV(shoulder[i], shoulder[n], cap[n], cap[i], (outN.normalized + Vector3.up).normalized, new(u0, .9f), new(u1, .9f), new(u1, 1f), new(u0, 1f));
                f.TriangleUV(new Vector3(0, .50f, 0), cap[i], cap[n], Vector3.up, new(.5f, .5f), new(.5f + cap[i].x, .5f + cap[i].z), new(.5f + cap[n].x, .5f + cap[n].z));
            }
            return f.ToMesh();
        }

        /// <summary>Sharp angular faceted glacial ice serac prism.</summary>
        static Mesh CrystalSeracMesh(int seed)
        {
            const int sides = 5;
            var rnd = new System.Random(1201 + seed * 71);
            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides + (float)rnd.NextDouble() * .25f;
                float r = .46f + ((float)rnd.NextDouble() - .5f) * .10f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                bot[i] = dir * (r * 1.08f) + Vector3.down * .5f;
                mid[i] = dir * (r * .92f) + Vector3.up * (.20f + ((float)rnd.NextDouble() - .5f) * .12f);
                top[i] = dir * (r * .42f) + Vector3.up * (.46f + ((float)rnd.NextDouble() - .5f) * .08f);
            }
            var apex = new Vector3(((float)rnd.NextDouble() - .5f) * .12f, .52f, ((float)rnd.NextDouble() - .5f) * .12f);
            var f = new Faces();
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                var outN = (mid[i] + mid[n]); outN.y = 0;
                float u0 = i / (float)sides, u1 = (i + 1) / (float)sides;
                f.QuadUV(bot[i], bot[n], mid[n], mid[i], outN, new(u0, 0), new(u1, 0), new(u1, .6f), new(u0, .6f));
                f.QuadUV(mid[i], mid[n], top[n], top[i], (outN.normalized + Vector3.up * .4f).normalized, new(u0, .6f), new(u1, .6f), new(u1, .9f), new(u0, .9f));
                f.TriangleUV(apex, top[i], top[n], Vector3.up, new(.5f, .5f), new(u0, 1), new(u1, 1));
            }
            return f.ToMesh();
        }

        /// <summary>Smooth curved amphitheater quarry terrace ring (beveled inner cliff face + flat bench top).</summary>
        static Mesh CurvedTerraceArcMesh(float innerR, float outerR, float startDeg, float endDeg, int segments)
        {
            var f = new Faces();
            const float bevel = .22f;
            float span = (endDeg - startDeg) * Mathf.Deg2Rad;
            float start = startDeg * Mathf.Deg2Rad;
            for (int i = 0; i < segments; i++)
            {
                float t0 = i / (float)segments;
                float t1 = (i + 1) / (float)segments;
                float a0 = start + span * t0;
                float a1 = start + span * t1;
                // Natural multi-frequency organic quarry cliff rock crag profile
                float w0 = 1f + .085f * Mathf.Sin(a0 * 5f + innerR * .7f) + .042f * Mathf.Cos(a0 * 11f - innerR * 1.1f);
                float w1 = 1f + .085f * Mathf.Sin(a1 * 5f + innerR * .7f) + .042f * Mathf.Cos(a1 * 11f - innerR * 1.1f);
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                var inBot0 = d0 * (innerR * w0) + Vector3.down * .5f;
                var inBot1 = d1 * (innerR * w1) + Vector3.down * .5f;
                var inMid0 = d0 * ((innerR + bevel * .45f) * w0) + Vector3.up * .38f;
                var inMid1 = d1 * ((innerR + bevel * .45f) * w1) + Vector3.up * .38f;
                var inTop0 = d0 * ((innerR + bevel) * w0) + Vector3.up * .5f;
                var inTop1 = d1 * ((innerR + bevel) * w1) + Vector3.up * .5f;
                var outTop0 = d0 * outerR + Vector3.up * .5f;
                var outTop1 = d1 * outerR + Vector3.up * .5f;
                var outBot0 = d0 * outerR + Vector3.down * .5f;
                var outBot1 = d1 * outerR + Vector3.down * .5f;

                var inward = -(d0 + d1).normalized;
                var outward = (d0 + d1).normalized;

                // Inner stratified cliff face + top bevel lip
                f.QuadUV(inBot0, inBot1, inMid1, inMid0, inward, new(t0 * 4f, 0), new(t1 * 4f, 0), new(t1 * 4f, .88f), new(t0 * 4f, .88f));
                f.QuadUV(inMid0, inMid1, inTop1, inTop0, (inward + Vector3.up).normalized, new(t0 * 4f, .88f), new(t1 * 4f, .88f), new(t1 * 4f, 1), new(t0 * 4f, 1));
                // Bench top surface
                f.QuadUV(inTop0, inTop1, outTop1, outTop0, Vector3.up, new(t0 * 4f, 0), new(t1 * 4f, 0), new(t1 * 4f, 1), new(t0 * 4f, 1));
                // Outer back wall
                f.QuadUV(outBot1, outBot0, outTop0, outTop1, outward, new(t1 * 4f, 0), new(t0 * 4f, 0), new(t0 * 4f, 1), new(t1 * 4f, 1));
            }
            return f.ToMesh();
        }

        static Mesh RoofMesh()
        {
            var faces = new Faces();
            var a = new Vector3(-.5f, -.5f, -.5f);
            var b = new Vector3(-.5f, -.5f, .5f);
            var c = new Vector3(.5f, -.5f, .5f);
            var d = new Vector3(.5f, -.5f, -.5f);
            var e = new Vector3(-.5f, .5f, 0);
            var f = new Vector3(.5f, .5f, 0);
            faces.TriangleUV(a, b, e, Vector3.left, new(0, 0), new(1, 0), new(.5f, 1));
            faces.TriangleUV(c, d, f, Vector3.right, new(0, 0), new(1, 0), new(.5f, 1));
            faces.QuadUV(a, d, f, e, (Vector3.up + Vector3.back).normalized, new(0, 0), new(1, 0), new(1, 1), new(0, 1));
            faces.QuadUV(c, b, e, f, (Vector3.up + Vector3.forward).normalized, new(0, 0), new(1, 0), new(1, 1), new(0, 1));
            faces.QuadUV(a, d, c, b, Vector3.down, new(0, 0), new(1, 0), new(1, 1), new(0, 1));
            return faces.ToMesh();
        }

        static Mesh ArchMesh(float thickness)
        {
            const int segments = 14;
            const float start = .58f;
            const float front = -.5f;
            const float back = .5f;
            float inner = .5f - thickness;
            var faces = new Faces();
            Vector3 Point(float x, float y, float z, float t) =>
                new Vector3(x * Mathf.Cos(t), start + y * Mathf.Sin(t), z);
            for (int i = 0; i < segments; i++)
            {
                float p = i * Mathf.PI / segments;
                float q = (i + 1) * Mathf.PI / segments;
                float u0 = i / (float)segments, u1 = (i + 1) / (float)segments;
                var a = Point(.5f, .42f, front, p);
                var b = Point(.5f, .42f, front, q);
                var c = Point(inner, .42f - thickness, front, q);
                var d = Point(inner, .42f - thickness, front, p);
                var across = Vector3.forward;
                var radial = new Vector3(Mathf.Cos((p + q) * .5f), Mathf.Sin((p + q) * .5f), 0);
                faces.QuadUV(a, b, c, d, Vector3.back, new(u0, 1), new(u1, 1), new(u1, 0), new(u0, 0));
                faces.QuadUV(a + across, b + across, c + across, d + across, Vector3.forward, new(u0, 1), new(u1, 1), new(u1, 0), new(u0, 0));
                faces.QuadUV(a, b, b + across, a + across, radial, new(u0, 0), new(u1, 0), new(u1, 1), new(u0, 1));
                faces.QuadUV(c, d, d + across, c + across, -radial, new(u0, 0), new(u1, 0), new(u1, 1), new(u0, 1));
            }
            foreach (float x in new[] { -.5f, inner })
            {
                var a = new Vector3(x, 0, front);
                var b = new Vector3(x + thickness, 0, front);
                var c = new Vector3(x + thickness, start, front);
                var d = new Vector3(x, start, front);
                var across = Vector3.forward;
                faces.QuadUV(a, b, c, d, Vector3.back, new(0, 0), new(1, 0), new(1, 1), new(0, 1));
                faces.QuadUV(a + across, b + across, c + across, d + across, new Vector3(0, 0, back), new(0, 0), new(1, 0), new(1, 1), new(0, 1));
                faces.QuadUV(a, d, d + across, a + across, Vector3.left, new(0, 0), new(0, 1), new(1, 1), new(1, 0));
                faces.QuadUV(b, c, c + across, b + across, Vector3.right, new(0, 0), new(0, 1), new(1, 1), new(1, 0));
                faces.QuadUV(a, b, b + across, a + across, Vector3.down, new(0, 0), new(1, 0), new(1, 1), new(0, 1));
            }
            return faces.ToMesh();
        }

        sealed class Faces
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uvs = new();

            public void TriangleUV(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                vertices.Add(a);
                uvs.Add(ua);
                bool forward = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) > 0;
                vertices.Add(forward ? b : c);
                uvs.Add(forward ? ub : uc);
                vertices.Add(forward ? c : b);
                uvs.Add(forward ? uc : ub);
            }

            public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                TriangleUV(a, b, c, outward, ua, ub, uc);
                TriangleUV(a, c, d, outward, ua, uc, ud);
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.triangles = Enumerable.Range(0, vertices.Count).ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
