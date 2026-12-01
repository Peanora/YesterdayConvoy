using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YesterdayConvoy.Editor;

namespace YesterdayConvoy.Tests
{
    public sealed class AuthoredSceneTests
    {
        [Test]
        public void HostAndMapScenesHaveIndependentSavedGeometry()
        {
            string entry = FormationBattleTools.ScenePath;
            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            var allScenes = new[] { entry }.Concat(boards.Select(FormationBattleMaps.ScenePath));
            var saved = Directory.GetFiles("Assets/Scenes", "*.unity", SearchOption.AllDirectories)
                .Select(path => path.Replace(Path.DirectorySeparatorChar, '/'));
            CollectionAssert.AreEquivalent(allScenes, saved);
            CollectionAssert.AreEqual(allScenes, GameSceneCatalog.BuildPaths());
            CollectionAssert.AreEqual(new[] { entry }, EditorBuildSettings.scenes.Select(scene => scene.path));
            Assert.That(EditorBuildSettings.scenes.Single().enabled, Is.True);

            var host = EditorSceneManager.OpenPreviewScene(entry);
            try
            {
                var roots = host.GetRootGameObjects();
                var controller = roots.SelectMany(root => root.GetComponentsInChildren<FormationBattleController>(true)).Single();
                Assert.That(controller.battleCamera, Is.Not.Null);
                Assert.That(controller.maps, Is.Not.Null);
                Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<FormationBattleTerrainAuthoring>(true)), Is.Empty);
                Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<ManualBattleController>(true)), Is.Empty);
                AssertReferencesArePersistent(host);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(host);
            }

            var gateRows = Enumerable.Range(0, FormationBattleModel.Height)
                .SelectMany(row => new[] { $"Red gate row {row}", $"Blue gate row {row}" });
            string sharedGatesPrefab = null;
            foreach (var board in boards)
            {
                var scene = EditorSceneManager.OpenPreviewScene(FormationBattleMaps.ScenePath(board));
                try
                {
                    var root = scene.GetRootGameObjects().Single();
                    var map = root.GetComponent<FormationMapScene>();
                    Assert.That(root.activeSelf, Is.True, scene.path);
                    Assert.That(map, Is.Not.Null, scene.path);
                    Assert.That(map.terrain, Is.Not.Null, scene.path);
                    Assert.That(map.terrain.gameObject.scene, Is.EqualTo(scene), scene.path);
                    Assert.That(root.GetComponentsInChildren<FormationBattleController>(true), Is.Empty, scene.path);
                    Assert.That(map.gates, Is.Not.Null, scene.path);
                    Assert.That(map.gates.gameObject.scene, Is.EqualTo(scene), scene.path);
                    Assert.That(PrefabUtility.GetPrefabInstanceStatus(map.gates.gameObject),
                        Is.EqualTo(PrefabInstanceStatus.Connected), scene.path);
                    string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(map.gates.gameObject);
                    Assert.That(prefabPath, Is.Not.Empty, scene.path);
                    sharedGatesPrefab ??= prefabPath;
                    Assert.That(prefabPath, Is.EqualTo(sharedGatesPrefab), scene.path);
                    CollectionAssert.AreEquivalent(gateRows, map.gates.Cast<Transform>().Select(gate => gate.name), scene.path);

                    int cellCount;
                    if (board == FormationBattleMaps.Board.Canyon)
                    {
                        cellCount = root.GetComponentsInChildren<Transform>()
                            .Count(tile => tile.name.StartsWith("Tile ", StringComparison.Ordinal));
                    }
                    else
                    {
                        if (board is FormationBattleMaps.Board.Street or FormationBattleMaps.Board.Hall or FormationBattleMaps.Board.Ice)
                            Assert.That(PrefabUtility.IsPartOfPrefabInstance(map.terrain.gameObject), Is.True, scene.path);
                        cellCount = map.terrain.transform.Find("Board cells").childCount;
                    }
                    Assert.That(cellCount, Is.EqualTo(FormationBattleModel.Width * FormationBattleModel.Height), scene.path);
                    AssertCampaignFootprint(map.terrain.BuildLayout(), scene.path);
                    AssertReferencesArePersistent(scene);
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }

        static void AssertCampaignFootprint(FormationBattleTerrainLayout layout, string scene)
        {
            const int red = FormationBattleModel.DeploymentColumns;
            const int blue = FormationBattleModel.Width - 1;
            var rows = Enumerable.Range(0, FormationBattleModel.Height).ToArray();
            foreach (int row in rows)
            {
                for (int col = 0; col <= red; col++)
                {
                    var cell = new Vector2Int(col, row);
                    Assert.That(layout.IsWalkable(cell) && layout.HeightAt(cell) == 0, Is.True, $"{scene} / staging {cell}");
                }
                var gate = new Vector2Int(blue, row);
                Assert.That(layout.IsWalkable(gate) && layout.HeightAt(gate) == 0, Is.True, $"{scene} / gate {gate}");
                Assert.That(rows.Any(exit => layout.TryApproach(new Vector2(red, row), new Vector2(blue, exit),
                    0.01f, out _, out _)), Is.True, $"{scene} / route from red gate row {row}");
            }
            var boss = new Vector2Int(FormationBattleModel.Width - 5, 4);
            Assert.That(layout.IsWalkable(boss) && layout.CanPlaceDefender(boss) && layout.HeightAt(boss) == 0,
                Is.True, $"{scene} / solo boss {boss}");
        }

        static void AssertReferencesArePersistent(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            foreach (var transform in roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)))
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), Is.Zero, transform.name);
            foreach (var filter in roots.SelectMany(root => root.GetComponentsInChildren<MeshFilter>(true)))
            {
                Assert.That(filter.sharedMesh, Is.Not.Null, filter.name);
                Assert.That(AssetDatabase.GetAssetPath(filter.sharedMesh), Is.Not.Empty, filter.name);
            }
            foreach (var renderer in roots.SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true)))
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.That(material, Is.Not.Null, renderer.name);
                    Assert.That(AssetDatabase.Contains(material), Is.True, renderer.name);
                }
        }

        [Test]
        public void EditedMapTilePositionSurvivesSavingAndReopeningACopy()
        {
            string canyon = FormationBattleMaps.ScenePath(FormationBattleMaps.Board.Canyon);
            string copy = AssetDatabase.GenerateUniqueAssetPath("Assets/Tests/FormationEditRoundtrip.unity");
            Assert.That(AssetDatabase.CopyAsset(canyon, copy), Is.True);
            try
            {
                const string tileName = "Tile 05,06";
                var scene = EditorSceneManager.OpenScene(copy);
                var tile = GameObject.Find(tileName);
                Assert.That(tile, Is.Not.Null);
                Vector3 position = tile.transform.position + Vector3.up * .15f;
                tile.transform.position = position;
                EditorSceneManager.MarkSceneDirty(scene);
                Assert.That(EditorSceneManager.SaveScene(scene), Is.True);

                EditorSceneManager.OpenScene(canyon);
                Assert.That(GameObject.Find(tileName).transform.position, Is.Not.EqualTo(position));
                EditorSceneManager.OpenScene(copy);
                Assert.That(GameObject.Find(tileName).transform.position, Is.EqualTo(position));
            }
            finally
            {
                EditorSceneManager.OpenScene(FormationBattleTools.ScenePath);
                AssetDatabase.DeleteAsset(copy);
            }
        }
    }
}
