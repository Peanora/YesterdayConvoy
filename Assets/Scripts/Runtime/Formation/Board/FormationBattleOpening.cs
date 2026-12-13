using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float FormationOpeningPanStart = .18f;
        const float FormationOpeningPanDuration = 1.38f;
        const float FormationOpeningPanEnd = FormationOpeningPanStart + FormationOpeningPanDuration;
        internal const float FormationBattleOpeningDuration = 2.40f;
        const string OpeningPaperAsset = "battle-order-paper";
        const string OpeningTitleAsset = "battle-order-title";
        const string OpeningSealAsset = "battle-order-seal";
        static readonly Color FormationOpeningMatte = new Color32(27, 38, 49, 255);
        static readonly Color FormationOpeningRule = new Color32(140, 139, 121, 170);
        static readonly Color FormationOpeningRoute = new Color32(186, 92, 62, 255);
        static readonly Color FormationOpeningMarker = new Color32(220, 138, 90, 255);

        FormationBattleModel formationOpeningBattle;
        FormationPvpBattleModel formationOpeningPvpBattle;
        float formationOpeningElapsed, formationOpeningReturnSeconds;
        Vector3 formationOpeningOrigin;

        internal bool FormationBattleOpeningActive =>
            (formationOpeningBattle != null && formationOpeningBattle == Model && Model.Phase == FormationPhase.Fighting) ||
            (PvpModeActive && formationOpeningPvpBattle != null && formationOpeningPvpBattle == pvpSession?.ActiveBattle &&
             pvpSession.Phase == PvpMatchPhase.Fighting);

        internal float FormationOpeningTime => formationOpeningElapsed - formationOpeningReturnSeconds;
        bool FormationOpeningReachedDefenders =>
            FormationOpeningTime >= (bossOpeningShot != null ? 3.35f : FormationOpeningPanEnd);
        bool FormationOpeningHudVisible => FormationOpeningTime >= (bossOpeningShot != null ? 3.35f : 2.16f);
        float FormationOpeningPanProgress =>
            FormationOpeningEase(Mathf.Clamp01((FormationOpeningTime - FormationOpeningPanStart) / FormationOpeningPanDuration));

        static float FormationOpeningEase(float progress) => .5f - .5f * Mathf.Cos(Mathf.PI * progress);
        static float FormationOpeningFade(float start, float end, float time) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));

        void WarmFormationOpening()
        {
            FormationPrint.Asset(OpeningPaperAsset);
            FormationPrint.Asset(OpeningTitleAsset);
            FormationPrint.Asset(OpeningSealAsset);
            const FormationUiSound cue = FormationUiSound.BattleStart;
            LoadFormationUiClip(cue, FormationUiSoundSpec(cue).Resource);
        }

        void BeginFormationBattleOpening()
        {
            SelectFormationBossOpening();
            formationOpeningPvpBattle = null;
            formationOpeningBattle = Model;
            formationOpeningElapsed = 0;
            formationOpeningOrigin = battleCamera.transform.position;
            // Start at the player's actual view. Scouting no longer travels back across the board.
            formationOpeningReturnSeconds = 0;
            formationPanElapsed = FormationPanDuration;
            ViewingDefenders = true;
            if (bossOpeningShot != null) SyncBossOpeningAudio();
        }

        void BeginPvpBattleOpening()
        {
            EndBossOpeningPresentation();
            bossOpeningShot = null;
            FormationPrint.Asset(OpeningPaperAsset);
            FormationPrint.Asset(OpeningTitleAsset);
            FormationPrint.Asset(OpeningSealAsset);
            formationOpeningBattle = null;
            formationOpeningPvpBattle = pvpSession?.ActiveBattle;
            formationOpeningElapsed = 0;
            formationOpeningOrigin = battleCamera != null ? battleCamera.transform.position : formationLeftPreparationPose;
            formationOpeningReturnSeconds =
                (formationOpeningOrigin - formationLeftPreparationPose).sqrMagnitude > .001f
                ? FormationPanDuration : 0;
            formationPanElapsed = FormationPanDuration;
            ViewingDefenders = true;
        }

        void TickFormationBattleOpening(float unscaledDeltaTime)
        {
            if (!FormationBattleOpeningActive) return;
            if (bossOpeningShot != null) SyncBossOpeningAudio();
            bool paused = PvpModeActive ? (pvpSession?.ActiveBattle?.Paused == true) : Model.Paused;
            if (paused) return;
            // Keep the order stamp and the boss/PvP timelines. Ordinary orders take 1.20 real seconds.
            float presentationRate = !PvpModeActive && bossOpeningShot == null ? 2f : 1f;
            formationOpeningElapsed += unscaledDeltaTime * presentationRate;
            float duration = bossOpeningShot != null ? FormationBossOpeningDuration : FormationBattleOpeningDuration;
            if (FormationOpeningTime >= duration) CancelFormationBattleOpening();
        }

        void CancelFormationBattleOpening()
        {
            formationOpeningBattle = null;
            formationOpeningPvpBattle = null;
            EndBossOpeningPresentation();
        }

        Vector3 FormationBattleOpeningCameraPose()
        {
            Vector3 targetBattlePose = PvpModeActive ? formationPvpBattlePose : CampaignCombatPose;
            if (!PvpModeActive || bossOpeningShot != null)
                return Vector3.Lerp(formationOpeningOrigin, targetBattlePose, FormationOpeningPanProgress);
            if (FormationOpeningTime < 0)
            {
                float returning = FormationOpeningEase(formationOpeningElapsed / formationOpeningReturnSeconds);
                return Vector3.Lerp(formationOpeningOrigin, formationLeftPreparationPose, returning);
            }
            return Vector3.Lerp(formationLeftPreparationPose, targetBattlePose, FormationOpeningPanProgress);
        }

        void DrawFormationBattleOpening()
        {
            if (Event.current.type != EventType.Repaint) return;
            float time = FormationOpeningTime;
            if (bossOpeningShot != null)
            {
                DrawBossOpening(time);
                return;
            }
            DrawFormationOpeningMatte(time);
            DrawFormationOpeningOrder(time);
        }

        void DrawFormationOpeningMatte(float time)
        {
            float matte = FormationOpeningFade(0, .16f, formationOpeningElapsed) *
                (1 - FormationOpeningFade(1.43f, 2.30f, time));
            if (matte <= 0) return;

            float pan = FormationOpeningPanProgress;
            float top = Mathf.Lerp(109, 184, pan) * matte;
            float bottom = Mathf.Lerp(107, 95, pan) * matte;
            Fill(new Rect(0, 0, 1280, top), FormationOpeningMatte);
            Fill(new Rect(0, 720 - bottom, 1280, bottom), FormationOpeningMatte);
            if (bottom >= 19) Fill(new Rect(35, 728 - bottom, 1210, 1), FormationOpeningRule);
            if (top < 32) return;

            float y = top - 12;
            float marker = Mathf.Lerp(164, 1076, pan);
            Fill(new Rect(35, y, 1210, 1), FormationOpeningRule);
            Fill(new Rect(35, y, marker - 35, 2), FormationOpeningRoute);
            for (int i = 0; i <= 50; i++)
            {
                float height = i % 4 == 0 ? 7 : 4;
                Fill(new Rect(35 + i * 24, y + 2 - height, 1, height), FormationOpeningRule);
            }

            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45, new Vector2(marker, y));
            Fill(new Rect(marker - 3, y - 3, 6, 6), FormationOpeningMarker);
            GUI.matrix = matrix;
        }

        void DrawFormationOpeningOrder(float time)
        {
            float enter = FormationOpeningFade(1.28f, 1.60f, time);
            float leave = FormationOpeningFade(2.06f, 2.37f, time);
            float alpha = FormationOpeningFade(1.28f, 1.40f, time) * (1 - leave);
            if (alpha <= 0) return;

            float scale = 1 + .025f * (1 - enter) - .028f * leave;
            float width = 646 * scale;
            float height = 151 * scale;
            var card = new Rect((1280 - width) * .5f - 54 * (1 - enter) + 73 * leave,
                65 - 10 * (1 - enter) - 28 * leave, width, height);
            var tint = GUI.color;
            float revealedWidth = Mathf.Min(width + 6, enter * (width + 48));
            GUI.BeginGroup(new Rect(card.x, card.y, revealedWidth, height + 10));
            try
            {
                GUI.color = new Color(.07f, .08f, .09f, alpha * .38f);
                FormationPrint.Image(new Rect(2, 6, width, height), OpeningPaperAsset);
                GUI.color = new Color(1, 1, 1, alpha);
                FormationPrint.Image(new Rect(0, 0, width, height), OpeningPaperAsset);

                float titleAlpha = alpha * FormationOpeningFade(1.43f, 1.61f, time);
                if (titleAlpha > 0)
                {
                    DrawFormationOpeningStage(scale, titleAlpha);
                    GUI.color = new Color(1, 1, 1, titleAlpha);
                    FormationPrint.Image(new Rect(39 * scale, 62 * scale, 232 * scale, 54 * scale), OpeningTitleAsset);
                }
                DrawFormationOpeningSeal(scale, alpha, time);
            }
            finally
            {
                GUI.EndGroup();
                GUI.color = tint;
            }
        }

        void DrawFormationOpeningStage(float scale, float alpha)
        {
            bool pvp = PvpModeActive && pvpSession != null;
            bool trial = !pvp && Campaign?.IsStandaloneBossTrial == true;
            string node = pvp ? pvpSession.CurrentSchedule.Label
                : trial ? "首领试玩" : Campaign?.CurrentNode.Id ?? Model.Round.ToString();
            string board = pvp
                ? FormationBattleMaps.DisplayName(pvpSession.ActiveBoard) +
                  (pvpSession.ActiveBattle?.IsCreepRound == true ? " · 补给" : " · 对决")
                : FormationBattleMaps.DisplayName(maps != null ? maps.ActiveBoard : FormationBattleMaps.Board.Canyon);
            float nodeWidth = (trial ? 68 : 42) * scale;
            var nodeRect = new Rect(43 * scale, 26 * scale, nodeWidth, 23 * scale);
            var red = FormationPrint.Red;
            red.a = alpha;
            Fill(nodeRect, red);
            GUI.color = new Color(1, 1, 1, alpha);
            FormationPrint.Text(nodeRect, node, 15, FormationPrint.PanelPaper, true, TextAnchor.MiddleCenter);
            FormationPrint.Text(new Rect(nodeRect.xMax + 12 * scale, 22 * scale, 260 * scale, 29 * scale),
                board, 20, FormationOpeningMatte, true);
        }

        static void DrawFormationOpeningSeal(float scale, float alpha, float time)
        {
            float ink = alpha * FormationOpeningFade(1.64f, 1.69f, time);
            if (ink <= 0) return;

            float settle = FormationOpeningFade(1.64f, 1.79f, time);
            float size = Mathf.Lerp(104, 66, settle) * scale;
            var center = new Vector2(303 * scale, Mathf.Lerp(83, 98, settle) * scale);
            var matrix = GUI.matrix;
            GUI.color = new Color(1, 1, 1, ink * .92f);
            GUIUtility.RotateAroundPivot(Mathf.Lerp(-6, -11, settle), center);
            FormationPrint.Image(new Rect(center.x - size * .5f, center.y - size * .5f, size, size), OpeningSealAsset);
            GUI.matrix = matrix;
        }
    }
}
