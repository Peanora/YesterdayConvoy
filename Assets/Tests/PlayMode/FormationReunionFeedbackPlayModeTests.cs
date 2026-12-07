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
    public sealed class FormationReunionFeedbackPlayModeTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator ReunionUpgradeAndRewardEffectsPlayOnHopeMilestonesAndTierUp()
        {
            var savedSession = FormationShopSession.Current;
            FormationBattleController board = null;
            try
            {
                FormationShopSession.StartNew(20261207, fullCampaign: true);
                yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
                yield return WaitFor(() =>
                {
                    board = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
                    return board != null && board.Ready;
                }, 100f, "FormationBattle scene must become ready.");

                // Switch into the Reunion synergy trial for immediate active Reunion board & Hope panel.
                Call(board, "SelectSynergyTrial", "整合");
                yield return WaitFor(() => board.RosterArtReady && State<bool>(board, "ReunionHopePanelVisible"),
                    60f, "Reunion synergy trial must be ready with visible Hope panel.");
                yield return null;
                yield return null;

                // 1. Trigger Hope 0 -> 32 (milestones 10 & 25 + stage promotion 集结 -> 切城).
                board.Campaign.AddHope(32);

                // Wait until milestone 10 upgrade banner peaks (after 0.34s fill).
                yield return WaitFor(() => State<bool>(board, "ReunionUpgradeEffectActive") &&
                    State<string>(board, "ReunionBannerTitle") != null, 5f,
                    "Milestone 10 upgrade banner must become active.");
                yield return WaitSeconds(0.46f);
                Assert.That(State<string>(board, "ReunionBannerTitle"), Does.Contain("希望升级"));
                yield return Capture("01-reunion-upgrade-milestone10");

                // Wait until milestone 10 rewards launch (coins + free refreshes).
                yield return WaitFor(() => State<bool>(board, "ReunionRewardEffectActive") &&
                    State<int>(board, "ReunionActiveRewardFlightCount") >= 2, 5f,
                    "Milestone 10 reward flights must launch.");
                yield return WaitSeconds(0.24f);
                yield return Capture("02-reunion-reward-flight-coins");

                // Wait for milestone 25 (1★ Talulah) upgrade + Talulah card flight.
                yield return WaitFor(() =>
                {
                    string sub = State<string>(board, "ReunionBannerSubtitle");
                    return sub != null && sub.Contains("25");
                }, 6f, "Milestone 25 upgrade must play after milestone 10.");
                yield return WaitFor(() => State<bool>(board, "ReunionRewardEffectActive") &&
                    State<int>(board, "ReunionActiveRewardFlightCount") >= 1, 3f,
                    "Milestone 25 must launch Talulah reward token flight.");
                yield return WaitSeconds(0.24f);
                yield return Capture("03-reunion-reward-flight-talulah");

                // Wait for stage promotion (集结 -> 切城) step after milestone 25.
                yield return WaitFor(() =>
                {
                    string title = State<string>(board, "ReunionBannerTitle");
                    return title != null && title.Contains("阶段晋升") && title.Contains("切城");
                }, 6f, "Stage promotion banner to 切城 must play.");
                yield return WaitSeconds(0.42f);
                yield return Capture("04-reunion-stage-promotion");

                // Wait until step completes so Hope panel settles at 32.
                yield return WaitFor(() => !State<bool>(board, "ReunionUpgradeEffectActive") &&
                    !State<bool>(board, "ReunionRewardEffectActive"), 6f,
                    "All initial Reunion feedback effects must finish cleanly.");
                Assert.That(State<int>(board, "ReunionDisplayedHope"), Is.EqualTo(32));

                // 2. Trigger Hope 32 -> 110 (crosses 45 blue orb, 75 choice + Talulah, 110 gold orb + Reunion badge).
                board.Campaign.AddHope(78);
                // Resolve the 75-Hope blocking component choice so Reunion playback resumes cleanly.
                yield return null;
                while (board.Campaign.HasBlockingChoice)
                {
                    var res = board.ChooseCampaignOption(0);
                    Assert.That(res.Success, Is.True, res.Message);
                    yield return null;
                }
                yield return WaitFor(() => !State<bool>(board, "FormationDecisionClosing"), 5f,
                    "Decision drawer must close.");
                yield return WaitFor(() => State<bool>(board, "ReunionUpgradeEffectActive") &&
                    State<bool>(board, "ReunionRewardEffectActive"), 6f,
                    "45-Hope orb & gold reward flight must play.");
                yield return WaitSeconds(0.20f);
                yield return Capture("05-reunion-orb-reward-flight");

                // 3. Test Reunion synergy tier-up VFX (bench one Reunion member to drop from 9 -> 7, then redeploy to 9).
                var lineup = board.Session.Seats.Lineup(board.Shop.Bench)
                    .Where(p => board.Campaign.HasTrait(p, "整合")).ToArray();
                var member = lineup.Last();
                int originalSlot = board.Session.Seats.For(member.Instance).Value.Index;
                int emptyReserve = board.Session.Seats.FirstEmpty(false, ShopSeatLayout.ReserveCapacity);
                Assert.That(board.MovePiece(member.Instance, false, emptyReserve).Success, Is.True);
                yield return null;
                yield return null;
                Assert.That(board.MovePiece(member.Instance, true, originalSlot).Success, Is.True);
                yield return WaitFor(() => State<bool>(board, "ReunionTierUpEffectActive"), 4f,
                    "Redeploying a Reunion member to upgrade the synergy tier must trigger the tier-up VFX.");
                yield return WaitSeconds(0.22f);
                yield return Capture("06-reunion-tier-up");
            }
            finally
            {
                if (board != null) board.enabled = false;
                typeof(FormationShopSession).GetProperty("Current", BindingFlags.Public | BindingFlags.Static)
                    .SetValue(null, savedSession);
            }
        }

        static IEnumerator WaitFor(Func<bool> condition, float seconds, string message)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(condition(), Is.True, message);
        }

        static IEnumerator WaitSeconds(float seconds)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        }

        static IEnumerator Capture(string filename)
        {
            string output = Environment.GetEnvironmentVariable("YESTERDAY_CONVOY_REUNION_CAPTURE");
            if (string.IsNullOrWhiteSpace(output) || Application.isBatchMode ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            try
            {
                Directory.CreateDirectory(output);
                File.WriteAllBytes(Path.Combine(output, filename + ".png"), image.EncodeToPNG());
            }
            finally { UnityEngine.Object.Destroy(image); }
        }

        static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);

        static T State<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
    }
}
