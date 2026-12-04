using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal const float PramanixOpeningDuration = 3.65f;
        const string PramanixOpeningResources = "UI/PramanixOpening/";

        static readonly string[] PramanixOpeningTextureNames =
            { "stage", "portrait", "panel", "slit-backing", "header", "title", "place" };
        static readonly int[] PramanixOpeningTextureIds =
        {
            Shader.PropertyToID("_Stage"), Shader.PropertyToID("_Portrait"), Shader.PropertyToID("_Panel"),
            Shader.PropertyToID("_SlitBacking"), Shader.PropertyToID("_Header"), Shader.PropertyToID("_Title"),
            Shader.PropertyToID("_Place")
        };
        static readonly int PramanixOpeningTimeId = Shader.PropertyToID("_OpeningTime");
        static readonly int PramanixOpeningIceLabelId = Shader.PropertyToID("_IceLabel");

        FormationBattleModel pramanixOpeningVoiceBattle;
        Material pramanixOpeningMaterial;
        AudioClip pramanixOpeningClip;
        bool pramanixOpeningWarmed, pramanixOpeningAudioPaused;

        internal bool FormationPramanixOpeningActive => FormationBattleOpeningActive && formationOpeningIsPramanix;
        internal AudioSource PramanixOpeningAudio { get; private set; }

        void WarmPramanixOpening()
        {
            if (pramanixOpeningWarmed) return;
            pramanixOpeningWarmed = true;
            var shader = Resources.Load<Shader>(PramanixOpeningResources + "PramanixOpening");
            pramanixOpeningClip = Resources.Load<AudioClip>(SnowBossAudioRoot + "opening");
            if (shader == null || !shader.isSupported || pramanixOpeningClip == null) return;

            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < PramanixOpeningTextureNames.Length; i++)
            {
                var texture = Resources.Load<Texture2D>(PramanixOpeningResources + PramanixOpeningTextureNames[i]);
                if (texture == null)
                {
                    Destroy(material);
                    return;
                }
                material.SetTexture(PramanixOpeningTextureIds[i], texture);
                if (i == 1)
                    material.SetVector("_PortraitSize", new Vector4(texture.width, texture.height, 0, 0));
            }
            pramanixOpeningMaterial = material;
        }

        bool CanPlayPramanixOpening()
        {
            if (!Model.Defenders.Any(guard => guard.IsSnowBoss && Model.IsBossDefender(guard))) return false;
            WarmPramanixOpening();
            return pramanixOpeningMaterial != null;
        }

        void SyncPramanixOpeningAudio()
        {
            PramanixOpeningAudio ??= CreateBossAudioSource(loop: false, volume: 1);
            PramanixOpeningAudio.mute = !soundEnabled;
            if (pramanixOpeningVoiceBattle != Model)
            {
                if (Model.Paused) return;
                pramanixOpeningVoiceBattle = Model;
                PramanixOpeningAudio.clip = pramanixOpeningClip;
                PramanixOpeningAudio.Play();
            }
            if (pramanixOpeningAudioPaused == Model.Paused) return;
            pramanixOpeningAudioPaused = Model.Paused;
            if (pramanixOpeningAudioPaused) PramanixOpeningAudio.Pause();
            else PramanixOpeningAudio.UnPause();
        }

        void StopPramanixOpeningAudio()
        {
            if (PramanixOpeningAudio != null) PramanixOpeningAudio.Stop();
            pramanixOpeningAudioPaused = false;
        }

        void DisposePramanixOpening()
        {
            StopPramanixOpeningAudio();
            if (pramanixOpeningMaterial != null) Destroy(pramanixOpeningMaterial);
        }

        void DrawPramanixOpening(float time)
        {
            var viewport = TacticalViewport.Current;
            var screenRect = new Rect(viewport.Offset.x, viewport.Offset.y, 1280 * viewport.Scale, 720 * viewport.Scale);
            var board = maps != null ? maps.ActiveBoard : FormationBattleMaps.Board.Canyon;
            bool ice = board == FormationBattleMaps.Board.Ice;
            pramanixOpeningMaterial.SetFloat(PramanixOpeningTimeId, time);
            pramanixOpeningMaterial.SetFloat(PramanixOpeningIceLabelId, ice ? 1 : 0);
            var matrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                Graphics.DrawTexture(screenRect, Texture2D.whiteTexture, pramanixOpeningMaterial);
            }
            finally { GUI.matrix = matrix; }

            if (ice || time < 1.86f || time >= 2.96f) return;
            // The confirmed preview is on Blue Ice Valley. Formal bosses can appear on any campaign map.
            float alpha = FormationOpeningFade(1.86f, 2.03f, time) * (1 - FormationOpeningFade(2.80f, 2.96f, time));
            Fill(new Rect(117, 421, 90, 1), new Color32(143, 178, 198, (byte)(123 * alpha)));
            FormationPrint.Text(new Rect(117, 430, 280, 32), FormationBattleMaps.DisplayName(board),
                22, new Color32(189, 213, 229, (byte)(255 * alpha)));
        }
    }
}
