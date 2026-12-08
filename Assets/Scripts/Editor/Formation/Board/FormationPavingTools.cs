using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Editor
{
    public static class FormationPavingTools
    {
        const string Environment = "Assets/Art/Environment/Formation";
        const string Art = Environment + "/Paving";
        const string MeshPath = Art + "/Board paving patches.asset";
        const string ChildName = "Continuous paving";
        const string ShaderName = "YesterdayConvoy/Formation Continuous Paving";
        const string SaltworkMarginsPath = Environment + "/PreviewMaps/PrintedObstacles/Saltworks-apron.mat";
        const float SurfaceOffset = .004f;
        static IReadOnlyDictionary<string, Mesh> patches;

        // The original tiles remain underneath for their side faces and editor references.
        // Each top patch is attached to its tile so the baked UVs follow the board hinges.
        internal static void ApplyToCells(string stem, FormationBattleTerrainAuthoring terrain, Transform cells)
        {
            string texturePath = $"{Art}/{stem}.png";
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer &&
                (importer.npotScale != TextureImporterNPOTScale.None || importer.wrapMode != TextureWrapMode.Clamp ||
                 importer.filterMode != FilterMode.Trilinear || importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) throw new InvalidOperationException($"Missing approved paving texture for {stem}.");
            if (texture.width * FormationBattleModel.Height != texture.height * FormationBattleModel.Width)
                throw new InvalidOperationException($"Invalid paving aspect ratio for {stem}.");

            var material = GetMaterial(stem, texture);
            if (stem == "Saltworks")
                ConfigureSaltworkMargins(AssetDatabase.LoadAssetAtPath<Material>(SaltworkMarginsPath));
            var meshes = LoadPatches();
            int placed = 0;
            WalkFloor(stem, terrain, cells, (tile, col, row, original, eligible) =>
            {
                var patch = tile.Find(ChildName);
                if (!eligible)
                {
                    if (patch != null) Object.DestroyImmediate(patch.gameObject);
                    return;
                }
                if (patch == null)
                {
                    var surface = new GameObject(ChildName, typeof(MeshFilter), typeof(MeshRenderer));
                    patch = surface.transform;
                    patch.SetParent(tile, false);
                }
                var point = FormationBattleController.WorldPoint(new Vector2(col, row));
                if (Mathf.Abs(original.bounds.max.y - point.y) > .014f)
                    throw new InvalidOperationException($"{stem} {tile.name}: expected level paving, top at {original.bounds.max.y}.");
                point.y += SurfaceOffset;
                patch.SetPositionAndRotation(point, Quaternion.identity);
                patch.localScale = Vector3.one;
                patch.localScale = new Vector3(1f / patch.TransformVector(Vector3.right).magnitude,
                    1f / patch.TransformVector(Vector3.up).magnitude, 1f / patch.TransformVector(Vector3.forward).magnitude);
                patch.GetComponent<MeshFilter>().sharedMesh = meshes[PatchName(col, row)];
                var renderer = patch.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                placed++;
            });
            if (placed == 0)
                throw new InvalidOperationException($"{stem} has no authored paving.");
            Debug.Log($"FORMATION_PAVING_AUTHORED {stem}: {placed}");
        }

        internal static void ConfigureSaltworkMargins(Material material)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Saltworks.png");
            var shader = Shader.Find(ShaderName);
            if (material == null || texture == null || shader == null)
                throw new InvalidOperationException("Missing saltwork margin material or continuous paving.");
            float width = FormationBattleModel.Width, height = FormationBattleModel.Height;
            material.shader = shader;
            material.mainTexture = texture;
            material.SetVector("_PavingWorldRect", new Vector4(-width / 2, -height / 2, 1 / width, 1 / height));
            EditorUtility.SetDirty(material);
        }

        [MenuItem("Yesterday Convoy/Formation Battle/Apply Approved Continuous Paving")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
                    .Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save open scenes and stop Play before authoring paving.");

            foreach (string path in Directory.GetFiles("Assets/Scenes/Maps", "*.unity").OrderBy(path => path, StringComparer.Ordinal))
            {
                string stem = Path.GetFileNameWithoutExtension(path);
                string prefabPath = $"{Environment}/Variants/{stem}/Board.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                {
                    var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
                    try
                    {
                        ApplyToCells(stem, prefab.GetComponent<FormationBattleTerrainAuthoring>(), prefab.transform.Find("Board cells"));
                        if (PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath) == null)
                            throw new InvalidOperationException($"Unable to save {prefabPath}.");
                    }
                    finally { PrefabUtility.UnloadPrefabContents(prefab); }
                }
                else
                {
                    var scene = EditorSceneManager.OpenScene(path.Replace('\\', '/'));
                    var map = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<FormationMapScene>(true)).Single(value => value != null);
                    var cells = stem == "Canyon" ? map.canyonScenery[0].transform : map.terrain.transform.Find("Board cells");
                    ApplyToCells(stem, map.terrain, cells);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                        throw new InvalidOperationException($"Unable to save {path}.");
                }
            }
            AssetDatabase.SaveAssets();
        }

        internal static void ValidateSaved(string stem, FormationBattleTerrainAuthoring terrain, Transform cells)
        {
            if (stem == "Saltworks")
            {
                var apron = AssetDatabase.LoadAssetAtPath<Material>(SaltworkMarginsPath);
                if (apron == null || apron.shader.name != ShaderName || apron.mainTexture == null ||
                    apron.mainTexture.name != stem || apron.GetVector("_PavingWorldRect").z <= 0)
                    throw new InvalidOperationException("Saltwork relief margins must use the continuous salt ground.");
            }
            WalkFloor(stem, terrain, cells, (tile, col, row, _, eligible) =>
            {
                var patch = tile.Find(ChildName);
                if (!eligible)
                {
                    if (patch != null) throw new InvalidOperationException($"{stem} paving overlaps protected {tile.name}.");
                    return;
                }
                var mesh = patch != null ? patch.GetComponent<MeshFilter>()?.sharedMesh : null;
                var renderer = patch != null ? patch.GetComponent<MeshRenderer>() : null;
                var material = renderer != null ? renderer.sharedMaterial : null;
                var center = FormationBattleController.WorldPoint(new Vector2(col, row)) + Vector3.up * SurfaceOffset;
                if (mesh == null || mesh.name != PatchName(col, row) || renderer == null || !renderer.enabled ||
                    material == null || material.shader.name != ShaderName || material.mainTexture == null ||
                    material.mainTexture.name != stem || Vector3.Distance(renderer.bounds.center, center) > .001f ||
                    Mathf.Abs(renderer.bounds.size.x - 1f) > .001f || Mathf.Abs(renderer.bounds.size.z - 1f) > .001f)
                    throw new InvalidOperationException($"{stem} has incomplete paving at {tile.name}.");
            });
        }

        static void WalkFloor(string stem, FormationBattleTerrainAuthoring terrain, Transform cells,
            Action<Transform, int, int, MeshRenderer, bool> visit)
        {
            if (cells == null) throw new InvalidOperationException($"Missing authored tiles for {stem}.");
            var layout = terrain.BuildLayout();
            for (int row = 0; row < FormationBattleModel.Height; row++)
                for (int col = 0; col < FormationBattleModel.Width; col++)
                {
                    var tile = cells.Find($"Tile {col:00},{row:00}");
                    var original = tile != null ? tile.GetComponent<MeshRenderer>() : null;
                    if (tile != null && original == null && tile.Find(tile.name + " surface") is Transform source)
                        original = source.GetComponent<MeshRenderer>();
                    if (original == null) throw new InvalidOperationException($"{stem} lacks floor geometry at {col},{row}.");
                    bool timberBridge = stem == "Canyon" && col == 14 && row is 1 or 2;
                    bool eligible = original.enabled && !timberBridge && layout.HeightAt(new Vector2(col, row)) == 0;
                    visit(tile, col, row, original, eligible);
                }
        }

        static Material GetMaterial(string stem, Texture2D texture)
        {
            string path = $"{Art}/{stem}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find(ShaderName);
                if (shader == null) throw new InvalidOperationException($"Missing shader {ShaderName}.");
                material = new Material(shader) { name = stem + " paving" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        // Unity names the main mesh after the asset file when it saves the mesh collection.
        static string PatchName(int col, int row) => col == 0 && row == 0
            ? Path.GetFileNameWithoutExtension(MeshPath)
            : $"Paving {col:00},{row:00}";

        static IReadOnlyDictionary<string, Mesh> LoadPatches()
        {
            if (patches != null) return patches;
            if (AssetDatabase.LoadMainAssetAtPath(MeshPath) == null)
            {
                var vertices = new[]
                {
                    new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f),
                    new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f)
                };
                var normals = Enumerable.Repeat(Vector3.up, vertices.Length).ToArray();
                const int width = FormationBattleModel.Width, height = FormationBattleModel.Height;
                for (int row = 0; row < height; row++)
                    for (int col = 0; col < width; col++)
                    {
                        var bottom = row / (float)height;
                        var top = (row + 1) / (float)height;
                        var left = col / (float)width;
                        var right = (col + 1) / (float)width;
                        var mesh = new Mesh
                        {
                            name = PatchName(col, row), vertices = vertices, normals = normals,
                            uv = new[] { new Vector2(left, bottom), new Vector2(left, top),
                                new Vector2(right, top), new Vector2(right, bottom) },
                            triangles = new[] { 0, 1, 2, 0, 2, 3 }
                        };
                        mesh.RecalculateBounds();
                        if (row == 0 && col == 0) AssetDatabase.CreateAsset(mesh, MeshPath);
                        else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
                    }
                AssetDatabase.SaveAssets();
            }
            patches = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);
            return patches;
        }
    }
}
