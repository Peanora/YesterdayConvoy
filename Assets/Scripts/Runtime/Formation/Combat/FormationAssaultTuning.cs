using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    // Shared by the campaign, practice and the corresponding detail views. PvP has its own spells.
    internal static class FormationAssaultTuning
    {
        internal static bool Applies(bool pvp) => pvp || FormationBalanceV09.Active != FormationBalanceV09.Variant.Baseline;

        internal static string Describe(string id, string original, bool pvp = false)
        {
            if (!Applies(pvp)) return original;
            if (pvp)
            {
                switch (id)
                {
                    case "M18": return "自身或3格内友方本体首次受击时获得6技力。嘲讽4.5秒，获得42%生命护盾7秒，主C减伤18%、攻击+15%。";
                    case "B05": return "轰击半径2格内最多5名敌人，造成330%物伤，照亮6秒，受到原生普攻和主技直接伤害+12%。";
                    case "M14": return "黑雪对半径2.6格内最多5人造成600%法伤，施加寒冷。雪原持续6秒，每秒55%法伤。二阶段0.5秒后追加寒冷。";
                    case "雪怪": return "2档每第3次普攻附加寒冷，对寒冷目标增伤15%。4档主技附加寒冷，对冻结目标增伤30%，凿冰人击碎时全体雪怪回复3技力，同目标间隔4秒。6档从第2秒起每8秒全场施加寒冷。";
                    case "B21": case "画中天地": return "默认朝当前敌人落爪，可手选首轮落点。显现4.5秒，半径3格内友方本体减伤10%，首击255%，后续三波各72%。";
                    case "BD": return "首次受敌方攻击前获得14%最大生命护盾，持续6秒。每累计吸收12%最大生命的敌伤，反击120%攻击力加8%最大生命的法伤，间隔1.5秒。";
                    case "M12": return "冰环对半径2格内最多5名敌人造成350%攻击力法伤，施加4秒寒冷。命中前已寒冷追加60%，已冻结则改为追加140%。";
                }
            }
            return id switch
            {
                "M17" => "接战后每4秒治疗3.5格内生命比例最低的伤员，回复80%攻击力和目标2%最大生命。主技治疗生命比例最低的2人，各160%攻击力。主C攻速常驻+12%，施法后4秒内再+18%，重复施法刷新。",
                "M18" => "自身或3格内友方本体首次受守军攻击时，盾卫获得6技力，首轮可在近战范围外开盾。主技嘲讽5秒，获得55%最大生命护盾8秒。盾存续时，指定主C减伤20%、攻击+12%。",
                "M12" => "冰环对半径2格内最多5名守军造成350%攻击力法伤，施加4秒寒冷。命中前已寒冷的目标追加60%攻击力法伤，已冻结则改为追加140%。",
                "B05" => "照明轰击对半径2格内最多5名守军造成330%攻击力物伤。命中后照亮6秒，受到我方原生普攻和主技的直接伤害+12%。近战贴身受击时后跃1格，冷却12秒。",
                "M14" => "黑雪对半径2.6格内最多5名守军造成600%攻击力法伤，施加寒冷4秒，留下雪原6秒，每秒55%攻击力法伤。首次致命伤后4秒以80%生命进入二阶段。二阶段主技在0.5秒后再施加一次寒冷。",
                "B25" => "赎罪祷告对当前目标造成8段各136%攻击力物伤，自回实际伤害的15%。每第3次施放，追加半径1.8格内最多3名目标各450%攻击力法伤。",
                "雪怪" => "2档每第3次普攻附加4秒寒冷，对寒冷目标增伤15%。4档主技也附加寒冷，对冻结目标增伤30%。凿冰人击碎时全体雪怪回复3技力，同目标每4秒一次。6档从第2秒起每8秒全场施加寒冷。两次寒冷可冻结2秒，间隔6秒。首领保留寒冷，4档起第二次寒冷还会凝霜4秒。凝霜可触发冻结增伤和击碎，首领仍能行动。",
                "便车" => original.Replace("4人载具", "步行载具会尽量靠近目标，让近战乘客进入射程。4人载具"),
                "爆破" => original + "原生范围主技的单段只覆盖一个目标时，该段伤害额外提高25/35/45%，持续地面伤害不触发。",
                "B21" => "岁默认朝当前守军落爪，也可手选我方画境中心。显现中，落点半径3格内的友方本体减伤10%。首击造成1800%攻击力范围物伤，之后每4秒一波全场物伤，每波合计480%攻击力。三星显现至战斗结束，首击全体20000%攻击力真伤，之后每4秒5000%。",
                "画中天地" => "岁默认朝当前守军落爪。战前可手选我方合法部署格作为首轮画境中心。显现中，落点半径3格内的友方本体减伤10%。",
                "迅攻" => original.Replace("成员攻速+15/30/50%。", "成员攻速+15/30/50%。各自首次完成普攻后，额外获得15/20/25%攻速，持续6秒。"),
                "连击" => original.Replace("60/80/100/140%的同类型伤害", "75/95/115/145%的同类型伤害，物理补击忽略30%正护甲"),
                "BC" => "首次完成原生普攻，以及每第3次原生普攻时回复3自然技力。攻击回复型每次改为回复1攻击技力。",
                "BD" => "首次受守军攻击前获得14%最大生命护盾，持续6秒。护盾每累计吸收12%最大生命的敌伤，反击120%攻击力加8%最大生命的法伤，间隔1.5秒。",
                "CD" => "开场获得18%最大生命护盾，持续12秒。自身护盾每累计吸收8%最大生命的敌伤，回复2.5自然技力，冷却3秒。",
                "FF" => "每第2次主技结束时，对仍存活的原目标重演35%的直接生命伤害、基础治疗和护盾。重演不回技力，不复制控制、元素、召唤或经济效果。",
                _ => original
            };
        }
    }

    public sealed partial class FormationBattleModel
    {
        bool AssaultLoadout => Campaign != null && FormationAssaultTuning.Applies(Campaign.IsPvpMode);

        // Once only one garrison member remains, reward keeping several real attackers in play.
        // Store progress on that guard, so a summon or an earlier victim cannot donate a stack.
        internal const int EncirclementBodies = 3, EncirclementBonus = 50;
        internal bool EncirclementEnabled => AssaultLoadout && EscalationEnabled &&
            Campaign.CurrentNode.Id != "3-5" && Defenders.Exists(d => d.ExposedPost);
        internal FormationDefender LastPost => RemainingDefenders == 1 && EncirclementEnabled
            ? Defenders.Find(d => d.Alive) : null;
        internal int EncirclingCount(FormationDefender guard) => State(guard).EncirclingBodies?.Count ?? 0;
        internal double EncircledAt(FormationDefender guard) => State(guard).EncircledAt;

        bool CanEncircle(FormationFighter fighter, FormationDefender guard) =>
            guard == LastPost && IsInitialGuard(guard) && !IsBossDefender(guard) && fighter.Alive && fighter.Enabled && Units.Contains(fighter);

        void MarkEncirclement(FormationFighter fighter, FormationDefender guard)
        {
            var state = State(guard);
            if (state.EncircledAt >= 0) return;
            var bodies = state.EncirclingBodies ??= new HashSet<int>();
            if (bodies.Add(fighter.Id) && bodies.Count == EncirclementBodies) state.EncircledAt = Clock;
        }

        FormationFighter openingProtector;
        internal FormationRoleMoments RoleMoments(FormationFighter fighter) => State(fighter).Moments;

        // A nearby ally can be targeted before slow frontliners reach their own melee range.
        void OnGuardHit(FormationFighter fighter)
        {
            if (openingProtector is { Alive: true } guard && !IsMech(guard) &&
                (guard.Position - fighter.Position).sqrMagnitude <= 9f)
            {
                RoleMoments(guard).Defend = Clock;
                GainSP(guard, 6);
                openingProtector = null;
            }
            var moments = RoleMoments(fighter);
            if (moments.FirstThreat >= 0) return;
            moments.FirstThreat = Clock;
            if (!AssaultLoadout) return;
            int copies = ItemCount(fighter, "BD");
            if (copies > 0)
                Shield(fighter, fighter, fighter.MaxHealth * .14f * copies, 6, "reactive");
        }

        void ApplyArmorBreak(FormationFighter source, FormationDefender guard)
        {
            if (Buff(guard, "armorbreak") <= 0 && AssaultLoadout) State(guard).Stacks.Remove("armorbreak");
            AddStack(guard, "armorbreak", 1, 5);
            GiveBuff(guard, "armorbreak", 1, 6);
            AddStack(source, "break_hits", 1);
        }

        void GrantItemCharge(FormationActor actor, float amount, string stat, bool attack = false)
        {
            float before = actor.SkillCharge;
            GainSP(actor, amount, attack);
            AddStack(actor, stat, Mathf.Max(0, actor.SkillCharge - before));
        }

        internal IReadOnlyDictionary<string, int> WornInBattle(FormationFighter actor) => State(actor).ItemStacks;
        internal IEnumerable<string> BattleTraits(FormationFighter actor) => State(actor).Tags.Where(t => Level(t) > 0)
            .OrderByDescending(Level).ThenBy(t => t, StringComparer.Ordinal).Select(t => $"{t} {Level(t)}");

        // Describe actual changes to the unit. Repeated copies share the same trigger and one subtotal.
        internal string BattleItemResult(FormationFighter actor, string key)
        {
            float Value(string stat) => Stack(actor, stat);
            string Layers(string stat) => $"本场累计 {Value(stat):0} 层";
            string Charge(string stat) => $"触发时回复 {Value(stat):0.##} 技力";
            string Damage(string label, string count, string dealt) =>
                $"{label} {Value(count):0} 次  ·  伤害 {Value(dealt):N0}";
            var badge = FormationCampaignRun.BadgeTrait(key);
            if (badge != null) return Level(badge) > 0 ? $"激活 {badge} {Level(badge)}" : "已计入人数，未达档";
            switch (key)
            {
                case "AA": return Layers("saw");
                case "AB": return Layers("flywheel");
                case "AC": return Charge("tape_gain");
                case "AD": return $"施加破甲 {Value("break_hits"):0} 次";
                case "AE": return Layers("blooddebt");
                case "AF": return Layers("measure");
                case "BB": return Damage("追击", "magazine_count", "magazine_damage");
                case "BC": return Charge("clockwork_gain");
                case "BD": return Damage("反击", "reflect_count", "reflect_damage");
                case "BE": return $"紧急护盾 {Value("emergency") / Math.Max(1, ItemCount(actor, key)):0} 次";
                case "BF": return $"施法消耗最高 {Value("coil_peak"):0} 层";
                case "CC": return Layers("reactor");
                case "CD": return Charge("curtain_gain");
                case "CE": return Charge("medical_gain");
                case "CF": return AttackRecovery(actor) ? "只提供开场技力" : $"主技消耗降低 {Mathf.Max(0, State(actor).BaseSP - actor.SkillRequired):0.#} 点";
                case "DD": return Layers("fold");
                case "DE": return $"触发救护 {Value("rescue") / Math.Max(1, ItemCount(actor, key)):0} 次";
                case "DF": return Layers("prism");
                case "EE": return $"实际自疗 {Value("pack_healing"):N0}";
                case "EF": return Layers("furnace");
                case "FF":
                    if (Value("mirror_count") == 0) return "本场未产生重演效果";
                    if (Value("mirror_damage") > 0) return Damage("重演", "mirror_count", "mirror_damage");
                    return Value("mirror_heal") > 0 ? $"重演治疗 {Value("mirror_heal"):N0}" : $"重演增加护盾 {Value("mirror_shield"):N0}";
                default: return FormationCampaignRules.FindRecord(key)?.Effect ?? "基础属性";
            }
        }

        internal string BattleUnitHighlight(FormationFighter actor)
        {
            if (Stack(actor, "combo_count") > 0)
                return $"连击 {Stack(actor, "combo_count"):0} 次    补击伤害 {Stack(actor, "combo_damage"):N0}";
            if (State(actor).HandoffStacks > 0) return $"接力 {State(actor).HandoffStacks} 层";
            if (Stack(actor, "native_segments") > 0) return $"原生伤害段数    {Stack(actor, "native_segments"):0}";
            return $"实际治疗    {actor.HealingDone:N0}";
        }

        void ClockworkRecovery(FormationFighter fighter)
        {
            int copies = ItemCount(fighter, "BC");
            if (copies <= 0) return;
            bool attack = AttackRecovery(fighter);
            GrantItemCharge(fighter, (attack ? 1 : AssaultLoadout ? 3 : 2.5f) * copies, "clockwork_gain", attack);
        }

        void TryRushOpening(FormationFighter fighter)
        {
            if (!AssaultLoadout || Stack(fighter, "rush_open") > 0) return;
            AddStack(fighter, "rush_open", 1);
            ClockworkRecovery(fighter);
            int level = Level("迅攻");
            if (level < 2 || !Tagged(fighter, "迅攻")) return;
            GiveBuff(fighter, "rush_start", level >= 6 ? .25f : level >= 4 ? .20f : .15f, 6);
        }

        void FrostRing(FormationFighter source, FormationDefender focus)
        {
            // Read the old state. This impact's own cold must not qualify as a prior setup.
            var victims = Nearby(focus.Position, AreaRadius(source, 2), 5, focus);
            var bonus = victims.Select(d => FrozenForDamage(d) ? 1.4f : Buff(d, "cold") > 0 ? .6f : 0).ToArray();
            SkillArea(source, focus, 3.5f, 1, 2, 5);
            for (int i = 0; i < victims.Length; ++i)
            {
                var d = victims[i];
                if (!d.Alive) continue;
                if (bonus[i] > 0) CombatDamage(source, d, source.Attack * Power(source) * bonus[i], 1, true, false);
                Cold(d);
            }
        }

        void ReplayMirror(FormationFighter owner, int copies)
        {
            var state = State(owner);
            bool revised = AssaultLoadout;
            if (copies <= 0 || state.Casts % (revised ? 2 : 3) != 0) return;
            float scale = (revised ? .35f : .5f) * copies;
            float damage = 0;
            float healing = owner.HealingDone;
            float shields = 0;
            foreach (var hit in state.SkillDamage)
            {
                var guard = Defenders.FirstOrDefault(d => d.Id == hit.Key && d.Alive);
                if (guard == null || hit.Value <= 0) continue;
                // This amount has already gone through defenses, vulnerability and late pressure.
                damage += CombatDamage(owner, guard, hit.Value * scale, 2, true, false, out _, recordedLoss: revised);
            }
            foreach (var heal in state.SkillHealing)
            {
                var ally = Units.FirstOrDefault(f => f.Id == heal.Key && f.Alive);
                if (ally != null) CombatHeal(owner, ally, heal.Value * scale, true, false);
            }
            foreach (var shield in state.SkillShields)
            {
                var ally = Units.FirstOrDefault(f => f.Id == shield.Key && f.Alive);
                if (ally == null) continue;
                float before = ally.Shield;
                Shield(owner, ally, shield.Value * scale, 8, "mirror");
                shields += Mathf.Max(0, ally.Shield - before);
            }
            float healed = owner.HealingDone - healing;
            if (damage <= 0 && healed <= 0 && shields <= 0) return;
            if (state.Moments.FirstMirror < 0) state.Moments.FirstMirror = Clock;
            AddStack(owner, "mirror_count", 1);
            AddStack(owner, "mirror_damage", damage);
            AddStack(owner, "mirror_heal", healed);
            AddStack(owner, "mirror_shield", shields);
            Review.Signal(Clock, BattleSignal.Mirror, owner, null);
        }
    }
}
