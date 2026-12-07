using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float ReunionHopeGainOnlySeconds = 0.78f;
        const float ReunionFillSeconds = 0.34f;
        const float ReunionBannerStart = 0.34f;
        const float ReunionRewardLaunchAt = 0.66f;
        const float ReunionStepAdvanceAt = 1.62f;
        const float ReunionBannerEnd = 1.72f;
        const float ReunionFlightDuration = 0.62f;
        const float ReunionArrivalDuration = 0.48f;
        const float ReunionTierUpDuration = 1.38f;
        const float ReunionFloaterDuration = 1.05f;

        static readonly Color ReunionCrimsonHot = new Color32(255, 114, 96, 255);
        static readonly Color ReunionCrimsonCore = new Color32(226, 74, 62, 255);
        static readonly Color ReunionCrimsonDeep = new Color32(142, 34, 28, 255);
        static readonly Color ReunionGoldHot = new Color32(255, 244, 198, 255);
        static readonly Color ReunionGoldCore = new Color32(246, 202, 106, 255);

        enum ReunionRewardTokenKind { Coin, Experience, Refresh, Talulah, Orb, Item, Choice }

        sealed class ReunionFeedbackStep
        {
            public int FromHope;
            public int ToHope;
            public int TotalGain;
            public int StageFrom;
            public int StageTo;
            public FormationCampaignRun.ReunionHopeMilestoneGrant Milestone;
            public bool StagePromoted => StageTo > StageFrom;
            public bool IsUpgrade => Milestone != null || StagePromoted;
            public float Age;
            public bool UpgradeCuePlayed;
            public bool RewardsLaunched;
        }

        sealed class ReunionRewardFlight
        {
            public ReunionRewardTokenKind Kind;
            public Vector2 Origin;
            public Vector2 Target;
            public Rect HighlightRect;
            public float Age;
            public float Delay;
            public float Fan;
            public string Label;
            public string Key;
            public int Cost;
            public int DropId;
            public int ItemInstance;
            public Color Accent;
            public bool ArrivalCuePlayed;
            public bool HasTargetRect;
        }

        sealed class ReunionSpark
        {
            public Vector2 Origin;
            public Vector2 Velocity;
            public float BornAt;
            public float Life;
            public float Size;
            public Color Color;
            public bool Streak;
        }

        sealed class ReunionHopeFloater
        {
            public Vector2 Origin;
            public string Text;
            public Color Color;
            public float Age;
            public float Duration;
        }

        readonly Queue<ReunionFeedbackStep> reunionFeedbackQueue = new Queue<ReunionFeedbackStep>();
        readonly List<ReunionRewardFlight> reunionRewardFlights = new List<ReunionRewardFlight>();
        readonly List<ReunionSpark> reunionSparks = new List<ReunionSpark>();
        readonly List<ReunionHopeFloater> reunionFloaters = new List<ReunionHopeFloater>();

        FormationCampaignRun reunionFeedbackRun;
        ReunionFeedbackStep reunionActiveStep;
        float reunionClock;
        int reunionObservedTier = -1;
        int reunionTierUpFrom;
        int reunionTierUpTo;
        float reunionTierUpAge = float.PositiveInfinity;
        float reunionPanelFlash;
        float reunionPanelScanAge = float.PositiveInfinity;
        float reunionPanelRingAge = float.PositiveInfinity;
        float reunionBannerRingAge = float.PositiveInfinity;
        float reunionLaunchRingAge = float.PositiveInfinity;
        Vector2 reunionLaunchRingOrigin;

        Texture2D reunionBannerBezel;
        Texture2D reunionBannerBorder;
        Texture2D reunionPanelRing;
        Texture2D reunionRadialGlow;
        Texture2D reunionDiamondRing;
        Texture2D reunionSparkTex;
        Texture2D reunionSweepTex;
        Texture2D reunionTokenPlate;

        internal bool ReunionUpgradeEffectActive => reunionActiveStep != null && reunionActiveStep.IsUpgrade;
        internal bool ReunionRewardEffectActive => reunionRewardFlights.Count > 0;
        internal bool ReunionTierUpEffectActive => reunionTierUpAge < ReunionTierUpDuration;
        internal int ReunionActiveRewardFlightCount => reunionRewardFlights.Count;

        internal int ReunionDisplayedHope
        {
            get
            {
                if (Campaign == null) return 0;
                if (reunionActiveStep == null) return Campaign.Hope;
                float fillT = Mathf.Clamp01(reunionActiveStep.Age / ReunionFillSeconds);
                return Mathf.RoundToInt(Mathf.Lerp(reunionActiveStep.FromHope, reunionActiveStep.ToHope,
                    FeedbackEaseOut(fillT)));
            }
        }

        internal int ReunionDisplayedMilestone
        {
            get
            {
                if (Campaign == null) return 0;
                if (reunionActiveStep == null) return Campaign.NextHopeMilestone;
                if (reunionActiveStep.Milestone != null && reunionActiveStep.Age < ReunionBannerStart + 0.16f)
                    return reunionActiveStep.Milestone.Threshold;
                return FormationCampaignRun.NextHopeMilestoneFor(ReunionDisplayedHope);
            }
        }

        internal string ReunionBannerTitle
        {
            get
            {
                if (reunionActiveStep == null || !reunionActiveStep.IsUpgrade) return null;
                if (reunionActiveStep.StagePromoted)
                    return $"整合运动 · 阶段晋升 · {FormationCampaignRun.HopeStageName(reunionActiveStep.ToHope)}";
                return $"整合运动 · 希望升级 LV.{reunionActiveStep.Milestone.Level}";
            }
        }

        internal string ReunionBannerSubtitle
        {
            get
            {
                if (reunionActiveStep == null || !reunionActiveStep.IsUpgrade) return null;
                if (reunionActiveStep.Milestone != null)
                    return $"希望 {reunionActiveStep.Milestone.Threshold} · {reunionActiveStep.Milestone.Summary}";
                return $"进入「{FormationCampaignRun.HopeStageName(reunionActiveStep.ToHope)}」阶段";
            }
        }

        bool CanPresentReunionFeedback => Ready && Campaign != null && Model != null &&
            Model.Phase == FormationPhase.Preparation && !FormationStartOverlayVisible &&
            !FormationBoardUnfoldActive && !CombatViewActive && !CampaignSettlementKeepsBattleView &&
            !formationMenuOpen && !FormationDecisionVisible && !FormationDecisionClosing &&
            Campaign.SupplyPicksRemaining == 0;

        static int ReunionHopePerRoundForTier(int tier) => tier >= 9 ? 32 : tier >= 7 ? 16 : tier >= 5 ? 8 : tier >= 3 ? 4 : 0;

        void ResetReunionFeedbackState()
        {
            reunionFeedbackQueue.Clear();
            reunionRewardFlights.Clear();
            reunionSparks.Clear();
            reunionFloaters.Clear();
            reunionActiveStep = null;
            reunionClock = 0f;
            reunionObservedTier = -1;
            reunionTierUpAge = float.PositiveInfinity;
            reunionPanelFlash = 0f;
            reunionPanelScanAge = float.PositiveInfinity;
            reunionPanelRingAge = float.PositiveInfinity;
            reunionBannerRingAge = float.PositiveInfinity;
            reunionLaunchRingAge = float.PositiveInfinity;
        }

        void TickFormationReunionFeedback(float deltaTime)
        {
            if (!ReferenceEquals(reunionFeedbackRun, Campaign))
            {
                reunionFeedbackRun = Campaign;
                ResetReunionFeedbackState();
            }
            if (Campaign == null || Model == null) return;

            float dt = Mathf.Min(Mathf.Max(0f, deltaTime), 0.10f);
            if (CombatViewActive)
            {
                // Keep queued Hope events intact for when the player returns to Preparation,
                // but clear in-flight visual particles when combat starts.
                reunionActiveStep = null;
                reunionRewardFlights.Clear();
                reunionSparks.Clear();
                reunionFloaters.Clear();
                reunionTierUpAge = float.PositiveInfinity;
                reunionPanelFlash = 0f;
                return;
            }

            if (!CanPresentReunionFeedback) return;

            reunionClock += dt;
            reunionPanelFlash = Mathf.Max(0f, reunionPanelFlash - dt * 2.4f);
            if (reunionPanelScanAge < 2f) reunionPanelScanAge += dt;
            if (reunionPanelRingAge < 2f) reunionPanelRingAge += dt;
            if (reunionBannerRingAge < 2f) reunionBannerRingAge += dt;
            if (reunionLaunchRingAge < 2f) reunionLaunchRingAge += dt;
            if (reunionTierUpAge < ReunionTierUpDuration + 0.5f) reunionTierUpAge += dt;

            // Observe Reunion synergy tier upgrades (3 -> 5 -> 7 -> 9) in Preparation.
            int currentTier = Model.ActiveSynergies != null && Model.ActiveSynergies.TryGetValue("整合", out int tier)
                ? tier : 0;
            if (reunionObservedTier < 0)
            {
                reunionObservedTier = currentTier;
            }
            else if (currentTier > reunionObservedTier && currentTier >= 3)
            {
                BeginReunionTierUpFeedback(reunionObservedTier, currentTier);
                reunionObservedTier = currentTier;
            }
            else if (currentTier != reunionObservedTier)
            {
                reunionObservedTier = currentTier;
            }

            // Dequeue newly recorded Hope events from the campaign run.
            while (Campaign.HasPendingReunionFeedback)
            {
                var ev = Campaign.DequeueReunionFeedback();
                if (ev != null) EnqueueReunionSteps(ev);
            }

            // Advance active Hope upgrade / gain step.
            if (reunionActiveStep == null && reunionFeedbackQueue.Count > 0)
                BeginNextReunionStep();

            if (reunionActiveStep != null)
            {
                reunionActiveStep.Age += dt;
                if (reunionActiveStep.IsUpgrade)
                {
                    if (!reunionActiveStep.UpgradeCuePlayed && reunionActiveStep.Age >= ReunionBannerStart)
                        TriggerReunionUpgradeBurst(reunionActiveStep);

                    if (!reunionActiveStep.RewardsLaunched && reunionActiveStep.Milestone != null &&
                        reunionActiveStep.Age >= ReunionRewardLaunchAt)
                        LaunchReunionMilestoneRewards(reunionActiveStep);

                    float stepEnd = reunionFeedbackQueue.Count > 0 ? ReunionStepAdvanceAt : ReunionBannerEnd;
                    if (reunionActiveStep.Age >= stepEnd)
                    {
                        reunionActiveStep = null;
                        if (reunionFeedbackQueue.Count > 0) BeginNextReunionStep();
                    }
                }
                else if (reunionActiveStep.Age >= ReunionHopeGainOnlySeconds)
                {
                    reunionActiveStep = null;
                    if (reunionFeedbackQueue.Count > 0) BeginNextReunionStep();
                }
            }

            // Advance reward flights.
            for (int i = reunionRewardFlights.Count - 1; i >= 0; i--)
            {
                var flight = reunionRewardFlights[i];
                flight.Age += dt;
                float travelAge = flight.Age - flight.Delay;
                if (!flight.ArrivalCuePlayed && travelAge >= ReunionFlightDuration)
                {
                    flight.ArrivalCuePlayed = true;
                    OnReunionRewardArrived(flight);
                }
                if (travelAge >= ReunionFlightDuration + ReunionArrivalDuration)
                    reunionRewardFlights.RemoveAt(i);
            }

            // Advance sparks & floaters.
            for (int i = reunionSparks.Count - 1; i >= 0; i--)
                if (reunionClock - reunionSparks[i].BornAt >= reunionSparks[i].Life)
                    reunionSparks.RemoveAt(i);

            for (int i = reunionFloaters.Count - 1; i >= 0; i--)
            {
                reunionFloaters[i].Age += dt;
                if (reunionFloaters[i].Age >= reunionFloaters[i].Duration)
                    reunionFloaters.RemoveAt(i);
            }
        }

        void EnqueueReunionSteps(FormationCampaignRun.ReunionHopeFeedbackEvent ev)
        {
            int gain = Mathf.Max(0, ev.HopeAfter - ev.HopeBefore);
            if (gain <= 0 && ev.Milestones.Count == 0) return;

            if (ev.Milestones.Count == 0)
            {
                reunionFeedbackQueue.Enqueue(new ReunionFeedbackStep
                {
                    FromHope = ev.HopeBefore,
                    ToHope = ev.HopeAfter,
                    TotalGain = gain,
                    StageFrom = ev.StageBefore,
                    StageTo = ev.StageAfter
                });
                return;
            }

            int cursor = ev.HopeBefore;
            for (int i = 0; i < ev.Milestones.Count; i++)
            {
                var milestone = ev.Milestones[i];
                bool isLast = i == ev.Milestones.Count - 1;
                int nextHope = milestone.Threshold;
                bool extraStageAfterLast = isLast &&
                    FormationCampaignRun.HopeStageIndex(ev.HopeAfter) > FormationCampaignRun.HopeStageIndex(milestone.Threshold);
                if (isLast && !extraStageAfterLast)
                    nextHope = ev.HopeAfter;

                reunionFeedbackQueue.Enqueue(new ReunionFeedbackStep
                {
                    FromHope = cursor,
                    ToHope = nextHope,
                    TotalGain = i == 0 ? gain : 0,
                    StageFrom = FormationCampaignRun.HopeStageIndex(cursor),
                    StageTo = FormationCampaignRun.HopeStageIndex(nextHope),
                    Milestone = milestone
                });
                cursor = nextHope;

                if (extraStageAfterLast)
                {
                    reunionFeedbackQueue.Enqueue(new ReunionFeedbackStep
                    {
                        FromHope = cursor,
                        ToHope = ev.HopeAfter,
                        TotalGain = 0,
                        StageFrom = FormationCampaignRun.HopeStageIndex(cursor),
                        StageTo = ev.StageAfter
                    });
                    cursor = ev.HopeAfter;
                }
            }
        }

        void BeginNextReunionStep()
        {
            reunionActiveStep = reunionFeedbackQueue.Dequeue();
            reunionPanelFlash = Mathf.Max(reunionPanelFlash, 0.55f);
            if (reunionActiveStep.TotalGain > 0 && ReunionHopePanelVisible)
            {
                var panel = ReunionHopePanelRect;
                reunionFloaters.Add(new ReunionHopeFloater
                {
                    Origin = new Vector2(panel.center.x, panel.yMin - 6f),
                    Text = $"希望 +{reunionActiveStep.TotalGain}",
                    Color = ReunionGoldHot,
                    Duration = ReunionFloaterDuration
                });
            }
        }

        void BeginReunionTierUpFeedback(int fromTier, int toTier)
        {
            reunionTierUpFrom = fromTier;
            reunionTierUpTo = toTier;
            reunionTierUpAge = 0f;
            reunionPanelFlash = 1f;
            reunionPanelScanAge = 0f;
            reunionPanelRingAge = 0f;
            PlayFormationUiSound(toTier >= 9 ? FormationUiSound.StarUp3 : FormationUiSound.StarUp2);
            if (ReunionHopePanelVisible)
            {
                var panel = ReunionHopePanelRect;
                SpawnReunionSparkBurst(panel.center, 18, 44f, 92f, 0.52f, highTier: toTier >= 7);
            }
        }

        void TriggerReunionUpgradeBurst(ReunionFeedbackStep step)
        {
            step.UpgradeCuePlayed = true;
            reunionPanelFlash = 1f;
            reunionPanelScanAge = 0f;
            reunionPanelRingAge = 0f;
            reunionBannerRingAge = 0f;

            bool highTier = step.StagePromoted || (step.Milestone != null && step.Milestone.Threshold >= 110);
            PlayFormationUiSound(highTier ? FormationUiSound.StarUp3 : FormationUiSound.StarUp2);

            if (ReunionHopePanelVisible)
                SpawnReunionSparkBurst(ReunionHopePanelRect.center, 16, 42f, 88f, 0.56f, highTier);

            var banner = ReunionUpgradeBannerRect;
            SpawnReunionSparkBurst(new Vector2(banner.x + 58f, banner.center.y), 24, 52f, 138f, 0.72f, highTier);
            SpawnReunionSparkBurst(banner.center, 12, 68f, 160f, 0.64f, highTier);
        }

        void LaunchReunionMilestoneRewards(ReunionFeedbackStep step)
        {
            step.RewardsLaunched = true;
            var milestone = step.Milestone;
            if (milestone == null) return;

            var banner = ReunionUpgradeBannerRect;
            var origin = new Vector2(banner.center.x, banner.yMax - 8f);
            reunionLaunchRingOrigin = origin;
            reunionLaunchRingAge = 0f;
            SpawnReunionSparkBurst(origin, 18, 36f, 108f, 0.48f, milestone.Threshold >= 110);
            PlayFormationUiSound(FormationUiSound.RewardBall);

            int tokenIndex = 0;
            const float stagger = 0.075f;

            if (milestone.Gold > 0)
            {
                int coins = Mathf.Clamp(milestone.Gold / 4, 2, 5);
                var wallet = FormationCoinRect;
                for (int i = 0; i < coins; i++)
                {
                    reunionRewardFlights.Add(new ReunionRewardFlight
                    {
                        Kind = ReunionRewardTokenKind.Coin,
                        Origin = origin + new Vector2((i - (coins - 1) * 0.5f) * 14f, 0f),
                        Target = wallet.center,
                        HighlightRect = wallet,
                        HasTargetRect = true,
                        Delay = tokenIndex * 0.045f,
                        Fan = i - (coins - 1) * 0.5f,
                        Label = i == coins - 1 ? $"+{milestone.Gold} 金币" : null,
                        Accent = ReunionGoldCore
                    });
                    tokenIndex++;
                }
            }

            if (milestone.Experience > 0)
            {
                var expRect = FormationExperienceRect;
                reunionRewardFlights.Add(new ReunionRewardFlight
                {
                    Kind = ReunionRewardTokenKind.Experience,
                    Origin = origin,
                    Target = expRect.center,
                    HighlightRect = expRect,
                    HasTargetRect = true,
                    Delay = tokenIndex * stagger,
                    Fan = -1.4f,
                    Label = $"经验 +{milestone.Experience}",
                    Accent = FormationHudChrome.TechCyan
                });
                tokenIndex++;
            }

            if (milestone.Refreshes > 0)
            {
                var targetRect = MarketVisible ? FormationRefreshRect : FormationCoinRect;
                reunionRewardFlights.Add(new ReunionRewardFlight
                {
                    Kind = ReunionRewardTokenKind.Refresh,
                    Origin = origin,
                    Target = targetRect.center,
                    HighlightRect = targetRect,
                    HasTargetRect = true,
                    Delay = tokenIndex * stagger,
                    Fan = 1.2f,
                    Label = $"免费刷新 +{milestone.Refreshes}",
                    Accent = FormationHudChrome.TechCyan
                });
                tokenIndex++;
            }

            if (milestone.Talulah)
            {
                var talRect = ResolveReunionTalulahTargetRect();
                reunionRewardFlights.Add(new ReunionRewardFlight
                {
                    Kind = ReunionRewardTokenKind.Talulah,
                    Origin = origin,
                    Target = talRect.center,
                    HighlightRect = talRect,
                    HasTargetRect = true,
                    Delay = tokenIndex * stagger,
                    Fan = -1.2f,
                    Key = milestone.TalulahCardId ?? "CARD_TAL",
                    Cost = milestone.TalulahCost > 0 ? milestone.TalulahCost : 3,
                    Label = $"{(milestone.TalulahCost > 0 ? milestone.TalulahCost : 3)}费 塔露拉入队",
                    Accent = ReunionCrimsonHot
                });
                tokenIndex++;
            }

            for (int i = 0; i < milestone.BallColors.Count; i++)
            {
                string color = milestone.BallColors[i];
                int dropId = i < milestone.DropIds.Count ? milestone.DropIds[i] : 0;
                Vector2 orbTarget = ResolveReunionOrbTarget(dropId, i);
                reunionRewardFlights.Add(new ReunionRewardFlight
                {
                    Kind = ReunionRewardTokenKind.Orb,
                    Origin = origin,
                    Target = orbTarget,
                    HighlightRect = new Rect(orbTarget.x - 24f, orbTarget.y - 24f, 48f, 48f),
                    HasTargetRect = false,
                    Delay = tokenIndex * stagger,
                    Fan = -0.6f + i * 0.9f,
                    Key = color,
                    DropId = dropId,
                    Label = $"{color}球掉落",
                    Accent = BallAccent(color)
                });
                tokenIndex++;
            }

            for (int i = 0; i < milestone.ItemKeys.Count; i++)
            {
                string itemKey = milestone.ItemKeys[i];
                int itemInstance = i < milestone.ItemInstances.Count ? milestone.ItemInstances[i] : 0;
                var itemRect = ResolveReunionItemTargetRect(itemInstance, i);
                reunionRewardFlights.Add(new ReunionRewardFlight
                {
                    Kind = ReunionRewardTokenKind.Item,
                    Origin = origin,
                    Target = itemRect.center,
                    HighlightRect = itemRect,
                    HasTargetRect = true,
                    Delay = tokenIndex * stagger,
                    Fan = 0.8f + i * 0.7f,
                    Key = itemKey,
                    ItemInstance = itemInstance,
                    Label = FormationCampaignRun.ItemName(itemKey),
                    Accent = itemKey.StartsWith("徽章:", StringComparison.Ordinal) ? ReunionCrimsonHot : ReunionGoldCore
                });
                tokenIndex++;
            }

            if (milestone.ComponentChoice)
            {
                var choiceRect = RewardChoiceRect;
                reunionRewardFlights.Add(new ReunionRewardFlight
                {
                    Kind = ReunionRewardTokenKind.Choice,
                    Origin = origin,
                    Target = choiceRect.center,
                    HighlightRect = choiceRect,
                    HasTargetRect = true,
                    Delay = tokenIndex * stagger,
                    Fan = 0.2f,
                    Label = "基础装备自选",
                    Accent = ReunionGoldCore
                });
            }
        }

        void OnReunionRewardArrived(ReunionRewardFlight flight)
        {
            SpawnReunionSparkBurst(flight.Target, 10, 24f, 64f, 0.42f, flight.Kind == ReunionRewardTokenKind.Talulah);
            if (!string.IsNullOrEmpty(flight.Label))
            {
                var origin = new Vector2(flight.Target.x, flight.Target.y - 18f);
                for (int i = 0; i < reunionFloaters.Count; i++)
                {
                    var existing = reunionFloaters[i];
                    if (Mathf.Abs(existing.Origin.x - origin.x) < 70f && Mathf.Abs(existing.Origin.y - origin.y) < 20f)
                        origin.y -= 21f;
                }
                reunionFloaters.Add(new ReunionHopeFloater
                {
                    Origin = origin,
                    Text = flight.Label,
                    Color = flight.Kind is ReunionRewardTokenKind.Refresh or ReunionRewardTokenKind.Experience ? (Color)FormationHudChrome.TechCyan : ReunionGoldHot,
                    Duration = 0.92f
                });
                PlayFormationUiSound(flight.Kind == ReunionRewardTokenKind.Coin
                    ? FormationUiSound.ShopBuy
                    : FormationUiSound.EquipBase);
            }
        }

        Rect ResolveReunionTalulahTargetRect()
        {
            if (Shop != null && Session != null)
            {
                var talulah = Shop.Bench.LastOrDefault(piece => piece.Id == Shop.TalulahId ||
                    FormationCampaignRules.Find(piece.Id)?.Id == "TAL");
                if (talulah != null)
                {
                    var rect = FormationPieceRect(talulah.Instance);
                    if (rect.width > 1f && rect.height > 1f) return rect;
                }
                int slot = Session.Seats.FirstEmpty(false, ShopSeatLayout.ReserveCapacity);
                if (slot >= 0 && slot < ShopSeatLayout.ReserveCapacity)
                    return FormationReserveRect(slot);
            }
            return FormationReserveRect(0);
        }

        Vector2 ResolveReunionOrbTarget(int dropId, int fallbackIndex)
        {
            if (dropId > 0 && TryGroundRewardPoint(dropId, out var projected))
                return projected;
            if (battleCamera != null)
            {
                float t = Mathf.Clamp01(0.35f + fallbackIndex * 0.22f);
                var world = GroundRewardPoint(Mathf.Lerp(RewardLeft, RewardRight, t),
                    Mathf.Lerp(RewardFar, RewardNear, 0.45f), RewardFloor + 0.16f);
                return RewardProjection(world);
            }
            return new Vector2(540f + fallbackIndex * 60f, 470f);
        }

        Rect ResolveReunionItemTargetRect(int itemInstance, int fallbackIndex)
        {
            if (itemInstance > 0 && TryEquipmentTilePoint(itemInstance, out var point))
                return new Rect(point.x - EquipmentTileWidth * 0.5f, point.y - EquipmentTileHeight * 0.5f,
                    EquipmentTileWidth, EquipmentTileHeight);
            int slotIndex = Mathf.Max(0, EquipmentRailItemCount - 1 - fallbackIndex);
            var target = EquipmentFlightTarget(slotIndex);
            return new Rect(target.x - EquipmentTileWidth * 0.5f, target.y - EquipmentTileHeight * 0.5f,
                EquipmentTileWidth, EquipmentTileHeight);
        }

        void SpawnReunionSparkBurst(Vector2 origin, int count, float minSpeed, float maxSpeed, float life, bool highTier)
        {
            for (int i = 0; i < count; i++)
            {
                float seed = (i + 1) * 19.37f + reunionClock * 41.1f;
                float angle = (i / (float)count) * Mathf.PI * 2f + (LootNoise(Mathf.RoundToInt(seed * 7f)) - 0.5f) * 0.38f;
                float speed = Mathf.Lerp(minSpeed, maxSpeed, LootNoise(Mathf.RoundToInt(seed * 13f)));
                bool gold = (i % 3 != 0) || highTier;
                reunionSparks.Add(new ReunionSpark
                {
                    Origin = origin,
                    Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed * 0.82f),
                    BornAt = reunionClock,
                    Life = life * Mathf.Lerp(0.76f, 1.18f, LootNoise(Mathf.RoundToInt(seed * 23f))),
                    Size = Mathf.Lerp(7f, highTier ? 17f : 13f, LootNoise(Mathf.RoundToInt(seed * 31f))),
                    Color = gold ? Color.Lerp(ReunionGoldCore, ReunionGoldHot, 0.45f) : ReunionCrimsonHot,
                    Streak = i % 4 == 0
                });
            }
        }

        static Rect ReunionUpgradeBannerRect => new Rect(405f, 102f, 470f, 114f);

        void EnsureReunionFeedbackTextures()
        {
            if (reunionBannerBezel != null) return;

            reunionBannerBezel = FormationHudChrome.BuildTexture("reunion-banner-bezel", 940, 228, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = FormationHudChrome.ChamferDistance(px, py, 940f, 228f, 12f, 28f, 12f, 28f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;

                float u = px / 940f;
                float v = py / 228f;
                Color c = Color.Lerp(new Color32(25, 31, 50, 250), new Color32(11, 15, 26, 252), v);

                // Warm crimson crest aura on left emblem medallion
                float dx = (px - 116f) / 210f;
                float dy = (py - 114f) / 140f;
                float aura = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                c = Color.Lerp(c, ReunionCrimsonDeep, aura * aura * 0.72f);

                // Subtle warm gold horizon glow across lower edge
                float bottomGlow = Mathf.Clamp01(1f - Mathf.Abs(v - 0.82f) * 3.5f) * 0.14f;
                c = Color.Lerp(c, ReunionGoldCore, bottomGlow);

                // Top dual filament (crimson left -> warm gold right)
                if (py < 4.2f)
                {
                    Color fil = Color.Lerp(ReunionCrimsonHot, ReunionGoldHot, Mathf.Clamp01(u * 1.15f));
                    c = Color.Lerp(c, fil, 0.92f);
                }

                // Crisp outer chamfered warm gold-crimson bezel
                if (d > -3.2f)
                {
                    float bMix = Mathf.Clamp01((d + 3.2f) / 2.2f);
                    Color rim = Color.Lerp(ReunionGoldCore, ReunionCrimsonHot, Mathf.Clamp01(1f - u * 1.4f) * 0.45f);
                    c = Color.Lerp(c, rim, bMix * 0.94f);
                }
                c.a = mask;
                return c;
            });

            reunionBannerBorder = FormationHudChrome.ChamferBorder("reunion-banner-border", 940, 228, 12f, 28f, 12f, 28f, 5f);
            reunionPanelRing = FormationHudChrome.ChamferBorder("reunion-panel-ring", 318, 144, 4f, 12f, 4f, 12f, 4.5f);

            reunionRadialGlow = FormationHudChrome.BuildTexture("reunion-radial-glow", 128, 128, (x, y) =>
            {
                float dx = (x + 0.5f) / 64f - 1f;
                float dy = (y + 0.5f) / 64f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= 1f) return Color.clear;
                float falloff = Mathf.Pow(1f - r, 2.15f);
                return new Color(1f, 1f, 1f, falloff);
            });

            reunionDiamondRing = FormationHudChrome.BuildTexture("reunion-diamond-ring", 128, 128, (x, y) =>
            {
                float dx = Mathf.Abs((x + 0.5f) / 64f - 1f);
                float dy = Mathf.Abs((y + 0.5f) / 64f - 1f);
                float manhattan = dx + dy;
                float outer = Mathf.Clamp01(1f - Mathf.Abs(manhattan - 0.84f) / 0.055f);
                float inner = Mathf.Clamp01(1f - Mathf.Abs(manhattan - 0.68f) / 0.032f) * 0.65f;
                float alpha = Mathf.Max(outer, inner);
                return new Color(1f, 1f, 1f, alpha);
            });

            reunionSparkTex = FormationHudChrome.BuildTexture("reunion-spark", 64, 64, (x, y) =>
            {
                float dx = Mathf.Abs((x + 0.5f) / 32f - 1f);
                float dy = Mathf.Abs((y + 0.5f) / 32f - 1f);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= 1f) return Color.clear;
                float core = Mathf.Exp(-r * r * 14f);
                float cross = Mathf.Max(
                    Mathf.Exp(-dy * dy * 90f) * Mathf.Clamp01(1f - dx),
                    Mathf.Exp(-dx * dx * 90f) * Mathf.Clamp01(1f - dy));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(core + cross * 0.92f));
            });

            reunionSweepTex = FormationHudChrome.BuildTexture("reunion-sweep", 128, 32, (x, y) =>
            {
                float u = (x + 0.5f) / 128f;
                float v = (y + 0.5f) / 32f;
                float diag = Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f + (v - 0.5f) * 0.32f) * 3.8f);
                return new Color(1f, 1f, 1f, diag * diag);
            });

            reunionTokenPlate = FormationHudChrome.BuildTexture("reunion-token-plate", 128, 128, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = FormationHudChrome.ChamferDistance(px, py, 128f, 128f, 10f, 18f, 10f, 18f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;
                float v = py / 128f;
                Color c = Color.Lerp(new Color32(28, 36, 58, 246), new Color32(13, 18, 30, 250), v);
                if (d > -4.2f)
                    c = Color.Lerp(c, ReunionGoldCore, Mathf.Clamp01((d + 4.2f) / 2.8f));
                c.a = mask;
                return c;
            });
        }

        // Called inside DrawReunionHopePanel (Repaint pass) to render Hope bar surge, scanline & expanding panel shockwaves.
        void DrawReunionHopePanelEffects(Rect panel, float barProgress)
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureReunionFeedbackTextures();

            // Glowing fill tip when Hope is rising
            if (reunionActiveStep != null && reunionActiveStep.Age < ReunionFillSeconds + 0.18f)
            {
                var track = new Rect(panel.x + 11f, panel.yMax - 12f, panel.width - 22f, 5f);
                float tipX = track.x + track.width * Mathf.Clamp01(barProgress);
                float glowA = 1f - Mathf.Clamp01((reunionActiveStep.Age - ReunionFillSeconds) / 0.18f);
                FormationHudChrome.DrawTinted(new Rect(tipX - 11f, track.center.y - 11f, 22f, 22f),
                    reunionRadialGlow, new Color(ReunionGoldHot.r, ReunionGoldHot.g, ReunionGoldHot.b, glowA * 0.92f));
            }

            // Panel border flash
            if (reunionPanelFlash > 0.01f)
            {
                var borderColor = Color.Lerp(ReunionCrimsonHot, ReunionGoldHot, reunionPanelFlash * 0.72f);
                borderColor.a = reunionPanelFlash * 0.95f;
                FormationHudChrome.DrawTinted(panel, reunionPanelRing, borderColor);
            }

            // Upward crimson-gold energy scanline wave across the Hope panel
            if (reunionPanelScanAge >= 0f && reunionPanelScanAge < 0.42f)
            {
                float progress = reunionPanelScanAge / 0.42f;
                float scanY = Mathf.Lerp(panel.yMax - 4f, panel.yMin + 4f, FeedbackEase(progress));
                float alpha = Mathf.Sin(progress * Mathf.PI);
                for (int band = -4; band <= 4; band++)
                {
                    float top = Mathf.Max(panel.yMin + 2f, scanY + band * 2.2f);
                    float bottom = Mathf.Min(panel.yMax - 2f, top + 2.2f);
                    if (bottom <= top) continue;
                    Color tint = Color.Lerp(ReunionCrimsonHot, ReunionGoldHot, 1f - Mathf.Abs(band) / 4.5f);
                    tint.a = 0.34f * alpha * (1f - Mathf.Abs(band) / 5f);
                    Fill(new Rect(panel.x + 2f, top, panel.width - 4f, bottom - top), tint);
                }
            }

            // Dual expanding chamfered shockwave rings around the Hope panel
            if (reunionPanelRingAge >= 0f && reunionPanelRingAge < 0.68f)
            {
                DrawReunionExpandingRing(panel, reunionPanelRing, reunionPanelRingAge / 0.56f, 22f, ReunionGoldHot);
                DrawReunionExpandingRing(panel, reunionPanelRing, (reunionPanelRingAge - 0.10f) / 0.58f, 30f, ReunionCrimsonHot);
            }
        }

        // Main non-blocking Repaint overlay drawn above preparation HUD.
        void DrawFormationReunionFeedbackOverlay()
        {
            if (Event.current.type != EventType.Repaint || !CanPresentReunionFeedback) return;
            if (reunionActiveStep == null && reunionRewardFlights.Count == 0 && reunionSparks.Count == 0 &&
                reunionFloaters.Count == 0 && !ReunionTierUpEffectActive)
                return;

            EnsureReunionFeedbackTextures();

            if (ReunionTierUpEffectActive && ReunionHopePanelVisible)
                DrawReunionTierUpCallout();

            if (reunionActiveStep != null && reunionActiveStep.IsUpgrade && reunionActiveStep.Age >= ReunionBannerStart)
                DrawReunionUpgradeBanner(reunionActiveStep);

            if (reunionLaunchRingAge >= 0f && reunionLaunchRingAge < 0.46f)
            {
                float t = reunionLaunchRingAge / 0.46f;
                float size = Mathf.Lerp(32f, 152f, FeedbackEaseOut(t));
                float a = (1f - t) * (1f - t) * 0.78f;
                FormationHudChrome.DrawTinted(
                    new Rect(reunionLaunchRingOrigin.x - size * 0.5f, reunionLaunchRingOrigin.y - size * 0.5f, size, size),
                    reunionRadialGlow, new Color(ReunionGoldHot.r, ReunionGoldHot.g, ReunionGoldHot.b, a));
            }

            DrawReunionRewardFlights();
            DrawReunionSparks();
            DrawReunionFloaters();
        }

        void DrawReunionTierUpCallout()
        {
            float age = reunionTierUpAge;
            float enter = FeedbackEaseOut(Mathf.Clamp01(age / 0.22f));
            float exit = 1f - FeedbackEase(Mathf.Clamp01((age - (ReunionTierUpDuration - 0.30f)) / 0.30f));
            float alpha = enter * exit;
            if (alpha <= 0.01f) return;

            var panel = ReunionHopePanelRect;
            float width = 232f;
            float height = 42f;
            float lift = (1f - enter) * 10f;
            var rect = new Rect(panel.x, panel.yMin - height - 8f + lift, width, height);

            var prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            try
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("reunion-tier-callout", 464, 84, 4f, 12f, 4f, 12f,
                    goldCorners: true, topGoldFilament: true);
                FormationHudChrome.DrawTinted(rect, bezel, Color.white);
                Fill(new Rect(rect.x + 1f, rect.y + 4f, 3f, rect.height - 8f), ReunionCrimsonHot);

                var emblem = SynergyBadgePresentation.IconFor("整合运动");
                if (emblem != null)
                {
                    var crestCenter = new Vector2(rect.x + 23f, rect.center.y);
                    FormationHudChrome.DrawTinted(new Rect(crestCenter.x - 18f, crestCenter.y - 18f, 36f, 36f),
                        reunionRadialGlow, new Color(ReunionCrimsonHot.r, ReunionCrimsonHot.g, ReunionCrimsonHot.b, 0.55f));
                    FormationHudChrome.DrawTinted(new Rect(crestCenter.x - 12f, crestCenter.y - 12f, 24f, 24f),
                        emblem, ReunionGoldHot);
                }

                // Specular sweep across tier callout
                if (age < 0.62f)
                {
                    float sweepP = age / 0.62f;
                    GUI.BeginGroup(rect);
                    float bx = -50f + sweepP * (rect.width + 100f);
                    FormationHudChrome.DrawTinted(new Rect(bx - 36f, -4f, 72f, rect.height + 8f),
                        reunionSweepTex, new Color(1f, 0.94f, 0.76f, Mathf.Sin(sweepP * Mathf.PI) * 0.42f));
                    GUI.EndGroup();
                }

                int hopePerRound = ReunionHopePerRoundForTier(reunionTierUpTo);
                string tierHeadline = reunionTierUpFrom > 0
                    ? $"整合运动升档 · {reunionTierUpFrom}→{reunionTierUpTo}人"
                    : $"整合运动激活 · {reunionTierUpTo}人档";
                EconomyLabel(new Rect(rect.x + 41f, rect.y + 4f, rect.width - 48f, 18f),
                    tierHeadline, 12, ReunionGoldHot, true);
                EconomyLabel(new Rect(rect.x + 41f, rect.y + 21f, rect.width - 48f, 16f),
                    $"每战结算 +{hopePerRound} 希望（胜 +2）", 10, FormationHudChrome.IvoryText);
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        void DrawReunionUpgradeBanner(ReunionFeedbackStep step)
        {
            float age = step.Age - ReunionBannerStart;
            float total = (reunionFeedbackQueue.Count > 0 ? ReunionStepAdvanceAt : ReunionBannerEnd) - ReunionBannerStart;
            if (age < 0f || age >= total) return;

            float enterT = Mathf.Clamp01(age / 0.24f);
            float exitT = Mathf.Clamp01((age - (total - 0.28f)) / 0.28f);
            float alpha = FeedbackEaseOut(enterT) * (1f - FeedbackEase(exitT));
            if (alpha <= 0.005f) return;

            float scale = enterT < 1f
                ? Mathf.Lerp(0.84f, 1f, ShopEaseOutBack(enterT, 1.25f))
                : Mathf.Lerp(1f, 1.03f, exitT);
            float yOffset = -10f * exitT + 8f * (1f - FeedbackEaseOut(enterT));
            var baseRect = ReunionUpgradeBannerRect;
            var center = new Vector2(baseRect.center.x, baseRect.center.y + yOffset);
            var rect = new Rect(center.x - baseRect.width * 0.5f * scale, center.y - baseRect.height * 0.5f * scale,
                baseRect.width * scale, baseRect.height * scale);

            var prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            try
            {
                // Soft backdrop crimson-gold halo behind banner
                float haloPulse = 0.72f + 0.28f * Mathf.Sin(age * 9f);
                FormationHudChrome.DrawTinted(
                    new Rect(rect.x - 42f, rect.y - 26f, rect.width + 84f, rect.height + 52f),
                    reunionRadialGlow, new Color(ReunionCrimsonCore.r, ReunionCrimsonCore.g, ReunionCrimsonCore.b, 0.36f * haloPulse));

                // Dual expanding chamfered shockwave rings on banner burst
                if (reunionBannerRingAge >= 0f && reunionBannerRingAge < 0.72f)
                {
                    DrawReunionExpandingRing(baseRect, reunionBannerBorder, reunionBannerRingAge / 0.58f, 28f, ReunionGoldHot);
                    DrawReunionExpandingRing(baseRect, reunionBannerBorder, (reunionBannerRingAge - 0.11f) / 0.60f, 44f, ReunionCrimsonHot);
                }

                // Chamfered obsidian + crimson + gold banner bezel
                FormationHudChrome.DrawTinted(rect, reunionBannerBezel, Color.white);

                // Left Reunion emblem medallion with rotating dual diamond reticles
                var crestCenter = new Vector2(rect.x + 58f * scale, rect.center.y);
                float haloSize = 96f * scale * (0.95f + 0.08f * Mathf.Sin(age * 11f));
                FormationHudChrome.DrawTinted(
                    new Rect(crestCenter.x - haloSize * 0.5f, crestCenter.y - haloSize * 0.5f, haloSize, haloSize),
                    reunionRadialGlow, new Color(ReunionGoldCore.r, ReunionGoldCore.g, ReunionGoldCore.b, 0.58f));

                var prevMatrix = GUI.matrix;
                float outerAngle = age * 46f;
                float innerAngle = -age * 68f;
                float diamondSize = 76f * scale;
                GUI.matrix = prevMatrix * Matrix4x4.TRS(crestCenter, Quaternion.Euler(0f, 0f, outerAngle), Vector3.one);
                FormationHudChrome.DrawTinted(
                    new Rect(-diamondSize * 0.5f, -diamondSize * 0.5f, diamondSize, diamondSize),
                    reunionDiamondRing, new Color(ReunionGoldHot.r, ReunionGoldHot.g, ReunionGoldHot.b, 0.88f));

                float innerSize = 58f * scale;
                GUI.matrix = prevMatrix * Matrix4x4.TRS(crestCenter, Quaternion.Euler(0f, 0f, innerAngle), Vector3.one);
                FormationHudChrome.DrawTinted(
                    new Rect(-innerSize * 0.5f, -innerSize * 0.5f, innerSize, innerSize),
                    reunionDiamondRing, new Color(ReunionCrimsonHot.r, ReunionCrimsonHot.g, ReunionCrimsonHot.b, 0.80f));
                GUI.matrix = prevMatrix;

                var emblem = SynergyBadgePresentation.IconFor("整合运动");
                if (emblem != null)
                {
                    float emblemScale = 44f * scale * (enterT < 1f ? ShopEaseOutBack(enterT, 1.55f) : 1f);
                    FormationHudChrome.DrawTinted(
                        new Rect(crestCenter.x - emblemScale * 0.5f, crestCenter.y - emblemScale * 0.5f, emblemScale, emblemScale),
                        emblem, ReunionGoldHot);
                }

                // Diagonal light sweep beam across banner
                if (age >= 0.06f && age < 0.72f)
                {
                    float sweepP = (age - 0.06f) / 0.66f;
                    GUI.BeginGroup(rect);
                    float beamX = -90f + sweepP * (rect.width + 180f);
                    FormationHudChrome.DrawTinted(new Rect(beamX - 72f, -12f, 144f, rect.height + 24f),
                        reunionSweepTex, new Color(1f, 0.96f, 0.82f, Mathf.Sin(sweepP * Mathf.PI) * 0.46f));
                    GUI.EndGroup();
                }

                // Header tag pill, bold upgrade title & reward preview strip
                float textX = rect.x + 108f * scale;
                float textW = rect.width - 124f * scale;
                var pillRect = new Rect(textX, rect.y + 13f * scale, Mathf.Min(212f, textW), 21f * scale);
                var pillTex = FormationHudChrome.Pill("reunion-banner-tag-pill", 220, 42, 6f);
                FormationHudChrome.DrawTinted(pillRect, pillTex, step.StagePromoted
                    ? new Color(0.86f, 0.28f, 0.22f, 0.88f)
                    : new Color(0.68f, 0.22f, 0.19f, 0.82f));
                ApprovedUi.Border(pillRect, new Color(ReunionGoldCore.r, ReunionGoldCore.g, ReunionGoldCore.b, 0.72f));

                string tagText = step.StagePromoted
                    ? $"整合运动 · 阶段晋升 · {FormationCampaignRun.HopeStageName(step.ToHope)}"
                    : $"整合运动 · 希望升级 LV.{step.Milestone.Level}";
                EconomyLabel(new Rect(pillRect.x + 8f, pillRect.y, pillRect.width - 16f, pillRect.height),
                    tagText, 11, ReunionGoldHot, true);

                string headline = step.Milestone != null
                    ? $"希望里程碑 {step.Milestone.Threshold} 达成"
                    : $"迈入「{FormationCampaignRun.HopeStageName(step.ToHope)}」阶段";
                EconomyLabel(new Rect(textX + 1f, rect.y + 39f * scale + 1f, textW, 32f * scale),
                    headline, 23, new Color(0f, 0f, 0f, 0.65f), true);
                EconomyLabel(new Rect(textX, rect.y + 39f * scale, textW, 32f * scale),
                    headline, 23, ReunionGoldHot, true);

                if (step.Milestone != null && !string.IsNullOrEmpty(step.Milestone.Summary))
                {
                    float rewardReveal = FeedbackEaseOut(Mathf.Clamp01((age - 0.04f) / 0.18f));
                    var rewardColor = Color.Lerp(FormationHudChrome.IvoryText, ReunionGoldHot,
                        age >= ReunionRewardLaunchAt - ReunionBannerStart ? 0.78f : 0.35f);
                    rewardColor.a = rewardReveal;
                    EconomyLabel(new Rect(textX, rect.y + 77f * scale, textW, 24f * scale),
                        $"发放奖励 · {step.Milestone.Summary}", 13, rewardColor, true);
                }
                else
                {
                    EconomyLabel(new Rect(textX, rect.y + 77f * scale, textW, 24f * scale),
                        $"当前希望 {step.ToHope} · 继续累积冲击高阶奖励", 12, FormationHudChrome.MutedText);
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        void DrawReunionRewardFlights()
        {
            if (reunionRewardFlights.Count == 0) return;

            for (int i = 0; i < reunionRewardFlights.Count; i++)
            {
                var flight = reunionRewardFlights[i];
                float travelAge = flight.Age - flight.Delay;
                if (travelAge < 0f) continue;

                // Keep orb target synchronized with live 3D ground crystal projection
                if (flight.Kind == ReunionRewardTokenKind.Orb && flight.DropId > 0 &&
                    TryGroundRewardPoint(flight.DropId, out var liveOrb))
                {
                    flight.Target = liveOrb;
                    flight.HighlightRect = new Rect(liveOrb.x - 24f, liveOrb.y - 24f, 48f, 48f);
                }

                if (travelAge >= ReunionFlightDuration)
                {
                    DrawReunionRewardArrival(flight, travelAge - ReunionFlightDuration);
                    continue;
                }

                float t = Mathf.Clamp01(travelAge / ReunionFlightDuration);
                float curvedT = FeedbackEase(t);

                // Glowing curved comet ribbon trail (outer soft aura + bright core)
                for (int seg = 11; seg > 0; seg--)
                {
                    float p0 = Mathf.Clamp01(curvedT - seg * 0.028f);
                    float p1 = Mathf.Clamp01(curvedT - (seg - 1) * 0.028f);
                    float strength = 1f - seg / 12f;
                    var a = ReunionFlightPoint(flight, p0);
                    var b = ReunionFlightPoint(flight, p1);
                    var glowColor = flight.Accent;
                    glowColor.a = strength * strength * 0.36f;
                    DrawReunionStreak(a, b, glowColor, strength * 11f);
                    var coreColor = Color.Lerp(flight.Accent, ReunionGoldHot, strength * 0.60f);
                    coreColor.a = strength * strength * 0.94f;
                    DrawReunionStreak(a, b, coreColor, strength * 4.6f);
                }

                var pos = ReunionFlightPoint(flight, curvedT);
                float pop = t < 0.18f ? Mathf.Lerp(0.45f, 1.15f, FeedbackEaseOut(t / 0.18f))
                    : Mathf.Lerp(1.15f, 0.90f, (t - 0.18f) / 0.82f);

                // Soft glowing aura around flying token
                float auraSize = (flight.Kind == ReunionRewardTokenKind.Talulah ? 76f : 56f) * pop;
                FormationHudChrome.DrawTinted(new Rect(pos.x - auraSize * 0.5f, pos.y - auraSize * 0.5f, auraSize, auraSize),
                    reunionRadialGlow, new Color(flight.Accent.r, flight.Accent.g, flight.Accent.b, 0.65f));

                DrawReunionRewardToken(flight, pos, pop);
            }
        }

        void DrawReunionRewardToken(ReunionRewardFlight flight, Vector2 pos, float scale)
        {
            switch (flight.Kind)
            {
                case ReunionRewardTokenKind.Coin:
                {
                    float size = 24f * scale;
                    var rect = new Rect(pos.x - size * 0.5f, pos.y - size * 0.5f, size, size);
                    if (formationCoin != null)
                        GUI.DrawTexture(rect, formationCoin, ScaleMode.ScaleToFit, true);
                    else
                        FormationHudChrome.DrawTinted(rect, reunionSparkTex, ReunionGoldHot);
                    break;
                }
                case ReunionRewardTokenKind.Talulah:
                {
                    float w = 54f * scale;
                    float h = 64f * scale;
                    var rect = new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h);
                    FormationHudChrome.DrawTinted(rect, reunionTokenPlate, Color.white);
                    var face = FormationUnitArt.For(flight.Key)?.Portrait;
                    if (face != null)
                        ApprovedShopPresentation.DrawTestPortrait(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 18f), face);
                    ApprovedUi.Border(rect, ReunionGoldHot, 2f);
                    EconomyLabel(new Rect(rect.x + 2f, rect.yMax - 15f, rect.width - 4f, 14f),
                        "1★ 塔露拉", 9, ReunionGoldHot, true, TextAnchor.MiddleCenter);
                    break;
                }
                case ReunionRewardTokenKind.Orb:
                {
                    float size = 38f * scale;
                    var rect = new Rect(pos.x - size * 0.5f, pos.y - size * 0.5f, size, size);
                    var orb = SupplyOrbArt(flight.Key);
                    if (orb != null)
                        GUI.DrawTexture(rect, orb, ScaleMode.ScaleToFit, true);
                    else
                    {
                        FormationHudChrome.DrawTinted(rect, reunionTokenPlate, flight.Accent);
                        EconomyLabel(rect, flight.Key + "球", 11, ReunionGoldHot, true, TextAnchor.MiddleCenter);
                    }
                    break;
                }
                case ReunionRewardTokenKind.Item:
                {
                    float size = 42f * scale;
                    var rect = new Rect(pos.x - size * 0.5f, pos.y - size * 0.5f, size, size);
                    FormationHudChrome.DrawTinted(rect, reunionTokenPlate, Color.white);
                    DrawSupplyItem(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f), flight.Key);
                    ApprovedUi.Border(rect, flight.Accent, 1.5f);
                    break;
                }
                case ReunionRewardTokenKind.Experience:
                {
                    float w = 54f * scale, h = 30f * scale;
                    var rect = new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h);
                    FormationHudChrome.DrawTinted(rect, reunionTokenPlate, new Color(0.42f, 0.90f, 0.78f, 1f));
                    ApprovedUi.Border(rect, FormationHudChrome.TechCyan, 1.5f);
                    EconomyLabel(rect, "作战经验", 10, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                    break;
                }
                case ReunionRewardTokenKind.Refresh:
                {
                    float w = 52f * scale, h = 30f * scale;
                    var rect = new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h);
                    FormationHudChrome.DrawTinted(rect, reunionTokenPlate, new Color(0.55f, 0.85f, 1f, 1f));
                    ApprovedUi.Border(rect, FormationHudChrome.TechCyan, 1.5f);
                    EconomyLabel(rect, "免费刷新", 10, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                    break;
                }
                case ReunionRewardTokenKind.Choice:
                {
                    float w = 58f * scale, h = 32f * scale;
                    var rect = new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h);
                    FormationHudChrome.DrawTinted(rect, reunionTokenPlate, Color.white);
                    ApprovedUi.Border(rect, ReunionGoldHot, 2f);
                    EconomyLabel(rect, "装备自选", 10, ReunionGoldHot, true, TextAnchor.MiddleCenter);
                    break;
                }
            }
        }

        void DrawReunionRewardArrival(ReunionRewardFlight flight, float age)
        {
            float t = Mathf.Clamp01(age / ReunionArrivalDuration);
            float fade = (1f - t) * (1f - t);
            if (fade <= 0.01f) return;

            var accent = Color.Lerp(flight.Accent, ReunionGoldHot, 0.45f);
            if (flight.HasTargetRect && flight.HighlightRect.width > 1f)
            {
                float expand = FeedbackEaseOut(t) * 10f;
                var ring = new Rect(flight.HighlightRect.x - expand, flight.HighlightRect.y - expand,
                    flight.HighlightRect.width + expand * 2f, flight.HighlightRect.height + expand * 2f);
                var borderColor = accent;
                borderColor.a = fade * 0.95f;
                ApprovedUi.Border(flight.HighlightRect, borderColor, 2f);
                var outerColor = accent;
                outerColor.a = fade * 0.55f;
                ApprovedUi.Border(ring, outerColor, 1.5f);
                Fill(flight.HighlightRect, new Color(accent.r, accent.g, accent.b, fade * 0.22f));
            }

            float haloSize = Mathf.Lerp(28f, 96f, FeedbackEaseOut(t));
            FormationHudChrome.DrawTinted(
                new Rect(flight.Target.x - haloSize * 0.5f, flight.Target.y - haloSize * 0.5f, haloSize, haloSize),
                reunionRadialGlow, new Color(accent.r, accent.g, accent.b, fade * 0.72f));
        }

        static Vector2 ReunionFlightPoint(ReunionRewardFlight flight, float progress)
        {
            float t = Mathf.Clamp01(progress);
            float inv = 1f - t;
            var p0 = flight.Origin;
            var p3 = flight.Target;
            var mid = (p0 + p3) * 0.5f;
            var p1 = p0 + new Vector2(flight.Fan * 52f, -46f - Mathf.Abs(flight.Fan) * 14f);
            var p2 = mid + new Vector2(flight.Fan * 26f, -58f);
            return inv * inv * inv * p0 + 3f * inv * inv * t * p1 + 3f * inv * t * t * p2 + t * t * t * p3;
        }

        void DrawReunionExpandingRing(Rect baseRect, Texture2D ringTexture, float progress, float maxExpand, Color color)
        {
            if (progress <= 0f || progress >= 1f) return;
            float expand = FeedbackEaseOut(progress) * maxExpand;
            float alpha = (1f - progress) * (1f - progress) * 0.90f;
            var rect = new Rect(baseRect.x - expand, baseRect.y - expand * 0.8f,
                baseRect.width + expand * 2f, baseRect.height + expand * 1.6f);
            FormationHudChrome.DrawTinted(rect, ringTexture, new Color(color.r, color.g, color.b, alpha));
        }

        void DrawReunionSparks()
        {
            for (int i = 0; i < reunionSparks.Count; i++)
            {
                var sp = reunionSparks[i];
                float age = reunionClock - sp.BornAt;
                if (age < 0f || age >= sp.Life) continue;
                float p = age / sp.Life;
                float ease = FeedbackEaseOut(p);
                var pos = sp.Origin + sp.Velocity * ease + new Vector2(0f, 18f * p * p);
                float alpha = Mathf.Sin(p * Mathf.PI);
                var col = sp.Color;
                col.a = alpha;
                if (sp.Streak)
                {
                    var dir = sp.Velocity.normalized;
                    float len = sp.Size * (1f - 0.45f * p);
                    DrawReunionStreak(pos - dir * len * 0.5f, pos + dir * len * 0.5f, col, 2.4f * (1f - 0.4f * p));
                }
                else
                {
                    float sz = sp.Size * (1f - 0.35f * p);
                    FormationHudChrome.DrawTinted(new Rect(pos.x - sz * 0.5f, pos.y - sz * 0.5f, sz, sz),
                        reunionSparkTex, col);
                }
            }
        }

        static void DrawReunionStreak(Vector2 start, Vector2 end, Color color, float thickness)
        {
            Vector2 edge = end - start;
            if (edge.sqrMagnitude < 0.001f || thickness <= 0f || color.a <= 0.001f) return;
            var prevMatrix = GUI.matrix;
            try
            {
                float angle = Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg;
                GUI.matrix = prevMatrix * Matrix4x4.TRS(start, Quaternion.Euler(0f, 0f, angle), Vector3.one);
                Fill(new Rect(0f, -thickness * 0.5f, edge.magnitude, thickness), color);
            }
            finally
            {
                GUI.matrix = prevMatrix;
            }
        }

        void DrawReunionFloaters()
        {
            for (int i = 0; i < reunionFloaters.Count; i++)
            {
                var floater = reunionFloaters[i];
                float p = Mathf.Clamp01(floater.Age / floater.Duration);
                float alpha = FeedbackEaseOut(Mathf.Clamp01(p / 0.16f)) * (1f - FeedbackEase(Mathf.Clamp01((p - 0.55f) / 0.45f)));
                if (alpha <= 0.01f) continue;
                float rise = FeedbackEaseOut(p) * 32f;
                var rect = new Rect(floater.Origin.x - 86f, floater.Origin.y - 11f - rise, 172f, 22f);
                EconomyLabel(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height),
                    floater.Text, 13, new Color(0f, 0f, 0f, alpha * 0.78f), true, TextAnchor.MiddleCenter);
                var col = floater.Color;
                col.a = alpha;
                EconomyLabel(rect, floater.Text, 13, col, true, TextAnchor.MiddleCenter);
            }
        }
    }
}
