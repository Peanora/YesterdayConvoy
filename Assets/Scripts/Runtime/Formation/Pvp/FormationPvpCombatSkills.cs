using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>
    /// Symmetric PvP skill implementations for all 47 recruitable units.
    /// Multipliers are TFT-calibrated so 1-to-5 cost kits feel authentic and impactful
    /// without degenerating into 2-second PvE boss-nuke one-shots.
    /// </summary>
    public sealed partial class FormationPvpBattleModel
    {
        // Scheduled hits retain their parent action. Replay only after its last segment,
        // using the original recipients and post-mitigation health damage.
        readonly Dictionary<FormationPresentationAction, List<Action>> echoes = new();
        List<Action> echoEffects => echoes[activeAction];

        bool RecordingEcho(FormationPvpUnit source) =>
            source != null && activeAction != null && activeAction.ActorId == source.Id && echoes.ContainsKey(activeAction);

        void FinishEchoIfReady()
        {
            if (activeAction == null || !echoes.TryGetValue(activeAction, out var effects) ||
                scheduled.Any(e => e.Action == activeAction)) return;
            echoes.Remove(activeAction);
            foreach (var replay in effects) replay();
        }

        void CastPvpUnitSkill(FormationPvpUnit u, UnitRuntime rt, FormationPvpUnit target)
        {
            var team = Teams[(int)u.Side];
            float castDur = rt.ActionSeconds;
            if (u.UnitKey == "M31") castDur = Math.Max(castDur, 1.45f);
            else if (u.UnitKey == "TAL") castDur = u.TalulahCost == 5 ? 2.0f : u.TalulahCost == 4 ? 1.5f : 1.2f;
            else if (u.UnitKey == "STEAM") castDur = Math.Max(castDur, 1.85f);
            else if (u.UnitKey == "WIS" && u.WisadelSkill == 3) castDur = Math.Max(castDur, 1.55f);

            u.SkillCharge = 0f;
            u.LastActionAt = Clock;
            u.LastSkillAt = Clock;
            u.ActionUntil = Clock + castDur;
            u.NextAttackAt = Math.Max(u.NextAttackAt, u.ActionUntil + 0.12);
            u.PresentationAction = "cast";
            u.PresentationStartedAt = Clock;
            u.PresentationDuration = castDur;
            u.PresentationRate = 2f;
            rt.Casts++;
            u.SkillUses = rt.Casts;
            if (u.FirstCastAt < 0) u.FirstCastAt = Clock;
            var castAction = RecordPresentationAction(u, target, isSkill: true, isHeal: u.DamageType == "治疗", castDur, "cast");
            activeAction = castAction;
            activeImpactIndex = 0;

            // Consume BF attack-stacking AP after capturing current skill power, update CC/CF/AF items
            float atk = EffectiveAttack(u, rt);
            float starScalar = u.SkillPowerScalar;
            var carry = Units.FirstOrDefault(a => a.Id == team.CarryId && a.Alive) ?? u;

            if (HasItem(u, "CC"))
            {
                AddStack(rt, "cc_mana", 1f, 8f);
                AddStack(rt, "cc_ap", 1f, 8f);
            }
            if (HasItem(u, "CF"))
            {
                u.SkillRequired = Mathf.Max(rt.BaseMaxMana * 0.70f, u.SkillRequired - 4f);
            }
            if (HasItem(u, "AF")) AddStack(rt, "af_ap", 2f, 8f);
            if (HasItem(u, "AC")) GainMana(u, 10f);

            // Prompting / Relay synergy (提词) — prefer pre-battle chosen partner pair
            int prompt = SynergyLevel(team, "提词");
            if (prompt >= 2 && u.Tags.Contains("提词"))
            {
                FormationPvpUnit buddy = null;
                if (u.Id == team.PromptPairAId && team.PromptPairBId >= 0)
                    buddy = Units.FirstOrDefault(a => a.Id == team.PromptPairBId && a.Alive && a.SkillRequired > 0f);
                else if (u.Id == team.PromptPairBId && team.PromptPairAId >= 0)
                    buddy = Units.FirstOrDefault(a => a.Id == team.PromptPairAId && a.Alive && a.SkillRequired > 0f);
                buddy ??= Units.Where(a => a.Side == u.Side && a.Alive && a.Id != u.Id && a.SkillRequired > 0f)
                    .OrderByDescending(a => a.Id == team.CarryId ? 1 : 0)
                    .ThenByDescending(a => a.SkillCharge / a.SkillRequired)
                    .ThenBy(a => a.Id)
                    .FirstOrDefault();
                if (buddy != null) GainMana(buddy, prompt >= 6 ? 20f : prompt >= 4 ? 14f : 8f);
            }

            if (HasItem(u, "FF") && rt.Casts % 2 == 0)
                echoes[castAction] = new List<Action>();
            ExecuteUnitKit(u, rt, target, carry, atk * starScalar);

            // A marker keeps instant skills open until their cast ends. Longer multi-hit
            // skills finish when their last scheduled direct impact resolves.
            if (echoes.ContainsKey(castAction)) Schedule(castAction.EndAt, null);

            // Consume one-shot skill buffs
            rt.Stacks.Remove("bf_ap");
            rt.Buffs.Remove("ember");
            rt.Buffs.Remove("res_amp");
            rt.RevivalShieldSkillStacks = 0;
            activeAction = null;
            activeImpactIndex = 0;
        }

        void ExecuteUnitKit(FormationPvpUnit u, UnitRuntime rt, FormationPvpUnit target, FormationPvpUnit carry, float scaledAtk)
        {
            var team = Teams[(int)u.Side];
            switch (u.UnitKey)
            {
                // === 1-COST ===
                case "M03": // 游击队猎犬：斩杀撕咬
                {
                    float mult = target.Health < target.MaxHealth * 0.50f ? 2.70f : 2.15f;
                    DealNativeDamage(u, target, scaledAtk * mult, 0, isSkill: true, isArea: false);
                    break;
                }
                case "M11": // 雪怪狙击手：贯冰箭
                {
                    bool frozen = Clock < runtime[target.Id].FreezeUntil;
                    DealNativeDamage(u, target, scaledAtk * (frozen ? 2.90f : 2.15f), 0, isSkill: true, isArea: false);
                    ApplyCold(target);
                    break;
                }
                case "M17": // 游击队传令兵：双人治疗 + 主C攻速
                {
                    foreach (var ally in LowestHealthAllies(u.Side, 2, u.Position, 20f))
                        ApplyHeal(u, ally, scaledAtk * 1.60f);
                    GiveBuff(runtime[carry.Id], "messenger", .18f, 4);
                    break;
                }
                case "M21": // 宿主士兵：吸血重击
                {
                    float dealt = DealNativeDamage(u, target, scaledAtk * 2.25f, 0, isSkill: true, isArea: false);
                    ApplyHeal(u, u, dealt * 0.40f + u.MaxHealth * 0.08f);
                    break;
                }
                case "M35": // 壳海狂奔者：神经突袭 + 背后闪现
                {
                    DealNativeDamage(u, target, scaledAtk * 2.05f, 0, isSkill: true, isArea: false);
                    ApplyElement(u, target, 24f, isFire: false);
                    BlinkBehind(u, target);
                    break;
                }
                case "B01": // W：C4范围眩晕爆破
                {
                    float r = AreaRadius(u, 1.9f);
                    var foes = NearbyEnemies(u.Side, target.Position, r, 4, target);
                    for (int i = 0; i < foes.Length; i++)
                    {
                        DealNativeDamage(u, foes[i], scaledAtk * 1.85f, 0, isSkill: true, isArea: true, coverage: foes.Length);
                        ApplyStun(foes[i], 1.0);
                    }
                    if (rt.Casts >= 2)
                        Schedule(Clock + 0.35, () =>
                        {
                            if (!u.Alive) return;
                            var areaTargets = NearbyEnemies(u.Side, target.Position, r, 4);
                            foreach (var f in areaTargets)
                                DealNativeDamage(u, f, scaledAtk * 0.95f, 0, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        });
                    break;
                }
                case "B22": // 狂躁异质裂兽：4段狂躁切割 + 叠层加速
                {
                    float perHit = 0.56f + Mathf.Min(8, rt.Casts - 1) * 0.03f;
                    ScheduleMultiHit(u, target, 4, scaledAtk * perHit, 0, 0.14);
                    if (u.RiftbeastLayers >= 8)
                        Schedule(Clock + 0.62, () =>
                        {
                            if (u.Alive && target.Alive)
                                DealDamage(u, target, scaledAtk * 1.35f, 0, isSkill: true, isNative: false);
                        });
                    break;
                }

                // === 2-COST ===
                case "M12": // 雪怪术师：冰环法伤 + 冻结追加
                {
                    float r = AreaRadius(u, 2f);
                    var areaTargets = NearbyEnemies(u.Side, target.Position, r, 5, target);
                    foreach (var f in areaTargets)
                    {
                        bool frozen = Clock < runtime[f.Id].FreezeUntil;
                        DealNativeDamage(u, f, scaledAtk * (3.5f + (frozen ? 1.4f : Clock < runtime[f.Id].ColdUntil ? .6f : 0)), 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        ApplyCold(f);
                    }
                    break;
                }
                case "M13": // 雪怪凿冰人：破冰重劈
                {
                    bool frozen = Clock < runtime[target.Id].FreezeUntil;
                    DealNativeDamage(u, target, scaledAtk * (frozen ? 3.25f : 2.35f), 0, isSkill: true, isArea: false);
                    if (frozen)
                    {
                        runtime[target.Id].FreezeUntil = -100f;
                        if (SynergyLevel(team, "雪怪") >= 4 && Clock - runtime[target.Id].LastShatterAt >= 4)
                        {
                            runtime[target.Id].LastShatterAt = Clock;
                            foreach (var ally in Units.Where(a => a.Side == u.Side && a.Alive && a.Tags.Contains("雪怪")))
                                GainMana(ally, 3);
                        }
                    }
                    break;
                }
                case "M16": // 游击队狙击手：5连射
                {
                    ScheduleMultiHit(u, target, 5, scaledAtk * 0.58f, 0, 0.12);
                    break;
                }
                case "M25": // 梅菲斯特：群体治疗 + 净控
                {
                    foreach (var ally in LowestHealthAllies(u.Side, 3, u.Position, 20f))
                    {
                        ApplyHeal(u, ally, scaledAtk * 2.25f + ally.MaxHealth * 0.08f);
                        var art = runtime[ally.Id];
                        art.ColdUntil = -100f;
                        art.Buffs.Remove("slow");
                        GiveBuff(art, "heal_boost", 0.15f, 4.0);
                    }
                    break;
                }
                case "M27": // 泥岩践行者：盾击 + 护盾
                {
                    DealNativeDamage(u, target, scaledAtk * 1.95f + u.MaxHealth * 0.08f, 0, isSkill: true, isArea: false);
                    GrantShield(u, u, u.MaxHealth * 0.24f, 6.0, "m27_skill");
                    break;
                }
                case "M29": // 深池方阵战士：大盾 + 前方顺劈
                {
                    GrantShield(u, u, u.MaxHealth * 0.34f, 6.0, "m29_skill");
                    var areaTargets = NearbyEnemies(u.Side, target.Position, 1.9f, 3, target);
                    foreach (var f in areaTargets)
                        DealNativeDamage(u, f, scaledAtk * 1.85f, 0, isSkill: true, isArea: true, coverage: areaTargets.Length);
                    break;
                }
                case "M30": // 深池逐火战士：3次强化炽焰普攻
                {
                    AddStack(rt, "fireautos", 3f, 6f);
                    DealNativeDamage(u, target, scaledAtk * 1.55f, 0, isSkill: true, isArea: false);
                    ApplyElement(u, target, 24f, isFire: true);
                    break;
                }
                case "M38": // 萨卡兹术师：束缚最高攻敌方 + 易伤
                {
                    var highest = LivingEnemies(u.Side).OrderByDescending(e => e.Attack).ThenBy(e => e.Id).FirstOrDefault() ?? target;
                    ApplyStun(highest, 1.8);
                    GiveBuff(runtime[highest.Id], "vuln", 0.18f, 7.0);
                    DealNativeDamage(u, highest, scaledAtk * 1.25f, 1, isSkill: true, isArea: false);
                    break;
                }
                case "B03": // 弑君者：背刺三连斩 + 护盾
                {
                    BlinkBehind(u, target);
                    GrantShield(u, u, u.MaxHealth * 0.22f, 4.5, "b03_shield");
                    ScheduleMultiHit(u, target, 3, scaledAtk * 0.92f, 0, 0.14);
                    break;
                }
                case "B05": // 大总统汉科：照明轰击
                {
                    float r = AreaRadius(u, 2.0f);
                    var areaTargets = NearbyEnemies(u.Side, target.Position, r, 5, target);
                    foreach (var f in areaTargets)
                    {
                        DealNativeDamage(u, f, scaledAtk * 3.30f, 0, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        GiveBuff(runtime[f.Id], "illuminated", .12f, 6);
                    }
                    break;
                }

                // === 3-COST ===
                case "M18": // 游击队盾卫：嘲讽 + 大盾 + 护主C
                {
                    rt.TauntUntil = (float)(Clock + 4.5);
                    GrantShield(u, u, u.MaxHealth * 0.42f, 7.0, "m18_shield");
                    GiveBuff(runtime[carry.Id], "dr_buff", 0.18f, 7.0);
                    GiveBuff(runtime[carry.Id], "atk_buff", 0.15f, 7.0);
                    break;
                }
                case "M24": // 萨卡兹宿主百夫长：4段斩击 + 治疗
                {
                    var targets = NearbyEnemies(u.Side, target.Position, 1.9f, 3, target);
                    for (int h = 0; h < 4; h++)
                    {
                        double delay = h * 0.18;
                        bool last = h == 3;
                        Schedule(Clock + delay, () =>
                        {
                            if (!u.Alive) return;
                            bool landed = false;
                            int covered = targets.Count(t => t.Alive);
                            for (int i = 0; i < targets.Length; i++)
                                if (targets[i].Alive) landed |= DealNativeDamage(u, targets[i], scaledAtk * 0.65f, 1, isSkill: true, isArea: true, coverage: covered) > 0f;
                            if (last && landed)
                                foreach (var ally in LowestHealthAllies(u.Side, 2, u.Position, 3.2f))
                                    ApplyHeal(u, ally, scaledAtk * 1.35f + ally.MaxHealth * 0.05f);
                        });
                    }
                    break;
                }
                case "M42": // 泥岩掷能者：破盾眩晕轰炸
                {
                    float r = AreaRadius(u, 2.1f);
                    var areaTargets = NearbyEnemies(u.Side, target.Position, r, 4, target);
                    foreach (var f in areaTargets)
                    {
                        float mult = f.Shield > 1f ? 2.75f : 2.15f;
                        DealNativeDamage(u, f, scaledAtk * mult, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        ApplyStun(f, 1.1);
                    }
                    break;
                }
                case "M31": // 深池焚毁者：6段喷火
                {
                    float r = AreaRadius(u, 2.3f);
                    for (int h = 0; h < 6; h++)
                    {
                        Schedule(Clock + h * 0.22, () =>
                        {
                            if (!u.Alive) return;
                            var areaTargets = NearbyEnemies(u.Side, target.Position, r, 4);
                            foreach (var f in areaTargets)
                            {
                                DealNativeDamage(u, f, scaledAtk * 0.45f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                                ApplyElement(u, f, 14f, isFire: true);
                            }
                        });
                    }
                    break;
                }
                case "M34": // 钵海收割者：4段范围神经吸血斩
                {
                    rt.AwakeActive = true;
                    float r = AreaRadius(u, 2.2f);
                    for (int h = 0; h < 4; h++)
                    {
                        Schedule(Clock + h * 0.18, () =>
                        {
                            if (!u.Alive) return;
                            float total = 0f;
                            var areaTargets = NearbyEnemies(u.Side, u.Position, r, 4);
                            foreach (var f in areaTargets)
                            {
                                total += DealNativeDamage(u, f, scaledAtk * 0.68f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                                ApplyElement(u, f, 16f, isFire: false);
                            }
                            if (total > 0f) ApplyHeal(u, u, total * 0.22f);
                        });
                    }
                    break;
                }
                case "TAL": // 塔露拉：3/4/5费三形态火焰
                {
                    int fee = Mathf.Clamp(u.TalulahCost, 3, 5);
                    if (fee <= 3)
                    {
                        float r = AreaRadius(u, 2.2f);
                        AddVisualZone(u, target.Position, r, 6.0, "burn");
                        var areaTargets = NearbyEnemies(u.Side, target.Position, r, 4, target);
                        foreach (var f in areaTargets)
                        {
                            DealNativeDamage(u, f, scaledAtk * 2.25f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                            ApplyBurnDot(u, f, scaledAtk * 0.22f, 5.0);
                        }
                    }
                    else if (fee == 4)
                    {
                        float r = AreaRadius(u, 2.5f);
                        AddVisualZone(u, target.Position, r, 6.0, "burn");
                        for (int h = 0; h < 3; h++)
                        {
                            int seg = h;
                            Schedule(Clock + h * 0.24, () =>
                            {
                                if (!u.Alive) return;
                                activeImpactIndex = seg;
                                var areaTargets = NearbyEnemies(u.Side, target.Position, r, 5);
                                foreach (var f in areaTargets)
                                {
                                    DealNativeDamage(u, f, scaledAtk * 0.92f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                                    ApplyBurnDot(u, f, scaledAtk * 0.28f, 5.0);
                                }
                            });
                        }
                        if (u.TalulahEnhanced) GrantShield(u, u, u.MaxHealth * 0.20f, 6.0, "tal_enh");
                    }
                    else // 5-cost Fire Rain (symmetric: sweeps enemy team with front-row priority + full Fire Rain VFX!)
                    {
                        AddVisualZone(u, target.Position, 100f, 8.0, "burn");
                        for (int h = 0; h < 5; h++)
                        {
                            int seg = h;
                            Schedule(Clock + h * 0.30, () =>
                            {
                                if (!u.Alive) return;
                                activeImpactIndex = seg;
                                var enemies = LivingEnemies(u.Side)
                                    .OrderBy(e => u.Side == PvpSide.Blue ? e.Position.x : -e.Position.x)
                                    .Take(5).ToArray();
                                int dt = u.Star >= 3 ? 2 : 1;
                                float hitMult = u.Star >= 3 ? 1.15f : 0.68f;
                                for (int i = 0; i < enemies.Length; i++)
                                {
                                    DealNativeDamage(u, enemies[i], scaledAtk * hitMult, dt, isSkill: true, isArea: true, coverage: enemies.Length);
                                    ApplyBurnDot(u, enemies[i], scaledAtk * 0.30f, 6.0);
                                }
                            });
                        }
                    }
                    break;
                }
                case "B09": // 酒神：增益主C AP + 延时重放爆发
                {
                    GiveBuff(runtime[carry.Id], "ap_buff", 0.28f, 8.0);
                    GiveBuff(runtime[carry.Id], "dmg_amp", 0.16f, 8.0);
                    Schedule(Clock + 1.8, () =>
                    {
                        var t2 = SelectEnemyTarget(carry) ?? target;
                        if (u.Alive && t2 != null && t2.Alive)
                            DealDamage(u, t2, scaledAtk * 1.95f, 1, isSkill: true, isNative: false);
                    });
                    break;
                }
                case "B14": // 卡德霍：范围痛吼 + 护盾 + 召犬
                {
                    CadejoBlinks.Add(new FormationCadejoBlink
                    {
                        ActorId = u.Id,
                        From = u.Position,
                        To = target.Position,
                        Facing = u.Facing,
                        StartedAt = Clock,
                        ArrivedAt = Clock + 0.18
                    });
                    GrantShield(u, u, u.MaxHealth * 0.22f, 6.0, "b14_shield");
                    var areaTargets = NearbyEnemies(u.Side, target.Position, 2.0f, 3, target);
                    foreach (var f in areaTargets)
                        DealNativeDamage(u, f, scaledAtk * 2.10f, 0, isSkill: true, isArea: true, coverage: areaTargets.Length);
                    if (CountSummonsOf(u.Id) < 2)
                        SpawnSummon(u, "P14H", "黑流猎犬", u.Position + u.Facing * 0.6f,
                            u.MaxHealth * 0.35f, scaledAtk * 0.68f, 24f, 20f, 1.0f, 1.15f, 1.45f, Clock + 10.0);
                    break;
                }
                case "B23": // 安纳斯塔西奥：6段递增连射
                {
                    float perHit = 0.48f + Mathf.Min(6, rt.B23CastBonus) * 0.04f;
                    rt.B23CastBonus++;
                    ScheduleMultiHit(u, target, 6, scaledAtk * perHit, 0, 0.11);
                    break;
                }

                // === 4-COST ===
                case "M14": // 霜星：黑雪大范围寒冷法伤
                {
                    float r = AreaRadius(u, 2.6f);
                    AddVisualZone(u, target.Position, r, 6.0, "snow");
                    var areaTargets = NearbyEnemies(u.Side, target.Position, r, 5, target);
                    foreach (var f in areaTargets)
                    {
                        DealNativeDamage(u, f, scaledAtk * 6, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        ApplyCold(f);
                        if (rt.SecondLifeStage >= 2) Schedule(Clock + .5, () => ApplyCold(f));
                    }
                    Vector2 snow = target.Position;
                    for (int tick = 1; tick <= 6; ++tick)
                        Schedule(Clock + tick, () =>
                        {
                            if (!u.Alive) return;
                            foreach (var enemy in NearbyEnemies(u.Side, snow, r, 5))
                                DealDamage(u, enemy, scaledAtk * .55f * (OvertimeActive ? 1 + FormationPvpRules.OvertimeDamageBonus : 1), 1, true, false);
                        }, periodic: true);
                    break;
                }
                case "M28": // 泥岩：震地范围物伤 + 生命盾
                {
                    GrantShield(u, u, u.MaxHealth * 0.32f, 7.0, "m28_shield");
                    float r = AreaRadius(u, 2.2f);
                    var areaTargets = NearbyEnemies(u.Side, u.Position, r, 5, target);
                    foreach (var f in areaTargets)
                        DealNativeDamage(u, f, scaledAtk * 1.95f + u.MaxHealth * 0.10f, 0, isSkill: true, isArea: true, coverage: areaTargets.Length);
                    break;
                }
                case "M32": // 蔓德拉：护盾 + 主C增攻 + 敌方双破防
                {
                    GrantShield(u, carry, carry.MaxHealth * 0.28f, 7.0, "m32_shield");
                    foreach (var ally in LowestHealthAllies(u.Side, 2, u.Position, 20f))
                        GrantShield(u, ally, ally.MaxHealth * 0.24f, 7.0, "m32_shield");
                    GiveBuff(runtime[carry.Id], "atk_buff", 0.26f, 8.0);
                    GiveBuff(runtime[target.Id], "armor_shred", 20f, 7.0);
                    GiveBuff(runtime[target.Id], "mr_shred", 16f, 7.0);
                    break;
                }
                case "M36": // 首言者：5段泡沫神经 + 技能易伤
                {
                    float r = AreaRadius(u, 2.5f);
                    var areaTargets = NearbyEnemies(u.Side, target.Position, r, 5, target);
                    foreach (var f in areaTargets)
                    {
                        DealNativeDamage(u, f, scaledAtk * 1.65f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        ApplyElement(u, f, 26f, isFire: false);
                        GiveBuff(runtime[f.Id], "vuln", 0.22f, 7.0);
                    }
                    break;
                }
                case "B04": // 锏：8段分摊速杀
                {
                    var targets = NearbyEnemies(u.Side, target.Position, 2.2f, 3, target);
                    if (targets.Length == 0) targets = new[] { target };
                    for (int h = 0; h < 8; h++)
                    {
                        var chosen = targets[h % targets.Length];
                        Schedule(Clock + h * 0.09, () =>
                        {
                            if (!u.Alive) return;
                            var t2 = chosen.Alive ? chosen : SelectEnemyTarget(u);
                            if (t2 != null) DealNativeDamage(u, t2, scaledAtk * 0.44f, 0, isSkill: true, isArea: false);
                        });
                    }
                    break;
                }
                case "B07": // 爱布拉娜：法术灼烧易伤 + 主C护盾
                {
                    GrantShield(u, carry, carry.MaxHealth * 0.20f, 7.0, "b07_shield");
                    foreach (var f in NearbyEnemies(u.Side, target.Position, 2.4f, 2, target))
                    {
                        GiveBuff(runtime[f.Id], "vuln", 0.22f, 7.0);
                        ApplyElement(u, f, 32f, isFire: true);
                        DealNativeDamage(u, f, scaledAtk * 1.35f, 1, isSkill: true, isArea: false);
                    }
                    break;
                }
                case "B15": // 最后的圣愚：国度双破防 + 斩杀
                {
                    var cells = new List<Vector2Int>();
                    var centerCell = Vector2Int.RoundToInt(target.Position);
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int cx = centerCell.x + dx, cy = centerCell.y + dy;
                            if (cx >= 0 && cx < FormationBattleModel.Width && cy >= 0 && cy < FormationBattleModel.Height)
                                cells.Add(new Vector2Int(cx, cy));
                        }
                    AddVisualZone(u, target.Position, 1.85f, 10.0, "kingdom", cells);
                    GiveBuff(runtime[carry.Id], "dmg_amp", 0.22f, 8.0);
                    var areaTargets = NearbyEnemies(u.Side, target.Position, 2.6f, 4, target);
                    foreach (var f in areaTargets)
                    {
                        GiveBuff(runtime[f.Id], "armor_shred", 16f, 8.0);
                        GiveBuff(runtime[f.Id], "mr_shred", 16f, 8.0);
                        DealNativeDamage(u, f, scaledAtk * 1.45f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        if (f.Alive && f.Health < f.MaxHealth * 0.12f)
                            DealDamage(u, f, f.Health + 10f, 2, isSkill: true, isNative: false);
                    }
                    break;
                }
                case "B24": // 不死的黑蛇：直线火焰战壕
                {
                    float bonus = rt.SecondLifeStage >= 2 ? 1.35f : 1.0f;
                    for (int h = 0; h < 4; h++)
                        Schedule(Clock + h * 0.35, () =>
                        {
                            if (!u.Alive) return;
                            var areaTargets = NearbyEnemies(u.Side, target.Position, 2.5f, 4);
                            foreach (var f in areaTargets)
                                DealNativeDamage(u, f, scaledAtk * 0.68f * bonus, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        });
                    break;
                }
                case "B25": // 圣徒瓦列里奥：8段吸血祷告
                {
                    if (rt.Casts % 3 == 0)
                    {
                        var areaTargets = NearbyEnemies(u.Side, target.Position, AreaRadius(u, 1.8f), 3, target);
                        foreach (var f in areaTargets)
                            DealNativeDamage(u, f, scaledAtk * 4.5f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                    }
                    for (int h = 0; h < 8; h++)
                        Schedule(Clock + h * 0.11, () =>
                        {
                            if (!u.Alive) return;
                            var t2 = target.Alive ? target : SelectEnemyTarget(u);
                            if (t2 == null) return;
                            float dealt = DealNativeDamage(u, t2, scaledAtk * 1.36f, 0, isSkill: true, isArea: false);
                            ApplyHeal(u, u, dealt * .15f);
                        });
                    break;
                }
                case "B26": // 易：落子法伤 + 主C AP/回蓝 + 岁影棋势
                {
                    DealNativeDamage(u, target, scaledAtk * 1.85f, 1, isSkill: true, isArea: false);
                    GiveBuff(runtime[carry.Id], "ap_buff", 0.28f, 8.0);
                    GiveBuff(runtime[carry.Id], "yi_mana", 2.2f, 8.0);
                    if (SynergyLevel(team, "岁影") >= 2)
                        foreach (var sui in Units.Where(a => a.Side == u.Side && a.Alive && a.UnitKey == "B21"))
                            runtime[sui.Id].YiChessStacks = Math.Min(4, runtime[sui.Id].YiChessStacks + 1);
                    break;
                }
                case "STEAM": // 蒸汽骑士：重拳三连范围砸击
                {
                    GrantShield(u, u, u.MaxHealth * 0.20f, 6.0, "steam_shield");
                    for (int h = 0; h < 3; h++)
                        Schedule(Clock + h * 0.26, () =>
                        {
                            if (!u.Alive) return;
                            var areaTargets = NearbyEnemies(u.Side, target.Position, 2.1f, 3);
                            foreach (var f in areaTargets)
                                DealNativeDamage(u, f, scaledAtk * 0.92f, 0, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        });
                    break;
                }

                // === 5-COST ===
                case "M20": // 爱国者：嘲讽 + 全队护盾 + 主C增攻减伤
                {
                    rt.TauntUntil = (float)(Clock + 5.0);
                    float shieldPct = u.Star >= 3 ? 0.55f : 0.28f;
                    foreach (var ally in Units.Where(a => a.Side == u.Side && a.Alive))
                        GrantShield(u, ally, ally.MaxHealth * shieldPct, 8.0, "patriot_shield");
                    GiveBuff(runtime[carry.Id], "atk_buff", 0.25f, 8.0);
                    GiveBuff(runtime[carry.Id], "dr_buff", 0.22f, 8.0);
                    break;
                }
                case "WIS": // 维维美：军械库 S1/S2/S3
                {
                    int dt = u.Star >= 3 ? 2 : 0;
                    if (u.WisadelSkill == 1)
                    {
                        ScheduleMultiHit(u, target, 4, scaledAtk * 0.92f, dt, 0.14);
                    }
                    else if (u.WisadelSkill == 2)
                    {
                        rt.WisadelModeActive = true;
                        rt.WisadelModeUntil = Clock + 7.0;
                        GiveBuff(rt, "as_buff", 0.35f, 7.0);
                    }
                    else
                    {
                        float r = AreaRadius(u, 2.3f);
                        var parentCast = activeAction;
                        rt.WisadelChannelUntil = Clock + 4 * 0.34 + 0.35;
                        for (int s = 0; s < 4; s++)
                        {
                            int shellIdx = s;
                            double launchAt = Clock + s * 0.34;
                            double impactAt = launchAt + 0.26;
                            var shell = new FormationPresentationAction
                            {
                                Sequence = ++presentationSequence,
                                ParentSequence = parentCast?.Sequence ?? 0,
                                ProjectileOnly = true,
                                ProjectileIndex = shellIdx,
                                ActorId = u.Id,
                                TargetId = target.Id,
                                At = launchAt,
                                LaunchedAt = launchAt,
                                ContactAt = impactAt,
                                EndAt = impactAt + 0.25,
                                From = u.Position,
                                To = target.Position,
                                Skill = true,
                                Rate = 2f,
                                Animation = "Skill_3_Loop",
                                ProjectileRaiseHeight = 0.55f,
                                NativePhase = u.NativePhase
                            };
                            PresentationActions.Add(shell);
                            Schedule(impactAt, () =>
                            {
                                if (!u.Alive) return;
                                var t2 = target.Alive ? target : SelectEnemyTarget(u);
                                if (t2 == null) return;
                                shell.To = t2.Position;
                                shell.TargetId = t2.Id;
                                activeImpactIndex = shellIdx;
                                var areaTargets = NearbyEnemies(u.Side, t2.Position, r, 4, t2);
                                foreach (var f in areaTargets)
                                    DealNativeDamage(u, f, scaledAtk * 0.85f, dt, isSkill: true, isArea: true, coverage: areaTargets.Length);
                            }, shell);
                        }
                    }
                    break;
                }
                case "B08": // 万火归一：大范围高倍率法伤 + 强灼烧
                {
                    float r = AreaRadius(u, 3.0f);
                    int dt = u.Star >= 3 ? 2 : 1;
                    var areaTargets = NearbyEnemies(u.Side, target.Position, r, 6, target);
                    foreach (var f in areaTargets)
                    {
                        DealNativeDamage(u, f, scaledAtk * (u.Star >= 3 ? 3.8f : 2.45f), dt, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        ApplyBurnDot(u, f, scaledAtk * 0.38f, 6.0);
                    }
                    break;
                }
                case "B10": // 坎诺特：高额群疗 + 主C狂暴增益 + 首次施法产金
                {
                    if (rt.Casts == 1)
                        team.BattleGold += u.Star >= 3 ? 10 : u.Star == 2 ? 4 : 2;
                    foreach (var ally in LowestHealthAllies(u.Side, 3, u.Position, 20f))
                        ApplyHeal(u, ally, scaledAtk * 2.85f + ally.MaxHealth * 0.14f);
                    GiveBuff(runtime[carry.Id], "atk_buff", u.Star >= 3 ? 0.75f : 0.32f, 9.0);
                    GiveBuff(runtime[carry.Id], "as_buff", u.Star >= 3 ? 0.75f : 0.32f, 9.0);
                    GiveBuff(runtime[carry.Id], "b10_can_attack", 1f, 9.0);
                    break;
                }
                case "B11": // 巫王：主C回蓝+技能增伤 + 全体法抗削减
                {
                    GiveBuff(runtime[carry.Id], "wk_mana", 3.0f, 9.0);
                    GiveBuff(runtime[carry.Id], "ap_buff", u.Star >= 3 ? 0.90f : 0.35f, 9.0);
                    var areaTargets = LivingEnemies(u.Side).ToArray();
                    foreach (var f in areaTargets)
                    {
                        GiveBuff(runtime[f.Id], "mr_shred", u.Star >= 3 ? 40f : 20f, 9.0);
                        DealNativeDamage(u, f, scaledAtk * 1.15f, 1, isSkill: true, isArea: true, coverage: areaTargets.Length);
                    }
                    break;
                }
                case "B12": // 阿米娅炉芯终曲：多目标真实伤害
                {
                    int dt = 2;
                    float mult = u.Star >= 3 ? 3.60f : 2.30f;
                    var areaTargets = NearbyEnemies(u.Side, target.Position, AreaRadius(u, 3.2f), 5, target);
                    foreach (var f in areaTargets)
                        DealNativeDamage(u, f, scaledAtk * mult, dt, isSkill: true, isArea: true, coverage: areaTargets.Length);
                    if (u.Star >= 3) GainMana(u, 25f);
                    break;
                }
                case "B13": // 圣徒：主C高额真实附伤
                {
                    float bonus = scaledAtk * (u.Star >= 3 ? 1.45f : 0.62f);
                    GiveBuff(runtime[carry.Id], "saint_bonus", bonus, 9.0);
                    GrantShield(u, carry, carry.MaxHealth * 0.18f, 6.0, "saint_shield");
                    break;
                }
                case "B21": // 岁界园版：落爪重击 + 撼山河三连震 + 画中天地减伤 + 岁影回蓝
                {
                    int usedChess = rt.YiChessStacks;
                    float chessBonus = 1f + usedChess * 0.25f;
                    rt.YiChessStacks = 0;
                    if (usedChess > 0 && SynergyLevel(team, "岁影") >= 2)
                        foreach (var yi in Units.Where(a => a.Side == u.Side && a.Alive && a.UnitKey == "B26"))
                            GainMana(yi, usedChess * 8f);

                    Vector2 clawCenter = rt.Casts == 1 && team.SuiCentre.HasValue ? team.SuiCentre.Value : target.Position;
                    rt.SuiManifestCenter = clawCenter;
                    rt.SuiManifestUntil = Clock + 4.5;

                    FormationSuiClawStrike strike = null;
                    if (activeAction != null)
                    {
                        strike = new FormationSuiClawStrike
                        {
                            Cast = activeAction,
                            Wave = 0,
                            LifeVersion = 0,
                            Center = clawCenter,
                            ReturnPoint = u.Position,
                            Flip = u.Side == PvpSide.Red,
                            WarningAt = Clock,
                            ImpactAt = Clock + 0.18,
                            LiftAt = Clock + 3.45,
                            Resolved = true,
                            Landed = true
                        };
                        SuiClawStrikes.Add(strike);
                    }

                    int dt = u.Star >= 3 ? 2 : 0;
                    var areaTargets = NearbyEnemies(u.Side, clawCenter, AreaRadius(u, 3.0f), 6, target);
                    foreach (var f in areaTargets)
                        DealNativeDamage(u, f, scaledAtk * 2.55f * chessBonus, dt, isSkill: true, isArea: true, coverage: areaTargets.Length);
                    for (int wave = 1; wave <= 3; wave++)
                    {
                        int w = wave;
                        double waveAt = Clock + wave * 0.9;
                        FormationSuiStomp stomp = null;
                        if (strike != null)
                        {
                            stomp = new FormationSuiStomp
                            {
                                StartAt = waveAt - 0.12,
                                EndAt = waveAt + 0.58
                            };
                            strike.Stomps.Add(stomp);
                        }
                        Schedule(waveAt, () =>
                        {
                            if (!u.Alive) return;
                            stomp?.ResolvedContacts.Add(Clock);
                            activeImpactIndex = w;
                            var areaTargets = LivingEnemies(u.Side).Take(6).ToArray();
                            foreach (var f in areaTargets)
                                DealNativeDamage(u, f, scaledAtk * 0.72f, dt, isSkill: true, isArea: true, coverage: areaTargets.Length);
                        });
                    }
                    break;
                }
                default:
                {
                    DealNativeDamage(u, target, scaledAtk * 2.0f, DamageTypeCode(u.DamageType), isSkill: true, isArea: false);
                    break;
                }
            }
        }

        void ScheduleMultiHit(FormationPvpUnit u, FormationPvpUnit initialTarget, int count, float rawPerHit, int dmgType, double spacing)
        {
            for (int h = 0; h < count; h++)
            {
                int seg = h;
                Schedule(Clock + h * spacing, () =>
                {
                    if (!u.Alive) return;
                    activeImpactIndex = seg;
                    var t = initialTarget.Alive ? initialTarget : SelectEnemyTarget(u);
                    if (t != null) DealNativeDamage(u, t, rawPerHit, dmgType, isSkill: true, isArea: false);
                });
            }
        }

        void BlinkBehind(FormationPvpUnit u, FormationPvpUnit target)
        {
            if (target == null) return;
            Vector2 dir = target.Position - u.Position;
            Vector2 step = dir.sqrMagnitude > 0.01f ? dir.normalized : u.Facing;
            u.Position = ClampBoard(target.Position + step * 0.9f);
            FaceToward(u, target.Position);
        }
    }
}
