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
    /// <summary>Saves scenery beside the existing map art, independently of the tactical geometry.</summary>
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
            finish.SetColor("_Tint", ColorFrom(0x19594e));
            finish.SetFloat("_BackdropShade", .66f);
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

        sealed class Backdrop
        {
            readonly Transform root;
            readonly string textures;
            readonly string materials;
            readonly Mesh cube = AssetDatabase.LoadAssetAtPath<Mesh>(PrimitiveArt + "/Box.asset");
            readonly Mesh cylinder = AssetDatabase.LoadAssetAtPath<Mesh>(PrimitiveArt + "/Cylinder.asset");
            readonly Shader standard = Shader.Find("Standard");
            readonly Shader painted = Shader.Find("YesterdayConvoy/Painted Surroundings");

            public Backdrop(Transform root, string stem)
            {
                this.root = root;
                textures = Art + "/" + stem;
                materials = textures + "/Finishes";
                EnsureFolder(materials);
                if (cube == null || cylinder == null || standard == null || painted == null)
                    throw new InvalidOperationException("Missing scenery shader or shared meshes.");
            }

            public void Box(string name, Vector3 center, Vector3 size, uint rgb, string skin = null, float yaw = 0f) =>
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0), cube, Finish(rgb, skin));

            public void Glow(string name, Vector3 center, Vector3 size, uint rgb) =>
                Piece(name, center, size, Quaternion.identity, cube, Finish(rgb, null, true));

            public void Tube(string name, Vector3 from, Vector3 to, float radius, uint rgb, string skin = null)
            {
                Vector3 axis = to - from;
                Piece(name, (from + to) * .5f, new Vector3(radius * 2f, axis.magnitude * .5f, radius * 2f),
                    Quaternion.FromToRotation(Vector3.up, axis), cylinder, Finish(rgb, skin));
            }

            public void Rock(string name, Vector3 center, Vector3 size, uint rgb, string skin = "Stone", float yaw = 0f, int seed = 0)
            {
                int variant = (seed & int.MaxValue) % 6;
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0),
                    SavedMesh($"Stratified Rock {variant + 1}", () => RockMesh(variant)), Finish(rgb, skin));
            }

            public void Gable(string name, Vector3 center, Vector3 size, uint rgb, string skin = "Roof", float yaw = 0f) =>
                Piece(name, center, size, Quaternion.Euler(0, yaw, 0), SavedMesh("Pitched Roof", RoofMesh), Finish(rgb, skin));

            public void Arch(string name, Vector3 bottom, float width, float height, float depth, float masonry,
                uint rgb, string skin = "Wall", float yaw = 0f)
            {
                int wall = Mathf.Clamp(Mathf.RoundToInt(masonry / width * 20), 2, 5);
                var mesh = SavedMesh($"Masonry Arch {wall}", () => ArchMesh(wall * .05f));
                Piece(name, bottom, new Vector3(width, height, depth), Quaternion.Euler(0, yaw, 0), mesh, Finish(rgb, skin));
            }

            void Piece(string name, Vector3 center, Vector3 size, Quaternion rotation, Mesh mesh, Material material)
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
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            Material Finish(uint rgb, string skin, bool glow = false)
            {
                string finishName = $"{skin ?? (glow ? "Lamp" : "Solid")} {rgb:X6}";
                string path = materials + "/" + finishName + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material != null)
                    return material;

                var color = ColorFrom(rgb);
                material = new Material(skin == null ? standard : painted) { name = finishName };
                material.SetColor("_Color", color);
                if (skin != null)
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}/{skin}.png");
                    if (texture == null)
                        throw new InvalidOperationException("Missing painted source for " + textures + "/" + skin);
                    material.SetTexture("_MainTex", texture);
                    material.SetFloat("_WorldScale", skin == "Ground" ? .28f : .7f);
                    material.SetFloat("_Glossiness", skin == "Metal" ? .29f : .13f);
                }
                else if (glow)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", color * .78f);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                else
                    material.SetFloat("_Glossiness", .13f);
                AssetDatabase.CreateAsset(material, path);
                return material;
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

        static Mesh RockMesh(int seed)
        {
            const int count = 9;
            var random = new System.Random(611 + seed);
            var rings = new Vector3[4, count];
            var radii = new[] { .39f, .48f, .45f, .29f };
            var levels = new[] { -.5f, -.28f, .24f, .48f };
            for (int i = 0; i < count; i++)
            {
                float angle = 2f * Mathf.PI * i / count;
                float breakOffset = .9f + .19f * (float)random.NextDouble();
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int ring = 0; ring < levels.Length; ring++)
                {
                    rings[ring, i] = radial * radii[ring] * breakOffset;
                    rings[ring, i].y = levels[ring] + (ring == 0 ? 0f : .075f * ((float)random.NextDouble() - .5f));
                    rings[ring, i].x -= ring * .022f;
                }
            }

            var faces = new Faces();
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                faces.Triangle(Vector3.down * .5f, rings[0, i], rings[0, next], Vector3.down);
                var outward = rings[1, i] + rings[1, next];
                outward.y = 0;
                for (int ring = 0; ring < levels.Length - 1; ring++)
                    faces.Quad(rings[ring, i], rings[ring, next], rings[ring + 1, next], rings[ring + 1, i], outward);
                faces.Triangle(new Vector3(-.065f, .49f, 0), rings[3, i], rings[3, next], Vector3.up);
            }
            return faces.ToMesh();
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
            faces.Triangle(a, b, e, Vector3.left);
            faces.Triangle(c, d, f, Vector3.right);
            faces.Quad(a, e, f, d, Vector3.up);
            faces.Quad(b, c, f, e, Vector3.up);
            faces.Quad(a, d, c, b, Vector3.down);
            return faces.ToMesh();
        }

        static Mesh ArchMesh(float thickness)
        {
            const int segments = 13;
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
                var a = Point(.5f, .42f, front, p);
                var b = Point(.5f, .42f, front, q);
                var c = Point(inner, .42f - thickness, front, q);
                var d = Point(inner, .42f - thickness, front, p);
                var across = Vector3.forward;
                var radial = new Vector3(Mathf.Cos((p + q) * .5f), Mathf.Sin((p + q) * .5f), 0);
                faces.Quad(a, b, c, d, Vector3.back);
                faces.Quad(a + across, b + across, c + across, d + across, Vector3.forward);
                faces.Quad(a, b, b + across, a + across, radial);
                faces.Quad(c, d, d + across, c + across, -radial);
            }
            foreach (float x in new[] { -.5f, inner })
            {
                var a = new Vector3(x, 0, front);
                var b = new Vector3(x + thickness, 0, front);
                var c = new Vector3(x + thickness, start, front);
                var d = new Vector3(x, start, front);
                var across = Vector3.forward;
                faces.Quad(a, b, c, d, Vector3.back);
                faces.Quad(a + across, b + across, c + across, d + across, new Vector3(0, 0, back));
                faces.Quad(a, d, d + across, a + across, Vector3.left);
                faces.Quad(b, c, c + across, b + across, Vector3.right);
                faces.Quad(a, b, b + across, a + across, Vector3.down);
            }
            return faces.ToMesh();
        }

        sealed class Faces
        {
            readonly List<Vector3> vertices = new();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                vertices.Add(a);
                bool forward = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) > 0;
                vertices.Add(forward ? b : c);
                vertices.Add(forward ? c : b);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Triangle(a, b, c, outward);
                Triangle(a, c, d, outward);
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.triangles = Enumerable.Range(0, vertices.Count).ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
