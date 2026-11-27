using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleModel
    {
        readonly Dictionary<FormationDifficultyTagId, float> difficultyValues = new Dictionary<FormationDifficultyTagId, float>();
        FormationDifficultyLevel combatDifficulty = FormationDifficulty.Get(1);

        FormationTrainingBonuses CampaignTraining => Campaign != null && !Campaign.IsPractice ? Campaign.Training : default;

        void ConfigureCombatDifficulty()
        {
            difficultyValues.Clear();
            bool active = !Campaign.IsPractice && Campaign.CurrentNode.Kind is not ("奖励" or "补给");
            combatDifficulty = FormationDifficulty.Get(active ? Campaign.Difficulty : 1);
            if (active)
                foreach (var tag in Campaign.DifficultyTags) difficultyValues[tag.Id] = tag.Value;
        }

        float DifficultyValue(FormationDifficultyTagId id) => difficultyValues.TryGetValue(id, out var value) ? value : 0;

        bool IsDifficultyBody(FormationFighter fighter) => fighter.Enabled && Units.Contains(fighter) && !IsHiddenDriver(fighter);

        float DifficultyMoveFactor(FormationFighter fighter)
        {
            if (Phase != FormationPhase.Fighting || !IsDifficultyBody(fighter)) return 1;
            float opening = Clock < 8 ? DifficultyValue(FormationDifficultyTagId.SluggishStart) : 0;
            var state = State(fighter);
            float burden = Clock < state.DifficultyReturnBurdenUntil ? DifficultyValue(FormationDifficultyTagId.BurdenedReturn) : 0;
            return (1 - opening) * (1 - burden);
        }

        double DifficultyControlDuration(FormationActor actor, string key, double duration) =>
            actor is FormationDefender && !State(actor).Boss && key is ("stun" or "freeze" or "root" or "bind")
                ? duration * (1 - DifficultyValue(FormationDifficultyTagId.ControlTraining))
                : duration;

        void InitializeGuardDifficulty(FormationDefender guard)
        {
            var state = State(guard);
            state.DifficultyLastDefenseUsed = false;
            state.DifficultyOpeningAction = state.DifficultyPreviousAttackTarget = -1;
            state.DifficultyFocusedAttacks?.Clear();
            float cover = DifficultyValue(FormationDifficultyTagId.TemporaryCover);
            if (cover > 0) AddGuardShield(guard, cover, double.PositiveInfinity, "difficulty_cover");
        }

        void CheckLastDefense(FormationDefender guard, float previousHealth)
        {
            float strength = DifficultyValue(FormationDifficultyTagId.LastDefense);
            if (strength <= 0 || guard.Health <= 0 || guard.Health > guard.MaxHealth * .30f || previousHealth <= guard.Health) return;
            var state = State(guard);
            if (state.DifficultyLastDefenseUsed) return;
            state.DifficultyLastDefenseUsed = true;
            GiveBuff(guard, "difficulty_last_defense", strength, 4);
        }

        void TrackDifficultyGuardAttack(FormationDefender guard, FormationPresentationAction action, FormationActor target)
        {
            if (action.Skill || action.Heal || target == null || DifficultyValue(FormationDifficultyTagId.FocusCalibration) <= 0) return;
            var state = State(guard);
            if (target.Id == state.DifficultyPreviousAttackTarget)
                (state.DifficultyFocusedAttacks ??= new HashSet<int>()).Add(action.Sequence);
            state.DifficultyPreviousAttackTarget = target.Id;
        }

        float DifficultyIncomingIncrease(FormationDefender source, FormationFighter target, bool area, bool direct, int action)
        {
            if (difficultyValues.Count == 0) return 0;
            float increase = 0;
            if (direct)
            {
                var hit = HitPresentation(source);
                if (hit != null) action = hit.ParentSequence != 0 ? hit.ParentSequence : hit.Sequence;
                if (action != 0)
                {
                    var state = State(source);
                    float volley = DifficultyValue(FormationDifficultyTagId.OpeningVolley);
                    if (volley > 0)
                    {
                        if (state.DifficultyOpeningAction < 0) state.DifficultyOpeningAction = action;
                        if (state.DifficultyOpeningAction == action) increase += volley;
                    }
                    if (target.Id == hit?.TargetId && state.DifficultyFocusedAttacks?.Contains(action) == true)
                        increase += DifficultyValue(FormationDifficultyTagId.FocusCalibration);
                }
            }
            if (!IsDifficultyBody(target)) return 0;
            if (source.Health < source.MaxHealth * .5f) increase += DifficultyValue(FormationDifficultyTagId.HalfHealthCounterattack);
            float isolated = DifficultyValue(FormationDifficultyTagId.IsolatedPressure);
            float surrounding = area ? DifficultyValue(FormationDifficultyTagId.SurroundingFire) : 0;
            if (isolated > 0 || surrounding > 0)
            {
                int nearby = 0;
                foreach (var ally in Units)
                {
                    if (ally == target || !ally.Alive || !ally.Enabled || IsHiddenDriver(ally) ||
                        (ally.Position - target.Position).sqrMagnitude > 4) continue;
                    if (++nearby == 2) break;
                }
                if (nearby == 0) increase += isolated;
                else if (nearby >= 2) increase += surrounding;
            }
            return Mathf.Min(FormationDifficulty.IncomingDamageCap, increase);
        }
    }
}
