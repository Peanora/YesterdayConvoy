using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleModel
    {
        const int MakotoWeakPointDamage = 3;
        internal const int RiftbeastComboSPBonus = 1;
        FormationDefender[] Nearby(Vector2 point,float radius,int cap,FormationDefender preferred=null)
        {
            if(radius<=0)return preferred!=null&&preferred.Alive?new[]{preferred}:Array.Empty<FormationDefender>();
            return Defenders.Where(d=>d.Alive&&(d.Position-point).sqrMagnitude<=radius*radius)
                .OrderBy(d=>d==preferred?0:1).ThenBy(d=>(d.Position-point).sqrMagnitude).ThenBy(d=>d.Id).Take(cap).ToArray();
        }
        float NativeSegment(FormationFighter source,IEnumerable<FormationDefender> targets,float raw,int type,bool skill,float element,bool area,bool fire=true)
        {
            if(!source.Alive)return 0;var s=State(source);var victims=targets.Where(t=>t!=null&&t.Alive).ToArray();if(victims.Length==0)return 0;
            s.ActionHits++;AddStack(source,"native_segments",1);float total=0;
            bool centurion = Key(source) == "M24";
            bool landed = false;
            float mult=skill?Power(source)*Mathf.Max(1,Stack(source,"cast_multiplier")):1;
            int blast = Tagged(source, "爆破") ? Level("爆破") : 0;
            if (area && skill && blast >= 2)
            {
                mult *= 1 + (blast >= 6 ? .5f : blast >= 4 ? .3f : .15f);
                // Concentrate a native blast against an isolated target. No extra contact,
                // skill charge, or element trigger. Ongoing ground ticks use another path.
                if (AssaultLoadout && victims.Length == 1)
                    mult *= blast >= 6 ? 1.45f : blast >= 4 ? 1.35f : 1.25f;
            }
            if(!skill&&victims.Length==1&&Campaign.HasAugment("CS5"))mult*=1.12f;
            float saintExtra=Summons.Contains(source)?0:V08SaintExtra(source,skill);
            for(int i=0;i<victims.Length;i++)
            {
                var t=victims[i];
                if(blast>=6&&skill&&s.ActionHits==1){GiveBuff(t,"blast_armor",-15,6);GiveBuff(t,"blast_mr",-15,6);}
                float projectileMultiplier=GuardProjectileMultiplier(source,t,area);
                bool encircling = CanEncircle(source, t);
                float focus = encircling && EncircledAt(t) >= 0 ? 1 + EncirclementBonus * .01f : 1;
                float actual=CombatDamage(source,t,raw*HeroShieldMultiplier(source,t,skill)*mult*(skill&&area&&blast>=4&&i>0?1.15f:1)*projectileMultiplier*focus,type,skill,true,out bool targetHit);total+=actual;
                if (encircling && actual > 0 && t.Alive) MarkEncirclement(source, t);
                landed |= targetHit;
                if(skill){if(targetHit||!centurion)s.SkillTargets.Add(t.Id);AddStack(source,"last_skill_raw",actual);s.SkillDamage[t.Id]=(s.SkillDamage.TryGetValue(t.Id,out var prev)?prev:0)+actual;}
                if(element>0)Element(source,t,element,fire);
                if(Tagged(source,"海嗣")&&Level("海嗣")>=2&&seaCells.Any(c=>(source.Position-c).sqrMagnitude<=.6f*.6f))Element(source,t,Level("海嗣")>=6?15:Level("海嗣")>=4?10:6,false);
                if(Tagged(source,"深池")&&Level("深池")>=2)DeepBurn(source,t);
                if(Buff(source,"eblana_fire")>0&&s.ActionHits==1&&i==0)Element(source,t,30,true);
                if(saintExtra>0&&t.Alive)
                {
                    float loss=CombatDamage(source,t,saintExtra,Stack(source,"saint_v08")>0?2:type,skill,false);
                    if(Campaign.SynergyTrial?.IsRiftbeastTrial==true)s.TrialSaintDamage+=loss;
                }
                int afCount = ItemCount(source, "AF");
                if(skill&&afCount>0&&s.MeasuredTargets.Add(t.Id)){AddStack(source,"measure",afCount,8*afCount);AddStack(source,"af_cast_added",afCount);}
                if (skill && HasItem(source, "AD")) ApplyArmorBreak(source, t);
                if (skill && s.Spec?.Id == "B05" && targetHit && t.Alive && AssaultLoadout)
                {
                    GiveBuff(t, "illuminated", .12f, 6);
                    Review.Signal(Clock, BattleSignal.Illuminate, source, t);
                }
            }
            if((Key(source)=="B23"||Key(source)=="B25")&&Tagged(source,"伊比利亚")&&Level("伊比利亚")>=2)AddStack(source,"evidence",1,24);
            int aaCount = ItemCount(source, "AA");
            if(aaCount>0&&(int)Stack(source,"native_segments")%2==0)AddStack(source,"saw",aaCount,10*aaCount);
            if (!skill && landed && s.ActionHits == 1 && source.Alive && centurion)
                HealCenturionOrdinary(source);
            if(Key(source)=="B25")CombatHeal(source,source,total*.15f,skill,false);
            if(Key(source)=="M34"&&skill)CombatHeal(source,source,total*.15f,true,false);
            if(skill)
            {
                int acCount = ItemCount(source, "AC");
                if(acCount>0&&s.SkillSPReturned<3.5f*acCount){float n=Mathf.Min(.45f*acCount,3.5f*acCount-s.SkillSPReturned);GrantItemCharge(source,n,"tape_gain");s.SkillSPReturned+=n;}
                PromptDamage(source);
                var partner=ResonancePartner();
                if(ResonanceLeader()==source&&partner?.Alive==true&&Key(partner)=="B13"&&s.SkillBeats<6){s.SkillBeats++;Beat(source,1,true);}
            }
            int combo=Tagged(source,"连击")?Level("连击"):0;
            if(combo>=2)
            {
                s.ComboProgress++;int required=combo>=8?3:combo>=6?4:combo>=4?5:6;
                if(s.ComboProgress>=required&&s.ComboPerAction<4)
                {
                    s.ComboProgress-=required;s.ComboPerAction++;var t=FighterTarget(source);
                    if (t != null)
                    {
                        float ratio = AssaultLoadout
                            ? combo >= 8 ? 1.45f : combo >= 6 ? 1.15f : combo >= 4 ? .95f : .75f
                            : combo >= 8 ? 1.40f : combo >= 6 ? 1f : combo >= 4 ? .80f : .60f;
                        float loss = CombatDamage(source, t, source.Attack * ratio, type, skill, false, out _,
                            extraArmorIgnore: AssaultLoadout ? .30f : 0);
                        AddStack(source, "combo_count", 1);
                        AddStack(source, "combo_damage", loss);
                    }
                    bool riftbeast = s.Spec?.Id == "B22";
                    if (riftbeast) s.RiftbeastComboTriggers++;
                    if (t != null) Review.Signal(Clock, BattleSignal.Combo, source, t);
                    Beat(source, .5f, false);
                    if (combo >= 6) GainSP(source, (combo >= 8 ? 2 : 1) + (riftbeast ? RiftbeastComboSPBonus : 0));
                    int acCombo = ItemCount(source, "AC");
                    if(acCombo>0&&Stack(source,"tape_auto")<acCombo){GrantItemCharge(source,.25f*acCombo,"tape_gain");AddStack(source,"tape_auto",.25f*acCombo,acCombo);}
                }
            }
            foreach(var recorder in Units.Where(u=>u.Enabled&&Key(u)=="B09"))
            {var r=State(recorder);if(r.RecordOwner==source&&r.RecordUntil>Clock)r.RecordDamage=Mathf.Min(recorder.Attack*32,r.RecordDamage+total*.30f);}
            if (skill && total > 0) AchievementBattleEvidence |= ActiveAchievementSkillEvidence(source);
            OnCommanderAllyNativeHit(source, victims, skill, total);
            return total;
        }
        static float DamageAfterDefense(float raw, int type, float armor, float mr)
        {
            return type == 2 ? raw : type == 1 ? raw * (1 - Mathf.Clamp(mr, -50, 80) / 100)
                : Mathf.Max(1, raw - Mathf.Max(-30, armor));
        }

        float CombatDamage(FormationActor source,FormationActor target,float raw,int type,bool skill,bool native,
            bool transferred=false) => CombatDamage(source,target,raw,type,skill,native,out _,transferred);

        float CombatDamage(FormationDefender source,FormationFighter target,float raw,int type,bool skill,bool native,
            bool guardArea,bool guardPeriodic=false,int guardAction=0) =>
            CombatDamage(source,target,raw,type,skill,native,out _,guardArea:guardArea,guardPeriodic:guardPeriodic,guardAction:guardAction);

        float CombatDamage(FormationActor source,FormationActor target,float raw,int type,bool skill,bool native,
            out bool landed,bool transferred=false,bool showPeriodicDamage=false,bool guardArea=false,bool guardPeriodic=false,int guardAction=0,float extraArmorIgnore=0,bool recordedLoss=false)
        {
            landed = target != null && target.Alive && raw > 0 &&
                !(target is FormationDefender boss && (SnowBossTransitionActive(boss) || SupernovaBossTransitionActive(boss) ||
                    MakotoBossTransitionActive(boss)));
            if (!landed) return 0;
            if(Buff(target,"v08_invulnerable")>0)return 0;
            var t=State(target);var s=State(source);
            float armor=target.Armor+Buff(target,"mandra_armor")+Buff(target,"blast_armor")+Buff(target,"kingdom_armor")+CommanderDefenderArmorDelta(target);
            float breakStacks=Buff(target,"armorbreak")>0?Mathf.Min(5,Stack(target,"armorbreak")):0;
            if(breakStacks>0)armor-=breakStacks*4;
            armor-=Stack(target,"guard_corrosion_defense");
            float armorIgnore=(source is FormationFighter sf&&HasItem(sf,"AA")?Mathf.Min(.6f,Stack(source,"saw")*.03f):0f)+extraArmorIgnore+CommanderExtraPenetration(source);
            if(armorIgnore>0&&armor>0)armor*=1-Mathf.Min(.75f,armorIgnore);
            float mr=target.MagicResistance+Buff(target,"mandra_mr")+Buff(target,"blast_mr")+Buff(target,"kingdom_mr")+Buff(target,"king_mr")+Buff(target,"burn_mr")+CommanderDefenderMrDelta(target);
            if(CommanderExtraPenetration(source)>0&&mr>0)mr*=1-Mathf.Min(.75f,CommanderExtraPenetration(source));
            if(Buff(target,"v08_king_mr")>0)mr=-50;
            if (type == MakotoWeakPointDamage)
                type = DamageAfterDefense(raw, 0, armor, mr) > DamageAfterDefense(raw, 1, armor, mr) ? 0 : 1;
            if(skill&&native&&Hero(source,"H42")&&armor>=35)raw*=FormationBalanceV09.Hero(1,1.18f);
            float baseDamage=DamageAfterDefense(raw,type,armor,mr);
            float expectedDamage=DamageAfterDefense(source.Attack,type,armor,mr);
            bool inKingdom=zones.Any(z=>z.Kind=="kingdom"&&z.Until>Clock&&z.Cells!=null&&z.Cells.Contains(Vector2Int.RoundToInt(source.Position)));
            float amp=Buff(source,"theatre_damage")+(inKingdom?Buff(source,"kingdom_damage"):0)+Buff(target,"vulnerable")+CommanderTargetVulnerability(target)+(type==1?Buff(target,"arts_vulnerable"):0)+(skill&&native?Buff(target,"skill_vulnerable"):0);
            if (native && source is FormationFighter && target is FormationDefender)
                amp += Buff(target, "illuminated");
            if(type==0&&breakStacks>0)amp+=breakStacks*.04f;
            if(source is FormationFighter)
            {
                if(HasItem(source,"AA"))amp+=Stack(source,"saw")*.015f;
                if(Hero(source,"H16")&&Stack(source,"hero_target")==target.Id&&!HeroFocusExpired(source))amp+=Stack(source,"hero_focus")*FormationBalanceV09.Hero(0,.06f);
                int l=Level("接棒");amp+=s.HandoffStacks*(l>=6?.18f:l>=4?.12f:.08f);
                if(Tagged(source,"雪怪")&&Level("雪怪")>=2&&Buff(target,"cold")>0)amp+=.15f;
                if(Tagged(source,"雪怪")&&Level("雪怪")>=4&&FrozenForDamage(target))amp+=.3f;
                if(Key(source)=="B24"&&inKingdom&&Level("国度")>=2)amp+=.2f;
                if(s.RidingCarrier!=0&&Level("便车")>=6)amp+=.25f;
            }
            if(target is FormationDefender&&Level("海嗣")>=6&&seaCells.Any(cell=>(target.Position-cell).sqrMagnitude<=.36f))amp+=.3f;
            float reduction=Buff(target,"patriot_dr")+t.DamageReduction+Stack(target,"fold")*.008f;
            if(target is FormationFighter && Units.Any(owner=>owner.Enabled&&owner.Alive&&Key(owner)=="B21"&&State(owner).BusyUntil>Clock&&Vector2.Distance(owner.Position,target.Position)<=3))reduction+=.1f;
            if (type != 2 && target is FormationDefender recoveringBoss && MakotoBossRecovering(recoveringBoss))
                reduction += MakotoRecoveryReduction;
            if(Buff(target,"shieldguard")>0&&Units.Any(u=>Key(u)=="M18"&&u.Alive&&u.Shield>0))reduction+=Buff(target,"shieldguard");
            if(Tagged(target,"海嗣")&&Level("海嗣")>=2&&seaCells.Any(c=>(target.Position-c).sqrMagnitude<=.36f))reduction+=Level("海嗣")>=6?.2f:Level("海嗣")>=4?.15f:.1f;
            if(t.RidingCarrier!=0&&source is FormationDefender&&skill&&Campaign.HasAugment("CP4"))reduction+=.25f;
            float amount=baseDamage*(1+amp)*CommanderSourceDamageMultiplier(source)*(1-Mathf.Min(.85f,reduction));
            if(target is FormationDefender) amount*=1-Buff(target,"difficulty_last_defense");
            if (!transferred && target is FormationFighter body)
            {
                if (source is FormationDefender guard) amount *= 1 + DifficultyIncomingIncrease(guard,body,guardArea,!guardPeriodic,guardAction);
                if (CampaignTraining.DamageReduction > 0 && IsDifficultyBody(body)) amount *= 1 - CampaignTraining.DamageReduction;
            }
            if (!transferred && (source is FormationFighter) != (target is FormationFighter))
                amount *= EscalationMultiplier;
            amount = recordedLoss ? raw : Mathf.Max(1, amount);
            if (!transferred && source is FormationDefender && target is FormationFighter front && !Summons.Contains(front))
                OnGuardHit(front);
            if(target is FormationFighter actor&&!transferred)
            {
                int theatre=Level("剧场");var lead=PairMember(Campaign.TheaterLeadInstance)??Units.FirstOrDefault(u=>u.Enabled&&Tagged(u,"剧场"));
                if(theatre>=2&&lead==actor&&actor.Health<actor.MaxHealth*.4f&&Buff(actor,"theatre_lock")==0)
                {
                    var backstage=Units.Where(u=>u!=actor&&u.Enabled&&u.Alive&&Tagged(u,"剧场")&&Stack(u,"understudy")==0).OrderBy(u=>(u.Position-actor.Position).sqrMagnitude).FirstOrDefault();
                    if(backstage!=null){AddStack(backstage,"understudy",1,1);GiveBuff(actor,"theatre_guard",backstage.Id,4);GiveBuff(actor,"theatre_lock",1,8);Schedule(Clock+4,()=>GiveBuff(actor,"theatre_damage",theatre>=6?.4f:theatre>=4?.25f:.15f,8));}
                }
                if(Buff(actor,"theatre_guard")!=0)
                {
                    var guard=Units.FirstOrDefault(u=>u.Id==(int)Buff(actor,"theatre_guard")&&u.Alive);float share=theatre>=6?.6f:theatre>=4?.4f:.25f;
                    if(guard!=null){CombatDamage(source,guard,amount*share,2,skill,false,true);amount*=1-share;}
                }
            }
            float originalAmount=amount;
            foreach(var shield in t.Shields.OrderBy(sh=>sh.Until).ToArray())
            {
                float absorbed=Mathf.Min(amount,shield.Amount);shield.Amount-=absorbed;amount-=absorbed;
                target.ShieldDamageTaken += absorbed;
                HeroAbsorb(source,target,shield,absorbed);
                if(target is FormationFighter f&&absorbed>0)
                {
                    if (source is FormationDefender)
                    {
                        t.ShieldAbsorbed += absorbed;
                        t.ReflectAbsorbed += absorbed;
                        int cdCount = ItemCount(f, "CD");
                        if (cdCount > 0 && t.ShieldAbsorbed >= f.MaxHealth * .08f && Clock - t.LastShieldSP >= 3)
                        {
                            t.ShieldAbsorbed -= f.MaxHealth * .08f;
                            t.LastShieldSP = Clock;
                            GrantItemCharge(f, 2.5f * cdCount, "curtain_gain");
                        }
                        int bdCount = ItemCount(f, "BD");
                        if (bdCount > 0 && source.Alive && t.ReflectAbsorbed >= f.MaxHealth * .12f && Clock - (AssaultLoadout ? t.LastArmorCounter : t.LastReflect) >= 1.5)
                        {
                            t.ReflectAbsorbed -= f.MaxHealth * .12f;
                            // Armor absorption and the crawler's lost-life pulse have independent clocks.
                            if (AssaultLoadout) t.LastArmorCounter = Clock;
                            else t.LastReflect = Clock;
                            float loss = CombatDamage(f, source, (f.Attack * 1.2f + f.MaxHealth * .08f) * bdCount,
                                1, false, false, transferred: !AssaultLoadout);
                            if (loss > 0)
                            {
                                if (t.Moments.FirstCounter < 0) t.Moments.FirstCounter = Clock;
                                AddStack(f, "reflect_count", 1);
                                AddStack(f, "reflect_damage", loss);
                                Review.Signal(Clock, BattleSignal.Counter, f, source);
                            }
                        }
                    }
                    if(shield.Renewal&&Campaign.HasAugment("CG5")&&Clock-t.LastResShield>=4&&absorbed>0)
                    {float n=AddStack(f,"res_reflect",absorbed);if(n>=f.MaxHealth*.15f){t.Stacks["res_reflect"]=0;t.LastResShield=Clock;CombatDamage(shield.Source??f,source,(shield.Source??f).Attack*.8f,1,false,false,true);}}
                }
                if(amount<=0)break;
            }
            target.Shield=t.Shields.Sum(sh=>Mathf.Max(0,sh.Amount));float previousHealth=target.Health;float healthLoss=Mathf.Min(target.Health,amount);target.Health=Mathf.Max(0,target.Health-healthLoss);
            target.HealthDamageTaken += healthLoss;
            source.DamageDone+=healthLoss;target.LastHitAt=Clock;HeroLeech(source,target,healthLoss,native);
            if(t.InitialGuard)t.LowestHealth=Mathf.Min(t.LowestHealth,target.Health);
            if(target is FormationDefender defendingGuard) CheckLastDefense(defendingGuard,previousHealth);
            if(target is FormationFighter fighter)
            {
                RecordTaken(fighter,healthLoss,type,originalAmount);
                if(Key(fighter)=="B04"&&fighter.Health<fighter.MaxHealth*.5f&&t.Stage==0){t.Stage=1;fighter.PhaseStage=1;NativePhasePresentation(fighter);GiveBuff(fighter,"stage_as",.3f,999);GainSP(fighter,6);RelayReturned(fighter);}
                int beCount = ItemCount(fighter, "BE");
                if(beCount>0&&!t.EmergencyUsedThisLife&&fighter.Health<fighter.MaxHealth*.35f&&Stack(fighter,"emergency")<2*beCount&&fighter.Health>0){t.EmergencyUsedThisLife=true;AddStack(fighter,"emergency",beCount,2*beCount);Shield(fighter,fighter,fighter.MaxHealth*.3f*beCount,6,"emergency");GiveBuff(fighter,"move",.4f,4);GainSP(fighter,4*beCount);}
                if(fighter.Health>0&&fighter.Health<fighter.MaxHealth*.35f&&!Summons.Contains(fighter)&&lowHealthRescues.Add(fighter.Id))
                    TriggerRescueMedic(fighter);
            }
            if(target is FormationFighter saved){ if(!V08PreventLethal(saved)) TryCommanderPreventLethal(saved); }
            if(native&&source is FormationFighter executor&&target is FormationDefender victim&&target.Health>0)V08Execute(executor,victim);
            bool killed=target.Health<=0 && !(target is FormationDefender transitioningBoss &&
                (BeginSnowBossTransition(transitioningBoss)||BeginSupernovaBossTransition(transitioningBoss)||
                    BeginMakotoBossTransition(transitioningBoss)));
            if (target is FormationDefender defender && t.InitialGuard)
            {
                Review.Contact(Clock, source, defender, healthLoss, killed);
                if (source is FormationFighter) s.Moments.Strike(Clock, defender, healthLoss, killed);
            }
            var presentation = HitPresentation(source);
            Hits.Add(new FormationHit
            {
                At=Clock, From=source.Position, To=target.Position, FromId=source.Id, ToId=target.Id,
                Amount=healthLoss, ExpectedDamage=expectedDamage, Skill=skill, Killed=killed, SourceArtId=source.ArtId,
                DamageType=type,
                IsOutgoingDamage=source is FormationFighter && target is FormationDefender, ShowPeriodicDamage=showPeriodicDamage,
                Action=presentation, ImpactIndex=presentation?.ProjectileOnly==true?presentation.ProjectileIndex:Math.Max(0,s.ActionHits-1),
                Absorbed=amount<originalAmount-.001f, Secondary=!native&&source is FormationFighter&&presentation==null
            });
            if(killed)
            {
                if(target is FormationFighter f)KillCampaignFighter(f);
                else
                {
                    target.Alive=false;target.LastDeathAt=Clock;target.TargetId=-1;
                    if(t.InitialGuard){killedGuards++;if(Campaign.HasAugment("CG6")&&killedGuards%3==0)foreach(var friend in Units.Where(u=>u.Enabled&&u.Alive))GainSP(friend,AttackRecovery(friend)?1:3,AttackRecovery(friend));}
                    DeepEmber(target);
                    OnCommanderDefenderKilled(target);
                }
            }
            if(t.Boss&&target.Alive&&!(target is FormationDefender specialBoss&&specialBoss.HasBossHealthPhases))
            {
                int plane=Campaign.CurrentNode.Plane;int stage=plane==3?(target.Health<target.MaxHealth*.35f?2:target.Health<target.MaxHealth*.7f?1:0):(target.Health<target.MaxHealth*.5f?1:0);
                if(stage>t.Stage){t.Stage=stage;target.PhaseStage=stage;target.Interval=t.BaseInterval/(1+(plane==1?.2f:plane==3?.15f:0));}
                if(plane==1&&source.Alive&&!transferred)
                {float allowance=Mathf.Max(0,target.Attack-Stack(target,"bossreflect"));float reflect=Mathf.Min(healthLoss*.15f,allowance);if(reflect>0){AddStack(target,"bossreflect",reflect);CombatDamage(target,source,reflect,2,false,false,true);Schedule(Clock+1,()=>State(target).Stacks["bossreflect"]=Mathf.Max(0,Stack(target,"bossreflect")-reflect));}}
            }
            return healthLoss;
        }
        void RecordTaken(FormationFighter f,float loss,int type,float includingShield)
        {
            var s=State(f);s.DamageStored+=loss;s.FurnaceStored+=loss;
            int aeCount = ItemCount(f, "AE"); if(aeCount>0)while(s.DamageStored>=f.MaxHealth*.12f){s.DamageStored-=f.MaxHealth*.12f;AddStack(f,"blooddebt",aeCount,6*aeCount);}
            int efCount = ItemCount(f, "EF"); if(efCount>0)while(s.FurnaceStored>=f.MaxHealth*.12f){s.FurnaceStored-=f.MaxHealth*.12f;AddStack(f,"furnace",efCount,6*efCount);}
            int dfCount = ItemCount(f, "DF"); if(dfCount>0&&includingShield>0){s.ArtsStored+=type==1?includingShield*2f:includingShield;while(s.ArtsStored>=f.MaxHealth*.08f){s.ArtsStored-=f.MaxHealth*.08f;AddStack(f,"prism",dfCount,6*dfCount);}}
            int ddCount = ItemCount(f, "DD"); if(ddCount>0&&includingShield>0&&Clock-s.LastFold>=.8){s.LastFold=Clock;AddStack(f,"fold",ddCount,10*ddCount);}
            if(Key(f)=="M33")
            {
                s.CrawlerStored+=loss;
                if(s.CrawlerStored>=f.MaxHealth*.15f&&Clock-s.LastReflect>=.8){s.LastReflect=Clock;s.CrawlerStored-=f.MaxHealth*.15f;var victims=Nearby(f.Position,2.2f,4);foreach(var d in victims){CombatDamage(f,d,f.Attack*1.8f*Power(f),1,false,false);Element(f,d,20,false);}}
            }
            if(Key(f)=="B05"&&Buff(f,"hanleap")==0&&Defenders.Any(d=>d.Alive&&d.Range<2&&(d.Position-f.Position).sqrMagnitude<=2.25f))
            {Vector2 before=f.Position,back=before+Vector2.left;if(Terrain==null||Terrain.CanTravel(before,back))f.Position=back;GiveBuff(f,"hanleap",1,12);}
        }
        void SelfLoss(FormationFighter f,float amount)
        {if(f.Health<=1)return;float loss=Mathf.Min(amount,f.Health-1);f.Health-=loss;RecordTaken(f,loss*.5f,2,0);}
        void CombatHeal(FormationActor source,FormationFighter target,float raw,bool skill,bool native,bool showFeedback=true)
        {
            if(target==null||!target.Alive||raw<=0)return;int renewal=Tagged(target,"复苏")?Level("复苏"):0;
            float receive=(renewal>=6?.4f:renewal>=4?.25f:renewal>=2?.15f:0)+Buff(target,"heal_received")-Buff(target,"heal_down");
            float amount=raw*(1+receive)*(native&&skill&&source is FormationFighter resonanceHealer&&Campaign.HasAugment("CG1")&&IsResonanceMember(resonanceHealer)?1.1f:1);
            if ((difficultyValues.Count > 0 || CampaignTraining.RecoveryPercent > 0) && IsDifficultyBody(target))
                amount *= (1 + CampaignTraining.RecoveryPercent) * (1 - DifficultyValue(FormationDifficultyTagId.MedicalSuppression));
            float actual=Mathf.Min(amount,target.MaxHealth-target.Health),over=Mathf.Max(0,amount-actual);
            target.Health+=actual;source.HealingDone+=actual;
            if (actual > 0 && source is FormationFighter healer && State(healer).Moments.FirstHeal < 0)
                State(healer).Moments.FirstHeal = Clock;
            if (native && skill)
            {
                var owner = State(source);
                owner.SkillHealing[target.Id] = (owner.SkillHealing.TryGetValue(target.Id, out var prev) ? prev : 0)
                    + (AssaultLoadout ? raw : amount);
            }
            if(actual>0&&showFeedback)Hits.Add(new FormationHit{At=Clock,From=source.Position,To=target.Position,FromId=source.Id,ToId=target.Id,Amount=actual,
                Heal=true,Skill=skill,SourceArtId=source.ArtId,Action=HitPresentation(source)});
            if(renewal>=2&&over>0)
            {
                float shield=Mathf.Min(target.MaxHealth*.15f,over*(renewal>=6?.5f:renewal>=4?.35f:.2f));
                bool gained=Shield(source,target,shield,8,"renewal:"+source.Id,true);
                if (gained) Review.Signal(Clock, BattleSignal.Renewal, source, target);
                if(gained&&renewal>=6&&Carry==target)GiveBuff(target,"revival_skill",Mathf.Min(.24f,Buff(target,"revival_skill")+.12f),999);
            }
            if(native&&source is FormationFighter f&&ItemCount(f,"CE") is int ceCount&&ceCount>0)
            {var s=State(f);s.HealStored+=actual;if(s.HealStored>=f.MaxHealth*.1f&&Clock-s.LastHealSP>=2.5){s.LastHealSP=Clock;s.HealStored-=f.MaxHealth*.1f;GrantItemCharge(f,3.5f*ceCount,"medical_gain");}}
        }
        bool Shield(FormationActor source,FormationFighter target,float amount,double seconds,string key,bool renewal=false)
        {
            if(target==null||!target.Alive||amount<=0)return false;var t=State(target);
            if(source.LastSkillAt==Clock&&source is FormationFighter resonanceShielder&&Campaign.HasAugment("CG1")&&IsResonanceMember(resonanceShielder))amount*=1.1f;
            // Source contact can be later than the start frame. Only record shields created by the spell.
            bool castShield = AssaultLoadout
                ? source.LastSkillAt >= 0 && key is "native" or "talulah" or "mandragora" or "eblana" or "patriot" or "hero_b22"
                : source.LastSkillAt == Clock && !key.StartsWith("mirror");
            if (source is FormationFighter && castShield)
            {
                var owner = State(source);
                owner.SkillShields[target.Id] = (owner.SkillShields.TryGetValue(target.Id, out var prev) ? prev : 0) + amount;
            }
            if(Tagged(target,"泥岩")){int l=Level("泥岩");amount*=1+(l>=5?.4f:l>=3?.25f:l>=2?.15f:0);}
            amount*=1+Buff(target,"golem_shield");
            if ((difficultyValues.Count > 0 || CampaignTraining.RecoveryPercent > 0) && IsDifficultyBody(target))
            {
                amount *= (1 + CampaignTraining.RecoveryPercent) * (1 - DifficultyValue(FormationDifficultyTagId.ShieldDepressurization));
                if (seconds < 999) seconds *= 1 - DifficultyValue(FormationDifficultyTagId.ShortenedShields);
            }
            var existing=t.Shields.FirstOrDefault(s=>s.Key==key);float old=existing?.Amount??0;
            float renewalOther=t.Shields.Where(s=>s.Renewal&&s!=existing).Sum(s=>s.Amount);
            float other=t.Shields.Where(s=>s!=existing).Sum(s=>s.Amount);
            amount=Mathf.Min(amount,target.MaxHealth*.8f-other);if(renewal)amount=Mathf.Min(amount,target.MaxHealth*.3f-renewalOther);
            if(existing==null){existing=new CombatShield{Key=key,Source=source,Renewal=renewal};t.Shields.Add(existing);}
            existing.Amount=Mathf.Max(old,Mathf.Max(0,amount));existing.Until=Clock+seconds;target.Shield=t.Shields.Sum(s=>s.Amount);
            return existing.Amount>old;
        }
        // Rime opens the same damage window as a freeze without setting a control
        // flag. Boss attacks, transitions and control immunity must keep ticking.
        bool FrozenForDamage(FormationActor target) => Buff(target, "freeze") > 0 || Buff(target, "rime") > 0;

        void Cold(FormationActor d)
        {
            if(d==null||!d.Alive)return;
            if(Buff(d,"cold")>0&&Buff(d,"freeze_lock")==0)
            {
                if (State(d).Boss)
                {
                    GiveBuff(d, "cold", 1, 4);
                    if (AssaultLoadout && Level("雪怪") >= 4)
                    {
                        GiveBuff(d, "rime", 1, 4);
                        Review.Signal(Clock, BattleSignal.Rime, null, d);
                    }
                }
                else
                {
                    GiveBuff(d,"freeze",1,2);
                    if (Buff(d,"freeze") > 0) Review.Signal(Clock, BattleSignal.Freeze, null, d);
                    State(d).Buffs.Remove("cold");
                }
                GiveBuff(d,"freeze_lock",1,6);
            }
            else GiveBuff(d,"cold",1,4);
        }
        void Stun(FormationActor d,float time){if(d!=null&&d.Alive)GiveBuff(d,"stun",1,time);}
        void Element(FormationActor source,FormationActor target,float amount,bool fire)
        {
            if(!target.Alive)return;string key=fire?"fire":"nerve";string locked=fire?"fire_lock":"nerve_lock";
            if(Buff(target,locked)>0)return;
            float n=AddStack(target,key,amount);if(n<100)return;State(target).Stacks[key]=0;
            GiveBuff(target,locked,1,fire?2:4);
            Review.Signal(Clock, fire ? BattleSignal.Ignite : BattleSignal.Nerve, source, target);
            if(fire){CombatDamage(source,target,source.Attack*1.5f,1,false,false);GiveBuff(target,"burn_mr",-10,6);}
            else{CombatDamage(source,target,source.Attack,2,false,false);if(State(target).Boss)GiveBuff(target,"nerve_slow",.2f,4);else Stun(target,1.5f);}
            if(!fire&&Tagged(source,"海嗣")&&Level("海嗣")>=4&&State(source).Spec?.Factions.Contains("海嗣")==true&&seaBursts.Add(Key(source))&&seaExtra<3){seaExtra++;ExtendSea();}
        }
        void DeepBurn(FormationFighter source,FormationActor target)
        {
            int l=Level("深池");float mult=l>=5?.4f:l>=4?.25f:.15f;string kind="deep:"+source.Id;
            var zone=zones.FirstOrDefault(z=>z.Kind==kind&&z.Center==target.Position);
            if(zone==null)AddZone(source,target.Position,.2f,mult,4,1,kind);
            else{zone.Multiplier=Mathf.Max(zone.Multiplier,mult);zone.Until=Clock+4;}
        }
        void DeepEmber(FormationActor dead)
        {
            if(!State(dead).InitialGuard||!zones.Any(z=>z.Kind.StartsWith("deep:")&&z.Until>Clock&&(z.Center-dead.Position).sqrMagnitude<.25f))return;
            var receiver=Units.Where(u=>u.Enabled&&u.Alive&&Tagged(u,"深池")).OrderBy(u=>(u.Position-dead.Position).sqrMagnitude).FirstOrDefault();
            if(receiver==null)return;int l=Level("深池");GiveBuff(receiver,"ember",l>=5?.5f:l>=4?.35f:.2f,999);
            Review.Signal(Clock, BattleSignal.Ember, receiver, dead);
            if(l>=5&&Buff(receiver,"ember_lock")==0){GainSP(receiver,4);GiveBuff(receiver,"ember_lock",1,2);}
        }
        void AddZone(FormationActor source,Vector2 center,float radius,float multiplier,double duration,int cap,string kind)
        {
            var z=new CombatZone{Source=source,Center=center,Radius=radius,Multiplier=multiplier,StartedAt=Clock,Until=Clock+duration,Next=Clock+1,Cap=cap,Kind=kind};
            // Main-skill zones deal separate periodic damage without using the cast's ember multiplier.
            if (kind is "snow" or "burn" or "trench" or "kingdom")
                z.AchievementEvidence = ActiveAchievementSkillEvidence(source) & FormationAchievementBattleEvidence.ThirdHandoffSkill;
            if(kind=="kingdom")z.Cells=Enumerable.Range(DeploymentColumns+1,Width-DeploymentColumns-2).SelectMany(x=>Enumerable.Range(0,Height).Select(y=>new Vector2Int(x,y))).OrderBy(c=>((Vector2)c-center).sqrMagnitude).ThenBy(c=>c.x).ThenBy(c=>c.y).Take(7).ToArray();
            zones.Add(z);
        }
        void TickZones()
        {
            if(Clock>=nextSeaDecay){nextSeaDecay=Clock+1;foreach(var d in Defenders){State(d).Stacks["fire"]=Mathf.Max(0,Stack(d,"fire")-5);State(d).Stacks["nerve"]=Mathf.Max(0,Stack(d,"nerve")-5);}}
            foreach(var z in zones.ToArray())
            {
                if(z.Next>Clock+1e-8||z.Until+1e-8<Clock)continue;z.Next+=1;
                var victims=Nearby(z.Center,z.Radius,z.Cap);
                if(z.Kind=="kingdom")
                {
                    foreach(var d in Defenders.Where(d=>d.Alive&&z.Cells.Contains(Vector2Int.RoundToInt(d.Position))).ToArray())
                    {
                        GiveBuff(d,"kingdom_armor",-15,1.1);GiveBuff(d,"kingdom_mr",-15,1.1);
                        if(d.Health<d.MaxHealth*.12f&&Stack(d,"execution")==0)
                        {
                            AddStack(d,"execution",1,1);
                            float damage = CombatDamage(z.Source,d,State(d).Boss||State(d).Elite?z.Source.Attack*3:d.Health+100,2,true,false);
                            if (damage > 0) AchievementBattleEvidence |= z.AchievementEvidence;
                        }
                    }continue;
                }
                if(z.Kind=="trench")victims=Defenders.Where(d=>d.Alive&&new[]{-.55f,0,.55f}.Any(offset=>Mathf.Abs(d.Position.y-z.Center.y-offset)<=.6f)).ToArray();
                bool rainBurn = z.Kind == "burn" && z.Source.ArtId == "TALULAH_TRIAL" && Campaign.TalulahCost == 5;
                if(rainBurn)victims=TalulahRainVictims(z.Cap);
                foreach(var d in victims)
                {
                    float mult=z.Multiplier*(z.Kind=="trench"?Math.Min(2,new[]{-.55f,0,.55f}.Count(offset=>Mathf.Abs(d.Position.y-z.Center.y-offset)<=.6f)):1);
                    float damage = CombatDamage(z.Source,d,z.Source.Attack*mult*Power(z.Source),1,true,false,out _,showPeriodicDamage:rainBurn);
                    if (damage > 0) AchievementBattleEvidence |= z.AchievementEvidence;
                    if(z.Kind=="trench"&&Level("国度")>=2&&Buff(d,"kingdom_mr")<0)GiveBuff(d,"kingdom_mr",-30,1.1);
                }
            }
            zones.RemoveAll(z=>z.Until+1e-8<Clock);
        }
    }
}
