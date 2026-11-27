using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float ExperienceFillSeconds = .25f, ExperienceLevelBeat = .31f, ExperienceRollSeconds = .15f;
        const float PopulationSweepStart = .36f, PopulationSweepEnd = .77f, PopulationShimmerEnd = 1.19f;
        const float PopulationArrowStart = .68f, ExperienceFeedbackEnd = 1.48f;
        static readonly Color ExperienceCyan = new Color32(183, 248, 230, 255);

        readonly struct ExperienceReadout
        {
            public readonly int Level, XP, RequiredXP, Capacity;
            public bool MaxLevel => RequiredXP == 0;
            public float Progress => MaxLevel ? 1 : Mathf.Clamp01((float)XP / RequiredXP);
            public string ExperienceText => MaxLevel ? "已满级" : $"{XP}/{RequiredXP}";

            public ExperienceReadout(ShopTrialModel shop)
            {
                Level = shop.Level;
                XP = shop.XP;
                RequiredXP = shop.NextLevelXP;
                Capacity = shop.PopulationCap;
            }
        }

        FormationShopSession experienceFeedbackSession;
        FormationBattleModel experienceFeedbackModel;
        int experienceFeedbackRound, populationIncrease, populationTargetCap;
        bool animatePopulationIncrease, levelCuePending;
        double experiencePurchasedAt = double.NegativeInfinity, experienceLeveledAt = double.NegativeInfinity;
        float experienceFromProgress, levelFromProgress;
        ExperienceReadout experienceBeforeLevel;

        bool ExperienceFeedbackHere => experienceFeedbackSession != null && Session == experienceFeedbackSession &&
            Model == experienceFeedbackModel && Model != null && Model.Round == experienceFeedbackRound &&
            Model.Phase == FormationPhase.Preparation && !FormationBoardUnfoldActive && !FormationBattleOpeningActive;
        float ExperiencePurchaseAge => ExperienceFeedbackHere ? (float)(Time.unscaledTimeAsDouble - experiencePurchasedAt) : float.PositiveInfinity;
        float ExperienceLevelAge => ExperienceFeedbackHere ? (float)(Time.unscaledTimeAsDouble - experienceLeveledAt) : float.PositiveInfinity;

        static float FeedbackEase(float progress) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress));
        static float FeedbackEaseOut(float progress)
        {
            float left = 1 - Mathf.Clamp01(progress);
            return 1 - left * left * left;
        }

        float FormationExperienceProgress(ExperienceReadout actual, float levelAge, float purchaseAge)
        {
            if (levelAge < ExperienceLevelBeat)
                return Mathf.Lerp(levelFromProgress, 1, FeedbackEaseOut(levelAge / ExperienceFillSeconds));
            if (levelAge < ExperienceLevelBeat + ExperienceRollSeconds)
                return Mathf.Lerp(1, actual.Progress, FeedbackEase((levelAge - ExperienceLevelBeat) / ExperienceRollSeconds));
            if (purchaseAge < ExperienceFillSeconds &&
                experiencePurchasedAt >= experienceLeveledAt + ExperienceLevelBeat + ExperienceRollSeconds)
                return Mathf.Lerp(experienceFromProgress, actual.Progress, FeedbackEaseOut(purchaseAge / ExperienceFillSeconds));
            return actual.Progress;
        }

        void BeginFormationExperienceFeedback(ExperienceReadout before, float drawnProgress)
        {
            if (!ExperienceFeedbackHere) ClearFormationExperienceFeedback();
            experienceFeedbackSession = Session;
            experienceFeedbackModel = Model;
            experienceFeedbackRound = Model.Round;
            experiencePurchasedAt = Time.unscaledTimeAsDouble;
            experienceFromProgress = drawnProgress;
            PlayFormationExperiencePurchaseAudio();
            if (Shop.Level <= before.Level) return;

            experienceLeveledAt = experiencePurchasedAt;
            experienceBeforeLevel = before;
            levelFromProgress = drawnProgress;
            populationTargetCap = Shop.PopulationCap;
            populationIncrease = Mathf.Max(0, populationTargetCap - before.Capacity);
            animatePopulationIncrease = populationIncrease > 0 && CanEditFormationView;
            levelCuePending = true;
        }

        void TickFormationExperienceFeedback()
        {
            if (experienceFeedbackSession == null) return;
            if (!ExperienceFeedbackHere || ExperiencePurchaseAge >= ExperienceFeedbackEnd && ExperienceLevelAge >= ExperienceFeedbackEnd)
            {
                ClearFormationExperienceFeedback();
                return;
            }

            if (!soundEnabled) StopFormationExperienceAudio();
            if (!CanEditFormationView || Shop.PopulationCap != populationTargetCap) animatePopulationIncrease = false;
            if (!levelCuePending || ExperienceLevelAge < ExperienceLevelBeat) return;
            levelCuePending = false;
            PlayFormationExperienceLevelAudio();
        }

        void ClearFormationExperienceFeedback()
        {
            experienceFeedbackSession = null;
            experienceFeedbackModel = null;
            experiencePurchasedAt = experienceLeveledAt = double.NegativeInfinity;
            animatePopulationIncrease = levelCuePending = false;
            StopFormationExperienceAudio();
        }
    }
}
