using System;
using System.IO;
using System.Linq;
using UnityEditor;

namespace YesterdayConvoy.Editor
{
    public static class GameSceneCatalog
    {
        public static string[] BuildPaths()
        {
            var paths = new[] { FormationBattleTools.ScenePath }
                .Concat(Enum.GetValues(typeof(FormationBattleMaps.Board)).Cast<FormationBattleMaps.Board>()
                    .Select(FormationBattleMaps.ScenePath)).ToArray();
            foreach (string path in paths)
                if (!File.Exists(path))
                    throw new InvalidOperationException("Missing formation scene: " + path);
            return paths;
        }

        [InitializeOnLoadMethod]
        private static void RegisterBuildWindow()
        {
            BuildPlayerWindow.RegisterBuildPlayerHandler(options =>
            {
                if (options.scenes?.Length == 1 && options.scenes[0] == FormationBattleTools.ScenePath)
                    options.scenes = BuildPaths();
                BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
            });
        }

        public static void UpdateBuildSettings()
        {
            BuildPaths();
            // The project's launch entry stays first and is the only scene selected in Build Profiles.
            // Official player builds pass their additive dependencies through BuildPaths().
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(FormationBattleTools.ScenePath, true) };
        }
    }
}
