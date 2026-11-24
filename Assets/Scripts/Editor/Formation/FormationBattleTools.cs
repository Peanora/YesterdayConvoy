using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YesterdayConvoy.Editor
{
    public static class FormationBattleTools
    {
        public const string ScenePath = "Assets/Scenes/FormationBattle.unity";

        [MenuItem("Yesterday Convoy/Formation Battle/Initialize Saved Scenes")]
        public static void Author()
        {
            GameSceneCatalog.UpdateBuildSettings();
            Validate();
        }

        internal static FormationMapScene OpenEditorComposition(out Scene entry, out FormationBattleController controller)
        {
            entry = SceneManager.GetSceneByPath(ScenePath);
            if (!entry.isLoaded)
            {
                for (int index = 0; index < SceneManager.sceneCount; index++)
                    if (SceneManager.GetSceneAt(index).isDirty)
                        throw new InvalidOperationException("Save open scenes before loading the formation entry.");
                entry = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            controller = entry.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<FormationBattleController>(true)).Single();
            var canyon = OpenMapForEditing(FormationBattleMaps.Board.Canyon);
            controller.terrain = canyon.terrain;
            SceneManager.SetActiveScene(entry);
            return canyon;
        }

        internal static FormationMapScene OpenMapForEditing(FormationBattleMaps.Board board)
        {
            string path = FormationBattleMaps.ScenePath(board);
            if (!File.Exists(path))
                throw new InvalidOperationException("Missing saved formation map: " + path);
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || !roots[0].activeSelf ||
                !roots[0].TryGetComponent(out FormationMapScene map) ||
                map.terrain == null || map.terrain.gameObject.scene != scene ||
                map.gates == null || map.gates.gameObject.scene != scene)
                throw new InvalidOperationException("Invalid saved map composition: " + path);

            return map;
        }

        [MenuItem("Yesterday Convoy/Formation Battle/Validate")]
        public static void Validate()
        {
            var map = OpenEditorComposition(out var entry, out var controller);
            if (controller.battleCamera == null || controller.maps == null || controller.maps.sunlight == null ||
                entry.GetRootGameObjects().Any(root => root.GetComponentInChildren<FormationBattleTerrainAuthoring>(true) != null))
                throw new InvalidOperationException("Incorrect formation entry bindings or terrain ownership.");

            int tiles = map.GetComponentsInChildren<Transform>()
                .Count(tile => tile.name.StartsWith("Tile ", StringComparison.Ordinal));
            if (tiles != FormationBattleModel.Width * FormationBattleModel.Height)
                throw new InvalidOperationException("Saved Canyon terrain tile count: " + tiles);
            foreach (var renderer in map.GetComponentsInChildren<MeshRenderer>())
                if (renderer.sharedMaterials.Any(material => material == null || !AssetDatabase.Contains(material)))
                    throw new InvalidOperationException("Unsaved terrain material: " + renderer.name);
            Debug.Log("FORMATION_SCENE_VALIDATE_PASS: " + tiles + " editable Canyon tiles, persistent materials and separate gameplay entry");
        }
    }
}
