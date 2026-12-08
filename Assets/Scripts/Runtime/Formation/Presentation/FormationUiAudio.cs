using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    internal enum FormationUiSound
    {
        Hover,
        Click,
        Cancel,
        DrawerOpen,
        DrawerClose,
        Reject,
        ShopRefresh,
        ShopBuy,
        ShopSell,
        StarUp2,
        StarUp3,
        ShopLock,
        ShopUnlock,
        BoardPickup,
        BoardDeploy,
        BoardBench,
        EquipBase,
        EquipCraft,
        ConsumableRemover,
        ConsumableReforger,
        ConsumableDuplicator,
        DecisionConfirm,
        RewardBall,
        BattleStart,
        BattleVictory,
        BattleDefeat
    }

    public sealed partial class FormationBattleController
    {
        internal const string FormationUiAudioRoot = "FormationUi/";
        const int FormationUiAudioVoiceCount = 4;
        const double FormationUiHoverCooldownSeconds = .055;
        const double FormationRewardBallComboWindowSeconds = 1.2;

        static readonly float[] FormationRewardBallSemitones = { 0, 1, 2, 3, 5, 7 };

        readonly Dictionary<FormationUiSound, AudioClip> formationUiClips = new Dictionary<FormationUiSound, AudioClip>();
        readonly AudioSource[] formationUiVoices = new AudioSource[FormationUiAudioVoiceCount];
        readonly System.Random formationUiRandom = new System.Random();
        readonly List<FormationUiSound> formationUiPlayLog = new List<FormationUiSound>(32);
        int formationUiNextVoice;
        string formationUiHoveredId;
        string formationUiHoverCandidateId;
        double formationUiLastHoverAt = -10;
        double formationUiLastRewardBallAt = -10;
        int formationUiRewardBallCombo;

        internal IReadOnlyList<FormationUiSound> FormationUiPlayLog => formationUiPlayLog;

        internal void ClearFormationUiPlayLog() => formationUiPlayLog.Clear();

        void PlayFormationPrintActionSound(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                return;
            }
            string trimmed = label.Trim();
            bool isCancel = trimmed == "×" || trimmed == "‹" ||
                trimmed.Contains("返回") || trimmed.Contains("取消") ||
                trimmed.Contains("关闭") || trimmed.Contains("退出") ||
                trimmed.Contains("收起");
            PlayFormationUiSound(isCancel ? FormationUiSound.Cancel : FormationUiSound.Click);
        }

        internal static (string Resource, float Volume) FormationUiSoundSpec(FormationUiSound sound) => sound switch
        {
            FormationUiSound.Hover => ("ui-hover", .30f),
            FormationUiSound.Click => ("ui-click", .45f),
            FormationUiSound.Cancel => ("ui-cancel", .42f),
            FormationUiSound.DrawerOpen => ("ui-drawer-open", .45f),
            FormationUiSound.DrawerClose => ("ui-drawer-close", .42f),
            FormationUiSound.Reject => ("ui-reject", .46f),
            FormationUiSound.ShopRefresh => ("ui-drawer-open", .48f),
            FormationUiSound.ShopBuy => ("shop-buy", .48f),
            FormationUiSound.ShopSell => ("shop-sell", .48f),
            FormationUiSound.StarUp2 => ("star-up-2", .52f),
            FormationUiSound.StarUp3 => ("star-up-3", .56f),
            FormationUiSound.ShopLock => ("shop-lock", .45f),
            FormationUiSound.ShopUnlock => ("shop-unlock", .42f),
            FormationUiSound.BoardPickup => ("board-pickup", .42f),
            FormationUiSound.BoardDeploy => ("board-deploy", .48f),
            FormationUiSound.BoardBench => ("board-bench", .42f),
            FormationUiSound.EquipBase => ("equip-base", .48f),
            FormationUiSound.EquipCraft => ("equip-craft", .52f),
            FormationUiSound.ConsumableRemover => ("consumable-remover", .46f),
            FormationUiSound.ConsumableReforger => ("consumable-reforger", .48f),
            FormationUiSound.ConsumableDuplicator => ("consumable-duplicator", .48f),
            FormationUiSound.DecisionConfirm => ("decision-confirm", .50f),
            FormationUiSound.RewardBall => ("reward-ball", .48f),
            FormationUiSound.BattleStart => ("battle-start", .50f),
            FormationUiSound.BattleVictory => ("battle-victory", .52f),
            FormationUiSound.BattleDefeat => ("battle-defeat", .48f),
            _ => ("ui-click", .45f)
        };

        void BeginFormationUiHoverFrame()
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
                formationUiHoverCandidateId = null;
        }

        void TrackFormationUiHover(string hoverId, Rect rect, bool enabled = true)
        {
            if (!enabled || Event.current == null || Event.current.type != EventType.Repaint) return;
            if (!GUI.enabled || string.IsNullOrEmpty(hoverId)) return;
            if (pointerHeld && shopDragInstance > 0) return;
            if (rect.Contains(Event.current.mousePosition))
                formationUiHoverCandidateId = hoverId;
        }

        void TrackFormationUiHover(Rect rect, bool enabled = true)
        {
            if (!enabled || Event.current == null || Event.current.type != EventType.Repaint) return;
            if (!GUI.enabled) return;
            if (pointerHeld && shopDragInstance > 0) return;
            if (rect.Contains(Event.current.mousePosition))
                formationUiHoverCandidateId = $"{Mathf.RoundToInt(rect.x)}:{Mathf.RoundToInt(rect.y)}:{Mathf.RoundToInt(rect.width)}:{Mathf.RoundToInt(rect.height)}";
        }

        void CommitFormationUiHoverFrame()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (formationUiHoverCandidateId == formationUiHoveredId) return;
            formationUiHoveredId = formationUiHoverCandidateId;
            if (string.IsNullOrEmpty(formationUiHoveredId)) return;

            double now = Time.unscaledTimeAsDouble;
            if (now - formationUiLastHoverAt < FormationUiHoverCooldownSeconds) return;
            formationUiLastHoverAt = now;
            PlayFormationUiSound(FormationUiSound.Hover);
        }

        internal void PlayFormationUiSound(FormationUiSound sound)
        {
            if (!soundEnabled) return;

            var spec = FormationUiSoundSpec(sound);
            var clip = LoadFormationUiClip(sound, spec.Resource);
            if (clip == null) return;

            float pitch = 1f;
            if (sound == FormationUiSound.Hover || sound == FormationUiSound.ShopRefresh || sound == FormationUiSound.ShopBuy)
                pitch = .97f + (float)formationUiRandom.NextDouble() * .06f;
            else if (sound == FormationUiSound.RewardBall)
            {
                double now = Time.unscaledTimeAsDouble;
                if (now - formationUiLastRewardBallAt > FormationRewardBallComboWindowSeconds)
                    formationUiRewardBallCombo = 0;
                else if (formationUiRewardBallCombo < FormationRewardBallSemitones.Length - 1)
                    formationUiRewardBallCombo++;
                formationUiLastRewardBallAt = now;
                pitch = Mathf.Pow(2f, FormationRewardBallSemitones[formationUiRewardBallCombo] / 12f);
            }

            var voice = AcquireFormationUiVoice();
            voice.Stop();
            voice.clip = clip;
            voice.volume = spec.Volume;
            voice.pitch = pitch;
            voice.mute = !soundEnabled;
            voice.Play();

            if (formationUiPlayLog.Count >= 128) formationUiPlayLog.RemoveAt(0);
            formationUiPlayLog.Add(sound);
        }

        AudioClip LoadFormationUiClip(FormationUiSound sound, string resource)
        {
            if (formationUiClips.TryGetValue(sound, out var cached)) return cached;
            var loaded = Resources.Load<AudioClip>(FormationUiAudioRoot + resource);
            if (loaded != null) formationUiClips[sound] = loaded;
            return loaded;
        }

        AudioSource AcquireFormationUiVoice()
        {
            for (int i = 0; i < formationUiVoices.Length; i++)
            {
                int index = (formationUiNextVoice + i) % formationUiVoices.Length;
                if (formationUiVoices[index] == null)
                {
                    formationUiVoices[index] = CreateBossAudioSource(loop: false, volume: .45f);
                    formationUiNextVoice = (index + 1) % formationUiVoices.Length;
                    return formationUiVoices[index];
                }
                if (!formationUiVoices[index].isPlaying)
                {
                    formationUiNextVoice = (index + 1) % formationUiVoices.Length;
                    return formationUiVoices[index];
                }
            }
            int fallback = formationUiNextVoice;
            formationUiNextVoice = (formationUiNextVoice + 1) % formationUiVoices.Length;
            return formationUiVoices[fallback];
        }

        void SyncFormationUiAudioMute()
        {
            for (int i = 0; i < formationUiVoices.Length; i++)
                if (formationUiVoices[i] != null) formationUiVoices[i].mute = !soundEnabled;
        }
    }
}
