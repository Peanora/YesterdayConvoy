using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal const string FormationMusicRoot = "FormationMusic/";
        internal const string FormationLobbyMusicKey = "sixty-percent-daily";
        internal const string FormationPreparationMusicKey = "sixty-percent-daily-freedom";
        internal const string FormationIndustrialBattleMusicKey = "endless-construction-day";
        internal const string FormationUrbanBattleMusicKey = "last-surprise";
        internal const string FormationTacticalBattleMusicKey = "chaos-alpha";
        internal const string FormationRewardBattleMusicKey = "meow";
        internal const string FormationHighTensionBattleMusicKey = "four-armed-sword";

        const float LobbyMusicVolume = .16f;
        const float PreparationMusicVolume = .16f;
        const float BattleMusicVolume = .18f;
        const float BackgroundMusicFadeInRate = 1.6f;

        readonly Dictionary<string, AudioClip> formationMusicClips = new Dictionary<string, AudioClip>();
        AudioSource formationBackgroundMusic;
        string activeBackgroundMusicKey;
        bool backgroundMusicPaused;

        internal AudioSource BackgroundMusic => formationBackgroundMusic;
        internal string ActiveBackgroundMusicKey => activeBackgroundMusicKey;

        internal static string SelectFormationBattleMusicKey(string nodeKind, FormationBattleMaps.Board board)
        {
            if (nodeKind == "遭遇" || nodeKind == "首领")
                return FormationHighTensionBattleMusicKey;
            if (nodeKind == "奖励")
                return FormationRewardBattleMusicKey;

            return board switch
            {
                FormationBattleMaps.Board.BasaltHeatExchange => FormationIndustrialBattleMusicKey,
                FormationBattleMaps.Board.NightFreight => FormationIndustrialBattleMusicKey,
                FormationBattleMaps.Board.StormSubstation => FormationIndustrialBattleMusicKey,
                FormationBattleMaps.Board.Saltworks => FormationIndustrialBattleMusicKey,
                FormationBattleMaps.Board.Street => FormationUrbanBattleMusicKey,
                FormationBattleMaps.Board.Hall => FormationUrbanBattleMusicKey,
                FormationBattleMaps.Board.ElevatedInterchange => FormationUrbanBattleMusicKey,
                FormationBattleMaps.Board.SubterraneanArchive => FormationTacticalBattleMusicKey,
                FormationBattleMaps.Board.Ice => FormationTacticalBattleMusicKey,
                FormationBattleMaps.Board.Canyon => FormationTacticalBattleMusicKey,
                _ => FormationTacticalBattleMusicKey
            };
        }

        bool HasDedicatedBossMusic() =>
            Model != null && Model.Defenders.Any(guard => guard.HasBossHealthPhases && Model.IsBossDefender(guard));

        void ResolveDesiredBackgroundMusic(out string trackKey, out float targetVolume, out bool pauseTrack)
        {
            pauseTrack = false;

            if (FormationStartOverlayVisible || !Ready)
            {
                trackKey = FormationLobbyMusicKey;
                targetVolume = LobbyMusicVolume;
                return;
            }

            if (FormationBossOpeningActive)
            {
                trackKey = null;
                targetVolume = 0;
                return;
            }

            if (CombatViewActive)
            {
                if (HasDedicatedBossMusic())
                {
                    trackKey = null;
                    targetVolume = 0;
                    return;
                }

                var board = maps != null
                    ? maps.ActiveBoard
                    : (Campaign?.CurrentBoard ?? FormationBattleMaps.Board.Canyon);
                trackKey = SelectFormationBattleMusicKey(Campaign?.CurrentNode?.Kind, board);
                targetVolume = BattleMusicVolume;
                pauseTrack = Model != null && Model.Paused;
                return;
            }

            trackKey = FormationPreparationMusicKey;
            targetVolume = PreparationMusicVolume;
        }

        void UpdateFormationBackgroundMusic()
        {
            ResolveDesiredBackgroundMusic(out string desiredKey, out float targetVolume, out bool desiredPause);

            if (string.IsNullOrEmpty(desiredKey))
            {
                StopFormationBackgroundMusic();
                return;
            }

            formationBackgroundMusic ??= CreateBossAudioSource(loop: true, volume: targetVolume);
            formationBackgroundMusic.mute = !soundEnabled;

            if (activeBackgroundMusicKey != desiredKey)
            {
                var clip = LoadFormationMusicClip(desiredKey);
                if (clip == null)
                {
                    StopFormationBackgroundMusic();
                    return;
                }

                formationBackgroundMusic.Stop();
                formationBackgroundMusic.clip = clip;
                formationBackgroundMusic.loop = true;
                formationBackgroundMusic.volume = desiredPause ? targetVolume : Mathf.Min(targetVolume, .04f);
                activeBackgroundMusicKey = desiredKey;
                backgroundMusicPaused = false;
                formationBackgroundMusic.Play();
            }

            if (desiredPause != backgroundMusicPaused)
            {
                backgroundMusicPaused = desiredPause;
                if (backgroundMusicPaused) formationBackgroundMusic.Pause();
                else formationBackgroundMusic.UnPause();
            }

            if (backgroundMusicPaused) return;
            if (!formationBackgroundMusic.isPlaying && formationBackgroundMusic.clip != null)
                formationBackgroundMusic.Play();

            float effectiveTarget = targetVolume * FormationImpactAudioDuckFactor();
            formationBackgroundMusic.volume = Mathf.MoveTowards(
                formationBackgroundMusic.volume,
                effectiveTarget,
                Time.unscaledDeltaTime * (effectiveTarget < formationBackgroundMusic.volume ? BackgroundMusicFadeInRate * 2.4f : BackgroundMusicFadeInRate));
        }

        AudioClip LoadFormationMusicClip(string key)
        {
            if (formationMusicClips.TryGetValue(key, out var cached)) return cached;
            var loaded = Resources.Load<AudioClip>(FormationMusicRoot + key);
            if (loaded != null) formationMusicClips[key] = loaded;
            return loaded;
        }

        void SyncFormationBackgroundMusicMute()
        {
            if (formationBackgroundMusic != null) formationBackgroundMusic.mute = !soundEnabled;
            if (bossPhaseMusic != null) bossPhaseMusic.mute = !soundEnabled;
            if (bossPhaseVoice != null) bossPhaseVoice.mute = !soundEnabled;
            SyncFormationUiAudioMute();
        }

        void StopFormationBackgroundMusic()
        {
            if (formationBackgroundMusic != null) formationBackgroundMusic.Stop();
            activeBackgroundMusicKey = null;
            backgroundMusicPaused = false;
        }
    }
}
