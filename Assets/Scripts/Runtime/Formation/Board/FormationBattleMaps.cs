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
        public enum Board
        {
            Canyon, Street, Hall, Ice,
            ElevatedInterchange, Saltworks, BasaltHeatExchange, StormSubstation, SubterraneanArchive, NightFreight
        }

        public Light sunlight;

        const int MapSeedSalt = 0x4d617073;
        static readonly Board[] Boards = (Board[])Enum.GetValues(typeof(Board));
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
            Board.ElevatedInterchange => "Assets/Scenes/Maps/ElevatedInterchange.unity",
            Board.Saltworks => "Assets/Scenes/Maps/Saltworks.unity",
            Board.BasaltHeatExchange => "Assets/Scenes/Maps/BasaltHeatExchange.unity",
            Board.StormSubstation => "Assets/Scenes/Maps/StormSubstation.unity",
            Board.SubterraneanArchive => "Assets/Scenes/Maps/SubterraneanArchive.unity",
            Board.NightFreight => "Assets/Scenes/Maps/NightFreight.unity",
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
        };

        internal static Board[] RollCampaignBoards(int seed)
        {
            var random = new System.Random(seed ^ MapSeedSalt);
            var pool = (Board[])Boards.Clone();
            // Only sample the first three entries of a Fisher–Yates shuffle.
            var planes = new Board[3];
            for (int plane = 0; plane < planes.Length; plane++)
            {
                int picked = random.Next(plane, pool.Length);
                (pool[plane], pool[picked]) = (pool[picked], pool[plane]);
                planes[plane] = pool[plane];
            }
            return planes;
        }

        // The node picker keeps its fixed terrain for repeatable difficulty practice.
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
            Board.Canyon => "同源石谷",
            Board.Street => "叙拉古街庭",
            Board.Hall => "金饰回廊",
            Board.Ice => "蓝冰雪谷",
            Board.ElevatedInterchange => "高架换乘站",
            Board.Saltworks => "盐蚀采掘场",
            Board.BasaltHeatExchange => "玄岩换热站",
            Board.StormSubstation => "雨幕变电站",
            Board.SubterraneanArchive => "地下档案库",
            Board.NightFreight => "夜间货运台",
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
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
                Board.ElevatedInterchange or Board.Saltworks => new Color(1f, .96f, .89f),
                Board.BasaltHeatExchange or Board.SubterraneanArchive => new Color(1f, .93f, .85f),
                Board.StormSubstation or Board.NightFreight => new Color(.87f, .93f, 1f),
                _ => canyonLight
            };
            sunlight.intensity = board switch
            {
                Board.Canyon => canyonIntensity,
                Board.Hall => .88f,
                Board.Ice => 1.03f,
                _ => .95f
            };
            sunlight.transform.rotation = board == Board.Canyon ? canyonDirection :
                Quaternion.LookRotation(new Vector3(.35f, -1f, .40f));
            return layout;
        }
    }
}
