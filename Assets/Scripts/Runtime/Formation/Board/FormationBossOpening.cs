using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal const float FormationBossOpeningDuration = 3.65f;
        internal const float PramanixOpeningDuration = FormationBossOpeningDuration;

        static readonly string[] BossOpeningLayers = { "stage", "portrait", "panel", "slit-backing", "title" };
        static readonly int[] BossOpeningLayerIds =
        {
            Shader.PropertyToID("_Stage"), Shader.PropertyToID("_Portrait"), Shader.PropertyToID("_Panel"),
            Shader.PropertyToID("_SlitBacking"), Shader.PropertyToID("_Title")
        };
        static readonly int BossOpeningTimeId = Shader.PropertyToID("_OpeningTime");
        static readonly int BossOpeningIceLabelId = Shader.PropertyToID("_IceLabel");

        sealed class BossOpeningShot
        {
            public readonly string ArtId, Folder, Audio;
            public readonly Vector4 CloseUpCenters, CloseUpScales, CloseUpScreen, PortraitPose;
            public readonly Color32 Matte, Accent;

            public BossOpeningShot(string artId, string folder, string audio,
                Vector4 closeUpCenters, Vector4 closeUpScales, Vector4 portraitPose, Color32 matte, Color32 accent,
                Vector4? closeUpScreen = null)
            {
                ArtId = artId;
                Folder = "UI/" + folder + "/";
                Audio = audio;
                CloseUpCenters = closeUpCenters;
                CloseUpScales = closeUpScales;
                CloseUpScreen = closeUpScreen ?? new Vector4(700, 350, 727, 352);
                PortraitPose = portraitPose;
                Matte = matte;
                Accent = accent;
            }
        }

        static readonly BossOpeningShot PramanixShot = new BossOpeningShot("D27", "PramanixOpening", SnowBossAudioRoot + "opening",
            new Vector4(330, 340, 740, 167), new Vector4(3.12f, .25f, 2.89f, .33f), new Vector4(104, 17, 1.18f, 0),
            new Color32(8, 18, 32, 255), new Color32(190, 224, 246, 255));
        static readonly BossOpeningShot SupernovaShot = new BossOpeningShot("D31", "SupernovaOpening", "SupernovaBoss/opening",
            new Vector4(605, 423, 922, 604), new Vector4(2.89f, .20f, 2.89f, .30f), new Vector4(-34, -406, 1.04f, 0),
            new Color32(25, 14, 29, 255), new Color32(239, 153, 174, 255));
        static readonly BossOpeningShot MakotoShot = new BossOpeningShot("D36", "MakotoOpening", "MakotoBoss/opening",
            new Vector4(478, 652, 533, 403), new Vector4(2.89f, .22f, 3.12f, .32f), new Vector4(436, -171, .96f, 0),
            new Color32(7, 18, 36, 255), new Color32(135, 199, 243, 255), new Vector4(680, 353, 924, 322));

        sealed class BossOpeningAssets
        {
            public readonly Material Material;
            public readonly AudioClip Clip;

            public BossOpeningAssets(Material material, AudioClip clip)
            {
                Material = material;
                Clip = clip;
            }
        }

        readonly Dictionary<BossOpeningShot, BossOpeningAssets> bossOpeningCache = new();
        BossOpeningShot bossOpeningShot;
        BossOpeningAssets bossOpeningAssets;
        FormationBattleModel bossOpeningVoiceBattle;
        FormationDefender bossOpeningGuard, bossOpeningVoiceGuard;
        bool bossOpeningAudioPaused;

        internal bool FormationBossOpeningActive => FormationBattleOpeningActive && bossOpeningShot != null;
        internal string FormationBossOpeningArtId => bossOpeningShot?.ArtId;
        internal AudioSource BossOpeningAudio { get; private set; }

        // Retain the original evidence entry point for the previously confirmed Pramanix opening.
        internal bool FormationPramanixOpeningActive => FormationBossOpeningActive && bossOpeningShot == PramanixShot;
        internal AudioSource PramanixOpeningAudio => BossOpeningAudio;

        (FormationDefender guard, BossOpeningShot shot) ResolveBossOpening()
        {
            foreach (var guard in Model.Defenders)
            {
                if (!Model.IsBossDefender(guard)) continue;
                if (guard.IsSnowBoss) return (guard, PramanixShot);
                if (guard.IsSupernovaBoss) return (guard, SupernovaShot);
                if (guard.IsMakotoBoss) return (guard, MakotoShot);
            }
            return (null, null);
        }

        BossOpeningAssets LoadBossOpening(BossOpeningShot shot)
        {
            if (bossOpeningCache.TryGetValue(shot, out var cached)) return cached;
            var assets = CreateBossOpeningAssets(shot);
            bossOpeningCache.Add(shot, assets);
            return assets;
        }

        static BossOpeningAssets CreateBossOpeningAssets(BossOpeningShot shot)
        {
            var shader = Resources.Load<Shader>("UI/BossOpening");
            var clip = Resources.Load<AudioClip>(shot.Audio);
            var header = Resources.Load<Texture2D>(PramanixShot.Folder + "header");
            var ice = shot == PramanixShot ? Resources.Load<Texture2D>(shot.Folder + "place") : null;
            if (shader == null || !shader.isSupported || clip == null || header == null ||
                (shot == PramanixShot && ice == null)) return null;

            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < BossOpeningLayers.Length; i++)
            {
                var texture = Resources.Load<Texture2D>(shot.Folder + BossOpeningLayers[i]);
                if (texture == null)
                {
                    Destroy(material);
                    return null;
                }
                material.SetTexture(BossOpeningLayerIds[i], texture);
                if (BossOpeningLayers[i] == "portrait")
                    material.SetVector("_PortraitSize", new Vector4(texture.width, texture.height, 0, 0));
                if (BossOpeningLayers[i] == "title")
                    material.SetVector("_TitleSize", new Vector4(texture.width, texture.height, 0, 0));
            }
            material.SetTexture("_Header", header);
            if (ice != null) material.SetTexture("_Place", ice);
            material.SetVector("_CloseUpCenters", shot.CloseUpCenters);
            material.SetVector("_CloseUpScales", shot.CloseUpScales);
            material.SetVector("_CloseUpScreen", shot.CloseUpScreen);
            material.SetVector("_PortraitPose", shot.PortraitPose);
            material.SetColor("_Matte", shot.Matte);
            material.SetColor("_Accent", shot.Accent);
            return new BossOpeningAssets(material, clip);
        }

        void WarmFormationBossOpening()
        {
            var (_, shot) = ResolveBossOpening();
            if (shot != null) LoadBossOpening(shot);
        }

        void SelectFormationBossOpening()
        {
            bossOpeningVoiceBattle = null;
            bossOpeningVoiceGuard = null;
            var (guard, shot) = ResolveBossOpening();
            bossOpeningAssets = shot == null ? null : LoadBossOpening(shot);
            bossOpeningShot = bossOpeningAssets != null ? shot : null;
            bossOpeningGuard = bossOpeningAssets != null ? guard : null;
        }

        bool BossOpeningPlayedVoice(FormationDefender guard) =>
            bossOpeningVoiceBattle == Model && bossOpeningVoiceGuard == guard;

        void SyncBossOpeningAudio()
        {
            BossOpeningAudio ??= CreateBossAudioSource(loop: false, volume: 1);
            BossOpeningAudio.mute = !soundEnabled;
            if (bossOpeningVoiceBattle != Model)
            {
                if (Model.Paused) return;
                bossOpeningVoiceBattle = Model;
                bossOpeningVoiceGuard = bossOpeningGuard;
                BossOpeningAudio.clip = bossOpeningAssets.Clip;
                BossOpeningAudio.Play();
            }
            if (bossOpeningAudioPaused == Model.Paused) return;
            bossOpeningAudioPaused = Model.Paused;
            if (bossOpeningAudioPaused) BossOpeningAudio.Pause();
            else BossOpeningAudio.UnPause();
        }

        void EndBossOpeningPresentation()
        {
            if (BossOpeningAudio != null) BossOpeningAudio.Stop();
            bossOpeningShot = null;
            bossOpeningGuard = null;
            bossOpeningAssets = null;
            bossOpeningAudioPaused = false;
        }

        void DisposeBossOpening()
        {
            EndBossOpeningPresentation();
            foreach (var assets in bossOpeningCache.Values)
                if (assets != null) Destroy(assets.Material);
        }

        void DrawBossOpening(float time)
        {
            var viewport = TacticalViewport.Current;
            var screenRect = new Rect(viewport.Offset.x, viewport.Offset.y, 1280 * viewport.Scale, 720 * viewport.Scale);
            var board = maps != null ? maps.ActiveBoard : FormationBattleMaps.Board.Canyon;
            bool bakedIceLabel = bossOpeningShot == PramanixShot && board == FormationBattleMaps.Board.Ice;
            var material = bossOpeningAssets.Material;
            material.SetFloat(BossOpeningTimeId, time);
            material.SetFloat(BossOpeningIceLabelId, bakedIceLabel ? 1 : 0);
            var matrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                Graphics.DrawTexture(screenRect, Texture2D.whiteTexture, material);
            }
            finally { GUI.matrix = matrix; }

            if (bakedIceLabel || time < 1.86f || time >= 2.96f) return;
            float alpha = FormationOpeningFade(1.86f, 2.03f, time) * (1 - FormationOpeningFade(2.80f, 2.96f, time));
            var accent = bossOpeningShot.Accent;
            if (bossOpeningShot == PramanixShot) accent = new Color32(189, 213, 229, 255);
            var rule = bossOpeningShot == PramanixShot ? new Color32(143, 178, 198, 255) : accent;
            rule.a = (byte)(123 * alpha);
            accent.a = (byte)(255 * alpha);
            Fill(new Rect(117, 421, 90, 1), rule);
            FormationPrint.Text(new Rect(117, 430, 280, 32), FormationBattleMaps.DisplayName(board), 22, accent);
        }
    }
}
