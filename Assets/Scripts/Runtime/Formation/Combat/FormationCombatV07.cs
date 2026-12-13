using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>v0.7 combat. All events use the battle clock; the campaign owns economic state.</summary>
    public sealed partial class FormationBattleModel
    {
        internal const float RiftbeastAttackPerLayer = .08f;
        const float AnastasioSkillRange = 1.1f;

        public FormationCampaignRun Campaign { get; private set; }
        public int BattleGold { get; private set; }
        public int InitialDefenderCount { get; private set; }
        public bool BossAlive => Defenders.Any(d => d.Alive && State(d).Boss);
        public float EncounterProgress
        {
            get
            {
                if (initialGuardHealth <= 0) return 0;
                double remaining = 0;
                foreach (var guard in Defenders)
                {
                    var state = State(guard);
                    if (state.InitialGuard) remaining += state.LowestHealth + GuardFutureHealth(guard);
                }
                return Mathf.Clamp01(1 - (float)remaining / initialGuardHealth);
            }
        }
        internal float GuardFutureHealth(FormationDefender guard) =>
            guard.IsMakotoBoss ? MakotoFutureHealth(guard) : guard.BossHealthPhase == 1 ? guard.MaxHealth : 0;
        internal bool IsInitialGuard(FormationDefender guard) => State(guard).InitialGuard;
        internal bool IsBossDefender(FormationDefender guard) => combat.TryGetValue(guard.Id, out var state) && state.Boss;
        public readonly List<FormationFighter> Summons = new List<FormationFighter>();
        public IReadOnlyDictionary<string,int> SynergyCounts => synergyCounts;
        public IReadOnlyDictionary<string,int> ActiveSynergies => synergyLevels;
        public readonly List<string> BattleEvents = new List<string>();
        public sealed class CastEvent {public double At;public int Instance;public string UnitId;}
        public readonly List<CastEvent> SkillCasts = new List<CastEvent>();
        internal readonly struct RiftbeastTrialStats
        {
            public int ComboTriggers { get; }
            public int SkillBeats { get; }
            public float ComboBeats { get; }
            public int ResonanceTriggers { get; }
            public int SkillCasts { get; }
            public float LastActionMultiplier { get; }
            public int EffectiveSkillCasts { get; }
            public int HeavyStrikes { get; }
            public float PersonalDamage { get; }
            public float Attack { get; }

            public RiftbeastTrialStats(int comboTriggers, int skillBeats, float comboBeats,
                int resonanceTriggers, int skillCasts, float lastActionMultiplier,
                int effectiveSkillCasts, int heavyStrikes, float personalDamage, float attack)
            {
                ComboTriggers = comboTriggers;
                SkillBeats = skillBeats;
                ComboBeats = comboBeats;
                ResonanceTriggers = resonanceTriggers;
                SkillCasts = skillCasts;
                LastActionMultiplier = lastActionMultiplier;
                EffectiveSkillCasts = effectiveSkillCasts;
                HeavyStrikes = heavyStrikes;
                PersonalDamage = personalDamage;
                Attack = attack;
            }
        }

        internal RiftbeastTrialStats RiftbeastTrialReadout()
        {
            var unit = Named("B22");
            if (unit == null) return new RiftbeastTrialStats(0, 0, 0, 0, 0, 1, 0, 0, 0, 0);
            var state = State(unit);
            float lastHaste = Stack(unit, "hasteused");
            return new RiftbeastTrialStats(state.RiftbeastComboTriggers, state.RiftbeastSkillBeats, state.RiftbeastComboBeats,
                state.RiftbeastResonanceTriggers, state.Casts, lastHaste > 0 ? lastHaste : 1,
                state.RiftbeastEffectiveCasts, state.RiftbeastHeavyStrikes, RiftbeastTrialPersonalDamage(unit), unit.Attack);
        }

        internal float RiftbeastTrialPersonalDamage(FormationFighter unit) =>
            Mathf.Max(0, unit.DamageDone - State(unit).TrialSaintDamage);

        internal int RiftbeastGrowthGrade()
        {
            var unit = Campaign != null ? Named("B22") : null;
            if (unit == null) return 0;
            var state = State(unit);
            int combo = Level("连击");
            if (combo >= 4 && Level("同频") >= 2 && ResonanceLeader() == unit &&
                state.RiftbeastComboBeats > 0 && state.RiftbeastHastedEffectiveCast)
            {
                if (combo >= 6 && state.RiftbeastSkillBeats > 0 && ResonancePartner()?.ArtId == "B13") return 3;
                return 2;
            }
            return Level("迅攻") >= 2 && state.RiftbeastEffectiveCasts >= 2 ? 1 : 0;
        }

        readonly Dictionary<int,CombatState> combat = new Dictionary<int,CombatState>();
        readonly Dictionary<string,int> synergyCounts = new Dictionary<string,int>(), synergyLevels = new Dictionary<string,int>();
        readonly List<CombatEvent> events = new List<CombatEvent>();
        readonly List<CombatZone> zones = new List<CombatZone>();
        readonly List<Vector2> seaCells = new List<Vector2>();
        public IReadOnlyList<Vector2> SeaCells => seaCells;
        readonly HashSet<string> seaBursts = new HashSet<string>();
        readonly HashSet<int> relaySources = new HashSet<int>(), finalDeaths = new HashSet<int>(), lowHealthRescues = new HashSet<int>();
        int actionSequence, killedGuards, nextSummon = -100000, seaExtra;
        float initialGuardHealth, resonanceBeats;
        double nextSeaDecay;

        sealed class CombatState
        {
            public FormationCampaignRules.UnitDefinition Spec;
            public readonly Dictionary<string,float> Stacks = new Dictionary<string,float>();
            public readonly Dictionary<string,CombatBuff> Buffs = new Dictionary<string,CombatBuff>();
            public readonly List<CombatShield> Shields = new List<CombatShield>();
            public readonly HashSet<int> SkillTargets = new HashSet<int>();
            public readonly HashSet<int> MeasuredTargets = new HashSet<int>();
            public readonly HashSet<string> Tags = new HashSet<string>();
            public readonly Dictionary<int,float> SkillDamage = new Dictionary<int,float>(), SkillHealing = new Dictionary<int,float>(), SkillShields = new Dictionary<int,float>();
            public readonly Dictionary<string,int> ItemStacks = new Dictionary<string,int>();
            public readonly FormationRoleMoments Moments = new();
            public float BaseAttack, BaseArmor, BaseMR, BaseInterval, BaseSpeed, BaseRange, BaseSP, AttackPct, Power, DamageAmp, AttackSpeed, NaturalRate, DamageReduction;
            public float GuardInitialSP, GuardActionSeconds;
            public float SPFraction, Echo, ComboProgress, SkillSPReturned, PromptReturned, RecordDamage, LowestHealth;
            public int LifeVersion, Action, ActionHits, ComboPerAction, Autos, Casts, NativeLives, LastTarget=-1, HandoffStacks, SkillBeats;
            public int RiftbeastComboTriggers, RiftbeastSkillBeats, RiftbeastResonanceTriggers;
            public int RiftbeastEffectiveCasts, RiftbeastHeavyStrikes;
            public bool RiftbeastHastedEffectiveCast;
            public float RiftbeastComboBeats, TrialSaintDamage;
            public int RidingCarrier, Passenger, Template, Stage;
            public double NativeReturnAt, NativeReturnHealth, BusyUntil, ExpiresAt, NextPulseAt, RecordUntil;
            public double HeraldHealCooldown;
            public double DifficultyRechargeUntil, DifficultyReturnBurdenUntil;
            public bool DifficultyRechargeStarted, DifficultyLastDefenseUsed;
            public int DifficultyOpeningAction = -1, DifficultyPreviousAttackTarget = -1;
            public HashSet<int> DifficultyFocusedAttacks;
            public HashSet<int> EncirclingBodies;
            public double EncircledAt = -1;
            public bool NativePending, Boss, Elite, InitialGuard, RelayQuickUsed, EmergencyUsedThisLife;
            public double NextEmergencyAt, LastShieldSP=-100, LastReflect=-100, LastArmorCounter=-100, LastFold=-100, LastHealSP=-100, LastRescueHeal=-100, LastMephistoResHeal=-100, LastResShield=-100, LastSnowBreak=-100, LastBless=-100;
            public float ShieldAbsorbed, ReflectAbsorbed, HealStored, DamageStored, ArtsStored, FurnaceStored, CrawlerStored;
            public FormationActor RecordOwner;
        }
        sealed class CombatBuff { public float Value; public double Until; }
        sealed class CombatShield { public string Key; public float Amount; public double Until; public FormationActor Source; public bool Renewal; }
        sealed class CombatEvent { public double At; public int Order; public Action Fire; }
        sealed class CombatZone
        {
            public FormationActor Source;
            public Vector2 Center;
            public float Radius, Multiplier;
            public int Type, Cap;
            public double StartedAt, Until, Next;
            public string Kind;
            public Vector2Int[] Cells;
            internal FormationAchievementBattleEvidence AchievementEvidence;
        }
        CombatState State(FormationActor a)
        {
            if (!combat.TryGetValue(a.Id,out var s)) combat[a.Id] = s = new CombatState();
            return s;
        }
        static FormationCampaignRules.UnitDefinition Spec(FormationActor a) => FormationCampaignRules.Find(a.ArtId) ?? FormationCampaignRules.Find("CARD_"+a.ArtId);
        string Key(FormationActor a) => State(a).Spec?.Id ?? Spec(a)?.Id ?? a.ArtId;
        int Level(string tag) => synergyLevels.TryGetValue(tag,out var n) ? n : 0;
        bool Tagged(FormationActor a,string tag) => State(a).Tags.Contains(tag);
        // Gear is locked from battle start until settlement. Avoid re-enumerating the run inventory
        // on every actor, tick and hit. Preparation rebuilds this snapshot along with the team.
        int ItemCount(FormationActor a, string key) =>
            a is FormationFighter && combat.TryGetValue(a.Id, out var state) &&
            state.ItemStacks.TryGetValue(key, out int copies) ? copies : 0;
        bool HasItem(FormationActor a,string key) => ItemCount(a, key) > 0;
        float Stack(FormationActor a,string k) => State(a).Stacks.TryGetValue(k,out var n) ? n : 0;
        float AddStack(FormationActor a,string k,float n,float cap=float.MaxValue) => State(a).Stacks[k] = Mathf.Min(cap,Stack(a,k)+n);
        float Buff(FormationActor a,string k) => State(a).Buffs.TryGetValue(k,out var b) && b.Until > Clock ? b.Value : 0;
        void GiveBuff(FormationActor a,string k,float value,double duration) { if(a!=null && !(ControlKey(k)&&(ControlImmune(a)||Buff(a,"cmd_debuff_immune")>0)))State(a).Buffs[k]=new CombatBuff{Value=value,Until=Clock+DifficultyControlDuration(a,k,duration)}; }
        void Schedule(double at,Action fire) => events.Add(new CombatEvent{At=at,Order=++actionSequence,Fire=fire});
        void ScheduleOwned(FormationActor owner,double at,Action fire) => ScheduleOwnedPresentation(owner,at,fire);
        FormationFighter Carry => ResolveV08Carry(Campaign.MainCarryInstance) ?? ResolveV08Carry(Campaign.SecondCarryInstance) ??
            HeroCarry ?? Units.Where(u => u.Enabled&&u.Alive).OrderByDescending(u=>u.Attack).FirstOrDefault();
        FormationFighter PairMember(int instance) => Units.FirstOrDefault(u => u.Enabled&&u.Instance==instance);
        FormationFighter Named(string id) => Units.FirstOrDefault(u => u.Enabled && Key(u)==id);
        bool HasLive(string id) => Named(id)?.Alive == true;
        public void BindCampaign(FormationCampaignRun run)
        {
            if(Phase!=FormationPhase.Preparation)throw new InvalidOperationException("Bind campaign in preparation only.");
            Campaign=run;
            GuardFormationId = GuardFormationName = null;
            ActivePlaneBoss = null;
            if(run!=null) { ConfigureCampaignTeam(); BuildCampaignDefenders(); RefreshSeaPreview(); }
        }

        void ConfigureCampaignTeam()
        {
            ResetSteamPresentation();
            foreach(var key in combat.Keys.Where(k=>k<100).ToArray())combat.Remove(key); synergyCounts.Clear(); synergyLevels.Clear();
            foreach(var unit in Units.Where(u=>u.Enabled))
            {
                var s=State(unit);s.Spec=Spec(unit);if(s.Spec==null)continue;
                foreach(var tag in s.Spec.Factions.Concat(s.Spec.Styles))s.Tags.Add(tag);
                s.ItemStacks.Clear();
                foreach(var item in Campaign.Equipment(unit.Instance))
                {
                    s.ItemStacks.TryGetValue(item.Key, out int copies);
                    s.ItemStacks[item.Key] = copies + 1;
                    string tag=BadgeTag(item.Key);if(tag!=null)s.Tags.Add(tag);
                }
                foreach(var tag in s.Tags)synergyCounts[tag]=synergyCounts.TryGetValue(tag,out var n)?n+1:1;
            }
            foreach(var rule in FormationCampaignRules.AllFactions.Concat(FormationCampaignRules.AllStyles))
            {
                int n=synergyCounts.TryGetValue(rule.Id,out var count)?count:0;
                synergyLevels[rule.Id]=rule.Levels.Where(l=>l<=n).DefaultIfEmpty(0).Max();
            }
            foreach(var unit in Units.Where(u=>u.Enabled))ConfigureCampaignFighter(unit);
        }
        static string BadgeTag(string key)
        {
            if(key==null)return null;
            if(key.StartsWith("徽章:"))return key.Split(':')[1];
            if(key.StartsWith("BADGE:"))return key.Substring(6);
            if(key.StartsWith("BADGE_"))return key.Substring(6);
            if(key.EndsWith("徽章"))return key.Replace("徽章","").Replace("运动","").Replace("小队","").Replace("时刻","").Replace("异响","").Replace("接力","");
            return null;
        }
        void ConfigureCampaignFighter(FormationFighter u)
        {
            var s=State(u);var p=s.Spec;if(p==null)return;
            int star=Mathf.Clamp(u.Star-1,0,3);
            float attackMultiplier=FormationCampaignRules.AttackStarMultiplier(p,star+1,Campaign.TalulahCost);
            var training = CampaignTraining;
            float hp=training.HealthPercent,attack=training.AttackPercent,power=0,aspeed=0,armor=0,mr=0,sp=0,dr=0;
            foreach(var item in Campaign.Equipment(u.Instance))
            {
                var r=FormationCampaignRules.FindRecord(item.Key);
                if(r==null&&item.Key.StartsWith("徽章:")&&item.Key.Split(':').Length>2)r=FormationCampaignRules.FindRecord(item.Key.Split(':')[2]);
                if(r==null)continue;
                foreach(var stat in r.Stats)
                    switch(stat.Key){case "hp_pct":hp+=stat.Value;break;case "attack_pct":attack+=stat.Value;break;case "power":power+=stat.Value;break;case "attack_speed":aspeed+=stat.Value;break;case "armor":armor+=stat.Value;break;case "mr":mr+=stat.Value;break;case "sp_per_second":sp+=stat.Value;break;case "dr":dr+=stat.Value;break;}
                if(item.Key=="EE")hp+=Mathf.Min(10,item.Stacks)*.03f;
            }
            if(Campaign.HasAugment("CS1")){hp+=.08f;armor+=3;}if(Campaign.HasAugment("CS2"))aspeed+=.1f;
            if(Campaign.HasAugment("CG6"))hp+=.1f;if(Campaign.HasAugment("CP1"))hp+=.05f;if(Campaign.HasAugment("CP6"))power+=.1f;
            if(Tagged(u,"萨卡兹")&&Level("萨卡兹")>0)
            {
                int l=Level("萨卡兹");bool blood=Campaign.SarkazPact==0||Campaign.SarkazPact==2&&l>=6,heavy=Campaign.SarkazPact==1||Campaign.SarkazPact==2&&l>=6;
                if(blood){if(l<10)hp-=.12f;attack+=l>=6?.55f:l>=4?.35f:.2f;}
                if(heavy){hp+=l>=6?.7f:l>=4?.45f:.25f;s.BaseInterval=p.Interval*(l>=10?1:1.15f);}else s.BaseInterval=p.Interval;
            }else s.BaseInterval=p.Interval;
            if(Level("萨卡兹")>=10){hp+=2.5f;attack+=2;}
            if(Campaign.HasIberiaOption(1))aspeed+=Tagged(u,"伊比利亚")?.40f:.20f;
            if(Tagged(u,"迅攻")){int l=Level("迅攻");aspeed+=l>=6?.5f:l>=4?.3f:l>=2?.15f:0;}
            s.BaseArmor=p.Armor+(FiveStar(u)?50:new[]{0,4,10,18}[star])+armor;s.BaseMR=p.MagicResistance+(FiveStar(u)?30:new[]{0,5,10,15}[star])+mr;
            attack+=Campaign.PreplanId=="P12"?Campaign.VeteranStacks(p.Id)*.02f:0;
            if(p.Id=="B22")attack+=Campaign.RiftbeastGrowthLayers*RiftbeastAttackPerLayer;
            if(Campaign.HasAugment("CG3"))attack+=Mathf.Min(.24f,Mathf.Floor(s.BaseArmor/10)*.04f);
            s.BaseAttack=p.Attack*attackMultiplier*HeroPromotion(u);s.AttackPct=attack;s.Power=power;s.AttackSpeed=aspeed;s.NaturalRate=1+sp;s.DamageReduction=dr;
            s.BaseRange=p.Range+(Campaign.HasAugment("CG4")?.4f:0);s.BaseSpeed=p.MoveSpeed*(Campaign.HasAugment("CS2")?1.1f:1);
            s.BaseSP=HeroRequired(u,p.RequiredSP);
            if(p.Id=="TAL")
            {
                int c=Campaign.TalulahCost;s.BaseAttack=(c==5?560:c==4?300:220)*attackMultiplier;s.BaseSP=c==5?28:c==4?24:20;
                s.BaseArmor=(c==5?26:c==4?18:15)+armor+(FiveStar(u)?50:new[]{0,4,10,18}[star]);s.BaseMR=(c==5?40:c==4?30:28)+mr+(FiveStar(u)?30:new[]{0,5,10,15}[star]);
                if(Campaign.TalulahEnhanced&&c==3){s.AttackPct+=.2f;s.BaseSP=16;}
            }
            float auraAmount=FormationCampaignRules.BaseHealthAtStar(p,star+1,Campaign.TalulahCost)*3;
            bool patriotAura=Units.Any(ally=>ally.Enabled&&Spec(ally)?.Id=="M20"&&ally.Star==3);
            if(patriotAura)hp+=3;
            s.Stacks["patriot_hp_amount"]=auraAmount;s.Stacks["patriot_hp_active"]=patriotAura?1:0;
            u.MaxHealth=FormationCampaignRules.BaseHealthAtStar(p,star+1,Campaign.TalulahCost)*(1+hp);
            if(p.Id=="WIS") { if(Campaign.WisadelSkill==1)s.BaseSP=3;else if(Campaign.WisadelSkill==2)s.BaseSP=24; }
            RefreshCampaignStats(u);u.Health=u.MaxHealth;u.Position=u.SpawnCenter;u.Alive=true;u.Shield=0;
        }
        void RefreshCampaignStats(FormationActor a)
        {
            var s=State(a);float aspeed=s.AttackSpeed+HeroSpeed(a)+Buff(a,"as")+Buff(a,"herald_as")+Buff(a,"herald_burst")+Buff(a,"rush_start")+Buff(a,"can_as")+Buff(a,"cmd_as")+Stack(a,"flywheel")*.04f+Stack(a,"rush")*.03f;
            int relay=Level("接棒");float per=relay>=6?.12f:relay>=4?.08f:.05f;aspeed+=s.HandoffStacks*per+Buff(a,"stage_as");
            if(Tagged(a,"海嗣")&&Level("海嗣")>=6&&seaBursts.Count>=4)aspeed+=.35f;
            a.Interval=s.BaseInterval<=0?0:s.BaseInterval/Mathf.Clamp(1+aspeed-(Buff(a,"cold")>0?.2f:0)-Buff(a,"nerve_slow"),0.1f,3);
            float shieldGuardAttack = Buff(a,"shieldguard_attack") > 0 && Units.Any(u=>Key(u)=="M18"&&u.Alive&&u.Shield>0) ? Buff(a,"shieldguard_attack") : 0;
            a.Attack=s.BaseAttack*(1+s.AttackPct+Buff(a,"attack")+Buff(a,"can_attack")+Buff(a,"patriot_attack")+Buff(a,"cmd_attack")+shieldGuardAttack+Stack(a,"stone")*.05f+Stack(a,"blooddebt")*.05f);
            a.Armor=s.BaseArmor+Stack(a,"fold");a.MagicResistance=Mathf.Min(80,s.BaseMR+Stack(a,"fold"));a.Range=s.BaseRange;
            float guardSlow = a is FormationFighter fighter ? GuardMovementSlow(fighter) : 0;
            a.MoveSpeed=s.BaseSpeed*(1+Buff(a,"move")+Buff(a,"cmd_move"))*(1-guardSlow);
            if(a is FormationFighter f)
            {
                if (difficultyValues.Count > 0) a.MoveSpeed *= DifficultyMoveFactor(f);
                float baseRequired=s.BaseSP;
                int manualCopies = Math.Max(1, ItemCount(a, "CF"));
                if(s.Spec?.Recovery!="攻击"&&!(s.Spec?.Id=="WIS"&&Campaign.WisadelSkill==1))baseRequired=Mathf.Max(s.BaseSP*.7f,s.BaseSP-Mathf.Min(4*manualCopies,Stack(a,"manual")));
                a.SkillRequired=baseRequired;
            }
        }
        float Power(FormationActor a) => 1+State(a).Power+Buff(a,"can_power")+Buff(a,"power")+Buff(a,"yi_power")+Buff(a,"cmd_power")+Stack(a,"measure")*.03f+Stack(a,"coil")*.06f+Stack(a,"prism")*.05f+Stack(a,"furnace")*.06f+Stack(a,"reactor")*.025f+(Campaign.HasAugment("CP5")?Mathf.Min(.4f,State(a).HandoffStacks*.08f):0);
        bool AttackRecovery(FormationActor a) => State(a).Spec?.Recovery=="攻击" || Key(a)=="WIS"&&Campaign.WisadelSkill==1;
        void GainSP(FormationActor a,float amount,bool attackPoint=false,bool echo=false)
        {
            if(a==null||a.SkillRequired<=0||a is FormationFighter fighter&&SnowBossFreezeRemaining(fighter)>0)return;var s=State(a);
            if(AttackRecovery(a)&&!attackPoint){s.SPFraction+=amount;amount=Mathf.Floor(s.SPFraction/3);s.SPFraction-=amount*3;}
            float actual=Mathf.Min(amount,Mathf.Max(0,a.SkillRequired-a.SkillCharge));a.SkillCharge+=actual;
            if(echo&&amount>actual)s.Echo=Mathf.Min(new[]{0,0,4,6,8,12}[Mathf.Clamp(Level("同频"),0,5)],s.Echo+amount-actual);
        }
        void BeginCampaignBattle()
        {
            ConfigureCampaignTeam();events.Clear();zones.Clear();Summons.Clear();relaySources.Clear();finalDeaths.Clear();lowHealthRescues.Clear();seaCells.Clear();seaBursts.Clear();seaExtra=0;
            BattleGold=0;killedGuards=0;actionSequence=0;resonanceBeats=0;nextSeaDecay=1;BattleEvents.Clear();SkillCasts.Clear();
            Review.Reset();
            snowBossFrozen.Clear();
            foreach(var d in Defenders){var s=State(d);s.LowestHealth=d.MaxHealth;d.Health=d.MaxHealth;d.Alive=true;d.SkillCharge=s.GuardInitialSP;ResetGuardKit(d);InitializeGuardDifficulty(d);}
            InitialDefenderCount=Defenders.Count(d=>State(d).InitialGuard);
            initialGuardHealth=Defenders.Where(d=>State(d).InitialGuard).Sum(d=>d.MaxHealth+GuardFutureHealth(d));
            foreach(var u in Units.Where(u=>u.Enabled))
            {
                var s=State(u);u.PhaseStage=0;s.NativeLives=0;u.NativePhase=0;u.NativePhaseChangedAt=0;u.NativePhaseReturningUntil=0;s.LastTarget=-1;s.Action=0;u.SkillCharge=Hero(u,"H42")?FormationBalanceV09.Hero(10,12):s.Spec?.InitialSP??0;
                if(Key(u)=="TAL")u.SkillCharge=Campaign.TalulahCost==5?16:Campaign.TalulahCost==4?12:10;
                if(Key(u)=="WIS")u.SkillCharge=Campaign.WisadelSkill==1?0:Campaign.WisadelSkill==2?12:16;
                u.SkillCharge = Mathf.Max(0, u.SkillCharge - DifficultyValue(FormationDifficultyTagId.SuppressedOpening));
                if(Campaign.HasAugment("CS3"))GainSP(u,u.SkillRequired*.2f,true);
                int cfCount = ItemCount(u, "CF"); if(cfCount>0)GainSP(u,u.SkillRequired*Mathf.Min(.5f,.2f*cfCount),true);
                if(FiveStar(u))u.SkillCharge=u.SkillRequired;
                if(Key(u)=="M27")Shield(u,u,u.MaxHealth*.25f,999,"native");
                int cdCount = ItemCount(u, "CD"); if(cdCount>0)Shield(u,u,u.MaxHealth*.18f*cdCount,AssaultLoadout ? 12 : 8,"curtain");
                if(Campaign.HasAugment("CS6")&&Units.Any(v=>v!=u&&v.Enabled&&Vector2.Distance(v.SpawnCenter,u.SpawnCenter)<=1.5f))Shield(u,u,u.MaxHealth*.08f,6,"mutual");
            }
            SetupPairs();SetupSea();SpawnGolem();SetupV08Battle();BeginCommanderBattle();
            openingProtector = AssaultLoadout ? Named("M18") : null;

        }

        void BuildCampaignDefenders()
        {
            foreach (var key in combat.Keys.Where(k => k >= 100).ToArray()) combat.Remove(key);
            Defenders.Clear();
            GuardFormationId = GuardFormationName = null;
            ActivePlaneBoss = null;
            var node = Campaign.CurrentNode;
            ConfigureCombatDifficulty();
            LimitSeconds = node.TimeLimit;
            if (Campaign.SynergyTrial?.IsRiftbeastTrial == true)
            {
                PlaceSingleGuard("D02");
                LimitSeconds = 30;
                var guard = Defenders[0];
                var state = State(guard);
                guard.Health = guard.MaxHealth = state.LowestHealth = 250000;
                guard.Attack = state.BaseAttack = 18;
                guard.Armor = state.BaseArmor = 60;
                guard.SkillRequired = float.PositiveInfinity;
                return;
            }
            if (Campaign.GuardTrialArt is { } trialArt)
            {
                PlaceSingleGuard(trialArt);
                return;
            }
            if (node.DefenderCount == 0) return;

            var (planeBoss, planeBossHealth) = Campaign.IsPractice ? default : FormationPlaneBossPlan.Resolve(Campaign.DefenseSeed, node);
            var boss = planeBoss ?? Campaign.StandaloneBoss ?? FormationCampaignRules.Bosses.FirstOrDefault(entry => entry.NodeId == node.Id);
            if (planeBoss != null || boss?.ArtId is "D27" or "D31" or FormationCampaignRules.MakotoBossArtId)
            {
                var cell = new Vector2Int(Width - 5, 4);
                if (Terrain != null && (!Terrain.CanPlaceDefender(cell) || !Terrain.IsWalkable(cell) || Terrain.HeightAt(cell) > 0))
                    throw new InvalidOperationException($"No legal boss cell for campaign node {node.Id} at {cell}.");
                ActivePlaneBoss = planeBoss;
                AddCampaignDefender(node, null, boss.ArtId, cell, 1, boss,
                    frontPost: planeBoss != null ? true : null,
                    formalBossHealth: planeBoss != null ? planeBossHealth : null);
                if (planeBoss != null)
                {
                    GuardFormationId = planeBoss.ArtId;
                    GuardFormationName = planeBoss.Name;
                }
                return;
            }

            int tier = node.Kind == "遭遇" ? Campaign.CurrentEncounterTier : 1;
            if (!Campaign.IsPractice && PlaceRolledDefense(node, tier, boss)) return;

            var rng = new FormationRandom(unchecked((uint)Seed ^ ((uint)(Campaign.NodeIndex + 1) * 0x9e3779b9u)));
            var north = Terrain?.FirstGuardFormation ?? FormationCampaignRules.NorthGuardFormation;
            var south = Terrain?.SecondGuardFormation ?? FormationCampaignRules.SouthGuardFormation;
            bool preferNorth = rng.Next(2) == 0;
            var primary = preferNorth ? north : south;
            var secondary = preferNorth ? south : north;
            var guards = PlanCampaignGuards(node, primary, secondary);
            if (!CanPlaceGuardFormation(guards)) guards = PlanCampaignGuards(node, primary, primary);
            if (!CanPlaceGuardFormation(guards)) guards = PlanCampaignGuards(node, secondary, secondary);
            if (!CanPlaceGuardFormation(guards))
                throw new InvalidOperationException($"No legal guard formation for campaign node {node.Id}.");

            foreach (var guard in guards)
                AddCampaignDefender(node, guard.Wing, guard.ArtId, guard.Cell, tier, boss, guard.WatchesApproach);
        }

        static bool IsRangedGuard(string id) => FormationCampaignRules.DefenderByArtId(id).Role is 3 or 4;

        static CampaignGuardPlacement[] PlanCampaignGuards(FormationCampaignRules.NodeDefinition node,
            FormationCampaignRules.GuardFormation primary, FormationCampaignRules.GuardFormation secondary)
        {
            var result = new List<CampaignGuardPlacement>(node.DefenderCount);
            bool split = primary != secondary;
            AddLine(node.Front, true);
            AddLine(node.Rear.OrderByDescending(IsRangedGuard).ToArray(), false);
            return result.ToArray();

            void AddLine(string[] artIds, bool front)
            {
                for (int i = 0; i < artIds.Length; i++)
                {
                    var wing = split && i % 2 == 1 ? secondary : primary;
                    int slot = split ? i / 2 : i;
                    var cell = front ? wing.Front[slot] : wing.Rear[slot];
                    bool watchesApproach = !front && slot == 0 && node.Kind != "奖励" && IsRangedGuard(artIds[i]);
                    result.Add(new CampaignGuardPlacement(artIds[i], cell, wing, front, watchesApproach));
                }
            }
        }

        readonly struct CampaignGuardPlacement
        {
            public readonly string ArtId;
            public readonly Vector2Int Cell;
            public readonly FormationCampaignRules.GuardFormation Wing;
            public readonly bool Front, WatchesApproach;

            public CampaignGuardPlacement(string artId, Vector2Int cell, FormationCampaignRules.GuardFormation wing,
                bool front, bool watchesApproach)
            {
                ArtId = artId;
                Cell = cell;
                Wing = wing;
                Front = front;
                WatchesApproach = watchesApproach;
            }
        }

        bool CanPlaceGuardFormation(CampaignGuardPlacement[] guards)
        {
            var occupied = new HashSet<Vector2Int>();
            foreach (var guard in guards)
            {
                if (!occupied.Add(guard.Cell) || Terrain != null && (!Terrain.CanPlaceDefender(guard.Cell) ||
                    guard.Front && Terrain.HeightAt(guard.Cell) > 0)) return false;
                var skillCell = guard.Wing.SkillCell(guard.ArtId);
                if (skillCell is { } cell && (!occupied.Add(cell) || Terrain != null && !Terrain.IsWalkable(cell)))
                    return false;
            }
            return true;
        }

        void AddCampaignDefender(FormationCampaignRules.NodeDefinition node, FormationCampaignRules.GuardFormation formation,
            string artId, Vector2Int cell, int tier, FormationCampaignRules.BossDefinition boss, bool watchesApproach = false,
            int? rolledHealth = null, float formationAttackScale = 1, bool? frontPost = null, float? approachCoverage = null,
            int? formalBossHealth = null)
        {
            var guard = FormationCampaignRules.DefenderByArtId(artId);
            var role = FormationCampaignRules.Defenders[guard.Role];
            bool isBoss = boss?.ArtId == artId;
            bool elite = guard.Rarity == 6;
            // The phased elite kits use normal encounter seats and the stage's health budget.
            bool campaignLineup = formation != null;
            var eliteKit = campaignLineup && !isBoss ? artId switch
            {
                "D31" => FormationCampaignRules.SupernovaBoss,
                FormationCampaignRules.MakotoBossArtId => FormationCampaignRules.MakotoBoss,
                _ => null
            } : null;
            bool supernova = (isBoss || eliteKit != null) && artId == "D31";
            bool makoto = (isBoss || eliteKit != null) && artId == FormationCampaignRules.MakotoBossArtId;
            float health = rolledHealth ?? GuardBaseHealth(node, guard);
            float attack = FormationCampaignRules.RoundedGuardStat(role.Attack, node.AttackScale, elite ? 1.10m : 1m);
            if (!elite && formationAttackScale != 1)
                attack = FormationCampaignRules.RoundedGuardStat(attack, formationAttackScale, 1m);
            bool applyNodeBalance = !Campaign.IsStandaloneBossTrial && !formalBossHealth.HasValue;
            float balanceHealth = applyNodeBalance ? FormationBalanceV09.GuardHealth(node.Id) : 1f;
            float encounterHealth = FormationCampaignRules.RoundedGuardStat(health, FormationCampaignRules.EncounterHealthScale(tier), 1m)*balanceHealth;
            if (eliteKit != null) attack = Mathf.Min(attack, eliteKit.Attack);
            var d = new FormationDefender
            {
                Id = 100 + Defenders.Count,
                Kind = int.Parse(artId.Substring(1)) - 1,
                ArtId = artId,
                Name = guard.Name,
                Healer = guard.Role == 5,
                Position = cell,
                FrontGuardPost = frontPost,
                SkillCell = formation?.SkillCell(artId),
                IsSnowBoss = isBoss && artId == "D27",
                SnowBossPhase = isBoss && artId == "D27" ? 1 : 0,
                IsSupernovaBoss = supernova,
                SupernovaBossPhase = supernova ? 1 : 0,
                IsMakotoBoss = makoto,
                MakotoBossPhase = makoto ? 1 : 0,
                MaxHealth = isBoss ? boss.Health*balanceHealth : campaignLineup && node.Kind == "奖励" ? (rolledHealth.HasValue ? rolledHealth.Value : Mathf.Max(1f, Mathf.Round(health * .01f))) :
                    supernova ? encounterHealth / 2 : encounterHealth,
                Attack = isBoss ? boss.Attack : FormationCampaignRules.RoundedGuardStat(attack, FormationCampaignRules.EncounterAttackScale(tier), 1m),
                Armor = isBoss ? boss.Armor : role.Armor,
                MagicResistance = isBoss ? boss.MagicResistance : role.MagicResistance,
                Range = isBoss ? boss.Range : eliteKit?.Range ?? role.Range,
                Interval = isBoss ? boss.Interval : eliteKit?.Interval ?? (artId == "D32" ? ChenAttackInterval : role.Interval),
                SkillRequired = isBoss ? boss.RequiredSP : eliteKit?.RequiredSP ?? guard.RequiredSP ?? role.RequiredSP,
            };
            if (makoto)
            {
                d.MakotoHealthScale = formalBossHealth is int total ? total * balanceHealth / MakotoTotalHealth :
                    isBoss ? MakotoTrialHealthScale : encounterHealth / MakotoTotalHealth;
                d.MaxHealth = MakotoPhaseHealth(d, 1);
            }
            if (!d.IsSupernovaBoss && !d.IsMakotoBoss) ConfigureArchivedGuard(d);
            if (applyNodeBalance) d.Attack *= FormationBalanceV09.GuardAttack(node.Id);
            // 3-5 uses both phased kits at once, in addition to the regular guards.
            // Only scale those two encounter seats. Solo bosses retain their own budgets.
            if (eliteKit != null && node.Id == "3-5" && AssaultLoadout) d.Attack *= .80f;
            if (combatDifficulty.Level > 1)
            {
                d.Attack = FormationCampaignRules.RoundedGuardStat(d.Attack, combatDifficulty.AttackMultiplier, 1m);
                if (makoto)
                {
                    d.MakotoHealthScale *= combatDifficulty.HealthMultiplier;
                    d.MaxHealth = MakotoPhaseHealth(d, 1);
                }
                else d.MaxHealth = FormationCampaignRules.RoundedGuardStat(d.MaxHealth, combatDifficulty.HealthMultiplier, 1m);
            }
            if (approachCoverage is float rolledCoverage) d.Range = Mathf.Max(d.Range, rolledCoverage);
            else if (watchesApproach)
            {
                // Cover a 3.5-cell attacker on the approach to this wing's first frontliner.
                Vector2 approach = (Vector2)formation.Front[0] - Vector2.right * 3.5f;
                float coverage = Vector2.Distance(cell, approach);
                // Opening lineups still have room to approach the first two full defenses.
                if (node.Id is "1-3" or "1-4") coverage = Mathf.Min(4.25f, coverage);
                d.Range = Mathf.Max(d.Range, coverage);
            }
            ResetActor(d, true, Vector2.left);
            var state = State(d);
            state.Template = guard.Role;
            state.Boss = isBoss;
            state.Elite = elite;
            state.InitialGuard = true;
            state.LowestHealth = d.MaxHealth;
            state.BaseAttack = d.Attack;
            state.BaseArmor = d.Armor;
            state.BaseMR = d.MagicResistance;
            state.BaseInterval = d.Interval;
            state.BaseRange = d.Range;
            if (makoto) d.Range = MakotoHumanRange;
            state.GuardInitialSP = isBoss ? boss.InitialSP : eliteKit?.InitialSP ?? guard.InitialSP ?? role.InitialSP;
            state.GuardActionSeconds = isBoss ? boss.ActionSeconds : eliteKit?.ActionSeconds ?? role.ActionSeconds;
            d.SkillCharge = state.GuardInitialSP;
            Defenders.Add(d);
        }

        void TickCampaign(float dt)
        {
            Hits.RemoveAll(h=>h.At<Clock-3);
            presentationActions.RemoveAll(action=>Math.Max(action.EndAt,action.ContactAt)<Clock-6);
            TickV08Battle(dt);
            TickCommander(dt);
            CompleteSnowBossTransition();
            CompleteSupernovaBossTransition();
            CompleteMakotoBossTransition();
            foreach(var a in Units.Cast<FormationActor>().Concat(Defenders).Concat(Summons).ToArray())
            {
                var s=State(a);a.IsMoving=false;
                s.Shields.RemoveAll(sh=>sh.Until<=Clock||sh.Amount<=.0001f);a.Shield=s.Shields.Sum(sh=>sh.Amount);
                if(a is FormationFighter u&&!a.Alive&&u.Enabled&&!IsHiddenDriver(u))
                {
                    double at=s.NativePending?s.NativeReturnAt:u.RebornAt;u.RespawnRemaining=(float)Math.Max(0,at-Clock);
                    if(Clock+1e-8>=at)ReturnCampaignFighter(u);continue;
                }
                if(!a.Alive||IsHiddenDriver(a))continue;
                if(a is FormationFighter frozen && SnowBossFreezeRemaining(frozen)>0)continue;
                if (s.HeraldHealCooldown > 0) s.HeraldHealCooldown = Math.Max(0, s.HeraldHealCooldown - dt);
                if(s.Spec!=null)
                {
                    RefreshCampaignStats(a);
                    if(!AttackRecovery(a)&&a.SkillRequired>0)
                    {
                        float rate=s.NaturalRate+Buff(a,"king_sp")+Buff(a,"yi_sp")+Stack(a,"reactor")*.12f;
                        if(a==Carry&&HasLive("B11"))rate+=1;if(Key(a)=="B21"&&FiveStar(a)&&s.BusyUntil<=Clock)rate=4;
                        if(LiveFive("B11"))rate=5;
                        rate = Mathf.Min(HasItem(a,"CC")?5.5f:5f, rate);
                        if (Clock < s.DifficultyRechargeUntil) rate *= 1 - DifficultyValue(FormationDifficultyTagId.RechargeInterference);
                        a.SkillCharge=Mathf.Min(a.SkillRequired,a.SkillCharge+rate*dt);
                    }
                    int eeCount = ItemCount(a, "EE");
                    if (eeCount > 0 && a is FormationFighter eeOwner && eeOwner.Health < eeOwner.MaxHealth)
                    {
                        float before = a.Health;
                        CombatHeal(eeOwner,eeOwner,eeOwner.MaxHealth*.012f*eeCount*dt,false,false,showFeedback:false);
                        AddStack(a, "pack_healing", a.Health - before);
                    }
                    if(Key(a)=="M21")CombatHeal(a,(FormationFighter)a,a.MaxHealth*(Hero(a,"H21")?FormationBalanceV09.Hero(.02f,.01f):.02f)*dt,false,false,showFeedback:false);
                    if(Key(a)=="M34"&&(Clock>=5||a.LastHitAt>=0||a.Health<a.MaxHealth)) { if(Stack(a,"awake")==0)AddStack(a,"awake",1,1);SelfLoss((FormationFighter)a,a.MaxHealth*.012f*dt); }
                }
                else if(a is FormationDefender defender && UsesGuardTimeCharge(defender) &&
                    (defender.ArtId is not ("D30" or "D32") && !IsArchivedSignatureGuard(defender.ArtId) || !GuardSkillActive(defender)))
                    a.SkillCharge=Mathf.Min(a.SkillRequired,a.SkillCharge+dt);
                if(s.RecordUntil>0&&Clock>=s.RecordUntil){s.RecordUntil=0;var target=(s.RecordOwner as FormationFighter)!=null?FighterTarget((FormationFighter)s.RecordOwner):null;if(target!=null)CombatDamage(a,target,s.RecordDamage,0,true,false);s.RecordDamage=0;}
            }
            // A fixed ordered queue prevents action haste, multihit, or deaths from recursing.
            while(true)
            {
                var next=events.Where(e=>e.At<=Clock+1e-8).OrderBy(e=>e.At).ThenBy(e=>e.Order).FirstOrDefault();if(next==null)break;events.Remove(next);next.Fire();
            }
            TickZones();
            foreach(var summon in Summons.ToArray())
            {
                if(State(summon).ExpiresAt<=Clock){Summons.Remove(summon);continue;}
                if(summon.Alive)TickCampaignFighter(summon,dt,true);
            }
            if(Phase==FormationPhase.Fighting)
            {
                foreach(var u in Units.Where(u=>u.Enabled&&u.Alive).ToArray())TickCampaignFighter(u,dt,false);
                ApplyCombatSeparation(dt, true);
                foreach(var d in Defenders.Where(d=>d.Alive).ToArray())TickCampaignDefender(d);
                if(RemainingDefenders==0)
                {
                    ReleaseSuiClawsOnClear();
                    Review.ClearedAt = Clock;
                    Phase=FormationPhase.Exiting;
                    engagementSlots.Clear();
                    foreach(var u in Units)
                    {
                        u.TargetId=-1;
                        if (difficultyValues.Count > 0 && u.Enabled && State(u).Spec != null) RefreshCampaignStats(u);
                    }
                }
            }
            if(Phase==FormationPhase.Exiting)foreach(var u in Units.Where(u=>u.Enabled&&u.Alive))if(Clock>=u.ActionUntil)Move(u,new Vector2(Width-1,u.Position.y),dt,false);
            UpdateRiders();
        }

        void TickCampaignFighter(FormationFighter u,float dt,bool summon)
        {
            var s=State(u);
            if(s.NativePending||Buff(u,"stun")>0||Buff(u,"freeze")>0||SnowBossFreezeRemaining(u)>0)return;
            if(s.RidingCarrier!=0){var carrier=Units.FirstOrDefault(v=>v.Id==s.RidingCarrier&&v.Alive);if(carrier!=null)u.Position=CampaignRiderPosition(carrier);}
            bool cadejo=u.ArtId=="B14";
            bool entered=HasEnteredBattleArea(u);
            if(!entered&&!cadejo) { if(Clock>=u.ActionUntil&&s.RidingCarrier==0)Move(u,new Vector2(DeploymentColumns+1,u.Position.y),dt,true);return; }
            if(Key(u)=="M34"&&Stack(u,"awake")==0)return;
            var target=FighterTarget(u);u.TargetId=target?.Id??-1;
            if (!summon && target != null && Key(u) == "M17") TryHeraldTreatment(u);
            if(Clock<u.ActionUntil||s.BusyUntil>Clock)return;
            if(MoveSnowBossInduced(u,dt))return;
            float engageRange = EffectiveAttackRange(u, target);
            if(cadejo&&(!entered||target==null||Vector2.Distance(u.Position,target.Position)>engageRange))
            {
                AdvanceCadejoEngagement(u,target);
                return;
            }
            if(target==null)return;
            if(Key(u)=="M03"&&Stack(u,"contact")==0){AddStack(u,"contact",1,1);GainSP(u,2,true);}
            bool healer=s.Spec?.DamageType=="治疗";
            float targetDistance = Vector2.Distance(u.Position, target.Position);
            if (targetDistance > engageRange && !healer)
            {
                // The opening taunt targets the shield bearer. A ranged guard may already be
                // hitting them while the nearest enemy is still beyond melee reach.
                if (!summon && s.Casts == 0 && s.Spec?.Id == "M18" && !IsMech(u) &&
                    s.Moments.Defend >= 0 && u.SkillCharge + 1e-5f >= u.SkillRequired &&
                    Buff(u, "silence") == 0 && CastCampaignSkill(u, target)) return;
                if (s.RidingCarrier == 0) MoveTowardDefender(u, target, dt, engageRange);
                return;
            }
            engagementSlots[u.Id]=u.Position;
            if(TalulahRainEnd(u)+1e-8>=Clock)return;
            Face(u,target.Position);
            if(!summon&&u.SkillRequired>0&&u.SkillCharge+1e-5>=u.SkillRequired&&Buff(u,"silence")==0)
            {
                float anastasioRange = Mathf.Min(AnastasioSkillRange, engageRange);
                if (Key(u) != "B23" || targetDistance <= anastasioRange)
                {
                    if (CastCampaignSkill(u, target)) return;
                }
                else if (s.RidingCarrier == 0 && (Terrain == null ||
                    Terrain.TryApproach(u.Position, target.Position, anastasioRange, out _, out _)))
                {
                    Move(u, target.Position, dt, true, anastasioRange);
                    return;
                }
            }
            if(u.Interval<=0||Clock+1e-8<u.NextAttackAt)return;
            if(healer)
            {
                var wounded=Units.Where(v=>v.Enabled&&v.Alive&&Vector2.Distance(u.Position,v.Position)<=u.Range&&
                    (v.Health<v.MaxHealth-.0001f||Level("复苏")>=2&&Tagged(v,"复苏"))).OrderBy(v=>v.Health/v.MaxHealth).FirstOrDefault();
                if(wounded==null)return;
                var heal=BeginAction(u,.35,false,wounded,true);
                QueueOrdinaryAction(u,wounded,heal,()=>{CombatHeal(u,wounded,u.Attack*(Key(u)=="B10"?1.4f:1.1f),false,true);CompleteAuto(u,false);});return;
            }
            if(!AllowsOrdinaryAttack(u))return;
            var attack=BeginAction(u,Math.Min(.36,u.Interval*.45),false,target);
            QueueOrdinaryAction(u,target,attack,()=>ResolveOrdinaryAttack(u,target));
        }
        void ResolveOrdinaryAttack(FormationFighter u,FormationDefender target)
        {
            var s=State(u);s.Autos++;HeroOrdinary(u,target);
            if(s.LastTarget!=target.Id){s.Stacks["rush"]=Mathf.Floor(Stack(u,"rush")/2);s.LastTarget=target.Id;}else if(Tagged(u,"迅攻")&&Level("迅攻")>=4)AddStack(u,"rush",1,10);
            string key=Key(u);float mult=key=="M16"?(Hero(u,"H16")?FormationBalanceV09.Hero(.75f,1.2f):.75f):key=="M20"?.4f:key=="WIS"&&Campaign.WisadelSkill==2&&Buff(u,"wisadel")>0?2:1;
            if(key=="M30"&&Stack(u,"fireautos")>0){mult=2.2f;s.Stacks["fireautos"]--;}
            if(key=="M13"&&FrozenForDamage(target))mult*=1.8f;
            int count=key=="GOLEM"&&s.Stage>=3?3:key=="M16"?(Hero(u,"H16")?1:2):key=="M24"?3:key=="WIS"&&Buff(u,"wisadel")>0?(u.Star>=3?5:3):1;
            bool wisadelThree=key=="WIS"&&FiveStar(u)&&Buff(u,"wisadel")>0;
            bool wisadelSecondSkill = key == "WIS" && Campaign.WisadelSkill == 2 && Buff(u,"wisadel") > 0;
            if(wisadelThree)mult=10;
            var victims=wisadelThree?Defenders.Where(enemy=>enemy.Alive).ToArray():Nearby(target.Position,count>1?1.8f:0,count,target);
            int segments=key=="M20"?3:1;
            for(int seg=0;seg<segments;seg++)
            {
                float damage = NativeSegment(u,victims,u.Attack*mult+(key=="SLUG"?u.MaxHealth*.03f:0),wisadelThree?2:s.Spec?.DamageType=="法"?1:0,false,0,false);
                if (wisadelSecondSkill && damage > 0) AchievementBattleEvidence |= FormationAchievementBattleEvidence.WisadelSkillTwo;
            }
            if(key=="M29"&&u.Shield>0)foreach(var v in victims)CombatDamage(u,v,u.Attack*.8f,1,false,false);
            if(key=="SLUG"&&s.Autos%4==0)foreach(var v in Nearby(target.Position,1.2f,3,target))CombatDamage(u,v,(u.Attack+u.MaxHealth*.03f)*.6f,0,false,false);
            foreach(var v in victims)
            {
                if(key=="M35")Element(u,v,6,false);if(key=="M34")Element(u,v,10,false);if(key=="M36")Element(u,v,15,false);if(key=="M30")Element(u,v,mult>1?24:12,true);
                if(HasItem(u,"AD")) ApplyArmorBreak(u, v);
                if(Tagged(u,"雪怪")&&Level("雪怪")>=2&&s.Autos%3==0)Cold(v);
            }
            HeroAfterOrdinary(u,target);
            if(key=="M28")AddStack(u,"stone",1,10);
            if(key=="B14"&&s.Autos%3==0)SpawnDog(u);
            CompleteAuto(u,true);
        }
        FormationPresentationAction BeginAction(FormationActor a,double duration,bool skill,FormationActor target=null,bool heal=false)
        {
            PreserveActivePresentationContext(a);
            var s=State(a);s.Action=++actionSequence;s.ActionHits=0;s.ComboPerAction=0;s.SkillTargets.Clear();s.SkillSPReturned=0;s.PromptReturned=0;s.SkillBeats=0;
            double nextInterval = skill ? duration : a.Interval;
            if (!skill && !heal && Clock >= 45 && a is FormationFighter body && difficultyValues.Count > 0 && IsDifficultyBody(body))
                nextInterval /= 1 - DifficultyValue(FormationDifficultyTagId.BattleFatigue);
            a.LastActionAt=Clock;a.ActionUntil=Clock+duration;a.NextAttackAt=Math.Max(a.NextAttackAt,Clock+nextInterval);
            if(skill)s.Stacks["saint_segments"]=0;
            if(skill){a.LastSkillAt=Clock;a.SkillAnimation=Key(a)=="B22"?"Attack_2":Key(a)=="WIS"?(Campaign.WisadelSkill==1?"Skill_1":Campaign.WisadelSkill==2?"Skill_2_Begin":"Skill_3_Begin"):"skill";}
            bool wisadelSkillTwoAttack=!skill&&Key(a)=="WIS"&&Campaign.WisadelSkill==2&&Buff(a,"wisadel")>0;
            a.PresentationAction=skill?a.SkillAnimation:wisadelSkillTwoAttack?"Skill_2_Loop":"attack";a.PresentationStartedAt=Clock;a.PresentationDuration=duration;
            s.Stacks["tape_auto"]=0;s.Stacks["af_cast_added"]=0;s.Stacks["last_skill_raw"]=0;s.SkillDamage.Clear();s.SkillHealing.Clear();s.SkillShields.Clear();
            if(target==null&&a is FormationFighter fighter)
            {
                heal=State(a).Spec?.DamageType=="治疗";
                target=heal?Units.Where(u=>u.Enabled&&u.Alive).OrderBy(u=>u.Health/u.MaxHealth).FirstOrDefault():FighterTarget(fighter);
            }
            if(heal&&target!=null&&a is FormationFighter)Face(a,target.Position);
            return BeginPresentation(a,target,skill,heal,duration);
        }
        void CompleteAuto(FormationFighter u,bool attack)
        {
            var s=State(u);
            if(attack&&AttackRecovery(u))GainSP(u,LiveFive("B11")?3:1,true);
            if (attack) TryRushOpening(u);
            if(Key(u)=="B22")GainSP(u,1);
            int abCount = ItemCount(u, "AB"); if(attack&&abCount>0)AddStack(u,"flywheel",abCount,12*abCount);
            int bfCount = ItemCount(u, "BF"); if(attack&&bfCount>0)AddStack(u,"coil",bfCount,8*bfCount);
            int bbCount = ItemCount(u, "BB");
            if (attack && s.Autos % 3 == 0 && bbCount > 0 && FighterTarget(u) is { } victim)
            {
                int type = s.Spec?.DamageType == "法" ? 1 : s.Spec?.DamageType == "真" ? 2 : 0;
                float loss = CombatDamage(u, victim, u.Attack * bbCount, type, false, false, out _, extraArmorIgnore: .25f);
                AddStack(u, "magazine_count", 1);
                AddStack(u, "magazine_damage", loss);
            }
            if(attack&&s.Autos%3==0)
            {
                ClockworkRecovery(u);
                if(Tagged(u,"迅攻")&&Level("迅攻")>=6)GainSP(u,AttackRecovery(u)?1:2,AttackRecovery(u));
                if(u==Carry&&((HasLive("B11")&&!LiveFive("B11"))||Buff(u,"yi_sp")>0)&&AttackRecovery(u))GainSP(u,1,true);
            }
            if(u==Carry&&HasLive("B13")&&Clock-s.LastBless>=.35)
            {s.LastBless=Clock;if(!AttackRecovery(u))GainSP(u,1);else if(s.Autos%2==0)GainSP(u,1,true);}
            if(AttackRecovery(u)&&Buff(u,"king_sp")>0)GainSP(u,1,true);
            Beat(u,1,false);
        }
    }
}
