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
    public sealed class FormationSteamSceneTests
    {
        FormationBattleController board;
        static object Invoke(FormationBattleController target,string name,params object[] args)=>
            typeof(FormationBattleController).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,args);
        [TearDown]public void Freeze(){if(board?.Model!=null)board.Model.Paused=true;}

        [UnityTest]
        public IEnumerator OriginalBodyAndRealImpactsRenderOnTheSavedBoard()
        {
            FormationShopSession.StartNew(81,fullCampaign:true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline=Time.realtimeSinceStartupAsDouble+600;
            while(Time.realtimeSinceStartupAsDouble<deadline)
            {board=UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();if(board?.Ready==true)break;yield return null;}
            Assert.That(board?.Ready,Is.True);
            Invoke(board, "EndFormationBoardUnfold");
            // Only one driver is legal since the removal of Steam badges.
            Assert.That(FormationCampaignRules.FindRecord("蒸汽").Levels, Is.EqualTo(new[] { 1 }));
            yield return (IEnumerator)Invoke(board, "PrepareShowcaseRoleFixture", new[] { "STEAM" }, 3, 3, null, false, true, 1);
            Invoke(board, "BeginShowcaseFixture");
            var model = board.Model;
            model.Paused = true;
            var machine = model.Units.Single();
            var target = model.Defenders.First();
            // A zero-range exhibition target still caps the approach distance at one cell.
            machine.Position = target.Position - Vector2.right * .95f;
            machine.SkillCharge = machine.SkillRequired;
            void Advance()
            {
                double before = model.Clock;
                model.Paused = false;
                model.Advance(.025f);
                model.Paused = true;
                Assert.That(model.Clock, Is.GreaterThan(before));
                Invoke(board, "SyncActors");
            }
            Advance();
            var cast = model.PresentationActions.Single(a => a.ActorId == machine.Id && a.Skill);
            Assert.That(machine.Facing.x, Is.GreaterThan(0));
            Assert.That(cast.ContactAt - cast.At, Is.EqualTo(2.85).Within(.001));
            while (model.Clock < cast.ContactAt + .075) { Advance(); yield return null; }
            yield return new WaitForEndOfFrame();
            var strikes = FormationNativeProbe.Roots(board, "STEAM/stmkgt_skill_01_hit_01");
            Assert.That(strikes, Is.Not.Empty);
            Assert.That(FormationNativeProbe.Pixels(board, strikes, "steam-heavy"), Is.GreaterThan(100));
            double frozen = model.Clock;
            yield return null;
            yield return null;
            Assert.That(model.Clock, Is.EqualTo(frozen));

            var damage = typeof(FormationBattleModel).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
                .Single(m => m.Name == "CombatDamage" && m.GetParameters().Length == 7);
            damage.Invoke(model, new object[] { target, machine, 100000000f, 2, false, false, false });
            Assert.That(machine.Alive, Is.False);
            double deathAt = machine.LastDeathAt;
            while (model.Clock < deathAt + 6.9) { Advance(); yield return null; }
            Assert.That(machine.Alive, Is.False, "The source rebirth must not shorten the real eight-second return.");
            yield return new WaitForEndOfFrame();
            var body = UnityEngine.Object.FindObjectsByType<SpriteRenderer>()
                .Single(renderer => renderer.name == machine.Name);
            Assert.That(body.enabled, Is.True);
            Assert.That(body.sprite.name, Does.Contain("Die_A"));
            var revival = FormationNativeProbe.Roots(board, "STEAM/stmkgt_reborn_");
            Assert.That(revival, Is.Not.Empty);
            Assert.That(FormationNativeProbe.Pixels(board, revival, "steam-rebirth"), Is.GreaterThan(100));
            double paused = model.Clock;
            model.Advance(1);
            Assert.That(model.Clock, Is.EqualTo(paused));
            while (model.Clock < deathAt + 8.05) { Advance(); yield return null; }
            Assert.That(machine.Alive, Is.True);
            Assert.That(machine.Health, Is.EqualTo(machine.MaxHealth));
        }
    }

    // Compare the real game camera twice at the same simulated instant. A live but
    // transparent, off-screen or occluded effect must not count as a visual pass.
    internal static class FormationNativeProbe
    {
        static readonly Type Tag = typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.OriginalNativeFxTag", true);
        internal static Component[] Roots(FormationBattleController board, string clip, string id = "")
        {
            return board.GetComponentsInChildren(Tag, false).Where(root =>
                root.name.StartsWith("Original Native FX / attacker/" + clip, StringComparison.Ordinal) &&
                root.name.Contains(id)).ToArray();
        }
        internal static double Age(Component root) => (double)Tag.GetField("SampleAge").GetValue(root);

        internal static int Pixels(FormationBattleController board, Component[] layers, string label)
        {
            if (layers.Length == 0) return 0;
            var renderers = layers.SelectMany(r => r.GetComponentsInChildren<Renderer>())
                .Where(r => r.enabled).Distinct().ToArray();
            if (renderers.Length == 0) return 0;
            Texture2D on = null, off = null;
            try
            {
                on = Capture(board.battleCamera);
                foreach (var r in renderers) r.enabled = false;
                off = Capture(board.battleCamera);
                var a = on.GetPixels32();
                var b = off.GetPixels32();
                int changed = 0;
                for (int i = 0; i < a.Length; ++i)
                    if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 20)
                        ++changed;
                string output = Environment.GetEnvironmentVariable("YC_PACE_RESULTS");
                if (!string.IsNullOrEmpty(output))
                {
                    output = Path.Combine(output, "pixels");
                    Directory.CreateDirectory(output);
                    File.WriteAllBytes(Path.Combine(output, label + "-on.png"), on.EncodeToPNG());
                    File.WriteAllBytes(Path.Combine(output, label + "-off.png"), off.EncodeToPNG());
                }
                Debug.Log($"NATIVE_PIXEL_EVIDENCE {label} at {board.Model.Clock:F3} changed={changed}");
                return changed;
            }
            finally
            {
                foreach (var r in renderers) r.enabled = true;
                if (on != null) UnityEngine.Object.Destroy(on);
                if (off != null) UnityEngine.Object.Destroy(off);
            }
        }
        static Texture2D Capture(Camera camera)
        {
            var prior=camera.targetTexture;var active=RenderTexture.active;var rect=camera.rect;
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            try
            {
                camera.targetTexture=target;camera.rect=new Rect(0,0,1,1);camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1280,720,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();return image;
            }
            finally{camera.targetTexture=prior;camera.rect=rect;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);}
        }
    }
}
