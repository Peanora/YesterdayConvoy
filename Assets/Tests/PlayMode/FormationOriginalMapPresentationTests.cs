using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationOriginalMapPresentationTests
    {
        [UnityTest]
        public IEnumerator SixMapVariantsRenderTheirOriginalGateBodiesAndPaving()
        {
            FormationShopSession.StartNew(20261117, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            var controller = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
            Assert.That(controller, Is.Not.Null);
            var deadline = Time.realtimeSinceStartupAsDouble + 120;
            while ((!controller.Ready || !controller.RosterArtReady) && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(controller.Ready && controller.RosterArtReady, Is.True);

            var select = typeof(FormationBattleController).GetMethod("SelectMapPractice", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(select, Is.Not.Null);
            string captureDirectory = Environment.GetEnvironmentVariable("YESTERDAY_CONVOY_MAP_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(captureDirectory)) Directory.CreateDirectory(captureDirectory);

            foreach (var board in new[]
            {
                FormationBattleMaps.Board.ElevatedInterchange, FormationBattleMaps.Board.Saltworks,
                FormationBattleMaps.Board.BasaltHeatExchange, FormationBattleMaps.Board.StormSubstation,
                FormationBattleMaps.Board.SubterraneanArchive, FormationBattleMaps.Board.NightFreight
            })
            {
                select.Invoke(controller, new object[] { board });
                controller.SetFormationView(true, true);
                yield return null;

                var map = controller.maps.ActiveMap;
                Assert.That(controller.maps.ActiveBoard, Is.EqualTo(board));
                Assert.That(map.gates.childCount, Is.EqualTo(FormationBattleModel.Height * 2));
                foreach (Transform gate in map.gates)
                {
                    var layers = gate.GetComponentsInChildren<MeshRenderer>();
                    Assert.That(layers, Has.Length.EqualTo(4), $"{board} / {gate.name}");
                    Assert.That(layers.All(layer => layer.enabled && !layer.forceRenderingOff &&
                        layer.sharedMaterial.shader.isSupported), Is.True, $"{board} / {gate.name}");
                }

                var surfaces = map.terrain.transform.Find("Board cells").GetComponentsInChildren<MeshRenderer>()
                    .Where(surface => surface.name.EndsWith(" surface", StringComparison.Ordinal)).ToArray();
                Assert.That(surfaces, Has.Length.EqualTo(FormationBattleModel.Width * FormationBattleModel.Height), board.ToString());
                Assert.That(surfaces.All(surface => surface.sharedMaterials.All(material =>
                    material.mainTexture != null && material.shader.isSupported)), Is.True, $"{board} paving");
                if (!string.IsNullOrEmpty(captureDirectory))
                    SaveCameraFrame(controller.battleCamera, Path.Combine(captureDirectory, board + ".png"));
            }
        }

        static void SaveCameraFrame(Camera camera, string path)
        {
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }
    }
}
