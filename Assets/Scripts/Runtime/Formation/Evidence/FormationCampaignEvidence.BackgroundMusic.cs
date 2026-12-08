using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignEvidence
    {
        const string BackgroundMusicSmokeFlag = "-formationBackgroundMusicSmokeTest";
        static bool BackgroundMusicRequested => Array.IndexOf(Environment.GetCommandLineArgs(), BackgroundMusicSmokeFlag) >= 0;

        IEnumerator VerifyBackgroundMusic()
        {
            result.scope = "Standalone Windows Player verification of FormationBattle out-of-game lobby, preparation/shop, diverse battle, pause/mute, and dedicated boss music handoff.";

            // 1. Out-of-game start screen plays 60% Daily.
            controller.OpenFormationStart();
            yield return WaitForBackgroundMusicTrack(FormationBattleController.FormationLobbyMusicKey, "Start screen plays 60% Daily");
            var music = controller.BackgroundMusic;
            Assert(music != null && music.loop && !music.mute && music.isPlaying, "Start screen BGM loops unmuted");
            int startSample = music.timeSamples;
            yield return new WaitForSecondsRealtime(.35f);
            Assert(music.timeSamples > startSample, "Start screen 60% Daily playhead advances");

            // 2. Launching campaign enters Preparation and switches to 60% Daily - Freedom.
            Assert(controller.LaunchFormationDifficulty(1), "Launching difficulty 1 enters formal campaign");
            yield return WaitForBackgroundMusicTrack(FormationBattleController.FormationPreparationMusicKey, "Preparation switches to 60% Daily - Freedom");
            Assert(controller.BossPhaseMusic?.isPlaying != true, "No boss phase music plays in preparation");
            yield return WaitForStrategyUi(() => !controller.FormationBoardUnfoldActive, "Board unfold settles before switching practice nodes", 6);
            yield return new WaitForSecondsRealtime(.20f);
            Assert(controller.BackgroundMusic.volume <= .17f, "Preparation BGM settles at confirmed 0.16 volume");

            // 2b. Verify interactive UI SFX (drawer open/close, shop refresh, buy, sell, hover/click) in Player.
            controller.SelectPracticeBattle(0);
            yield return ResolveChoices();
            controller.ClearFormationUiPlayLog();
            controller.SetMarketVisible(true);
            Assert(controller.FormationUiPlayLog.Contains(FormationUiSound.DrawerOpen), "Opening shop drawer plays DrawerOpen SFX");
            var refresh = controller.RefreshMarket();
            Assert(refresh.Success && controller.FormationUiPlayLog.Contains(FormationUiSound.ShopRefresh), "Refreshing shop plays ShopRefresh SFX");
            var bought = controller.BuyOffer(0);
            Assert(bought.Success && controller.FormationUiPlayLog.Contains(FormationUiSound.ShopBuy), "Buying a card plays ShopBuy SFX");
            var sold = controller.SellPiece(bought.Instance);
            Assert(sold.Success && controller.FormationUiPlayLog.Contains(FormationUiSound.ShopSell), "Selling a card plays ShopSell SFX");
            controller.SetMarketVisible(false);
            Assert(controller.FormationUiPlayLog.Contains(FormationUiSound.DrawerClose), "Closing shop drawer plays DrawerClose SFX");
            controller.PlayFormationUiSound(FormationUiSound.Hover);
            controller.PlayFormationUiSound(FormationUiSound.Click);
            Assert(controller.FormationUiPlayLog.Contains(FormationUiSound.Hover) &&
                controller.FormationUiPlayLog.Contains(FormationUiSound.Click), "Hover and Click UI sounds play cleanly");

            // 3. Reward node (1-1, 奖励) plays Meow~, supports pause/resume and mute/unmute.
            int rewardNodeIndex = Array.FindIndex(FormationCampaignRules.Nodes, n => n.Kind == "奖励");
            Assert(rewardNodeIndex >= 0, "Campaign defines a reward node");
            yield return VerifyPracticeNodeMusic(rewardNodeIndex, FormationBattleController.FormationRewardBattleMusicKey, "Reward battle plays Meow~");

            var battleMusic = controller.BackgroundMusic;
            yield return WaitForStrategyUi(() => battleMusic.isPlaying && battleMusic.timeSamples > 0,
                "Reward battle music playhead advances before pause check", 2);
            controller.Model.Paused = true;
            yield return WaitForStrategyUi(() => !battleMusic.isPlaying, "Pausing a normal battle pauses background music", 2);
            yield return new WaitForSecondsRealtime(.15f);
            int pausedSample = battleMusic.timeSamples;
            yield return new WaitForSecondsRealtime(.25f);
            Assert(pausedSample > 0 && battleMusic.timeSamples == pausedSample && !battleMusic.isPlaying,
                "Pause holds background music playhead without advancing");
            controller.Model.Paused = false;
            yield return WaitForStrategyUi(() => battleMusic.isPlaying && battleMusic.timeSamples > pausedSample,
                "Resuming battle advances paused background music", 2);

            controller.SetFormationSoundEnabled(false);
            yield return null;
            Assert(battleMusic.mute, "Disabling sound mutes background music immediately");
            controller.SetFormationSoundEnabled(true);
            yield return null;
            Assert(!battleMusic.mute && battleMusic.isPlaying, "Re-enabling sound unmutes background music");

            // 4. Diverse normal battle boards map to Industrial / Urban / Tactical tracks.
            yield return VerifyBoardBattleMusic(FormationBattleMaps.Board.NightFreight, FormationBattleController.FormationIndustrialBattleMusicKey, "NightFreight plays Endless Construction Day");
            yield return VerifyBoardBattleMusic(FormationBattleMaps.Board.Street, FormationBattleController.FormationUrbanBattleMusicKey, "SyracuseStreet plays Last Surprise");
            yield return VerifyBoardBattleMusic(FormationBattleMaps.Board.SubterraneanArchive, FormationBattleController.FormationTacticalBattleMusicKey, "SubterraneanArchive plays Chaos Alpha");

            // 5. Encounter node (遭遇) plays Four-Armed Sword.
            int encounterNodeIndex = Array.FindIndex(FormationCampaignRules.Nodes, n => n.Kind == "遭遇");
            Assert(encounterNodeIndex >= 0, "Campaign defines an encounter node");
            yield return VerifyPracticeNodeMusic(encounterNodeIndex, FormationBattleController.FormationHighTensionBattleMusicKey, "Encounter battle plays Four-Armed Sword");

            // 6. Dedicated boss trial (Makoto) yields general BGM cleanly to BossPhaseMusic.
            controller.SelectMakotoBossTrial();
            yield return ReadyArt();
            yield return WaitForBackgroundMusicTrack(FormationBattleController.FormationPreparationMusicKey, "Boss trial prep plays 60% Daily - Freedom");
            controller.StartBattle();
            yield return WaitForStrategyUi(() =>
                controller.BossPhaseMusic is { isPlaying: true } boss &&
                boss.clip?.name == "master-of-shadow-reload" &&
                boss.volume <= .21f &&
                controller.BackgroundMusic?.isPlaying != true,
                "Dedicated Makoto boss battle stops general BGM and hands off to BossPhaseMusic at 0.20 volume", 3);

            // 7. Returning to start screen stops BossPhaseMusic and resumes 60% Daily.
            controller.OpenFormationStart();
            yield return WaitForBackgroundMusicTrack(FormationBattleController.FormationLobbyMusicKey, "Returning to start screen resumes 60% Daily");
            Assert(controller.BossPhaseMusic?.isPlaying != true, "Returning to start screen stops BossPhaseMusic");
        }

        IEnumerator VerifyPracticeNodeMusic(int nodeIndex, string expectedKey, string label)
        {
            controller.SelectPracticeBattle(nodeIndex);
            yield return ResolveChoices();
            StageDefenseEvidenceRoster(1, false);
            yield return ReadyArt();
            controller.SyncActors();
            yield return WaitForBackgroundMusicTrack(FormationBattleController.FormationPreparationMusicKey, label + " (prep)");
            controller.StartBattle();
            yield return WaitForBackgroundMusicTrack(expectedKey, label);
            result.battles++;
        }

        IEnumerator VerifyBoardBattleMusic(FormationBattleMaps.Board board, string expectedKey, string label)
        {
            controller.SelectMapPractice(board);
            yield return ResolveChoices();
            StageDefenseEvidenceRoster(1, false);
            yield return ReadyArt();
            controller.SyncActors();
            yield return WaitForBackgroundMusicTrack(FormationBattleController.FormationPreparationMusicKey, label + " (prep)");
            controller.StartBattle();
            yield return WaitForBackgroundMusicTrack(expectedKey, label);
            result.battles++;
        }

        IEnumerator WaitForBackgroundMusicTrack(string expectedKey, string label)
        {
            yield return WaitForStrategyUi(() =>
                controller.BackgroundMusic is { isPlaying: true } source &&
                source.clip != null &&
                source.clip.name == expectedKey &&
                controller.ActiveBackgroundMusicKey == expectedKey,
                label, 3);
        }
    }
}
