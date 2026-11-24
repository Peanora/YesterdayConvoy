using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace YesterdayConvoy
{
    /// <summary>Selects saved scenery and the matching combat footprint as one board.</summary>
    [DisallowMultipleComponent]
    public sealed class FormationBattleMaps : MonoBehaviour
    {
        public enum Board { Canyon, Street, Hall, Ice }

        public Light sunlight;

        static readonly Board[] Boards = { Board.Canyon, Board.Street, Board.Hall, Board.Ice };
        readonly FormationMapScene[] maps = new FormationMapScene[Boards.Length];
        readonly FormationBattleTerrainLayout[] layouts = new FormationBattleTerrainLayout[Boards.Length];
        Color canyonLight;
        Quaternion canyonDirection;
        float canyonIntensity;
        bool scenesLoaded;

        public Board ActiveBoard { get; private set; }
        public FormationMapScene Canyon => maps[(int)Board.Canyon];
        public FormationMapScene ActiveMap => maps[(int)ActiveBoard];
        public Scene ActiveScene => ActiveMap == null ? default : ActiveMap.gameObject.scene;
        public GameObject[] canyonScenery => Canyon?.canyonScenery;
        public FormationBattleTerrainAuthoring street => maps[(int)Board.Street]?.terrain;
        public FormationBattleTerrainAuthoring hall => maps[(int)Board.Hall]?.terrain;
        public FormationBattleTerrainAuthoring ice => maps[(int)Board.Ice]?.terrain;

        public static string ScenePath(Board board) => board switch
        {
            Board.Canyon => "Assets/Scenes/Maps/Canyon.unity",
            Board.Street => "Assets/Scenes/Maps/SyracuseStreet.unity",
            Board.Hall => "Assets/Scenes/Maps/GildedHall.unity",
            Board.Ice => "Assets/Scenes/Maps/BlueIceValley.unity",
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
        };

        public static Board ForNode(string nodeId, int plane)
        {
            return plane switch
            {
                1 when nodeId != "1-1" && nodeId != "1-2" && nodeId != "1-3" => Board.Street,
                2 => Board.Hall,
                3 => Board.Ice,
                _ => Board.Canyon
            };
        }

        public static string DisplayName(Board board) => board switch
        {
            Board.Street => "叙拉古街庭",
            Board.Hall => "金饰回廊",
            Board.Ice => "蓝冰雪谷",
            _ => "同源石谷"
        };

        public IEnumerator LoadScenes()
        {
            if (scenesLoaded) yield break;
            if (sunlight == null) throw new InvalidOperationException("The formation host is missing its sunlight.");
            canyonLight = sunlight.color;
            canyonDirection = sunlight.transform.rotation;
            canyonIntensity = sunlight.intensity;

            // Campaign and practice transitions select scenery and terrain together
            // synchronously after these saved scenes are available.
            foreach (Board board in Boards)
            {
                string path = ScenePath(board);
                var scene = SceneManager.GetSceneByPath(path);
                if (!scene.isLoaded)
                {
#if UNITY_EDITOR
                    yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                        new LoadSceneParameters(LoadSceneMode.Additive));
#else
                    yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
#endif
                    scene = SceneManager.GetSceneByPath(path);
                }

                if (!scene.isLoaded) throw new InvalidOperationException("Could not load formation map " + path);
                var roots = scene.GetRootGameObjects();
                if (roots.Length != 1 || !roots[0].TryGetComponent(out FormationMapScene map) ||
                    map.terrain == null || map.gates == null)
                    throw new InvalidOperationException("Missing authored board or gates in " + path);

                map.gameObject.SetActive(false);
                maps[(int)board] = map;
            }
            scenesLoaded = true;
        }

        public FormationBattleTerrainLayout Select(Board board)
        {
            var map = maps[(int)board];
            var layout = layouts[(int)board] ??= map.terrain.BuildLayout();
            if (ActiveMap != map) ActiveMap.gameObject.SetActive(false);
            ActiveBoard = board;
            map.gameObject.SetActive(true);
            sunlight.color = board switch
            {
                Board.Street => new Color(1f, .95f, .86f),
                Board.Hall => new Color(1f, .91f, .77f),
                Board.Ice => new Color(.83f, .92f, 1f),
                _ => canyonLight
            };
            sunlight.intensity = board switch { Board.Street => .95f, Board.Hall => .88f, Board.Ice => 1.03f, _ => canyonIntensity };
            sunlight.transform.rotation = board == Board.Canyon ? canyonDirection :
                Quaternion.LookRotation(new Vector3(.35f, -1f, .40f));
            return layout;
        }
    }
}
