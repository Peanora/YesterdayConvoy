using System;
using UnityEngine;

namespace YesterdayConvoy
{
    internal enum BattleSignal
    {
        None, CarryCast, Combo, Mirror, Counter, Illuminate, Resonance, Freeze, Rime, Shatter, Ignite, Nerve, Renewal, Ember, Breach, Medic, Chain, PhaseChange
    }

    // Sparse, resolved events for the selected unit. Do not retain all hits or projectile objects.
    internal sealed class FormationRoleMoments
    {
        internal double FirstThreat = -1, FirstHit = -1, FirstHeal = -1, FirstBreak = -1;
        internal double Defend = -1, FirstCounter = -1, FirstMirror = -1;
        internal double FirstFall = -1, FirstReturn = -1, FirstPhase = -1;
        internal double PeakAt = -1;
        internal float Peak;
        internal FormationDefender FirstVictim;

        internal void Strike(double at, FormationDefender target, float loss, bool killed)
        {
            if (loss > 0 && FirstHit < 0) FirstHit = at;
            if (loss > Peak) { PeakAt = at; Peak = loss; }
            if (!killed || FirstBreak >= 0) return;
            FirstBreak = at;
            FirstVictim = target;
        }
    }

    // One presentation slot, independent of effect resolution. Entry is by actual combat event.
    internal sealed class FormationBattleReview
    {
        internal double FirstDamageAt, FirstDefeatAt, MedicDefeatAt, ClearedAt, TransitionAt, SignalAt;
        internal FormationActor FirstAttacker, Breaker, MedicBreaker;
        internal FormationDefender FirstTarget, FirstDefeat, MedicDefeat, TransitionGuard;
        internal FormationFighter GateRunner;
        internal FormationActor SignalSource, SignalTarget;
        internal BattleSignal Current;
        internal int Transitions, ChainCount, SignalCount, LongestChain, IncomingPhase;
        internal double LastDefeatAt;
        internal const double SignalDuration = 2.1;
        const double ChainWindow = 1.10;
        // The two elites can start changing phases on the very same simulation step.
        internal FormationDefender ConcurrentGuard;
        internal int ConcurrentPhase;
        internal FormationDefender PhaseGuard => Current != BattleSignal.PhaseChange ? null :
            SignalSource is FormationDefender { Alive: true } guard ? guard :
            ConcurrentGuard is { Alive: true } ? ConcurrentGuard : null;
        internal int DisplayPhase => PhaseGuard == SignalSource ? IncomingPhase : ConcurrentPhase;
        internal bool BothChanging => Current == BattleSignal.PhaseChange && SignalSource is { Alive: true } &&
            ConcurrentGuard is { Alive: true };

        internal bool SignalVisible(double at) => Current != BattleSignal.None && at - SignalAt < SignalDuration - 1e-8 &&
            (Current != BattleSignal.PhaseChange || PhaseGuard != null);

        readonly double[] previous = new double[(int)BattleSignal.PhaseChange + 1];

        internal FormationBattleReview() => Reset();

        internal void Reset()
        {
            FirstDamageAt = FirstDefeatAt = MedicDefeatAt = ClearedAt = TransitionAt = SignalAt = -1;
            FirstAttacker = Breaker = MedicBreaker = SignalSource = SignalTarget = null;
            FirstTarget = FirstDefeat = MedicDefeat = TransitionGuard = ConcurrentGuard = null;
            ConcurrentPhase = 0;
            GateRunner = null;
            Current = BattleSignal.None;
            Transitions = ChainCount = SignalCount = LongestChain = IncomingPhase = 0;
            LastDefeatAt = -10;
            Array.Clear(previous, 0, previous.Length);
        }

        internal void Contact(double at, FormationActor source, FormationDefender target, float dealt, bool killed)
        {
            // Direct commander damage uses a separate, non-deployable actor.
            if (FirstDamageAt < 0 && dealt > 0 && source != null && source is not FormationDefender)
            {
                FirstDamageAt = at;
                FirstAttacker = source;
                FirstTarget = target;
            }
            if (!killed) return;
            // 44 fixed ticks are exactly 1.10 s. Accumulating .025 in a double can put
            // the same interval just above or below that boundary late in the fight.
            ChainCount = at - LastDefeatAt <= ChainWindow + 1e-8 ? ChainCount + 1 : 1;
            LongestChain = Math.Max(LongestChain, ChainCount);
            LastDefeatAt = at;
            if (FirstDefeatAt < 0)
            {
                FirstDefeatAt = at;
                Breaker = source;
                FirstDefeat = target;
                Signal(at, BattleSignal.Breach, source, target);
            }
            if (target.Healer && MedicDefeatAt < 0)
            {
                MedicDefeatAt = at;
                MedicBreaker = source;
                MedicDefeat = target;
                Signal(at, BattleSignal.Medic, source, target);
            }
            if (ChainCount >= 2) Signal(at, BattleSignal.Chain, source, target);
        }

        static int Priority(BattleSignal kind) => kind switch
        {
            BattleSignal.PhaseChange => 6,
            BattleSignal.Chain => 5,
            BattleSignal.Medic or BattleSignal.Breach => 4,
            BattleSignal.Resonance or BattleSignal.Ember or BattleSignal.Mirror or BattleSignal.Shatter => 3,
            BattleSignal.CarryCast or BattleSignal.Freeze or BattleSignal.Rime or BattleSignal.Ignite or BattleSignal.Nerve or BattleSignal.Counter or BattleSignal.Illuminate => 2,
            _ => 1
        };

        internal void Signal(double at, BattleSignal kind, FormationActor source, FormationActor target)
        {
            if (kind == BattleSignal.PhaseChange)
            {
                TransitionAt = at;
                TransitionGuard = source as FormationDefender;
                ++Transitions;
            }
            int rank = Priority(kind);
            if (rank < 4 && previous[(int)kind] > at) return;
            bool visible = SignalVisible(at);
            if (visible && kind != BattleSignal.PhaseChange &&
                !(kind == BattleSignal.Chain && Current == BattleSignal.Chain) &&
                !(kind == BattleSignal.Medic && Current == BattleSignal.Breach) &&
                (rank <= Priority(Current) || rank < 4 && at - SignalAt < .95)) return;
            // Keep the other live elite's warning when the two overlap. The latest phase
            // always wins on the same boss, even if its preceding banner is still visible.
            var other = kind == BattleSignal.PhaseChange && visible ? PhaseGuard : null;
            if (other != null && other != source)
            {
                ConcurrentPhase = DisplayPhase;
                ConcurrentGuard = other;
            }
            else if (other == null || !BothChanging)
            {
                ConcurrentPhase = 0;
                ConcurrentGuard = null;
            }
            Current = kind;
            // The health refill can complete while the same warning is still on screen.
            IncomingPhase = kind == BattleSignal.PhaseChange && source is FormationDefender guard
                ? guard.BossHealthPhase + 1 : 0;
            SignalCount = kind == BattleSignal.Chain ? ChainCount : 0;
            SignalAt = at;
            SignalSource = source;
            SignalTarget = target;
            previous[(int)kind] = at + (rank == 1 ? 7 : 4);
        }
    }

    public sealed partial class FormationBattleModel
    {
        internal readonly FormationBattleReview Review = new();

        // A long fight should become dangerous for both sides. No changes to the opening plane,
        // practice, PvP or standalone encounters. Clock is the same one used by attack resolution.
        const int EscalationStart = 40, EscalationInterval = 20, MaxEscalationSteps = 3, EscalationIncrement = 20;
        internal static readonly string EscalationScouting =
            $"战至 {EscalationStart} / {EscalationStart + EscalationInterval} / {EscalationStart + 2 * EscalationInterval} 秒     " +
            $"双方伤害 +{EscalationIncrement}% / +{EscalationIncrement * 2}% / +{EscalationIncrement * MaxEscalationSteps}%";
        bool IsCampaignAssault => Campaign is { IsPractice: false, IsPvpMode: false, IsBossTrial: false, SynergyTrial: null };
        internal bool EscalationEnabled => IsCampaignAssault && Campaign.CurrentNode.Plane >= 2 && Campaign.CurrentNode.Kind != "奖励";
        int EscalationStep => Clock + .00001 >= EscalationStart && EscalationEnabled
                ? Math.Min(MaxEscalationSteps, 1 + (int)((Clock + .00001 - EscalationStart) / EscalationInterval))
                : 0;
        internal int EscalationPercent => EscalationStep * EscalationIncrement;
        float EscalationMultiplier => 1 + EscalationPercent * .01f;
        internal double EscalationAt => EscalationStart + (EscalationStep - 1) * EscalationInterval;
        internal bool FastExit => Phase == FormationPhase.Exiting && Review.ClearedAt >= 0 &&
            Clock - Review.ClearedAt >= .35 && TimeRemaining > 10 + 1e-6 && !CommanderCountdownFrozen;

        // The actual exit still consumes normal 25 ms simulation steps, including revives,
        // movement locks and the deadline. Never fast-forward the final ten seconds.
        internal float BattleFrameSeconds(float realSeconds, float commanderScale)
        {
            if (!FastExit || Paused || commanderScale != 1 || Speed != 1) return realSeconds * commanderScale;
            float ramp = Mathf.SmoothStep(1, 5, (float)(Clock - Review.ClearedAt - .35) / .65f);
            return Mathf.Min(realSeconds * ramp, Mathf.Max(realSeconds, (float)TimeRemaining - 10));
        }

        // Show the same rounded phase values used by the actual refill, including the odd-HP remainder.
        internal float ScoutPhaseHealth(FormationDefender guard, int phase) =>
            guard.IsMakotoBoss ? MakotoPhaseHealth(guard, phase) : guard.MaxHealth;

        internal static string IncomingThreat(FormationDefender guard, int phase)
        {
            if (guard.IsSnowBoss) return $"我方冻结 {SnowBossTransitionSeconds:0} 秒，随后持续失血";
            if (guard.IsSupernovaBoss) return $"每轮 {SupernovaShellsPerSalvo} 发，爆炸半径 {SupernovaBlastRadius:0.0} 格";
            return phase == 2 ? $"弱点伤害，每击最多命中 {MakotoThanatosTargets} 人" :
                $"物法减伤 {MakotoRecoveryReduction * 100:0}%，开始回血";
        }

        internal static string BriefThreat(FormationDefender guard, int phase)
        {
            if (guard.IsSupernovaBoss) return $"{SupernovaShellsPerSalvo} 发齐射";
            if (guard.IsSnowBoss) return $"冻结 {SnowBossTransitionSeconds:0} 秒";
            return phase == 2 ? $"弱点 {MakotoThanatosTargets} 人" : "减伤回血";
        }

        internal string ScoutPhaseThreat(FormationDefender guard, int phase)
        {
            if (guard.IsSnowBoss)
                return phase == 1
                    ? $"命中扩散雪区，持续失血。转阶段时全队冻结 {SnowBossTransitionSeconds:0} 秒。"
                    : $"开场 {SnowBossS3OpeningDamageSeconds:0} 秒持续伤害，留出治疗应对爆发。";
            if (guard.IsSupernovaBoss)
                return phase == 1
                    ? $"最多锁定 3 人，开火 {SupernovaOverloadAfter:0} 秒后过载，每轮 4 发。"
                    : $"每轮 {SupernovaShellsPerSalvo} 发，爆炸半径 {SupernovaBlastRadius:0.0} 格。分散站位降低波及。";
            return phase switch
            {
                1 => $"近身单体攻击，射程 {MakotoHumanRange:0.0} 格。让前排先接敌。",
                2 => $"攻速倍率 {MakotoThanatosAttackFrequency:0.0}，每次最多命中 {MakotoThanatosTargets} 人，造成弱点伤害。",
                _ => $"物法减伤 {MakotoRecoveryReduction * 100:0}%，最多回复 {MakotoRecoveryPulses} 次，每次 {MakotoRecoveryPerPulse(guard):0}。"
            };
        }

        internal FormationFighter LeadingBody()
        {
            FormationFighter leader = null;
            foreach (var u in Units)
                if (u.Enabled && u.Alive && (leader == null || u.Position.x > leader.Position.x)) leader = u;
            return leader;
        }
    }
}
