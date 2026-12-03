using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Editor
{
    /// <summary>Authors the six approved concepts as complete saved maps. Runs only in the editor.</summary>
    public static partial class FormationPreviewMapTools
    {
        const string PreviewArt = "Assets/Art/Environment/Formation/PreviewMaps";
        const string MapScenes = "Assets/Scenes/Maps";
        const string GatesPath = "Assets/Art/Environment/Shared/FormationGates.prefab";

        readonly struct Map
        {
            public readonly string Stem, Title;
            public readonly Color Platform, Edge, Accent, Recess;
            public readonly FormationBattleTerrainRegion[] Terrain;
            public readonly RectInt[] Corridors;
            public readonly FormationGuardPositions[] Guards;

            public Map(string stem, string title, uint platform, uint edge, uint accent, uint recess,
                FormationBattleTerrainRegion[] terrain, RectInt[] corridors, FormationGuardPositions[] guards = null)
            {
                Stem = stem;
                Title = title;
                Platform = Tone(platform);
                Edge = Tone(edge);
                Accent = Tone(accent);
                Recess = Tone(recess);
                Terrain = terrain;
                Corridors = corridors;
                Guards = guards ?? MiddleWings;
            }
        }

        static readonly FormationGuardPositions[] MiddleWings =
        {
            Wing(new[] { C(15, 3), C(15, 2), C(16, 3), C(14, 3) },
                new[] { C(17, 3), C(17, 2), C(18, 2), C(18, 3), C(20, 2) }, C(16, 2), C(13, 2)),
            Wing(new[] { C(15, 4), C(15, 5), C(16, 4), C(14, 4) },
                new[] { C(17, 4), C(17, 5), C(18, 5), C(18, 4), C(20, 5) }, C(16, 5), C(13, 5))
        };

        static readonly Map[] PreviewMaps =
        {
            new("ElevatedInterchange", "高架换乘站", 0x898994, 0x595765, 0xbb8d44, 0x524c51,
                new[] { Raised(13, 6, 5, 2, .42f), Raised(16, 0, 4, 2, .42f) },
                new[] { Area(11, 2, 4, 2), Area(15, 3, 6, 2) }),

            new("Saltworks", "盐蚀采掘场", 0xb3a08f, 0x816d60, 0x9f5445, 0x837785,
                new[] { Raised(13, 6, 4, 2, .39f), Raised(14, 0, 3, 2, .39f),
                    Raised(17, 6, 4, 2, -.67f, false), Raised(17, 0, 2, 2, -.67f, false) },
                new[] { Area(11, 3, 10, 2) }),

            new("BasaltHeatExchange", "玄岩换热站", 0x575b67, 0x42434c, 0xb2784b, 0x343841,
                new[] { Raised(14, 7, 6, 1, -.58f, false), Raised(13, 6, 1, 2, -.58f, false),
                    Raised(20, 6, 1, 2, -.58f, false), Raised(15, 6, 4, 1, .33f), Raised(15, 1, 4, 1, .33f) },
                new[] { Area(11, 3, 10, 2), Area(11, 1, 4, 1) }),

            new("StormSubstation", "雨幕变电站", 0x506570, 0x394f58, 0xbd9b48, 0x344e56,
                new[] { Raised(14, 3, 3, 2, .42f, false), Raised(17, 6, 3, 2, .37f, false), Raised(17, 0, 3, 1, .31f) },
                new[] { Area(11, 2, 6, 1), Area(11, 5, 6, 1), Area(17, 2, 4, 4) },
                new[]
                {
                    Wing(new[] { C(15, 2), C(15, 1), C(16, 2), C(14, 1) },
                        new[] { C(17, 2), C(17, 1), C(18, 1), C(18, 2), C(20, 2) }, C(14, 2), C(13, 2)),
                    Wing(new[] { C(15, 5), C(15, 6), C(16, 5), C(14, 6) },
                        new[] { C(17, 5), C(17, 4), C(18, 4), C(18, 5), C(20, 5) }, C(16, 6), C(13, 5))
                }),

            new("SubterraneanArchive", "地下档案库", 0x665766, 0x634d48, 0xac7549, 0x61464b,
                new[] { Raised(13, 6, 4, 1, .27f, false), Raised(13, 1, 4, 1, .27f, false) },
                new[] { Area(11, 3, 10, 2) }),

            new("NightFreight", "夜间货运台", 0x885858, 0x474952, 0xb98b51, 0x554950,
                new[] { Raised(14, 2, 4, 2, .37f) },
                new[] { Area(11, 0, 10, 2), Area(11, 4, 10, 2) },
                new[]
                {
                    Wing(new[] { C(15, 1), C(15, 0), C(16, 1), C(14, 1) },
                        new[] { C(18, 1), C(18, 0), C(19, 1), C(17, 1), C(20, 1) }, C(14, 0), C(13, 1)),
                    MiddleWings[1]
                })
        };

        [MenuItem("Yesterday Convoy/Formation Battle/Author Six Concept Maps")]
        public static void Author()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(index => SceneManager.GetSceneAt(index).isDirty))
                throw new InvalidOperationException("Save open scenes and stop Play before authoring maps.");

            var gates = AssetDatabase.LoadAssetAtPath<GameObject>(GatesPath);
            var terrainShader = Shader.Find("YesterdayConvoy/Formation Canyon Surface");
            var standardShader = Shader.Find("Standard");
            if (gates == null || terrainShader == null || standardShader == null)
                throw new InvalidOperationException("Cannot author maps without the shared gates and terrain shaders.");

            EnsureFolder(PreviewArt);
            boxMesh = LoadPrimitive(PrimitiveType.Cube, "Box");
            cylinderMesh = LoadPrimitive(PrimitiveType.Cylinder, "Cylinder");
            var grain = LoadTileGrain();
            var originalActiveScene = SceneManager.GetActiveScene();
            // A clean batch-mode launch starts on the unsaved default scene, which Unity
            // cannot keep open while creating another scene additively.
            if (string.IsNullOrEmpty(originalActiveScene.path))
                originalActiveScene = EditorSceneManager.OpenScene(FormationBattleTools.ScenePath, OpenSceneMode.Single);
            foreach (var map in PreviewMaps)
            {
                var path = $"{MapScenes}/{map.Stem}.unity";
                if (SceneManager.GetSceneByPath(path).isLoaded)
                    throw new InvalidOperationException("Close " + path + " before rebuilding it.");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    WriteMap(map, scene, gates, terrainShader, standardShader, grain);
                    if (!EditorSceneManager.SaveScene(scene, path))
                        throw new InvalidOperationException("Could not save " + path);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
            if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                SceneManager.SetActiveScene(originalActiveScene);
            AssetDatabase.SaveAssets();
            Debug.Log($"FORMATION_PREVIEW_MAPS_AUTHOR_PASS: {PreviewMaps.Length} editable scenes, 176 cells each, complete red and blue gate bands.");
        }

        static void WriteMap(Map map, Scene scene, GameObject gates, Shader terrainShader, Shader standardShader,
            Texture2D grain)
        {
            var root = new GameObject(map.Title + " · 地图场景");
            SceneManager.MoveGameObjectToScene(root, scene);
            var bindings = root.AddComponent<FormationMapScene>();
            var board = Group(root.transform, "Terrain");
            var authoring = board.gameObject.AddComponent<FormationBattleTerrainAuthoring>();
            authoring.regions = map.Terrain;
            authoring.guardPositions = map.Guards;
            authoring.preferredGround = map.Corridors;
            authoring.offRoadCost = .33f;
            var layout = authoring.BuildLayout();
            ValidateLayout(map, layout);

            bindings.terrain = authoring;
            bindings.gates = ((GameObject)PrefabUtility.InstantiatePrefab(gates, scene)).transform;
            bindings.gates.SetParent(root.transform, false);
            ValidateOriginalGates(bindings.gates);
            var tiles = Group(board, "Board cells");
            var surroundings = Group(root.transform, "Surroundings");
            var perimeter = Group(root.transform, "Deck perimeter");

            string folder = $"{PreviewArt}/{map.Stem}";
            EnsureFolder(folder);
            var (floor, raised) = SourcePaving(map.Stem);
            Material SceneryMaterial(string name, Color color) => SaveMaterial(folder, name, standardShader, color);

            var platform = SaveMaterial(folder, "Platform", terrainShader, map.Platform, grain);
            var edge = SaveMaterial(folder, "Rim cladding", terrainShader, map.Edge, grain);
            var recess = SaveMaterial(folder, "Recess floor", terrainShader, map.Recess, grain);
            var stripe = SceneryMaterial("Safety paint", map.Accent);
            bool archive = map.Stem == "SubterraneanArchive";
            var loading = archive
                ? LoadingDeck(map.Stem)
                : Array.Empty<NativeSurface>();

            for (int row = 0; row < FormationBattleModel.Height; row++)
                for (int col = 0; col < FormationBattleModel.Width; col++)
                {
                    var cell = C(col, row);
                    float height = layout.HeightAt(cell);
                    var point = FormationBattleController.WorldPoint(cell) + Vector3.up * height;
                    var tile = Group(tiles, $"Tile {col:00},{row:00}");
                    tile.position = point;
                    var source = archive && Area(18, 3, 2, 2).Contains(cell) ? loading : height > 0 ? raised : floor;
                    int choice = (col * 17 + row * 13) % source.Length;
                    source[choice].Place(tile, tile.name + " surface", point,
                        new Vector3(.992f, height > 0 ? .22f : .15f, .992f));
                    BuildTileEdges(tile, cell, point, height, layout, height < 0 ? recess : edge, stripe);
                    BuildTileFeature(map.Stem, tile, cell, point, SceneryMaterial);
                }

            BuildPrintedObstacles(map.Stem, authoring, tiles);
            FormationPavingTools.ApplyToCells(map.Stem, authoring, tiles);
            BuildDeck(map.Stem, perimeter, edge, platform, stripe, SceneryMaterial);
            Dress(map.Stem, surroundings, SceneryMaterial);
            ValidateSceneryFootprint(map.Stem, surroundings);
        }

        static void ValidateSceneryFootprint(string map, Transform surroundings)
        {
            const float floorY = .12f;
            const float edgeTolerance = .035f;
            const float halfWidth = FormationBattleModel.Width * .5f - edgeTolerance;
            const float halfDepth = FormationBattleModel.Height * .5f - edgeTolerance;
            foreach (var renderer in surroundings.GetComponentsInChildren<MeshRenderer>())
            {
                var bounds = renderer.bounds;
                if (bounds.max.y > floorY && bounds.min.x < halfWidth && bounds.max.x > -halfWidth &&
                    bounds.min.z < halfDepth && bounds.max.z > -halfDepth)
                    throw new InvalidOperationException($"{map} scenery '{renderer.name}' extends over the playfield: {bounds}");
            }
        }

        static void ValidateLayout(Map map, FormationBattleTerrainLayout layout)
        {
            int first = FormationBattleModel.DeploymentColumns + 1;
            int last = FormationBattleModel.Width - 1;
            for (int row = 0; row < FormationBattleModel.Height; row++)
                for (int col = 0; col <= last; col++)
                {
                    var cell = new Vector2(col, row);
                    bool walkable = layout.IsWalkable(cell);
                    if ((!walkable && (col <= first || col == last)) || (walkable && !layout.TryExit(cell, out _)))
                        throw new InvalidOperationException($"{map.Stem} has an incomplete entry / exit at {cell}.");
                }

            if (!layout.IsWalkable(new Vector2(FormationBattleModel.Width - 5, 4)))
                throw new InvalidOperationException($"{map.Stem} blocks the reserved boss tile.");

            foreach (var wing in map.Guards)
            {
                var slots = wing.front.Concat(wing.rear).Append(wing.reconstruction).Append(wing.chess).ToArray();
                if (wing.front.Length != 4 || wing.rear.Length != 5 || slots.Distinct().Count() != slots.Length ||
                    wing.front.Any(cell => !layout.IsWalkable(cell)) ||
                    wing.rear.Any(cell => !layout.CanPlaceDefender(cell) || !Enumerable.Range(0, FormationBattleModel.Height)
                        .Any(row => layout.TryApproach(new Vector2(first, row), cell, .8f, out _, out _))) ||
                    !layout.IsWalkable(wing.reconstruction) || !layout.IsWalkable(wing.chess))
                    throw new InvalidOperationException($"{map.Stem} has an invalid saved guard or skill slot.");
            }
        }

        static void BuildTileEdges(Transform tile, Vector2Int cell, Vector3 point, float height,
            FormationBattleTerrainLayout layout, Material edge, Material stripe)
        {
            foreach (var direction in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
            {
                var next = cell + direction;
                bool inside = next.x >= 0 && next.x < FormationBattleModel.Width &&
                    next.y >= 0 && next.y < FormationBattleModel.Height;
                float heightBelow = inside ? layout.HeightAt(next) : -.26f;
                float drop = height - heightBelow;
                if (drop < .25f) continue;
                var offset = new Vector3(direction.x, 0, direction.y);
                bool eastWest = direction.x != 0;
                var side = eastWest ? new Vector3(.075f, drop, .988f) : new Vector3(.988f, drop, .075f);
                var wallPoint = point + offset * .455f - Vector3.up * (drop * .5f + .012f);
                Box(tile, $"Riser {direction}", wallPoint, side, edge);

                if (height <= 0) continue;
                var strip = eastWest ? new Vector3(.025f, .018f, .86f) : new Vector3(.86f, .018f, .025f);
                Box(tile, $"Platform safety edge {direction}", point + offset * .46f + Vector3.up * .006f, strip, stripe);
            }
        }

        static void BuildTileFeature(string stem, Transform tile, Vector2Int cell, Vector3 p,
            Func<string, Color, Material> material)
        {
            if (stem == "ElevatedInterchange" && p.y > .4f)
                BuildInterchangePlatformTile(tile, cell, p, material);
            else if (stem == "Saltworks" && p.y < 0)
                BuildSaltworkPitTile(tile, cell, p, material);
            else if (stem == "BasaltHeatExchange" && p.y < 0)
            {
                var steel = material("Trench grate", Tone(0x4b4b50));
                for (int row = -2; row <= 2; row++)
                    Box(tile, "Drainage grille", p + new Vector3(0, .055f, row * .155f), new Vector3(.87f, .075f, .064f), steel);
            }
            else if (stem == "StormSubstation")
            {
                if (Area(14, 3, 3, 2).Contains(cell) && cell.y == 4)
                {
                    var body = material("Transformer blue steel", Tone(0x414a54));
                    var rib = material("Cooler fins", Tone(0x76818a));
                    Box(tile, "Transformer body", p + new Vector3(0, .21f, -.31f), new Vector3(.96f, .42f, 1.22f), body);
                    for (int fin = -2; fin <= 2; fin++)
                        Box(tile, "Cooling fin", p + new Vector3(fin * .15f, .24f, -.31f), new Vector3(.045f, .42f, 1.40f), rib);
                }
                else if (Area(17, 6, 3, 2).Contains(cell) && cell.y == 6)
                {
                    var ceramic = material("Porcelain insulator", Tone(0xc0cbc9));
                    var mount = material("Switch mount", Tone(0x56616a));
                    Box(tile, "Insulator mount", p + Vector3.up * .09f, new Vector3(.65f, .18f, .72f), mount);
                    Cylinder(tile, "Insulator spine", p + Vector3.up * .34f, new Vector3(.19f, .53f, .19f), ceramic);
                    for (int disc = 0; disc < 4; disc++)
                        Cylinder(tile, "Porcelain skirt", p + Vector3.up * (.22f + disc * .093f), new Vector3(.38f, .048f, .38f), ceramic);
                }
            }
            else if (stem == "SubterraneanArchive" && p.y > .2f)
            {
                var panel = material("Archive cabinet finish", Tone(0x49424e));
                var handle = material("Cabinet handle", Tone(0xb98d58));
                Box(tile, "Archive cabinet", p + Vector3.up * .19f, new Vector3(.87f, .38f, .64f), panel);
                Box(tile, "Cabinet handle", p + new Vector3(0, .24f, -.335f), new Vector3(.25f, .04f, .03f), handle);
            }
        }

        static Vector2Int C(int column, int row) => new(column, row);
        static RectInt Area(int column, int row, int width, int depth) => new(column, row, width, depth);
        static Color Tone(uint hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        static FormationBattleTerrainRegion Raised(int column, int row, int width, int depth, float height, bool allowDefender = true) =>
            new(Area(column, row, width, depth), height, allowDefender);

        static FormationGuardPositions Wing(Vector2Int[] front, Vector2Int[] rear, Vector2Int reconstruction, Vector2Int chess) =>
            new() { front = front, rear = rear, reconstruction = reconstruction, chess = chess };

        static Mesh boxMesh, cylinderMesh;

        static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        static Transform Box(Transform parent, string name, Vector3 worldCenter, Vector3 size, Material material)
        {
            var part = MeshPart(parent, name, worldCenter, boxMesh, material);
            part.localScale = size;
            return part;
        }

        static Transform Cylinder(Transform parent, string name, Vector3 worldCenter, Vector3 size, Material material)
        {
            var part = MeshPart(parent, name, worldCenter, cylinderMesh, material);
            part.localScale = new Vector3(size.x, size.y * .5f, size.z);
            return part;
        }

        static Transform MeshPart(Transform parent, string name, Vector3 point, Mesh mesh, params Material[] materials)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.position = point;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = materials;
            return part.transform;
        }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }

        static Material SaveMaterial(string folder, string name, Shader shader, Color color, Texture2D texture = null)
        {
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.shader == shader)
            {
                if (texture == null)
                {
                    material.color = color;
                    material.SetFloat("_Glossiness", .29f);
                }
                else
                {
                    material.mainTexture = texture;
                    material.SetColor("_Tint", color);
                    material.SetFloat("_TintMix", .90f);
                    material.SetFloat("_Fill", .22f);
                }
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        static Mesh LoadPrimitive(PrimitiveType primitive, string name)
        {
            string path = $"{PreviewArt}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;

            var helper = GameObject.CreatePrimitive(primitive);
            try
            {
                mesh = Object.Instantiate(helper.GetComponent<MeshFilter>().sharedMesh);
                mesh.name = name;
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            finally { Object.DestroyImmediate(helper); }
        }

        static Texture2D LoadTileGrain()
        {
            string path = $"{PreviewArt}/Slab grain.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture;

            const int size = 128;
            texture = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = "Slab grain",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 4
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float mottling = Mathf.PerlinNoise(x * .068f, y * .068f);
                    float pores = Mathf.PerlinNoise(x * .37f + 71, y * .37f + 27);
                    byte shade = (byte)Mathf.RoundToInt(155 + mottling * 56 + pores * 30);
                    pixels[y * size + x] = new Color32(shade, shade, shade, 255);
                }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }
    }
}
