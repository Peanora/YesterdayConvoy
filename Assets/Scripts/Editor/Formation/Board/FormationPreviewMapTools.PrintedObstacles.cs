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
    public static partial class FormationPreviewMapTools
    {
        const string ObstacleArt = PreviewArt + "/PrintedObstacles";
        const string ObstacleGroup = "Printed obstacles";
        const float TileSurfaceY = .12f;
        const int AtlasWidth = 512;
        const int AtlasHeight = 256;
        static readonly string[] PrintedMaps = { "ElevatedInterchange", "Saltworks", "SubterraneanArchive" };

        // Pixel rectangles in the atlas, measured down from the top of the image.
        static readonly RectInt CapPrint = new(4, 4, 384, 144);
        static readonly RectInt SouthPrint = new(4, 154, 248, 44);
        static readonly RectInt NorthPrint = new(4, 204, 248, 44);
        static readonly RectInt WestPrint = new(264, 154, 128, 44);
        static readonly RectInt EastPrint = new(264, 204, 128, 44);

        [MenuItem("Yesterday Convoy/Formation/Author Approved Printed Obstacles")]
        public static void AuthorPrintedObstacles()
        {
            var previous = EditorSceneManager.GetSceneManagerSetup();
            if (EditorApplication.isPlayingOrWillChangePlaymode || previous.Any(item =>
                UnityEngine.SceneManagement.SceneManager.GetSceneByPath(item.path).isDirty))
                throw new InvalidOperationException("Save open scenes and stop Play before authoring obstacles.");

            foreach (string stem in PrintedMaps)
            {
                var map = PreviewMaps.Single(item => item.Stem == stem);
                for (int i = 1; i <= map.Terrain.Length; i++)
                    ImportPrintedTexture(ObstaclePath(stem, i) + ".png", stem != "Saltworks");
            }
            ImportPrintedTexture(ObstacleArt + "/Saltworks-apron.png", false);

            try
            {
                foreach (string stem in PrintedMaps)
                {
                    var scene = EditorSceneManager.OpenScene($"{MapScenes}/{stem}.unity", OpenSceneMode.Single);
                    var map = scene.GetRootGameObjects().Single().GetComponent<FormationMapScene>();
                    BuildPrintedObstacles(stem, map.terrain, map.terrain.transform.Find("Board cells"));
                    if (stem == "Saltworks")
                        ClearSaltworkFrontPit(map.transform.Find("Surroundings/Piers over the salt wash"));
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                        throw new IOException("Could not save " + scene.path);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("FORMATION_PRINTED_OBSTACLES_AUTHOR_PASS: eight obstacle meshes saved in three maps.");
            }
            finally
            {
                if (previous.Length > 0 && previous.All(item => !string.IsNullOrEmpty(item.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        static string ObstaclePath(string stem, int number) => $"{ObstacleArt}/{stem}-O{number}";

        static void ImportPrintedTexture(string path, bool atlas)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new FileNotFoundException("Missing the approved obstacle atlas.", path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (atlas && (width != AtlasWidth || height != AtlasHeight))
                throw new InvalidOperationException("Unexpected obstacle atlas dimensions: " + path);

            if (importer.textureCompression == TextureImporterCompression.Uncompressed &&
                importer.wrapMode == TextureWrapMode.Clamp && importer.filterMode == FilterMode.Trilinear &&
                importer.anisoLevel == 4 && importer.mipmapEnabled && importer.npotScale == TextureImporterNPOTScale.None)
                return;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        static void BuildPrintedObstacles(string stem, FormationBattleTerrainAuthoring terrain, Transform tiles)
        {
            if (!PrintedMaps.Contains(stem))
                return;

            var regions = terrain.regions.OrderByDescending(region => region.height > 0)
                .ThenByDescending(region => region.cells.y).ToArray();
            var existing = terrain.transform.Find(ObstacleGroup);
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);
            var art = Group(terrain.transform, ObstacleGroup);

            foreach (Transform tile in tiles)
            {
                var suffix = tile.name.Substring("Tile ".Length).Split(',');
                var cell = new Vector2Int(int.Parse(suffix[0]), int.Parse(suffix[1]));
                bool replaceTile = regions.Any(region => region.cells.Contains(cell));
                if (replaceTile)
                {
                    foreach (var renderer in tile.GetComponentsInChildren<MeshRenderer>())
                        renderer.enabled = false;
                }
                else
                {
                    // Original risers along a pit were attached to neighboring floor cells.
                    foreach (var direction in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                    {
                        if (!regions.Any(region => region.height < 0 && region.cells.Contains(cell + direction)))
                            continue;
                        var riser = tile.Find($"Riser {direction}");
                        if (riser != null)
                            riser.GetComponent<MeshRenderer>().enabled = false;
                    }
                }
            }

            for (int i = 0; i < regions.Length; i++)
            {
                var region = regions[i];
                string assetPath = ObstaclePath(stem, i + 1);
                string name = PrintedObstacleName(stem, i);
                bool salt = stem == "Saltworks";
                var mesh = salt ? SaveSaltReliefMesh(assetPath, name) : SavePrintedObstacleMesh(assetPath, name, region);
                var material = LoadPrintedObstacleMaterial(assetPath, name);
                Vector3 origin = FormationBattleController.WorldPoint(region.cells.min) -
                    new Vector3(.5f, TileSurfaceY, .5f);
                Transform part;
                if (salt)
                {
                    var margins = LoadPrintedObstacleMaterial(ObstacleArt + "/Saltworks-apron", "Saltwork cut margins");
                    FormationPavingTools.ConfigureSaltworkMargins(margins);
                    part = MeshPart(art, name, origin, mesh, material, margins);
                }
                else
                    part = MeshPart(art, name, origin, mesh, material);
                part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static string PrintedObstacleName(string stem, int index) => stem switch
        {
            "ElevatedInterchange" => index == 0 ? "Grated service platform" : "Fan service platform",
            "Saltworks" => index switch
            {
                0 => "Wind-cut salt shelf",
                1 => "Fractured salt shelf",
                2 => "Terraced excavation",
                _ => "Collapsed excavation"
            },
            _ => index == 0 ? "Brass map drawers" : "Recessed scroll cabinet"
        };

        static Material LoadPrintedObstacleMaterial(string assetPath, string name)
        {
            string path = assetPath + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Unlit/Texture")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = RequiredAsset<Texture2D>(assetPath + ".png");
            EditorUtility.SetDirty(material);
            return material;
        }

        static Mesh SavePrintedObstacleMesh(string assetPath, string name, FormationBattleTerrainRegion region)
        {
            var vertices = new List<Vector3>(20);
            var uv = new List<Vector2>(20);
            var indices = new List<int>(30);
            void Face(RectInt texture, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool reverse = false)
            {
                int start = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                float u0 = (texture.xMin + .5f) / AtlasWidth;
                float u1 = (texture.xMax - .5f) / AtlasWidth;
                float v0 = 1 - (texture.yMin + .5f) / AtlasHeight;
                float v1 = 1 - (texture.yMax - .5f) / AtlasHeight;
                uv.AddRange(new[] { new Vector2(u0, v0), new Vector2(u1, v0),
                    new Vector2(u1, v1), new Vector2(u0, v1) });
                indices.AddRange(reverse
                    ? new[] { start, start + 2, start + 1, start, start + 3, start + 2 }
                    : new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            float width = region.cells.width;
            float depth = region.cells.height;
            bool pit = region.height < 0;
            float surface = TileSurfaceY + region.height;
            float high = Mathf.Max(surface, TileSurfaceY);
            float low = Mathf.Min(surface, TileSurfaceY);
            Face(CapPrint, new(0, surface, depth), new(width, surface, depth),
                new(width, surface, 0), new(0, surface, 0));
            Face(SouthPrint, new(0, high, 0), new(width, high, 0),
                new(width, low, 0), new(0, low, 0), pit);
            Face(NorthPrint, new(0, high, depth), new(width, high, depth),
                new(width, low, depth), new(0, low, depth), !pit);
            Face(WestPrint, new(0, high, 0), new(0, high, depth),
                new(0, low, depth), new(0, low, 0), !pit);
            Face(EastPrint, new(width, high, 0), new(width, high, depth),
                new(width, low, depth), new(width, low, 0), pit);

            var mesh = OpenPrintedMesh(assetPath, name);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            return FinishPrintedMesh(mesh);
        }

        [Serializable]
        sealed class SaltRelief
        {
            public Vector3[] vertices;
            public Vector2[] uv;
            public int[] triangles;
            public int[] apronTriangles;
        }

        static Mesh SaveSaltReliefMesh(string assetPath, string name)
        {
            var source = RequiredAsset<TextAsset>(assetPath + "-relief.json");
            var relief = JsonUtility.FromJson<SaltRelief>(source.text);
            if (relief.vertices.Length != relief.uv.Length || relief.triangles.Length == 0 ||
                relief.apronTriangles.Length == 0)
                throw new InvalidOperationException("Incomplete saltwork surface mesh: " + source.name);
            var mesh = OpenPrintedMesh(assetPath, name);
            mesh.vertices = relief.vertices;
            mesh.uv = relief.uv;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(relief.triangles, 0);
            mesh.SetTriangles(relief.apronTriangles, 1);
            return FinishPrintedMesh(mesh);
        }

        static Mesh OpenPrintedMesh(string assetPath, string name)
        {
            string path = assetPath + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                mesh.Clear();
            else
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.subMeshCount = 1;
            return mesh;
        }

        static Mesh FinishPrintedMesh(Mesh mesh)
        {
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
