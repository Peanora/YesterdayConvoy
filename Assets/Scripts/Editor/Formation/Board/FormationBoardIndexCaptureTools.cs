using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Editor
{
    public static class FormationBoardIndexCaptureTools
    {
        const string OutputPath = "Assets/Art/UI/Title/Resources/UI/Handbook/board-index.png";
        const int CellWidth = 960;
        const int CellHeight = 400;
        const int AtlasCols = 2;
        const int AtlasRows = 5;

        [MenuItem("Yesterday Convoy/Formation Battle/Rebuild High-Res Board Index")]
        public static void RebuildBoardIndex()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before rebuilding board-index.png.");

            var hostScene = EditorSceneManager.OpenScene("Assets/Scenes/FormationBattle.unity", OpenSceneMode.Single);
            var controller = Object.FindFirstObjectByType<FormationBattleController>();
            var maps = Object.FindFirstObjectByType<FormationBattleMaps>();
            var cam = controller != null && controller.battleCamera != null ? controller.battleCamera : Camera.main;
            if (maps == null || cam == null || maps.sunlight == null)
                throw new InvalidOperationException("FormationBattle.unity is missing maps, camera, or sunlight.");

            var canyonLightColor = maps.sunlight.color;
            var canyonLightRot = maps.sunlight.transform.rotation;
            var canyonLightIntensity = maps.sunlight.intensity;

            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            var atlas = new Texture2D(CellWidth * AtlasCols, CellHeight * AtlasRows, TextureFormat.RGBA32, false);
            var rt = new RenderTexture(CellWidth, CellHeight, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };
            var cellTex = new Texture2D(CellWidth, CellHeight, TextureFormat.RGBA32, false);

            var oldTarget = cam.targetTexture;
            var oldActive = RenderTexture.active;
            var oldPos = cam.transform.position;
            var oldRot = cam.transform.rotation;
            var oldFov = cam.fieldOfView;
            var oldOrtho = cam.orthographic;
            var oldAspect = cam.aspect;

            try
            {
                cam.orthographic = false;
                cam.fieldOfView = 28f;
                cam.aspect = (float)CellWidth / CellHeight;
                var rot = Quaternion.Euler(60f, 0f, 0f);
                var focus = new Vector3(0f, 0.12f, 0.25f);
                cam.transform.SetPositionAndRotation(focus - (rot * Vector3.forward) * 22.8f, rot);
                cam.targetTexture = rt;

                var standardLightDir = new Vector3(.35f, -1f, .40f);
                for (int index = 0; index < boards.Length; index++)
                {
                    var board = boards[index];
                    string scenePath = FormationBattleMaps.ScenePath(board);
                    var mapScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                    try
                    {
                        var (color, intensity, direction) = board switch
                        {
                            FormationBattleMaps.Board.Street => (new Color(1f, .95f, .86f), .95f, standardLightDir),
                            FormationBattleMaps.Board.Hall => (new Color(1f, .91f, .77f), .88f, standardLightDir),
                            FormationBattleMaps.Board.Ice => (new Color(.83f, .92f, 1f), 1.03f, standardLightDir),
                            FormationBattleMaps.Board.ElevatedInterchange => (new Color(1f, .87f, .78f), .81f, new Vector3(.62f, -.93f, .28f)),
                            FormationBattleMaps.Board.Saltworks => (new Color(1f, .97f, .90f), .84f, new Vector3(-.42f, -.93f, .34f)),
                            FormationBattleMaps.Board.BasaltHeatExchange => (new Color(1f, .91f, .83f), .61f, new Vector3(-.36f, -.96f, .49f)),
                            FormationBattleMaps.Board.StormSubstation => (new Color(.91f, .97f, 1f), .60f, new Vector3(.12f, -1f, .24f)),
                            FormationBattleMaps.Board.SubterraneanArchive => (new Color(1f, .86f, .74f), .58f, new Vector3(.13f, -.94f, .54f)),
                            FormationBattleMaps.Board.NightFreight => (new Color(.80f, .89f, 1f), .52f, new Vector3(.27f, -.94f, .26f)),
                            _ => (canyonLightColor, canyonLightIntensity, Vector3.zero)
                        };
                        maps.sunlight.color = color;
                        maps.sunlight.intensity = intensity;
                        maps.sunlight.transform.rotation = board == FormationBattleMaps.Board.Canyon
                            ? canyonLightRot
                            : Quaternion.LookRotation(direction);

                        cam.Render();
                        RenderTexture.active = rt;
                        cellTex.ReadPixels(new Rect(0, 0, CellWidth, CellHeight), 0, 0, false);
                        cellTex.Apply(false, false);

                        int col = index % AtlasCols;
                        int rowFromBottom = (AtlasRows - 1) - (index / AtlasCols);
                        atlas.SetPixels32(col * CellWidth, rowFromBottom * CellHeight, CellWidth, CellHeight, cellTex.GetPixels32());
                    }
                    finally
                    {
                        EditorSceneManager.CloseScene(mapScene, true);
                    }
                }

                atlas.Apply(false, false);
                File.WriteAllBytes(OutputPath, atlas.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                cam.transform.SetPositionAndRotation(oldPos, oldRot);
                cam.fieldOfView = oldFov;
                cam.orthographic = oldOrtho;
                cam.aspect = oldAspect;
                maps.sunlight.color = canyonLightColor;
                maps.sunlight.transform.rotation = canyonLightRot;
                maps.sunlight.intensity = canyonLightIntensity;
                Object.DestroyImmediate(cellTex);
                Object.DestroyImmediate(atlas);
                rt.Release();
                Object.DestroyImmediate(rt);
            }

            AssetDatabase.ImportAsset(OutputPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(OutputPath) as TextureImporter;
            if (importer != null)
            {
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            Debug.Log($"BOARD_INDEX_REBUILT: {OutputPath} ({CellWidth * AtlasCols}x{CellHeight * AtlasRows}, 10 full maps)");
        }
    }
}
