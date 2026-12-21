using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed class FormationCommanderVisualEffect
    {
        public string Kind; // "priestess_q", "priestess_e", "theresia_q", "theresia_e", "sw999_sword", "sw999_bomb", "sw999_bean", "sw999_beam", "vertin_q", "vertin_e", "phaethon_q", "phaethon_e", "haimao_buff", "haimao_nerf", "haimao_maint"
        public Vector2 Origin;
        public Vector2 Target;
        public float Radius;
        public double StartedAt;
        public double EndsAt;
        public Color Color;
        public string Label;
    }

    public sealed class FormationCommanderNotice
    {
        public double At;
        public string Text;
        public Color Color;
    }

    public sealed partial class FormationBattleModel
    {
        const int CommanderActorId = -900001;
        const float CommanderNaturalEnergyPerSecond = 3.0f;

        readonly FormationActor commanderSourceActor = new FormationActor { Id = CommanderActorId, Name = "执棋者", ArtId = "COMMANDER" };
        readonly List<FormationCommanderVisualEffect> commanderEffects = new List<FormationCommanderVisualEffect>();
        readonly List<FormationCommanderNotice> commanderNotices = new List<FormationCommanderNotice>();
        readonly HashSet<int> commanderAnalyzedDefenders = new HashSet<int>();
        readonly HashSet<int> commanderTheresiaTriggeredAllies = new HashSet<int>();
        readonly HashSet<string> commanderGoldKeys = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<int, float> commanderStagger = new Dictionary<int, float>();
        readonly Dictionary<int, float> commanderStaggerCap = new Dictionary<int, float>();
        readonly Dictionary<int, double> commanderStaggerUntil = new Dictionary<int, double>();
        readonly List<int> sw999BoxBag = new List<int>(3);

        FormationRandom commanderRng;
        double commanderLastSkillGainAt = -10;
        double commanderLastPriestessAnalyzedGainAt = -10;
        double commanderLastVertinGainAt = -10;
        double commanderLastSw999HitGainAt = -10;
        double commanderNextPriestessMarkAt;
        double commanderNextHaimaoLogAt;
        int commanderSw999HitCounter;
        int commanderVertinCastCounter;
        int commanderHaimaoLogCount;
        int commanderGoldGrantedThisBattle;
        double commanderMaintenanceUntil;

        public FormationCommanderId CommanderId => Campaign?.SelectedCommander ?? FormationCommanderId.None;
        public FormationCommanderDefinition CommanderDef => FormationCommanderCatalog.Find(CommanderId);
        public bool HasCommander => CommanderDef != null;
        public int CommanderTier => Campaign?.CommanderTier ?? 0;
        public float CommanderEnergy { get; private set; }
        public float CommanderOverflow { get; private set; }
        public double CommanderQReadyAt { get; private set; }
        public double CommanderEReadyAt { get; private set; }
        public double CommanderQRemaining => Math.Max(0, CommanderQReadyAt - Clock);
        public double CommanderERemaining => Math.Max(0, CommanderEReadyAt - Clock);
        public float CommanderDamageDone { get; private set; }
        public bool CommanderUltimateUnlocked => HasCommander && CommanderTier >= 2;
        public bool CommanderCountdownFrozen => HasCommander && commanderMaintenanceUntil > Clock;
        public double CommanderMaintenanceRemaining => Math.Max(0, commanderMaintenanceUntil - Clock);
        public double CommanderLastCutinAt { get; private set; } = -100;
        public string CommanderLastCutinTitle { get; private set; } = string.Empty;
        public string CommanderLastCutinQuote { get; private set; } = string.Empty;
        public string CommanderLastCutinSeal { get; private set; } = string.Empty;
        public IReadOnlyList<FormationCommanderVisualEffect> CommanderEffects => commanderEffects;
        public IReadOnlyList<FormationCommanderNotice> CommanderNotices => commanderNotices;
        public IReadOnlyCollection<int> CommanderAnalyzedDefenderIds => commanderAnalyzedDefenders;

        public bool CanCastCommanderQ =>
            HasCommander && Phase == FormationPhase.Fighting &&
            CommanderEnergy + 1e-4f >= CommanderDef.QCost && Clock + 1e-6 >= CommanderQReadyAt;

        public bool CanCastCommanderE =>
            HasCommander && CommanderUltimateUnlocked && Phase == FormationPhase.Fighting &&
            CommanderEnergy + 1e-4f >= CommanderDef.ECost && Clock + 1e-6 >= CommanderEReadyAt;

        public float CommanderDefenderStaggerRatio(FormationDefender defender)
        {
            if (CommanderId != FormationCommanderId.PhaethonFairy || defender == null || !defender.Alive) return 0f;
            if (!commanderStaggerCap.TryGetValue(defender.Id, out float cap) || cap <= 0f) return 0f;
            commanderStagger.TryGetValue(defender.Id, out float cur);
            return Mathf.Clamp01(cur / cap);
        }

        public bool CommanderDefenderIsStaggered(FormationDefender defender) =>
            defender != null && commanderStaggerUntil.TryGetValue(defender.Id, out double until) && until > Clock;

        public int CommanderVertinRank(FormationFighter unit) =>
            unit != null ? Mathf.RoundToInt(Stack(unit, "vertin_rank")) : 0;

        public bool CommanderHasHotfixBuff(FormationFighter unit) => unit != null && Buff(unit, "cmd_hotfix") > 0;
        public bool CommanderHasNerfedDebuff(FormationDefender defender) => defender != null && Buff(defender, "cmd_nerfed") > 0;
        public bool CommanderHasAnalyzedMark(FormationDefender defender) => defender != null && commanderAnalyzedDefenders.Contains(defender.Id);

        void BeginCommanderBattle()
        {
            commanderEffects.Clear();
            commanderNotices.Clear();
            commanderAnalyzedDefenders.Clear();
            commanderTheresiaTriggeredAllies.Clear();
            commanderGoldKeys.Clear();
            commanderStagger.Clear();
            commanderStaggerCap.Clear();
            commanderStaggerUntil.Clear();
            sw999BoxBag.Clear();

            CommanderEnergy = 0f;
            CommanderOverflow = 0f;
            CommanderQReadyAt = 0;
            CommanderEReadyAt = 0;
            CommanderDamageDone = 0f;
            CommanderLastCutinAt = -100;
            CommanderLastCutinTitle = CommanderLastCutinQuote = CommanderLastCutinSeal = string.Empty;
            commanderLastSkillGainAt = -10;
            commanderLastPriestessAnalyzedGainAt = -10;
            commanderLastVertinGainAt = -10;
            commanderLastSw999HitGainAt = -10;
            commanderNextPriestessMarkAt = 25.0;
            commanderNextHaimaoLogAt = 15.0;
            commanderSw999HitCounter = 0;
            commanderVertinCastCounter = 0;
            commanderHaimaoLogCount = 0;
            commanderGoldGrantedThisBattle = 0;
            commanderMaintenanceUntil = 0;

            var def = CommanderDef;
            if (def == null) return;

            commanderSourceActor.Name = "执棋者 · " + def.Name;
            commanderSourceActor.ArtId = "CMD_" + def.Key.ToUpperInvariant();
            commanderSourceActor.Position = new Vector2(DeploymentColumns - 1, Height * 0.5f);
            commanderSourceActor.DamageDone = 0;
            commanderSourceActor.HealingDone = 0;
            commanderRng = new FormationRandom(unchecked((uint)Seed ^ ((uint)(Campaign.NodeIndex + 1) * 0x517cc1b7u) ^ ((uint)def.Id * 0x9e3779b9u)));

            CommanderEnergy = def.InitialEnergy;

            if (def.Id == FormationCommanderId.Priestess)
                RefreshPriestessAnalyzedMarks();

            if (def.Id == FormationCommanderId.PhaethonFairy)
            {
                foreach (var d in Defenders)
                {
                    var st = State(d);
                    float cap = st.Boss || d.HasBossHealthPhases ? 300f : st.Elite ? 180f : 100f;
                    commanderStaggerCap[d.Id] = cap;
                    commanderStagger[d.Id] = 0f;
                }
            }
        }

        void TickCommander(float dt)
        {
            var def = CommanderDef;
            if (def == null) return;

            commanderEffects.RemoveAll(e => e.EndsAt <= Clock);
            commanderNotices.RemoveAll(n => Clock - n.At > 5.0);

            if (Phase == FormationPhase.Fighting)
                GainCommanderEnergy(CommanderNaturalEnergyPerSecond * dt);

            if (def.Id == FormationCommanderId.Priestess && Phase == FormationPhase.Fighting && Clock + 1e-6 >= commanderNextPriestessMarkAt)
            {
                commanderNextPriestessMarkAt += 25.0;
                RefreshPriestessAnalyzedMarks();
            }

            if (def.Id == FormationCommanderId.Haimao && Phase == FormationPhase.Fighting && commanderHaimaoLogCount < 3 && Clock + 1e-6 >= commanderNextHaimaoLogAt)
            {
                commanderNextHaimaoLogAt += 15.0;
                TriggerHaimaoScheduleLog();
            }

            // Refresh defender intervals modified by commander slows
            foreach (var d in Defenders)
            {
                if (!d.Alive) continue;
                var st = State(d);
                if (st.BaseInterval > 0f)
                {
                    float slow = CommanderDefenderAttackSlow(d);
                    d.Interval = st.BaseInterval / Mathf.Clamp(1f - slow, 0.25f, 1.5f);
                }
            }
        }

        internal void GainCommanderEnergy(float amount)
        {
            var def = CommanderDef;
            if (def == null || amount <= 0f) return;
            float room = Mathf.Max(0f, def.MaxEnergy - CommanderEnergy);
            float baseAdd = Mathf.Min(room, amount);
            CommanderEnergy += baseAdd;
            float leftover = amount - baseAdd;
            if (leftover > 0f && def.OverflowCap > 0f)
                CommanderOverflow = Mathf.Min(def.OverflowCap, CommanderOverflow + leftover);
        }

        internal float CommanderBaseAttack()
        {
            int plane = Campaign?.CurrentNode.Plane ?? 1;
            float planeFloor = plane >= 3 ? 620f : plane == 2 ? 410f : 240f;
            float softCap = plane >= 3 ? 1650f : plane == 2 ? 1150f : 720f;
            float highest = 0f;
            foreach (var u in Units)
            {
                if (!u.Enabled) continue;
                float effectiveAtk = FiveStar(u) ? Mathf.Min(u.Attack, softCap) : u.Attack;
                if (effectiveAtk > highest) highest = effectiveAtk;
            }
            return Mathf.Clamp(Mathf.Max(highest, planeFloor), planeFloor, softCap);
        }

        float CommanderPassiveAllyDamageAmp()
        {
            if (CommanderId != FormationCommanderId.SilverWolf999) return 0f;
            float totalMmr = Mathf.Min(160f, CommanderEnergy + CommanderOverflow);
            int steps = Mathf.FloorToInt(totalMmr / 20f);
            return Mathf.Min(0.20f, steps * 0.025f);
        }

        float CommanderDefenderAttackSlow(FormationDefender guard)
        {
            if (!HasCommander || guard == null) return 0f;
            float slow = 0f;
            slow = Mathf.Max(slow, Buff(guard, "cmd_as_slow"));
            if (Buff(guard, "cmd_matrix_slow") > 0) slow = Mathf.Max(slow, Buff(guard, "cmd_matrix_slow"));
            if (Buff(guard, "cmd_nerfed_as") > 0) slow = Mathf.Max(slow, Buff(guard, "cmd_nerfed_as"));
            if (Buff(guard, "cmd_maint_boss") > 0) slow = Mathf.Max(slow, Buff(guard, "cmd_maint_boss"));
            return Mathf.Min(0.75f, slow);
        }

        bool CommanderBlocksDefenderAction(FormationDefender guard)
        {
            if (!HasCommander || guard == null) return false;
            bool isBoss = State(guard).Boss || guard.HasBossHealthPhases;
            if (!isBoss && Buff(guard, "cmd_disconnect") > 0) return true;
            return false;
        }

        bool CommanderSilencesDefender(FormationDefender guard)
        {
            if (!HasCommander || guard == null) return false;
            bool isBoss = State(guard).Boss || guard.HasBossHealthPhases;
            return !isBoss && Buff(guard, "cmd_silence") > 0;
        }

        float CommanderDefenderArmorDelta(FormationActor target)
        {
            if (!HasCommander || !(target is FormationDefender d)) return 0f;
            float delta = 0f;
            if (commanderAnalyzedDefenders.Contains(d.Id)) delta -= d.Armor * 0.15f;
            float pct = Buff(d, "cmd_armor_pct");
            if (pct > 0f) delta -= d.Armor * pct;
            float flat = Buff(d, "cmd_flat_armor");
            if (flat != 0f) delta += flat;
            return delta;
        }

        float CommanderDefenderMrDelta(FormationActor target)
        {
            if (!HasCommander || !(target is FormationDefender d)) return 0f;
            float delta = 0f;
            if (commanderAnalyzedDefenders.Contains(d.Id)) delta -= 15f;
            delta += Buff(d, "cmd_mr");
            return delta;
        }

        float CommanderTargetVulnerability(FormationActor target)
        {
            if (!HasCommander || target == null) return 0f;
            float vuln = Buff(target, "cmd_vuln");
            if (target is FormationDefender d && Buff(d, "cmd_matrix_vuln") > 0f)
                vuln += Buff(d, "cmd_matrix_vuln");
            return vuln;
        }

        float CommanderSourceDamageMultiplier(FormationActor source)
        {
            if (!HasCommander || source == null) return 1f;
            float mult = 1f;
            if (source is FormationFighter)
                mult += CommanderPassiveAllyDamageAmp() + Buff(source, "cmd_dmg");
            else if (source is FormationDefender)
                mult *= Mathf.Clamp(1f - Buff(source, "cmd_atk_down"), 0.25f, 1.5f);
            return mult;
        }

        float CommanderExtraPenetration(FormationActor source) =>
            HasCommander && source is FormationFighter ? Buff(source, "cmd_pen") : 0f;

        bool TryCommanderPreventLethal(FormationFighter target)
        {
            if (!HasCommander || target == null || target.Health > 0 || Summons.Contains(target) || IsHiddenDriver(target)) return false;
            if (Buff(target, "theresia_aegis") <= 0f) return false;
            State(target).Buffs.Remove("theresia_aegis");
            target.Health = 1f;
            Shield(commanderSourceActor, target, target.MaxHealth * 0.35f, 5.0, "theresia_aegis_shield");
            PushCommanderNotice($"特蕾西娅 · 织梦护佑触发：{target.Name} 免疫致命伤", CommanderDef.AccentColor);
            BattleEvents.Add($"{Clock:0.00}:执棋者:织梦免死:{target.Instance}");
            return true;
        }

        void OnCommanderAllyEnteredRevivalOrPhase(FormationFighter unit)
        {
            if (CommanderId != FormationCommanderId.Theresia || unit == null || Summons.Contains(unit)) return;
            if (!commanderTheresiaTriggeredAllies.Add(unit.Id)) return;
            GainCommanderEnergy(12f);
            foreach (var ally in Units.Where(u => u.Enabled && u.Alive))
            {
                CombatHeal(commanderSourceActor, ally, ally.MaxHealth * 0.08f, false, false);
                Shield(commanderSourceActor, ally, ally.MaxHealth * 0.10f, 6.0, "theresia_passive");
            }
            BattleEvents.Add($"{Clock:0.00}:执棋者:特蕾西娅被动:{unit.Instance}");
        }

        void OnCommanderDefenderKilled(FormationActor dead)
        {
            if (!HasCommander || !(dead is FormationDefender d)) return;
            if (Campaign?.CurrentNode.Kind == "奖励") return;
            if (!State(d).InitialGuard) return;
            GainCommanderEnergy(4f);
            commanderAnalyzedDefenders.Remove(d.Id);
        }

        void OnCommanderAllyNativeHit(FormationFighter source, FormationDefender[] victims, bool skill, float totalDamage)
        {
            if (!HasCommander || source == null || victims == null || victims.Length == 0) return;

            if (CommanderId == FormationCommanderId.Priestess && skill && Clock - commanderLastPriestessAnalyzedGainAt >= 2.0)
            {
                if (victims.Any(v => commanderAnalyzedDefenders.Contains(v.Id)))
                {
                    commanderLastPriestessAnalyzedGainAt = Clock;
                    GainCommanderEnergy(4f);
                }
            }

            if (CommanderId == FormationCommanderId.SilverWolf999)
            {
                commanderSw999HitCounter += victims.Length;
                if (commanderSw999HitCounter >= 18 && Clock - commanderLastSw999HitGainAt >= 2.0)
                {
                    commanderSw999HitCounter -= 18;
                    commanderLastSw999HitGainAt = Clock;
                    GainCommanderEnergy(5f);
                }
            }

            if (CommanderId == FormationCommanderId.PhaethonFairy && totalDamage > 0f)
            {
                float gain = skill ? 14f : 6f;
                foreach (var v in victims)
                {
                    if (v != null && v.Alive)
                        AddPhaethonStagger(v, gain);
                }
            }
        }

        float CommanderSkillActionScale(FormationFighter unit, bool free)
        {
            if (!HasCommander || unit == null) return 1f;
            float scale = 1f;
            if (Buff(unit, "cmd_priestess_haste") > 0f) scale *= 0.75f;
            if (free && Buff(unit, "cmd_chain_fast") > 0f)
            {
                State(unit).Buffs.Remove("cmd_chain_fast");
                scale *= 0.65f;
            }
            return scale;
        }

        void OnCommanderAllyMainSkillStart(FormationFighter unit, FormationDefender target, bool free, ref float actionDuration, ref float skillBonus)
        {
            if (!HasCommander || unit == null || Summons.Contains(unit)) return;

            if (!free && Clock - commanderLastSkillGainAt >= 0.5)
            {
                commanderLastSkillGainAt = Clock;
                GainCommanderEnergy(2f);
            }

            // Vertin passive: every 2 native main skills -> +20 Moxie (3s ICD)
            if (CommanderId == FormationCommanderId.Vertin && !free)
            {
                commanderVertinCastCounter++;
                if (commanderVertinCastCounter >= 2 && Clock - commanderLastVertinGainAt >= 3.0)
                {
                    commanderVertinCastCounter -= 2;
                    commanderLastVertinGainAt = Clock;
                    GainCommanderEnergy(20f);
                }
            }

            // Vertin [Q] Rank II / III enhancement consumed on this main skill
            int rank = CommanderVertinRank(unit);
            if (rank > 0)
            {
                State(unit).Stacks["vertin_rank"] = 0;
                if (rank >= 2)
                {
                    skillBonus *= 1.85f;
                    // Schedule bonus 30% true damage follow-up on primary target
                    if (target != null && target.Alive)
                    {
                        var capturedTarget = target;
                        float bonusRaw = unit.Attack * Power(unit) * 1.15f;
                        Schedule(Clock + Math.Max(0.2, actionDuration * 0.65), () =>
                        {
                            if (capturedTarget.Alive)
                                DealCommanderDamage(capturedTarget, bonusRaw, 2);
                        });
                    }
                    PushCommanderNotice($"维尔汀 · 三阶神秘术爆发：{unit.Name}", CommanderDef.AccentColor);
                }
                else
                {
                    skillBonus *= 1.35f;
                    if (target != null && target.Alive)
                    {
                        GiveBuff(target, "cmd_flat_armor", -20f, 6.0);
                        GiveBuff(target, "cmd_mr", -20f, 6.0);
                    }
                    PushCommanderNotice($"维尔汀 · 二阶神秘术增幅：{unit.Name}", CommanderDef.AccentColor);
                }
            }

            // Theresia [E] golden memory echo: 0.5s after skill ends, replay 65% (85% at T3) burst
            if (!free && Buff(unit, "theresia_echo") > 0f)
            {
                State(unit).Buffs.Remove("theresia_echo");
                float echoRatio = CommanderTier >= 3 ? 0.85f : 0.65f;
                var capturedUnit = unit;
                var capturedTarget = target;
                double fireAt = Clock + actionDuration + 0.5;
                Schedule(fireAt, () =>
                {
                    if (Phase != FormationPhase.Fighting) return;
                    var focus = (capturedTarget != null && capturedTarget.Alive)
                        ? capturedTarget
                        : Defenders.Where(d => d.Alive).OrderBy(d => (d.Position - capturedUnit.Position).sqrMagnitude).FirstOrDefault();
                    if (focus == null) return;
                    float recorded = Stack(capturedUnit, "last_skill_raw");
                    float echoRaw = Mathf.Max(recorded * echoRatio, CommanderBaseAttack() * 2.2f * echoRatio);
                    var splash = Nearby(focus.Position, 2.2f, 4, focus);
                    foreach (var d in splash)
                        DealCommanderDamage(d, echoRaw / Math.Max(1, splash.Length) * (d == focus ? 1.25f : 0.85f), 1);
                    AddCommanderEffect("theresia_e", capturedUnit.Position, focus.Position, 2.2f, 1.0, CommanderDef.AccentColor, "文明回响");
                    PushCommanderNotice($"特蕾西娅 · 金色虚影重演：{capturedUnit.Name}", CommanderDef.AccentColor);
                });
            }
        }

        // ==================== Manual Cast Entry Points ====================

        public bool TryCastCommanderQ(Vector2 targetCell, int targetActorId = -1)
        {
            var def = CommanderDef;
            if (!CanCastCommanderQ || def == null) return false;

            bool ok = def.Id switch
            {
                FormationCommanderId.Priestess => CastPriestessQ(targetCell),
                FormationCommanderId.Theresia => CastTheresiaQ(targetCell, targetActorId),
                FormationCommanderId.SilverWolf999 => CastSilverWolfQ(targetCell),
                FormationCommanderId.Vertin => CastVertinQ(targetCell, targetActorId),
                FormationCommanderId.PhaethonFairy => CastPhaethonQ(targetCell),
                FormationCommanderId.Haimao => CastHaimaoQ(targetCell, targetActorId),
                _ => false
            };

            if (!ok) return false;
            CommanderEnergy = Mathf.Max(0f, CommanderEnergy - def.QCost);
            CommanderQReadyAt = Clock + def.QCooldown;
            BattleEvents.Add($"{Clock:0.00}:执棋者Q:{def.Key}");
            return true;
        }

        public bool TryCastCommanderE(Vector2 targetCell, int targetActorId = -1)
        {
            var def = CommanderDef;
            if (!CanCastCommanderE || def == null) return false;

            float overflowSpent = CommanderOverflow;
            bool ok = def.Id switch
            {
                FormationCommanderId.Priestess => CastPriestessE(targetCell, targetActorId),
                FormationCommanderId.Theresia => CastTheresiaE(targetCell, targetActorId),
                FormationCommanderId.SilverWolf999 => CastSilverWolfE(overflowSpent),
                FormationCommanderId.Vertin => CastVertinE(),
                FormationCommanderId.PhaethonFairy => CastPhaethonE(targetCell, targetActorId),
                FormationCommanderId.Haimao => CastHaimaoE(),
                _ => false
            };

            if (!ok) return false;
            CommanderEnergy = Mathf.Max(0f, CommanderEnergy - def.ECost);
            if (def.Id == FormationCommanderId.SilverWolf999) CommanderOverflow = 0f;
            CommanderEReadyAt = Clock + def.ECooldown;
            CommanderLastCutinAt = Clock;
            CommanderLastCutinTitle = def.ECutinTitle;
            CommanderLastCutinQuote = def.Quote;
            CommanderLastCutinSeal = def.Id == FormationCommanderId.Haimao && CommanderTier >= 3 ? "HOTFIX 5.0s" : def.SealText;
            BattleEvents.Add($"{Clock:0.00}:执棋者E:{def.Key}");
            return true;
        }

        // ==================== 1. Priestess ====================

        void RefreshPriestessAnalyzedMarks()
        {
            commanderAnalyzedDefenders.Clear();
            int cap = CommanderTier >= 3 ? 2 : 1;
            var targets = Defenders.Where(d => d.Alive)
                .OrderByDescending(d => (State(d).Boss || d.HasBossHealthPhases) ? 3 : State(d).Elite ? 2 : 1)
                .ThenByDescending(d => d.MaxHealth)
                .Take(cap);
            foreach (var d in targets) commanderAnalyzedDefenders.Add(d.Id);
        }

        bool CastPriestessQ(Vector2 center)
        {
            float radius = CommanderTier >= 3 ? 3.2f : 2.5f;
            foreach (var d in Nearby(center, radius, 99))
            {
                GiveBuff(d, "cmd_matrix_slow", 0.25f, 6.0);
                GiveBuff(d, "cmd_matrix_vuln", commanderAnalyzedDefenders.Contains(d.Id) ? 0.25f : 0.18f, 6.0);
            }
            int allyCap = CommanderTier >= 3 ? 2 : 1;
            var allies = Units.Where(u => u.Enabled && u.Alive && Vector2.Distance(u.Position, center) <= radius + 0.6f)
                .OrderByDescending(u => u == Carry ? 1 : 0).ThenByDescending(u => u.Attack).Take(allyCap).ToArray();
            if (allies.Length == 0 && Carry != null && Carry.Alive)
                allies = new[] { Carry };
            foreach (var ally in allies)
            {
                GainSP(ally, 6f);
                CommanderCleanseFighter(ally, elementsOnly: true);
            }
            AddCommanderEffect("priestess_q", center, center, radius, 6.0, CommanderDef.AccentColor, "菱形覆写");
            return true;
        }

        bool CastPriestessE(Vector2 center, int targetActorId)
        {
            var primary = ResolveDefenderTarget(center, targetActorId);
            if (primary == null) return false;
            Vector2 origin = primary.Position;
            var victims = Nearby(origin, 3.0f, 99, primary);
            float baseAtk = CommanderBaseAttack();

            foreach (var d in victims)
            {
                bool isBoss = State(d).Boss || d.HasBossHealthPhases;
                if (isBoss) GiveBuff(d, "cmd_as_slow", 0.35f, 4.0);
                else GiveBuff(d, "cmd_silence", 1f, 4.0);

                float mult = d == primary ? 3.5f : 2.0f;
                DealCommanderDamage(d, baseAtk * mult, 2);
                if (!isBoss && d.Alive && d.Health < d.MaxHealth * 0.12f)
                    DealCommanderDamage(d, d.Health + 10f, 2);
            }

            if (Carry != null && Carry.Alive)
            {
                GiveBuff(Carry, "cmd_pen", 0.35f, 6.0);
                GiveBuff(Carry, "cmd_priestess_haste", 1f, 6.0);
            }
            AddCommanderEffect("priestess_e", origin, origin, 3.0f, 1.4, CommanderDef.AccentColor, "信息抹除");
            return true;
        }

        // ==================== 2. Theresia ====================

        bool CastTheresiaQ(Vector2 point, int targetActorId)
        {
            var target = ResolveAllyTarget(point, targetActorId, includeReviving: true);
            if (target == null) return false;

            ApplyTheresiaWeave(target);
            if (CommanderTier >= 3)
            {
                var chain = Units.Where(u => u.Enabled && u.Alive && u != target)
                    .OrderBy(u => u.Health / Math.Max(1f, u.MaxHealth)).FirstOrDefault();
                if (chain != null) ApplyTheresiaWeave(chain);
            }
            AddCommanderEffect("theresia_q", target.Position, target.Position, 1.5f, 1.2, CommanderDef.AccentColor, "记忆织网");
            return true;
        }

        void ApplyTheresiaWeave(FormationFighter target)
        {
            if (target.Alive)
            {
                CommanderCleanseFighter(target, elementsOnly: false);
                CombatHeal(commanderSourceActor, target, target.MaxHealth * 0.35f, true, false);
                GiveBuff(target, "theresia_aegis", 1f, 5.0);
            }
            else if (target.RespawnRemaining > 0f)
            {
                var st = State(target);
                double rem = target.RespawnRemaining;
                double cut = Math.Max(3.0, rem * 0.5);
                if (st.NativePending) st.NativeReturnAt = Math.Max(Clock, st.NativeReturnAt - cut);
                else target.RebornAt = Math.Max(Clock, target.RebornAt - cut);
                target.RespawnRemaining = (float)Math.Max(0, (st.NativePending ? st.NativeReturnAt : target.RebornAt) - Clock);
                if (target.SkillRequired > 0) target.SkillCharge = Mathf.Max(target.SkillCharge, target.SkillRequired * 0.5f);
                if (target.RespawnRemaining <= 0.01f) ReturnCampaignFighter(target, immediateRecall: true);
            }
        }

        bool CastTheresiaE(Vector2 point, int targetActorId)
        {
            foreach (var ally in Units.Where(u => u.Enabled).ToArray())
            {
                if (!ally.Alive && !IsHiddenDriver(ally))
                {
                    ally.RebornAt = 0;
                    State(ally).NativePending = false;
                    ReturnCampaignFighter(ally, immediateRecall: true);
                    ally.Health = ally.MaxHealth;
                }
                if (ally.Alive)
                {
                    CombatHeal(commanderSourceActor, ally, ally.MaxHealth * 0.25f, true, false);
                    Shield(commanderSourceActor, ally, ally.MaxHealth * 0.25f, 6.0, "theresia_ult");
                }
            }

            var core = ResolveAllyTarget(point, targetActorId, includeReviving: false) ?? Carry;
            if (core != null && core.Alive)
                GiveBuff(core, "theresia_echo", 1f, 8.0);

            AddCommanderEffect("theresia_e", core?.Position ?? new Vector2(12, 4), core?.Position ?? new Vector2(12, 4), 4.0f, 1.5, CommanderDef.AccentColor, "昨日重现");
            return true;
        }

        // ==================== 3. Silver Wolf LV.999 ====================

        int DrawSilverWolfBoxKind(int? excludeKind = null)
        {
            if (sw999BoxBag.Count == 0)
            {
                sw999BoxBag.Add(0); // Sword
                sw999BoxBag.Add(1); // Bomb
                sw999BoxBag.Add(2); // Bean
                for (int i = sw999BoxBag.Count - 1; i > 0; i--)
                {
                    int j = commanderRng.Next(i + 1);
                    (sw999BoxBag[i], sw999BoxBag[j]) = (sw999BoxBag[j], sw999BoxBag[i]);
                }
            }
            int idx = 0;
            if (excludeKind.HasValue)
            {
                int alt = sw999BoxBag.FindIndex(k => k != excludeKind.Value);
                if (alt >= 0) idx = alt;
            }
            int picked = sw999BoxBag[idx];
            sw999BoxBag.RemoveAt(idx);
            return picked;
        }

        bool CastSilverWolfQ(Vector2 center)
        {
            int firstBox = DrawSilverWolfBoxKind();
            ResolveSilverWolfBox(center, firstBox, allowGold: true);

            if (CommanderTier >= 3 && commanderRng.Next(100) < 35)
            {
                int secondBox = DrawSilverWolfBoxKind(excludeKind: firstBox);
                Schedule(Clock + 0.35, () =>
                {
                    if (Phase == FormationPhase.Fighting)
                    {
                        ResolveSilverWolfBox(center, secondBox, allowGold: true);
                        PushCommanderNotice("银狼 LV.999 · 暴击双开触发！", CommanderDef.AccentColor);
                    }
                });
            }
            return true;
        }

        void ResolveSilverWolfBox(Vector2 center, int boxKind, bool allowGold)
        {
            float baseAtk = CommanderBaseAttack();
            var victims = Nearby(center, 2.5f, 99);
            if (victims.Length == 0)
                victims = Defenders.Where(d => d.Alive).OrderBy(d => (d.Position - center).sqrMagnitude).Take(3).ToArray();

            switch (boxKind)
            {
                case 0: // 像素大剑
                    foreach (var d in victims) DealCommanderDamage(d, baseAtk * 2.2f, 1);
                    var highest = victims.Where(d => d.Alive).OrderByDescending(d => d.Health).FirstOrDefault();
                    if (highest != null) DealCommanderDamage(highest, baseAtk * 1.8f, 2);
                    AddCommanderEffect("sw999_sword", center, highest?.Position ?? center, 2.5f, 1.1, new Color32(168, 128, 255, 255), "像素大剑");
                    PushCommanderNotice("银狼 LV.999 · 盲盒开出【像素大剑】", new Color32(175, 140, 255, 255));
                    break;

                case 1: // 高爆炸弹
                    foreach (var d in victims)
                    {
                        DealCommanderDamage(d, baseAtk * 2.0f, 1);
                        GiveBuff(d, "cmd_armor_pct", 0.20f, 6.0);
                        GiveBuff(d, "cmd_mr", -20f, 6.0);
                        GiveBuff(d, "cmd_vuln", 0.15f, 6.0);
                    }
                    string goldNote = "";
                    if (allowGold && TryGrantCommanderGold($"sw999_bomb_{commanderGoldGrantedThisBattle + 1}", 1, 3))
                        goldNote = " (+1 金币)";
                    AddCommanderEffect("sw999_bomb", center, center, 2.5f, 1.1, new Color32(255, 130, 88, 255), "高爆炸弹" + goldNote);
                    PushCommanderNotice("银狼 LV.999 · 盲盒开出【高爆炸弹】" + goldNote, new Color32(255, 165, 92, 255));
                    break;

                default: // 搞怪豆子
                    foreach (var d in victims)
                    {
                        DealCommanderDamage(d, baseAtk * 1.6f, 1);
                        bool isBoss = State(d).Boss || d.HasBossHealthPhases;
                        if (isBoss) GiveBuff(d, "cmd_as_slow", 0.30f, 3.0);
                        else Stun(d, 2.0f);
                    }
                    foreach (var ally in Units.Where(u => u.Enabled && u.Alive))
                    {
                        GainSP(ally, 4f);
                        GiveBuff(ally, "cmd_as", 0.20f, 5.0);
                    }
                    AddCommanderEffect("sw999_bean", center, center, 2.5f, 1.2, new Color32(94, 224, 255, 255), "搞怪豆子");
                    PushCommanderNotice("银狼 LV.999 · 盲盒开出【搞怪豆子】全队加速 +4 SP", new Color32(94, 224, 255, 255));
                    break;
            }
        }

        bool CastSilverWolfE(float overflowSpent)
        {
            if (RemainingDefenders == 0) return false;
            float baseAtk = CommanderBaseAttack();
            float overflowBonus = 1f + Mathf.Floor(overflowSpent / 10f) * 0.10f;
            float totalRaw = baseAtk * 4.2f * overflowBonus;
            const int bounces = 30;
            float perBounce = totalRaw / bounces;

            for (int i = 0; i < bounces; i++)
            {
                int idx = i;
                double fireAt = Clock + 0.05 + idx * (1.75 / bounces);
                Schedule(fireAt, () =>
                {
                    if (Phase != FormationPhase.Fighting) return;
                    var alive = Defenders.Where(d => d.Alive).ToArray();
                    if (alive.Length == 0) return;
                    var victim = alive[commanderRng.Next(alive.Length)];
                    DealCommanderDamage(victim, perBounce, 1);
                    if (idx % 3 == 0)
                        AddCommanderEffect("sw999_beam", new Vector2(DeploymentColumns, Height * 0.5f), victim.Position, 0.5f, 0.28, new Color32(165, 130, 255, 255), null);
                });
            }

            // Auto-open 2 free Loot Boxes (3 at Tier III: all 3 distinct boxes!)
            int boxCount = CommanderTier >= 3 ? 3 : 2;
            for (int b = 0; b < boxCount; b++)
            {
                int forcedKind = boxCount == 3 ? b : DrawSilverWolfBoxKind();
                double boxAt = Clock + 0.55 + b * 0.55;
                Schedule(boxAt, () =>
                {
                    if (Phase != FormationPhase.Fighting) return;
                    var alive = Defenders.Where(d => d.Alive).ToArray();
                    if (alive.Length == 0) return;
                    var pick = alive[commanderRng.Next(alive.Length)];
                    ResolveSilverWolfBox(pick.Position, forcedKind, allowGold: false);
                });
            }

            // Pro-Gamer Move finisher buff
            Schedule(Clock + 1.85, () =>
            {
                if (Phase != FormationPhase.Fighting) return;
                foreach (var ally in Units.Where(u => u.Enabled && u.Alive))
                {
                    GiveBuff(ally, "cmd_dmg", 0.15f, 6.0);
                    GiveBuff(ally, "cmd_as", 0.15f, 6.0);
                }
            });

            PushCommanderNotice(overflowSpent >= 10f
                ? $"银狼 LV.999 · 神仙模式 ON！（溢出增伤 +{(overflowBonus - 1f) * 100:0}%）"
                : "银狼 LV.999 · 神仙模式 ON！", CommanderDef.AccentColor);
            return true;
        }

        // ==================== 4. Vertin ====================

        bool CastVertinQ(Vector2 point, int targetActorId)
        {
            var target = ResolveAllyTarget(point, targetActorId, includeReviving: false);
            if (target == null) return false;
            int add = CommanderTier >= 3 && commanderRng.Next(100) < 35 ? 2 : 1;
            int before = CommanderVertinRank(target);
            int after = Mathf.Min(2, before + add);
            State(target).Stacks["vertin_rank"] = after;

            if (after >= 2)
            {
                float missingSp = Mathf.Max(0f, target.SkillRequired - target.SkillCharge);
                if (missingSp > 0f) GainSP(target, missingSp * 0.5f, attackPoint: true);
            }
            AddCommanderEffect("vertin_q", target.Position, target.Position, 1.4f, 1.1, CommanderDef.AccentColor, after >= 2 ? "III 阶" : "II 阶");
            PushCommanderNotice(add >= 2
                ? $"维尔汀 · 灵感迸发！{target.Name} 直达三阶"
                : $"维尔汀 · 律的调校：{target.Name} 升至 {(after >= 2 ? "三阶" : "二阶")}", CommanderDef.AccentColor);
            return true;
        }

        bool CastVertinE()
        {
            foreach (var d in Defenders.Where(d => d.Alive))
            {
                var st = State(d);
                st.Shields.Clear();
                d.Shield = 0f;
                GiveBuff(d, "cmd_as_slow", 0.30f, 5.0);
                d.SkillCharge = Mathf.Max(0f, d.SkillCharge - d.SkillRequired * 0.25f);
            }
            CommanderClearSnowBossTiles();

            foreach (var ally in Units.Where(u => u.Enabled && u.Alive))
            {
                CommanderCleanseFighter(ally, elementsOnly: false);
                GiveBuff(ally, "cmd_debuff_immune", 1f, 5.0);
                if (ally.SkillRequired > 0f && ally.SkillCharge < ally.SkillRequired * 0.35f)
                    ally.SkillCharge = ally.SkillRequired * 0.55f;
            }
            AddCommanderEffect("vertin_e", new Vector2(Width * 0.55f, Height * 0.5f), new Vector2(Width * 0.55f, Height * 0.5f), 8.0f, 2.2, CommanderDef.AccentColor, "暴雨将至");
            return true;
        }

        void CommanderClearSnowBossTiles()
        {
            foreach (var d in Defenders)
            {
                if (!d.IsSnowBoss || !guardKits.TryGetValue(d.Id, out var kit)) continue;
                kit.SnowTiles?.Clear();
                kit.InSnow?.Clear();
            }
            snowBossFrozen.Clear();
        }

        // ==================== 5. Phaethon & Fairy ====================

        void AddPhaethonStagger(FormationDefender defender, float amount)
        {
            if (defender == null || !defender.Alive || amount <= 0f) return;
            if (!commanderStaggerCap.TryGetValue(defender.Id, out float cap) || cap <= 0f)
            {
                var st = State(defender);
                cap = st.Boss || defender.HasBossHealthPhases ? 300f : st.Elite ? 180f : 100f;
                commanderStaggerCap[defender.Id] = cap;
            }
            if (CommanderDefenderIsStaggered(defender)) return;
            commanderStagger.TryGetValue(defender.Id, out float cur);
            cur += amount;
            if (cur >= cap)
            {
                commanderStagger[defender.Id] = 0f;
                TriggerPhaethonStagger(defender, 3.0, 0.25f);
                GainCommanderEnergy(15f);
            }
            else
                commanderStagger[defender.Id] = cur;
        }

        void TriggerPhaethonStagger(FormationDefender defender, double duration, float vuln)
        {
            commanderStaggerUntil[defender.Id] = Math.Max(commanderStaggerUntil.TryGetValue(defender.Id, out double prev) ? prev : 0, Clock + duration);
            GiveBuff(defender, "cmd_vuln", Mathf.Max(Buff(defender, "cmd_vuln"), vuln), duration);
            bool isBoss = State(defender).Boss || defender.HasBossHealthPhases;
            if (isBoss) GiveBuff(defender, "cmd_as_slow", 0.25f, duration);
            else Stun(defender, (float)duration);
        }

        bool CastPhaethonQ(Vector2 center)
        {
            float baseAtk = CommanderBaseAttack();
            var victims = Nearby(center, 2.2f, 99);
            foreach (var d in victims)
            {
                int adaptiveType = DamageAfterDefense(baseAtk, 0, d.Armor, d.MagicResistance) >=
                    DamageAfterDefense(baseAtk, 1, d.Armor, d.MagicResistance) ? 0 : 1;
                DealCommanderDamage(d, baseAtk * 1.8f, adaptiveType);
                if (!d.Alive) continue;
                if (CommanderDefenderIsStaggered(d))
                {
                    commanderStaggerUntil[d.Id] = commanderStaggerUntil[d.Id] + 1.5;
                    GiveBuff(d, "cmd_vuln", Mathf.Max(Buff(d, "cmd_vuln"), 0.25f), 2.5);
                    DealCommanderDamage(d, baseAtk * 2.2f, 2);
                }
                else
                    AddPhaethonStagger(d, 90f);
            }
            foreach (var ally in Units.Where(u => u.Enabled && u.Alive && Vector2.Distance(u.Position, center) <= 3.0f))
                GiveBuff(ally, "cmd_move", 0.25f, 4.0);

            AddCommanderEffect("phaethon_q", center, center, 2.2f, 1.0, CommanderDef.AccentColor, "电磁骇入");
            return true;
        }

        bool CastPhaethonE(Vector2 center, int targetActorId)
        {
            var primary = ResolveDefenderTarget(center, targetActorId);
            if (primary == null) return false;
            int chainCap = CommanderTier >= 3 ? 3 : 2;
            var chainAllies = Units.Where(u => u.Enabled && u.Alive && State(u).Spec != null && u.SkillRequired > 0)
                .OrderByDescending(u => u == Carry ? 2 : u.Instance == Campaign?.SecondCarryInstance ? 1 : 0)
                .ThenByDescending(u => u.Attack)
                .Take(chainCap).ToArray();

            float deepVuln = CommanderTier >= 3 && chainAllies.Length < 3 ? 0.50f : 0.35f;
            var victims = Nearby(primary.Position, 2.0f, 3, primary);
            foreach (var d in victims)
                TriggerPhaethonStagger(d, 4.5, deepVuln);

            for (int i = 0; i < chainAllies.Length; i++)
            {
                var ally = chainAllies[i];
                double delay = i * 0.22;
                Schedule(Clock + delay, () =>
                {
                    if (Phase != FormationPhase.Fighting || !ally.Alive) return;
                    var focus = primary.Alive ? primary : Defenders.Where(d => d.Alive).OrderBy(d => (d.Position - primary.Position).sqrMagnitude).FirstOrDefault();
                    if (focus == null) return;
                    GiveBuff(ally, "cmd_chain_fast", 1f, 2.0);
                    CastCampaignSkill(ally, focus, free: true);
                });
            }

            AddCommanderEffect("phaethon_e", primary.Position, primary.Position, 2.0f, 1.5, CommanderDef.AccentColor, "连携齐射");
            return true;
        }

        // ==================== 6. Haimao ====================

        void TriggerHaimaoScheduleLog()
        {
            commanderHaimaoLogCount++;
            GainCommanderEnergy(10f);
            switch (commanderHaimaoLogCount)
            {
                case 1:
                    foreach (var ally in Units.Where(u => u.Enabled && u.Alive)) GiveBuff(ally, "cmd_as", 0.08f, 999);
                    PushCommanderNotice("[Log] 优化了我方索敌手感：全队攻速 +8%", CommanderDef.AccentColor);
                    break;
                case 2:
                    foreach (var d in Defenders.Where(d => d.Alive)) { GiveBuff(d, "cmd_flat_armor", -6f, 999); GiveBuff(d, "cmd_mr", -6f, 999); }
                    PushCommanderNotice("[Log] 修复了守军过硬的问题：全体守军双抗 -6", CommanderDef.AccentColor);
                    break;
                default:
                    foreach (var ally in Units.Where(u => u.Enabled && u.Alive)) GiveBuff(ally, "cmd_move", 0.12f, 999);
                    PushCommanderNotice("[Log] 调整了移动速度：全队移速 +12%", CommanderDef.AccentColor);
                    break;
            }
        }

        bool CastHaimaoQ(Vector2 point, int targetActorId)
        {
            // Dual-target: explicit actor ID or nearest alive ally/defender to point
            FormationFighter ally = null;
            FormationDefender guard = null;
            if (targetActorId != -1)
            {
                ally = Units.FirstOrDefault(u => u.Enabled && u.Alive && u.Id == targetActorId);
                if (ally == null) guard = Defenders.FirstOrDefault(d => d.Alive && d.Id == targetActorId);
            }
            if (ally == null && guard == null)
            {
                var nearAlly = Units.Where(u => u.Enabled && u.Alive).OrderBy(u => (u.Position - point).sqrMagnitude).FirstOrDefault();
                var nearGuard = Defenders.Where(d => d.Alive).OrderBy(d => (d.Position - point).sqrMagnitude).FirstOrDefault();
                float da = nearAlly != null ? Vector2.Distance(nearAlly.Position, point) : float.MaxValue;
                float dg = nearGuard != null ? Vector2.Distance(nearGuard.Position, point) : float.MaxValue;
                if (da <= dg && da <= 2.5f) ally = nearAlly;
                else if (nearGuard != null) guard = nearGuard;
                else ally = nearAlly;
            }

            if (ally != null)
            {
                GiveBuff(ally, "cmd_attack", 0.45f, 6.0);
                GiveBuff(ally, "cmd_power", 0.45f, 6.0);
                GiveBuff(ally, "cmd_hotfix", 1f, 6.0);
                var captured = ally;
                Schedule(Clock + 6.0, () =>
                {
                    if (Phase == FormationPhase.Fighting && captured.Alive)
                    {
                        GainSP(captured, 4f);
                        PushCommanderNotice($"[紧急回滚] {captured.Name} 返还 4 SP", CommanderDef.AccentColor);
                    }
                });
                AddCommanderEffect("haimao_buff", ally.Position, ally.Position, 1.4f, 6.0, new Color32(235, 92, 68, 255), "HOTFIX +45%");
                PushCommanderNotice($"[数值笔误] {ally.Name} 攻击/能力强度 +45% (6s)", new Color32(235, 108, 78, 255));
                return true;
            }
            if (guard != null)
            {
                GiveBuff(guard, "cmd_nerfed_as", 0.35f, 5.0);
                GiveBuff(guard, "cmd_atk_down", 0.30f, 5.0);
                GiveBuff(guard, "cmd_vuln", 0.20f, 5.0);
                GiveBuff(guard, "cmd_nerfed", 1f, 5.0);
                AddCommanderEffect("haimao_nerf", guard.Position, guard.Position, 1.4f, 5.0, new Color32(165, 178, 194, 255), "NERFED");
                PushCommanderNotice($"[紧急削弱] {guard.Name} 攻速 -35% / 伤害 -30% / 受伤 +20%", new Color32(180, 194, 210, 255));
                return true;
            }
            return false;
        }

        bool CastHaimaoE()
        {
            double duration = CommanderTier >= 3 ? 5.0 : 4.0;
            commanderMaintenanceUntil = Math.Max(commanderMaintenanceUntil, Clock + duration);
            foreach (var d in Defenders.Where(d => d.Alive))
            {
                bool isBoss = State(d).Boss || d.HasBossHealthPhases;
                if (isBoss) GiveBuff(d, "cmd_maint_boss", 0.70f, duration);
                else GiveBuff(d, "cmd_disconnect", 1f, duration);
            }
            AddCommanderEffect("haimao_maint", new Vector2(Width * 0.5f, Height * 0.5f), new Vector2(Width * 0.5f, Height * 0.5f), 10f, duration, CommanderDef.AccentColor, $"停服维护 {duration:0.0}s");
            PushCommanderNotice($"[系统公告] 正在停服热更（{duration:0.0}s），关卡倒计时已暂停", CommanderDef.AccentColor);

            Schedule(Clock + duration, () =>
            {
                if (!Running) return;
                foreach (var ally in Units.Where(u => u.Enabled && u.Alive))
                {
                    CombatHeal(commanderSourceActor, ally, ally.MaxHealth * 0.20f, true, false);
                    GainSP(ally, 5f);
                }
                bool granted = TryGrantCommanderGold("haimao_maint_comp", 3, 3);
                PushCommanderNotice(granted
                    ? "[开服补偿] 全队回血 20% + 5 SP + 3 金币！"
                    : "[开服补偿] 全队回血 20% + 5 SP！", new Color32(236, 198, 118, 255));
            });
            return true;
        }

        // ==================== Shared Commander Helpers ====================

        float DealCommanderDamage(FormationDefender target, float raw, int damageType)
        {
            if (target == null || !target.Alive || raw <= 0f) return 0f;
            if (SnowBossTransitionActive(target) || SupernovaBossTransitionActive(target) || MakotoBossTransitionActive(target)) return 0f;
            if (Buff(target, "v08_invulnerable") > 0f) return 0f;

            var t = State(target);
            float armor = target.Armor + Buff(target, "mandra_armor") + Buff(target, "blast_armor") + Buff(target, "kingdom_armor") + CommanderDefenderArmorDelta(target);
            float mr = target.MagicResistance + Buff(target, "mandra_mr") + Buff(target, "blast_mr") + Buff(target, "kingdom_mr") + Buff(target, "king_mr") + Buff(target, "burn_mr") + CommanderDefenderMrDelta(target);
            if (Buff(target, "v08_king_mr") > 0) mr = -50f;

            float baseDmg = DamageAfterDefense(raw, damageType, armor, mr);
            float amp = Buff(target, "vulnerable") + (damageType == 1 ? Buff(target, "arts_vulnerable") : 0f) + CommanderTargetVulnerability(target);
            float reduction = Buff(target, "patriot_dr") + t.DamageReduction + Stack(target, "fold") * 0.008f;
            if (damageType != 2 && MakotoBossRecovering(target)) reduction += MakotoRecoveryReduction;

            float amount = Mathf.Max(1f, baseDmg * (1f + amp) * (1f - Mathf.Min(0.85f, reduction)) *
                (1f - Buff(target, "difficulty_last_defense")) * EscalationMultiplier);
            float originalAmount = amount;

            foreach (var shield in t.Shields.OrderBy(sh => sh.Until).ToArray())
            {
                float absorbed = Mathf.Min(amount, shield.Amount);
                shield.Amount -= absorbed;
                amount -= absorbed;
                if (amount <= 0f) break;
            }
            target.Shield = t.Shields.Sum(sh => Mathf.Max(0f, sh.Amount));

            float previousHealth = target.Health;
            float healthLoss = Mathf.Min(target.Health, amount);
            target.Health = Mathf.Max(0f, target.Health - healthLoss);
            target.ShieldDamageTaken += originalAmount - amount;
            target.HealthDamageTaken += healthLoss;
            CommanderDamageDone += healthLoss;
            commanderSourceActor.DamageDone += healthLoss;
            target.LastHitAt = Clock;
            if (t.InitialGuard) t.LowestHealth = Mathf.Min(t.LowestHealth, target.Health);
            CheckLastDefense(target, previousHealth);

            bool killed = target.Health <= 0f && !(BeginSnowBossTransition(target) || BeginSupernovaBossTransition(target) || BeginMakotoBossTransition(target));
            if (t.InitialGuard) Review.Contact(Clock, commanderSourceActor, target, healthLoss, killed);
            Hits.Add(new FormationHit
            {
                At = Clock,
                From = commanderSourceActor.Position,
                To = target.Position,
                FromId = CommanderActorId,
                ToId = target.Id,
                Amount = healthLoss,
                ExpectedDamage = CommanderBaseAttack(),
                Skill = true,
                Killed = killed,
                SourceArtId = commanderSourceActor.ArtId,
                DamageType = damageType,
                IsOutgoingDamage = true,
                Absorbed = amount < originalAmount - 0.001f,
                Secondary = true
            });

            if (killed)
            {
                target.Alive = false;
                target.LastDeathAt = Clock;
                target.TargetId = -1;
                if (t.InitialGuard) killedGuards++;
                DeepEmber(target);
                OnCommanderDefenderKilled(target);
            }
            return healthLoss;
        }

        bool TryGrantCommanderGold(string dedupeKey, int amount, int battleCap)
        {
            if (amount <= 0 || Campaign?.CurrentNode.Kind == "奖励") return false;
            if (commanderGoldGrantedThisBattle + amount > battleCap) return false;
            if (!commanderGoldKeys.Add(dedupeKey)) return false;
            commanderGoldGrantedThisBattle += amount;
            BattleGold += amount;
            return true;
        }

        void CommanderCleanseFighter(FormationFighter unit, bool elementsOnly)
        {
            if (unit == null) return;
            var st = State(unit);
            st.Buffs.Remove("cold");
            st.Buffs.Remove("freeze");
            st.Stacks["fire"] = 0f;
            if (!elementsOnly)
            {
                st.Buffs.Remove("stun");
                st.Buffs.Remove("silence");
                st.Buffs.Remove("heal_down");
                st.Buffs.Remove("slow");
                st.Stacks["nerve"] = 0f;
                snowBossFrozen.Remove(unit.Id);
            }
        }

        FormationFighter ResolveAllyTarget(Vector2 point, int targetActorId, bool includeReviving)
        {
            if (targetActorId != -1)
            {
                var exact = Units.FirstOrDefault(u => u.Enabled && u.Id == targetActorId && (u.Alive || (includeReviving && u.RespawnRemaining > 0f)));
                if (exact != null) return exact;
            }
            return Units.Where(u => u.Enabled && (u.Alive || (includeReviving && u.RespawnRemaining > 0f)))
                .OrderBy(u => Vector2.Distance(u.Alive ? u.Position : u.SpawnCenter, point))
                .FirstOrDefault();
        }

        FormationDefender ResolveDefenderTarget(Vector2 point, int targetActorId)
        {
            if (targetActorId != -1)
            {
                var exact = Defenders.FirstOrDefault(d => d.Alive && d.Id == targetActorId);
                if (exact != null) return exact;
            }
            return Defenders.Where(d => d.Alive)
                .OrderBy(d => Vector2.Distance(d.Position, point))
                .FirstOrDefault();
        }

        void AddCommanderEffect(string kind, Vector2 origin, Vector2 target, float radius, double duration, Color color, string label)
        {
            commanderEffects.Add(new FormationCommanderVisualEffect
            {
                Kind = kind,
                Origin = origin,
                Target = target,
                Radius = radius,
                StartedAt = Clock,
                EndsAt = Clock + duration,
                Color = color,
                Label = label
            });
        }

        void PushCommanderNotice(string text, Color color)
        {
            commanderNotices.Add(new FormationCommanderNotice { At = Clock, Text = text, Color = color });
            if (commanderNotices.Count > 4) commanderNotices.RemoveAt(0);
        }
    }
}
