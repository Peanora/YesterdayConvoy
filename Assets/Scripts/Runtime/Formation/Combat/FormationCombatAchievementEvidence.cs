using System;

namespace YesterdayConvoy
{
    [Flags]
    internal enum FormationAchievementBattleEvidence
    {
        None = 0,
        IceBreak = 1 << 0,
        EmberSkill = 1 << 1,
        ThirdHandoffSkill = 1 << 2,
        WisadelSkillOne = 1 << 3,
        WisadelSkillTwo = 1 << 4,
        WisadelSkillThree = 1 << 5,
        SteamEnteredBlueGate = 1 << 6,
        SuiChessClaw = 1 << 7,
        ResonanceSkill = 1 << 8
    }

    public sealed partial class FormationBattleModel
    {
        internal FormationAchievementBattleEvidence AchievementBattleEvidence { get; private set; }

        FormationAchievementBattleEvidence CaptureAchievementSkillEvidence(CombatState state, float ember)
        {
            var evidence = FormationAchievementBattleEvidence.None;
            if (ember > 0) evidence |= FormationAchievementBattleEvidence.EmberSkill;
            if (state.HandoffStacks >= 3) evidence |= FormationAchievementBattleEvidence.ThirdHandoffSkill;
            if (state.Spec?.Id != "WIS") return evidence;

            return evidence | (Campaign.WisadelSkill switch
            {
                1 => FormationAchievementBattleEvidence.WisadelSkillOne,
                3 => FormationAchievementBattleEvidence.WisadelSkillThree,
                _ => FormationAchievementBattleEvidence.None
            });
        }

        FormationAchievementBattleEvidence ActiveAchievementSkillEvidence(FormationActor source) =>
            activePresentationOwner == source && activePresentationContext is { CapturesCast: true } context
                ? context.AchievementEvidence : FormationAchievementBattleEvidence.None;
    }
}
