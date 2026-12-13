using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float FormationPanDuration = .48f;
        const float FormationCameraFov = 40f;
        static readonly float FormationFocalLength = 360 / Mathf.Tan(FormationCameraFov * .5f * Mathf.Deg2Rad);
        static readonly Quaternion FormationCameraRotation = Quaternion.Euler(60, 0, 0);
        static readonly Vector3 FormationCameraForward = FormationCameraRotation * Vector3.forward;
        static readonly Vector3 FormationCameraUp = FormationCameraRotation * Vector3.up;
        static readonly Vector3 FormationCameraRight = FormationCameraRotation * Vector3.right;
        static readonly Quaternion FormationCameraInverse = Quaternion.Inverse(FormationCameraRotation);
        public static Rect PreparationCameraSafeRect => new Rect(188, 64, 816, 472);
        public static Rect LeftPreparationCameraSafeRect => BoardInputRect;
        public static Rect BattleCameraSafeRect => new Rect(12, 64, 1256, 644);
        public static Rect FormationCameraSafeRect => PreparationCameraSafeRect;
        public Rect CurrentFormationCameraSafeRect => UseFormationBattleCamera ? BattleCameraSafeRect :
            ViewingDefenders ? PreparationCameraSafeRect : LeftPreparationCameraSafeRect;
        public bool ViewingDefenders { get; private set; }
        public bool CameraTransitioning => formationPanElapsed < FormationPanDuration;
        public bool CanEditFormationView => Ready && !PvpCombatViewActive && Model != null && Model.Phase == FormationPhase.Preparation &&
            !FormationBoardUnfoldActive && !ViewingDefenders && !CameraTransitioning;
        bool formationCameraInitialized, formationCameraWasPreparing;
        bool formationCameraHasSetPiece;
        int formationCameraRound;
        float formationPanElapsed = FormationPanDuration;
        Vector3 formationPanOrigin;
        Vector3 formationLeftPreparationPose, formationRightPreparationPose, formationRightBattlePose, formationPvpBattlePose;
        readonly List<Vector3> formationCameraPoints = new List<Vector3>();
        bool UseFormationBattleCamera => PvpCombatViewActive || (Model != null &&
            (Model.Phase == FormationPhase.Fighting || Model.Phase == FormationPhase.Exiting || CampaignSettlementKeepsBattleView));

        public bool FormationPointVisibleInView(Vector2 point)
        {
            if (battleCamera == null) return false;
            var projected = battleCamera.WorldToViewportPoint(WorldPoint(DisplayBoardCell(point)));
            // Keep bodies and effects whose feet are just outside the viewport.
            return projected.z > 0 && projected.x >= -.2f && projected.x <= 1.2f;
        }
        public bool FormationActorVisibleInView(FormationActor actor) => actor != null && FormationPointVisibleInView(actor.Position);

        internal void InitializeFormationCamera()
        {
            if (battleCamera == null || Model == null) return;
            formationCameraInitialized = true;
            formationCameraWasPreparing = Model.Phase == FormationPhase.Preparation;
            formationCameraRound = Model.Round;
            ViewingDefenders = !formationCameraWasPreparing;
            // These poses depend only on map dimensions and fixed visible-body envelopes.
            // Buying, moving or opening the shop never reframes a preparation view.
            RebuildFormationCameraPoses();
            formationPanElapsed = FormationPanDuration;
            ApplyFormationCamera(FormationCameraTarget);
        }
        public void ToggleFormationView()
        {
            if (Model == null || FormationBoardUnfoldActive || Model.Phase != FormationPhase.Preparation || openingGroundBall != null) return;
            SetMarketVisible(false);
            CloseFormationTraitDetails();
            CloseFormationRouteDetails();
            campaignSeaPainting = false;
            SetFormationView(!ViewingDefenders);
        }
        public void SetFormationView(bool defenders, bool immediate = false)
        {
            if (battleCamera == null || Model == null) return;
            if (!formationCameraInitialized) InitializeFormationCamera();
            bool preparing = Model.Phase == FormationPhase.Preparation;
            bool nextView = preparing ? defenders : !HasGroundRewards || UseFormationBattleCamera;
            bool changed = ViewingDefenders != nextView;
            if (changed)
            {
                CloseFormationInspection();
                CancelFormationEquipmentInteraction();
                CloseFormationEquipmentDetails();
                CancelFormationDrag();
            }
            ViewingDefenders = nextView;
            if (immediate || !preparing)
            {
                formationPanElapsed = FormationPanDuration;
                ApplyFormationCamera(FormationCameraTarget);
            }
            else if (changed)
            {
                formationPanOrigin = battleCamera.transform.position;
                formationPanElapsed = 0;
            }
        }
        internal void TickFormationCamera(float unscaledDt)
        {
            if (battleCamera == null || Model == null) return;
            if (!formationCameraInitialized) InitializeFormationCamera();
            bool setPiece=HasFormationSetPiece();
            if(setPiece!=formationCameraHasSetPiece)RebuildFormationCameraPoses();
            bool preparing = Model.Phase == FormationPhase.Preparation;
            if (FormationBattleOpeningActive)
            {
                formationCameraWasPreparing = preparing;
                formationCameraRound = Model.Round;
                ApplyFormationCamera(FormationBattleOpeningCameraPose());
                return;
            }
            if (preparing != formationCameraWasPreparing || preparing && Model.Round != formationCameraRound)
                SetFormationView(!preparing, true);
            if (!preparing && !UseFormationBattleCamera && HasGroundRewards && ViewingDefenders)
                SetFormationView(false);
            formationCameraWasPreparing = preparing;
            formationCameraRound = Model.Round;
            if (CameraTransitioning)
            {
                formationPanElapsed = Mathf.Min(formationPanElapsed + unscaledDt, FormationPanDuration);
                float progress = Mathf.SmoothStep(0, 1, formationPanElapsed / FormationPanDuration);
                ApplyFormationCamera(Vector3.Lerp(formationPanOrigin, FormationCameraTarget, progress));
            }
            else ApplyFormationCamera(FormationCameraTarget);
        }
        // Move parallel to the image plane only as far as needed to keep row zero above
        // the commander buttons. This preserves perspective, tile scale and the scouting pose.
        Vector3 ClearCommanderDock(Vector3 pose, float fov)
        {
            if (PvpModeActive || Model?.HasCommander != true) return pose;
            var lowerFoot = WorldPoint(new Vector2(FormationBattleModel.Width - 5, 0));
            Vector3 local = FormationCameraInverse * (lowerFoot - pose);
            float focal = 360 / Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
            float shift = local.y + (CommanderDockRect.yMin - 12 - 360) * local.z / focal;
            return pose + FormationCameraUp * Mathf.Min(0, shift);
        }

        Vector3 CampaignCombatPose => ClearCommanderDock(formationRightBattlePose, FormationCameraFov);
        Vector3 FormationCameraTarget => PvpCombatViewActive ? formationPvpBattlePose : UseFormationBattleCamera ? CampaignCombatPose :
            ViewingDefenders ? formationRightPreparationPose : formationLeftPreparationPose;
        void RebuildFormationCameraPoses()
        {
            formationCameraHasSetPiece=HasFormationSetPiece();
            formationRightPreparationPose=FixedGuardPose(false);
            formationRightBattlePose=FixedGuardPose(true);
            formationPvpBattlePose=FixedFullArenaPose();
            formationLeftPreparationPose=LeftPreparationPose(formationRightBattlePose);
        }

        Vector3 FixedFullArenaPose()
        {
            formationCameraPoints.Clear();
            float first = -.5f;
            float last = FormationBattleModel.Width - .5f;
            const float horizontalMargin = 1.6f;
            const float topMargin = 3.2f;
            foreach (float col in new[] { first, last })
                foreach (float row in new[] { -.5f, FormationBattleModel.Height - .5f })
                {
                    var foot = WorldPoint(new Vector2(col, row));
                    foreach (float side in new[] { -horizontalMargin, horizontalMargin })
                    {
                        var edge = foot + FormationCameraRight * side;
                        formationCameraPoints.Add(edge - FormationCameraUp * .2f);
                        formationCameraPoints.Add(edge);
                        formationCameraPoints.Add(edge + FormationCameraUp * topMargin);
                    }
                }
            return FitFormationCamera(WorldPoint(new Vector2((first + last) * .5f, (FormationBattleModel.Height - 1) * .5f)),
                BattleCameraSafeRect);
        }
        bool HasFormationSetPiece()=>Model.Units.Any(u=>u.Enabled&&u.ArtId=="B08"&&u.NativePhase>0);

        static Vector3 LeftPreparationPose(Vector3 combatPose)
        {
            // Center the ten deployable columns in the usable window. Keep the entire
            // red gate inside it too, using the near row where perspective is widest.
            float center = (FormationBattleModel.DeploymentColumns - 1) * .5f;
            var frontEdge = WorldPoint(new Vector2(center, -.5f));
            var relativeEdge = frontEdge - combatPose;
            float depth = Vector3.Dot(relativeEdge, FormationCameraForward);
            float frontEdgeY = LeftPreparationCameraSafeRect.yMax - 12;
            float gateExtent = FormationBattleModel.DeploymentColumns + .5f - center;
            float unitsPerPixel = depth / FormationFocalLength;
            float centerOffset = (640 - LeftPreparationCameraSafeRect.center.x) * unitsPerPixel;
            float gateOffset = gateExtent - (LeftPreparationCameraSafeRect.xMax - .5f - 640) * unitsPerPixel;
            float horizontalShift = Vector3.Dot(relativeEdge, FormationCameraRight) + Mathf.Max(centerOffset, gateOffset);
            float verticalShift = Vector3.Dot(relativeEdge, FormationCameraUp) + (frontEdgeY - 360) * depth / FormationFocalLength;
            // Moving across the image plane preserves the combat perspective and grid scale.
            return combatPose + FormationCameraRight * horizontalShift + FormationCameraUp * verticalShift;
        }

        Vector3 FixedGuardPose(bool combat)
        {
            formationCameraPoints.Clear();
            float first = FormationBattleModel.BattleAreaStart;
            float last = FormationBattleModel.Width - .5f;
            float horizontalMargin = formationCameraHasSetPiece ? 5.1f : combat ? 2.1f : 1.5f;
            float topMargin = formationCameraHasSetPiece ? 6.2f : 3.4f;
            foreach (float col in new[] { first, last })
                foreach (float row in new[] { -.5f, FormationBattleModel.Height - .5f })
                {
                    var foot = WorldPoint(new Vector2(col, row));
                    // Fit playable tiles and the usual visible bodies, ignoring the
                    // transparent padding of their atlas cells.
                    foreach (float side in new[] { -horizontalMargin, horizontalMargin })
                    {
                        var edge = foot + FormationCameraRight * side;
                        formationCameraPoints.Add(edge - FormationCameraUp * .2f);
                        formationCameraPoints.Add(edge);
                        formationCameraPoints.Add(edge + FormationCameraUp * topMargin);
                    }
                }
            return FitFormationCamera(WorldPoint(new Vector2((first + last) * .5f, (FormationBattleModel.Height - 1) * .5f)),
                combat ? BattleCameraSafeRect : PreparationCameraSafeRect);
        }
        Vector3 FitFormationCamera(Vector3 focus, Rect safeRect)
        {
            float low = 8, high = 16;
            while (!TryFormationCameraFit(focus, high, safeRect, out _) && high < 128) high *= 2;
            for (int pass = 0; pass < 24; pass++)
            {
                float distance = (low + high) * .5f;
                if (TryFormationCameraFit(focus, distance, safeRect, out _)) high = distance;
                else low = distance;
            }
            float fittedDistance = high + .06f;
            TryFormationCameraFit(focus, fittedDistance, safeRect, out var offset);
            return focus - FormationCameraForward * fittedDistance + FormationCameraRight * offset.x + FormationCameraUp * offset.y;
        }

        bool TryFormationCameraFit(Vector3 focus, float distance, Rect rect, out Vector2 offset)
        {
            float minX = float.NegativeInfinity, maxX = float.PositiveInfinity;
            float minY = float.NegativeInfinity, maxY = float.PositiveInfinity;
            foreach (var point in formationCameraPoints)
            {
                Vector3 local = FormationCameraInverse * (point - focus);
                float depth = local.z + distance;
                if (depth <= .1f) { offset = default; return false; }
                minX = Mathf.Max(minX, local.x - (rect.xMax - 640) * depth / FormationFocalLength);
                maxX = Mathf.Min(maxX, local.x - (rect.xMin - 640) * depth / FormationFocalLength);
                minY = Mathf.Max(minY, local.y + (rect.yMin - 360) * depth / FormationFocalLength);
                maxY = Mathf.Min(maxY, local.y + (rect.yMax - 360) * depth / FormationFocalLength);
            }
            offset = new Vector2((minX + maxX) * .5f, (minY + maxY) * .5f);
            return minX <= maxX && minY <= maxY;
        }

        // A single cast owns the camera and grading until it has released. A volley of child
        // projectiles or another high-cost unit cannot pull the framing across the board.
        FormationBattleModel focusModel;
        FormationPresentationAction focusCast;
        FormationActor focusCaster;
        Vector2 focusCell;
        int focusTier;
        double focusSampleAt = -1, nextFocusAt;
        float focusPeak, focusDuration;
        float heldFocusZoom;
        Vector3 heldFocusLean;

        bool TryCampaignFocus(out float strength)
        {
            strength = 0;
            if (Model == null || PvpCombatViewActive || !ActiveFeedbackInBattle || FormationBattleOpeningActive)
                return false;
            double now = Model.Clock;
            if (Model != focusModel || now < focusSampleAt)
            {
                focusModel = Model;
                focusCast = null;
                focusCaster = null;
                nextFocusAt = 0;
                focusSampleAt = -1;
                heldFocusZoom = 0;
                heldFocusLean = Vector3.zero;
            }
            if (focusSampleAt != now)
            {
                focusSampleAt = now;
                if (now >= nextFocusAt && Model.Phase == FormationPhase.Fighting && !CommanderAimingActive)
                {
                    int best = 0;
                    var actions = ActiveFeedbackActions;
                    for (int i = actions.Count - 1; i >= 0; --i)
                    {
                        var a = actions[i];
                        if (a.Cancelled || !a.Skill || a.ProjectileOnly || a.ParentSequence != 0 ||
                            a.At < nextFocusAt || now - a.At > .17 || a.At > now) continue;
                        var actor = FormationFeedbackActor(a.ActorId);
                        if (actor == null || !actor.Alive || !FormationActorVisibleInView(actor)) continue;
                        bool carry = actor is FormationFighter u && u.Instance > 0 &&
                            (u.Instance == Model.Campaign?.MainCarryInstance ||
                             Model.Review.Current == BattleSignal.CarryCast && Model.Review.SignalSource == actor);
                        int tier = FormationActorVisualTier(actor);
                        if (carry) tier = Mathf.Max(tier, 3);
                        if (tier < 2 || actor is FormationDefender { HasBossHealthPhases: false }) continue;
                        int weight = tier * 2 + (carry ? 1 : 0);
                        if (weight <= best) continue;
                        best = weight;
                        focusCast = a;
                        focusCaster = actor;
                        focusTier = tier;
                        var target = FormationFeedbackActor(a.TargetId >= 0 ? a.TargetId : actor.TargetId);
                        Vector2 end = target?.Position ?? a.To;
                        focusCell = Vector2.Lerp(a.From, end, .58f);
                        focusPeak = Mathf.Clamp((float)(a.ContactAt - a.At), .18f, .50f);
                        focusDuration = focusPeak + (tier >= 4 ? .76f : tier >= 3 ? .63f : .51f);
                    }
                    if (best > 0) nextFocusAt = now + (focusTier > 2 ? 2.65 : 2.05);
                }
            }
            if (focusCast == null || focusCast.Cancelled) return false;
            float age = (float)(now - focusCast.At);
            if (age < 0 || age >= focusDuration) return false;
            strength = age < focusPeak ? Mathf.SmoothStep(0, 1, age / focusPeak) :
                1 - Mathf.SmoothStep(0, 1, (age - focusPeak) / (focusDuration - focusPeak));
            return true;
        }

        void CampaignFocusCamera(out float zoom, out Vector3 lean)
        {
            bool active = TryCampaignFocus(out float envelope);
            // Hold the view under the cursor for the entire commander targeting gesture.
            if (!CommanderAimingActive)
            {
                float weight = active ? envelope * (focusTier >= 4 ? 1f : focusTier >= 3 ? .82f : .52f) : 0;
                heldFocusZoom = -4.35f * weight;
                var centre = new Vector2((FormationBattleModel.BattleAreaStart + FormationBattleModel.Width - 1) * .5f,
                    (FormationBattleModel.Height - 1) * .5f);
                var offset = WorldPoint(focusCell) - WorldPoint(centre);
                offset.y = 0;
                heldFocusLean = Vector3.ClampMagnitude(offset, 4.5f) * (.22f * weight);
            }
            zoom = heldFocusZoom;
            lean = heldFocusLean;
        }

        void ComputeUltimateCameraPunch(out float fovDelta, out Vector3 focusLean)
        {
            fovDelta = 0f;
            focusLean = Vector3.zero;
            if (!skillCameraEnabled || !Ready || !ActiveFeedbackInBattle || !UseFormationBattleCamera || CameraTransitioning ||
                FormationStartOverlayVisible || FormationBoardUnfoldActive || FormationBattleOpeningActive)
                return;
            if (!PvpCombatViewActive)
            {
                CampaignFocusCamera(out fovDelta, out focusLean);
                return;
            }
            double now = ActiveFeedbackClock;
            var actions = ActiveFeedbackActions;
            float bestWeight = 0f;
            Vector3 bestFocusWorld = Vector3.zero;

            for (int i = actions.Count - 1; i >= 0; i--)
            {
                var action = actions[i];
                if (action.Cancelled || !action.Skill) continue;
                double age = now - action.At;
                if (age < 0) continue;
                if (age > 1.25) break;

                var actor = FormationFeedbackActor(action.ActorId);
                if (actor is not FormationFighter || !FormationActorVisibleInView(actor)) continue;
                int tier = FormationActorVisualTier(actor);
                if (tier < 2) continue;

                float duration = tier >= 4 ? 1.15f : tier >= 3 ? 0.90f : 0.62f;
                if (age >= duration) continue;
                float t = (float)(age / duration);
                // Smooth ease-out attack (0..0.18) then gentle glide back (0.18..1.0), zero jitter!
                float env = t < 0.18f
                    ? Mathf.SmoothStep(0f, 1f, t / 0.18f)
                    : Mathf.Pow(1f - (t - 0.18f) / 0.82f, 1.6f);
                float strength = (tier >= 4 ? 1.0f : tier >= 3 ? 0.72f : 0.42f) * env;
                if (strength > bestWeight)
                {
                    bestWeight = strength;
                    Vector2 midpoint = Vector2.Lerp(action.From, action.To, 0.55f);
                    bestFocusWorld = ActorWorldPoint(midpoint);
                }
            }

            if (bestWeight <= 0.001f) return;
            fovDelta = -4.8f * bestWeight;
            Vector3 boardCenter = WorldPoint(new Vector2(
                (FormationBattleModel.BattleAreaStart + FormationBattleModel.Width - 1) * 0.5f,
                (FormationBattleModel.Height - 1) * 0.5f));
            Vector3 offset = bestFocusWorld - boardCenter;
            offset.y = 0f;
            if (offset.magnitude > 4.5f) offset = offset.normalized * 4.5f;
            focusLean = offset * (0.20f * bestWeight);
        }

        void ApplyFormationCamera(Vector3 position)
        {
            ComputeUltimateCameraPunch(out float fovDelta, out Vector3 focusLean);
            battleCamera.orthographic = false;
            battleCamera.usePhysicalProperties = false;
            battleCamera.fieldOfView = FormationCameraFov + fovDelta;
            battleCamera.lensShift = Vector2.zero;
            Vector3 pose = position + focusLean;
            if (UseFormationBattleCamera && !FormationBattleOpeningActive && !CameraTransitioning)
                pose = ClearCommanderDock(pose, battleCamera.fieldOfView);
            battleCamera.transform.SetPositionAndRotation(pose, FormationCameraRotation);
        }
    }
}
