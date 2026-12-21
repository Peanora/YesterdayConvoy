using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed class FormationPvpUnit : FormationFighter
    {
        public PvpSide Side;
        public bool IsCreep;
        public bool IsSummon;
        public int Cost = 1;
        public string DamageType = "物";
        public string UnitKey;
        public int TalulahCost = 3;
        public bool TalulahEnhanced;
        public int WisadelSkill = 3;
        internal float HealthLost, DamageBlocked;
        internal double FirstCastAt = -1;
        internal int SkillUses;
        public int RiftbeastLayers;
        public int ExpeditionStacks;
        public float SkillPowerScalar = 1f;
        public string[] Items = Array.Empty<string>();
        public readonly HashSet<string> Tags = new HashSet<string>(StringComparer.Ordinal);
    }

    /// <summary>
    /// Pure C#, deterministic fixed-step (40 Hz) symmetric 2-team PvP combat engine.
    /// Supports both Monster-vs-Monster PvP duels and TFT-style Monster-vs-Creep neutral rounds.
    /// Does not mutate any PvE campaign state.
    /// </summary>
    public sealed partial class FormationPvpBattleModel
    {
        public const double StepSeconds = 0.025;
        const float PersonalSpace = 0.90f;

        public sealed class TeamState
        {
            public PvpSide Side;
            public string PlayerName;
            public bool IsCreepTeam;
            public int MudrockXp;
            public int Level = 3;
            public int CarryId = -1;
            public string IberiaChoice = "狂信";
            public int SarkazPact;
            public bool SarkazBloodPact = true;
            public int ResonanceLeaderId = -1;
            public int ResonancePartnerId = -1;
            public int PromptPairAId = -1;
            public int PromptPairBId = -1;
            public int RelayReceiverId = -1;
            public int TheatreLeadId = -1;
            public Vector2? SuiCentre;
            public readonly List<Vector2> SeaCells = new List<Vector2>();
            public readonly HashSet<string> NerveBurstSpecies = new HashSet<string>(StringComparer.Ordinal);
            public int SeaExpandedCount;
            public bool SeaSixAttackSpeedGranted;
            public double LastSnowBreakAt = -100;
            public int BattleGold;
            public double NextGolemVShieldAt = double.PositiveInfinity;
            public int GolemTier;
            public readonly HashSet<string> Augments = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, int> SynergyCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            public readonly Dictionary<string, int> SynergyLevels = new Dictionary<string, int>(StringComparer.Ordinal);
            public float ResonanceBeats;
            public bool SaintTeamSaveUsed;
            public int HandoffTriggeredCount;
            public readonly HashSet<int> HandoffSources = new HashSet<int>();
            public double LastTheaterSaveAt = -100;
            public double TheaterActiveUntil = -100;
            public int TheaterHelperId = -1;
            public readonly HashSet<int> UsedTheaterAllies = new HashSet<int>();
            public int InitialNonSummonCount;
        }

        sealed class UnitRuntime
        {
            public float BaseMaxHealth, BaseAttack, BaseArmor, BaseMR, BaseInterval, BaseSpeed, BaseRange, BaseMaxMana;
            public float AttackPct, Power, DamageAmp, AttackSpeedBonus, NaturalManaRate, DamageReduction, HealReceivedBonus, ShieldPowerBonus;
            public float ActionSeconds = 0.85f;
            public int Autos, Casts, ComboHits, NativeSegments, TargetSwitchHits;
            public int LastTargetId = -1;
            public int SecondLifeStage; // 0 = first life, 1 = transitioning, 2 = phase 2 active
            public double Phase2WakeAt = double.NegativeInfinity;
            public bool LowHpShieldUsed, AugmentWillUsed, WisadelModeActive, SteamEntered;
            public double WisadelModeUntil = double.NegativeInfinity;
            public double WisadelChannelUntil = double.NegativeInfinity;
            public double SuiManifestUntil = double.NegativeInfinity;
            public Vector2 SuiManifestCenter;
            public double NextTickHealAt, NextCreepSkillAt;
            public float DamageTakenAccum, ShieldAbsorbedAccum, HealDoneAccum;
            public double LastReflectAt = -100, LastHealManaAt = -100, LastDefStackAt = -100, LastRescueAt = -100, LastEmberManaAt = -100;
            public int RescueUses;
            public int RidingCarrierId = -1;
            public int PassengerId = -1;
            public bool AwakeActive;
            public int RevivalShieldSkillStacks;
            public int CastTargetSequence;
            public int LastCastSequenceForBlast = -1;
            public readonly HashSet<int> BlastTargetsThisCast = new HashSet<int>();
            public float ColdUntil = -100f, FreezeUntil = -100f, FreezeImmuneUntil = -100f;
            public float StunUntil = -100f, TauntUntil = -100f, InvulnUntil = -100f;
            public float BurnMeter, NervousMeter;
            public double BurnImmuneUntil = -100, NervousImmuneUntil = -100;
            public double LastBurnMeterAt = -100, LastNervousMeterAt = -100;
            public float BurnDotDps;
            public double BurnDotUntil = -100;
            public int BurnDotSourceId = -1;
            public bool EternalBurn;
            public double EternalBurnUntil = -100;
            public int EternalBurnSourceId = -1;
            public double NextDotTickAt;
            public readonly Dictionary<string, float> Stacks = new Dictionary<string, float>(StringComparer.Ordinal);
            public readonly Dictionary<string, BuffEntry> Buffs = new Dictionary<string, BuffEntry>(StringComparer.Ordinal);
            public readonly List<ShieldEntry> Shields = new List<ShieldEntry>();
            public double SummonExpireAt = double.PositiveInfinity;
            public int SummonOwnerId = -1;
            public bool ArmorTriggered, GuardAlert;
            public float ReflectAbsorbed;
            public double LastCurtainAt = -100, LastShatterAt = -100, LastArmorCounterAt = -100;
            public double NextM17PulseAt = 4.0;
            public int YiChessStacks;
            public int B23CastBonus;
        }

        sealed class BuffEntry
        {
            public float Value;
            public double Until;
        }

        sealed class ShieldEntry
        {
            public string Key;
            public float Amount;
            public double Until;
        }

        sealed class ScheduledEffect
        {
            public double At;
            public int Order;
            public FormationPresentationAction Action;
            public Action Run;
        }

        public int Round { get; private set; }
        public int BattleSeed { get; private set; }
        public bool IsCreepRound { get; private set; }
        public FormationPhase Phase { get; private set; } = FormationPhase.Preparation;
        public double Clock { get; private set; }
        public bool Paused;
        public float Speed = 1f;
        public bool OvertimeActive => Clock >= FormationPvpRules.OvertimeStartSeconds;
        public double TimeRemaining => Math.Max(0.0, FormationPvpRules.MaxCombatSeconds - Clock);
        public int WinnerSide { get; private set; } = -1; // 0 = Blue, 1 = Red, -1 = Draw / Undecided

        public readonly TeamState[] Teams = { new TeamState { Side = PvpSide.Blue }, new TeamState { Side = PvpSide.Red } };
        public readonly List<FormationPvpUnit> Units = new List<FormationPvpUnit>();
        public readonly List<FormationHit> Hits = new List<FormationHit>();
        public readonly List<FormationPresentationAction> PresentationActions = new List<FormationPresentationAction>();
        internal readonly List<FormationBattleModel.LegacyZoneSnapshot> VisualZones = new List<FormationBattleModel.LegacyZoneSnapshot>();
        internal readonly List<FormationCadejoBlink> CadejoBlinks = new List<FormationCadejoBlink>();
        internal readonly List<FormationSuiClawStrike> SuiClawStrikes = new List<FormationSuiClawStrike>();
        public readonly List<Vector2> SeaCells = new List<Vector2>();
        public readonly List<string> BattleEvents = new List<string>();
        int activeImpactIndex;

        public int BattleGoldFor(PvpSide side) => Teams[(int)side]?.BattleGold ?? 0;

        struct PvpRng
        {
            uint state;
            public PvpRng(uint seed) { state = seed == 0 ? 0x6D2B79F5u : seed; }
            public uint NextUInt() { uint x = state; x ^= x << 13; x ^= x >> 17; x ^= x << 5; state = x; return x; }
            public int Next(int max) => max <= 0 ? 0 : (int)(NextUInt() % (uint)max);
        }

        readonly Dictionary<int, UnitRuntime> runtime = new Dictionary<int, UnitRuntime>();
        readonly List<ScheduledEffect> scheduled = new List<ScheduledEffect>();
        readonly List<FormationPvpUnit> separationScratch = new List<FormationPvpUnit>(24);
        PvpRng rng;
        double accumulator;
        int nextUnitId = 1000;
        int scheduleOrder;
        int presentationSequence;
        FormationPresentationAction activeAction;
        double nextSnowPulseAt = 2.0;

        public bool Running => Phase == FormationPhase.Fighting;
        public int AliveCount(PvpSide side, bool includeSummons = false)
        {
            int count = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Side == side && u.Alive && (includeSummons || !u.IsSummon)) count++;
            }
            return count;
        }

        public int LivingCombatantCount(PvpSide side)
        {
            int count = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Side != side || u.IsSummon) continue;
                if (u.Alive || (runtime.TryGetValue(u.Id, out var rt) && rt.SecondLifeStage == 1))
                    count++;
            }
            return count;
        }

        public float TotalHealthFraction(PvpSide side)
        {
            float hp = 0f, max = 0f;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Side != side || u.IsSummon) continue;
                max += Mathf.Max(1f, u.MaxHealth);
                if (u.Alive) hp += Mathf.Max(0f, u.Health);
            }
            return max > 0f ? hp / max : 0f;
        }

        internal bool IsCarry(FormationPvpUnit unit) => Teams[(int)unit.Side].CarryId == unit.Id;

        public float TotalDamageDone(PvpSide side)
        {
            float sum = 0f;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Side == side) sum += Units[i].DamageDone;
            return sum;
        }

        public void SetupPvpMatch(int round, int battleSeed, FormationPvpRosterSnapshot blue, FormationPvpRosterSnapshot red)
        {
            ResetInternal(round, battleSeed, isCreepRound: false);
            PopulateTeamFromSnapshot(PvpSide.Blue, blue, mirrorToRight: false);
            PopulateTeamFromSnapshot(PvpSide.Red, red, mirrorToRight: true);
            FinalizeSetup();
        }

        public void SetupCreepRound(int round, int battleSeed, FormationPvpRosterSnapshot blue)
        {
            ResetInternal(round, battleSeed, isCreepRound: true);
            PopulateTeamFromSnapshot(PvpSide.Blue, blue, mirrorToRight: false);
            PopulateCreepTeam(round);
            FinalizeSetup();
        }

        public void StartBattle()
        {
            if (Phase != FormationPhase.Preparation) return;
            Phase = FormationPhase.Fighting;
            Paused = false;
            ApplyBattleStartTriggers();
            CheckResolution();
        }

        void ResetInternal(int round, int battleSeed, bool isCreepRound)
        {
            Round = Math.Max(1, round);
            BattleSeed = battleSeed;
            IsCreepRound = isCreepRound;
            Clock = 0;
            accumulator = 0;
            Paused = false;
            Speed = 1f;
            WinnerSide = -1;
            Phase = FormationPhase.Preparation;
            Units.Clear();
            Hits.Clear();
            PresentationActions.Clear();
            VisualZones.Clear();
            CadejoBlinks.Clear();
            SuiClawStrikes.Clear();
            SeaCells.Clear();
            BattleEvents.Clear();
            runtime.Clear();
            scheduled.Clear();
            echoes.Clear();
            nextUnitId = 1000;
            scheduleOrder = 0;
            presentationSequence = 0;
            activeAction = null;
            activeImpactIndex = 0;
            nextSnowPulseAt = 2.0;
            rng = new PvpRng(unchecked((uint)(battleSeed == 0 ? 20261208 : battleSeed)));

            Teams[0] = new TeamState { Side = PvpSide.Blue, PlayerName = "蓝方" };
            Teams[1] = new TeamState { Side = PvpSide.Red, PlayerName = isCreepRound ? "野怪防线" : "红方", IsCreepTeam = isCreepRound };
        }

        void PopulateTeamFromSnapshot(PvpSide side, FormationPvpRosterSnapshot snapshot, bool mirrorToRight)
        {
            var team = Teams[(int)side];
            if (snapshot == null) return;
            team.PlayerName = string.IsNullOrWhiteSpace(snapshot.PlayerName) ? (side == PvpSide.Blue ? "蓝方" : "红方") : snapshot.PlayerName;
            team.MudrockXp = snapshot.MudrockXp;
            team.Level = Math.Max(1, snapshot.Level);
            team.IberiaChoice = string.IsNullOrEmpty(snapshot.IberiaChoice) ? "狂信" : snapshot.IberiaChoice;
            team.SarkazPact = snapshot.SarkazPact;
            team.SarkazBloodPact = snapshot.SarkazBloodPact;
            if (snapshot.SuiCentreCell >= 0)
            {
                int col = snapshot.SuiCentreCell % FormationBattleModel.Width;
                int row = snapshot.SuiCentreCell / FormationBattleModel.Width;
                Vector2 raw = new Vector2(col, row);
                team.SuiCentre = mirrorToRight
                    ? FormationPvpRules.MirrorDeploymentPosition(raw, Vector2Int.one)
                    : raw;
            }
            if (snapshot.Augments != null)
                foreach (string aug in snapshot.Augments)
                    if (!string.IsNullOrEmpty(aug)) team.Augments.Add(aug);

            var units = snapshot.Units ?? Array.Empty<FormationPvpUnitSnapshot>();
            // Deterministic order by Instance then ArtId
            var ordered = units.Where(u => u != null && !string.IsNullOrEmpty(u.ArtId))
                .OrderBy(u => u.Instance).ThenBy(u => u.ArtId, StringComparer.Ordinal).ToArray();

            int idBase = side == PvpSide.Blue ? 100 : 500;
            for (int i = 0; i < ordered.Length; i++)
            {
                var snap = ordered[i];
                var stats = FormationPvpRules.StatsForUnit(snap.ArtId, snap.Star, snap.TalulahCost);
                var catalog = FormationUnitCatalog.Find(snap.ArtId);
                var footprint = catalog?.Footprint ?? Vector2Int.one;
                Vector2 anchor = new Vector2(snap.SpawnX, snap.SpawnY);
                Vector2 placedAnchor = mirrorToRight
                    ? FormationPvpRules.MirrorDeploymentPosition(anchor, footprint)
                    : new Vector2(Mathf.Clamp(anchor.x, 0, FormationBattleModel.DeploymentColumns - footprint.x),
                                  Mathf.Clamp(anchor.y, 0, FormationBattleModel.Height - footprint.y));
                Vector2 center = FormationPvpRules.AnchorToCenter(placedAnchor, footprint);

                var unit = new FormationPvpUnit
                {
                    Id = idBase + i,
                    Slot = i,
                    Instance = snap.Instance > 0 ? snap.Instance : idBase + i,
                    Side = side,
                    IsCreep = false,
                    IsSummon = false,
                    Enabled = true,
                    Alive = true,
                    Name = string.IsNullOrEmpty(snap.Name) ? stats.Name : snap.Name,
                    ArtId = snap.ArtId,
                    UnitKey = stats.Id,
                    Cost = stats.Cost,
                    Star = stats.Star,
                    DamageType = stats.DamageType,
                    TalulahCost = snap.TalulahCost,
                    TalulahEnhanced = snap.TalulahEnhanced,
                    WisadelSkill = snap.WisadelSkill <= 0 ? 3 : snap.WisadelSkill,
                    RiftbeastLayers = snap.RiftbeastLayers,
                    ExpeditionStacks = snap.ExpeditionStacks,
                    SkillPowerScalar = stats.SkillPowerScalar,
                    Items = snap.Items != null ? (string[])snap.Items.Clone() : Array.Empty<string>(),
                    Spawn = placedAnchor,
                    Position = center,
                    Facing = side == PvpSide.Blue ? Vector2.right : Vector2.left,
                    MaxHealth = stats.MaxHealth,
                    Health = stats.MaxHealth,
                    Attack = stats.Attack,
                    Armor = stats.Armor,
                    MagicResistance = stats.MagicResistance,
                    Range = stats.Range,
                    Interval = stats.AttackInterval,
                    MoveSpeed = stats.MoveSpeed,
                    SkillRequired = stats.MaxMana,
                    SkillCharge = stats.InitialMana,
                };

                PopulateUnitTags(unit);
                var rt = new UnitRuntime
                {
                    BaseMaxHealth = stats.MaxHealth,
                    BaseAttack = stats.Attack,
                    BaseArmor = stats.Armor,
                    BaseMR = stats.MagicResistance,
                    BaseInterval = stats.AttackInterval,
                    BaseSpeed = stats.MoveSpeed,
                    BaseRange = stats.Range,
                    BaseMaxMana = stats.MaxMana,
                    ActionSeconds = stats.ActionSeconds,
                    NaturalManaRate = FormationPvpRules.BaseNaturalManaPerSecond,
                    NextDotTickAt = 1.0,
                    NextTickHealAt = 1.0
                };
                Units.Add(unit);
                runtime[unit.Id] = rt;
            }

            team.InitialNonSummonCount = ordered.Length;
            ComputeTeamSynergies(team);
            PickTeamCarry(team, snapshot.CarryInstance);
            ResolveTeamTraitRoles(team, snapshot, mirrorToRight);
            ApplyTeamPreBattleStats(team);
        }

        void ResolveTeamTraitRoles(TeamState team, FormationPvpRosterSnapshot snapshot, bool mirrorToRight)
        {
            FormationPvpUnit FindTagged(int inst, string trait, int excludeId = -1)
            {
                if (inst > 0)
                {
                    var picked = Units.FirstOrDefault(u => u.Side == team.Side && !u.IsSummon && u.Instance == inst && u.Id != excludeId && u.Tags.Contains(trait));
                    if (picked != null) return picked;
                }
                return Units.FirstOrDefault(u => u.Side == team.Side && !u.IsSummon && u.Id != excludeId && u.Tags.Contains(trait));
            }

            var resLead = FindTagged(snapshot.ResonanceLeaderInstance, "同频");
            var resPartner = resLead != null ? FindTagged(snapshot.ResonancePartnerInstance, "同频", resLead.Id) : null;
            team.ResonanceLeaderId = resLead?.Id ?? -1;
            team.ResonancePartnerId = resPartner?.Id ?? -1;

            var promptA = FindTagged(snapshot.PromptPairA, "提词");
            var promptB = promptA != null ? FindTagged(snapshot.PromptPairB, "提词", promptA.Id) : null;
            team.PromptPairAId = promptA?.Id ?? -1;
            team.PromptPairBId = promptB?.Id ?? -1;

            var relayRecv = FindTagged(snapshot.RelayReceiverInstance, "接棒");
            team.RelayReceiverId = relayRecv?.Id ?? team.CarryId;

            var theatreLead = FindTagged(snapshot.TheatreLeadInstance, "剧场");
            team.TheatreLeadId = theatreLead?.Id ?? team.CarryId;

            // Abyssal SeaCells setup (4/7/10 contiguous cells on the enemy/midfield side)
            int seaLv = SynergyLevel(team, "海嗣");
            if (seaLv >= 2)
            {
                int count = seaLv >= 6 ? 10 : seaLv >= 4 ? 7 : 4;
                if (snapshot.SeaCellIds != null && snapshot.SeaCellIds.Length > 0)
                {
                    foreach (int cellId in snapshot.SeaCellIds.Distinct().Take(count))
                    {
                        int c = cellId % FormationBattleModel.Width;
                        int r = cellId / FormationBattleModel.Width;
                        Vector2 p = mirrorToRight ? new Vector2(FormationBattleModel.Width - 1 - c, r) : new Vector2(c, r);
                        if (p.x >= 0 && p.x < FormationBattleModel.Width && p.y >= 0 && p.y < FormationBattleModel.Height)
                            team.SeaCells.Add(p);
                    }
                }
                if (team.SeaCells.Count == 0)
                {
                    var anchorUnit = Units.FirstOrDefault(u => u.Side == team.Side && !u.IsSummon && u.Tags.Contains("海嗣"));
                    Vector2 centre = anchorUnit != null
                        ? new Vector2(Mathf.Clamp(anchorUnit.Position.x + (team.Side == PvpSide.Blue ? 3.5f : -3.5f), 2f, FormationBattleModel.Width - 3f), anchorUnit.Position.y)
                        : new Vector2(team.Side == PvpSide.Blue ? 12f : 9f, 3.5f);
                    var candidates = Enumerable.Range(1, FormationBattleModel.Width - 2)
                        .SelectMany(x => Enumerable.Range(0, FormationBattleModel.Height).Select(y => new Vector2(x, y)))
                        .OrderBy(p => (p - centre).sqrMagnitude).ThenBy(p => p.x).ThenBy(p => p.y);
                    team.SeaCells.AddRange(candidates.Take(count));
                }
                foreach (var cell in team.SeaCells)
                    if (!SeaCells.Contains(cell)) SeaCells.Add(cell);
            }
        }

        void PopulateCreepTeam(int round)
        {
            var team = Teams[(int)PvpSide.Red];
            var squad = FormationPvpRules.BuildCreepSquad(round);
            int idBase = 700;
            for (int i = 0; i < squad.Length; i++)
            {
                var c = squad[i];
                var unit = new FormationPvpUnit
                {
                    Id = idBase + i,
                    Slot = i,
                    Instance = idBase + i,
                    Side = PvpSide.Red,
                    IsCreep = true,
                    IsSummon = false,
                    Enabled = true,
                    Alive = true,
                    Name = c.Name,
                    ArtId = c.ArtId,
                    UnitKey = c.ArtId,
                    Cost = 1,
                    Star = 1,
                    DamageType = c.DamageType,
                    Spawn = new Vector2(c.Col, c.Row),
                    Position = new Vector2(c.Col, c.Row),
                    Facing = Vector2.left,
                    MaxHealth = c.Health,
                    Health = c.Health,
                    Attack = c.Attack,
                    Armor = c.Armor,
                    MagicResistance = c.MagicResistance,
                    Range = c.Range,
                    Interval = c.Interval,
                    MoveSpeed = 0f,
                    SkillRequired = 75f,
                    SkillCharge = 15f,
                    SkillPowerScalar = 1f
                };
                Units.Add(unit);
                runtime[unit.Id] = new UnitRuntime
                {
                    BaseMaxHealth = c.Health,
                    BaseAttack = c.Attack,
                    BaseArmor = c.Armor,
                    BaseMR = c.MagicResistance,
                    BaseInterval = c.Interval,
                    BaseSpeed = 0f,
                    BaseRange = c.Range,
                    BaseMaxMana = 75f,
                    ActionSeconds = 0.85f,
                    NaturalManaRate = 1.2f,
                    NextDotTickAt = 1.0,
                    NextTickHealAt = 1.0
                };
            }
            team.InitialNonSummonCount = squad.Length;
        }

        void PopulateUnitTags(FormationPvpUnit unit)
        {
            unit.Tags.Clear();
            var spec = FormationCampaignRules.Find(unit.ArtId);
            if (spec != null)
            {
                foreach (var f in spec.Factions) unit.Tags.Add(f);
                foreach (var s in spec.Styles) unit.Tags.Add(s);
            }
            if (unit.Items != null)
            {
                foreach (string key in unit.Items)
                {
                    string emblemTrait = FormationCampaignRun.BadgeTrait(key);
                    if (!string.IsNullOrEmpty(emblemTrait)) unit.Tags.Add(emblemTrait);
                }
            }
        }

        void ComputeTeamSynergies(TeamState team)
        {
            team.SynergyCounts.Clear();
            team.SynergyLevels.Clear();
            var seenKinds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var u in Units)
            {
                if (u.Side != team.Side || u.IsSummon || u.IsCreep) continue;
                if (!seenKinds.Add(u.UnitKey)) continue;
                foreach (string tag in u.Tags)
                {
                    team.SynergyCounts[tag] = (team.SynergyCounts.TryGetValue(tag, out int prev) ? prev : 0) + 1;
                }
            }
            foreach (var rec in FormationCampaignRules.AllFactions.Concat(FormationCampaignRules.AllStyles))
            {
                if (!team.SynergyCounts.TryGetValue(rec.Id, out int count) || count <= 0) continue;
                int active = 0;
                foreach (int lv in rec.Levels)
                    if (count >= lv) active = lv;
                if (active > 0) team.SynergyLevels[rec.Id] = active;
            }
        }

        void PickTeamCarry(TeamState team, int preferredInstance)
        {
            FormationPvpUnit best = null;
            if (preferredInstance > 0)
                best = Units.FirstOrDefault(u => u.Side == team.Side && !u.IsSummon && u.Instance == preferredInstance);
            if (best == null)
            {
                best = Units.Where(u => u.Side == team.Side && !u.IsSummon)
                    .OrderByDescending(u => u.Items?.Length ?? 0)
                    .ThenByDescending(u => u.Cost * 10 + u.Star * 3)
                    .ThenByDescending(u => u.Attack)
                    .ThenBy(u => u.Id)
                    .FirstOrDefault();
            }
            team.CarryId = best?.Id ?? -1;
        }

        void ApplyTeamPreBattleStats(TeamState team)
        {
            int sarkaz = SynergyLevel(team, "萨卡兹");
            int swift = SynergyLevel(team, "迅攻");
            int revival = SynergyLevel(team, "复苏");
            int mudrock = SynergyLevel(team, "泥岩");
            int abyssal = SynergyLevel(team, "海嗣");
            int iberia = SynergyLevel(team, "伊比利亚");

            foreach (var u in Units)
            {
                if (u.Side != team.Side || u.IsCreep || u.IsSummon) continue;
                var rt = runtime[u.Id];
                float hpPct = 0f;
                float atkPct = 0f;
                float asBonus = 0f;
                float armorBonus = 0f;
                float mrBonus = 0f;
                float drBonus = 0f;
                float powerBonus = 0f;
                float manaRegenBonus = 0f;
                float startManaPct = 0f;

                // Items static stats
                int cfCount = 0;
                if (u.Items != null)
                {
                    foreach (string itemKey in u.Items)
                    {
                        if (itemKey == "CF") cfCount++;
                        var rec = FormationCampaignRules.FindRecord(itemKey);
                        if (rec?.Stats == null) continue;
                        if (rec.Stats.TryGetValue("attack_pct", out float a)) atkPct += a * 0.85f;
                        if (rec.Stats.TryGetValue("attack_speed", out float s)) asBonus += s * 0.90f;
                        if (rec.Stats.TryGetValue("sp_per_second", out float sp)) manaRegenBonus += sp * 3.0f;
                        if (rec.Stats.TryGetValue("armor", out float ar)) armorBonus += ar * 1.4f;
                        if (rec.Stats.TryGetValue("mr", out float mr)) mrBonus += mr * 1.4f;
                        if (rec.Stats.TryGetValue("dr", out float dr)) drBonus += dr * 0.75f;
                        if (rec.Stats.TryGetValue("hp_pct", out float hp)) hpPct += hp * 0.85f;
                        if (rec.Stats.TryGetValue("power", out float pw)) powerBonus += pw * 0.85f;
                    }
                }
                if (cfCount > 0) startManaPct += Mathf.Min(0.50f, cfCount * 0.20f);

                // Steam Knight mech form bonus
                if (u.UnitKey == "STEAM")
                {
                    hpPct += 0.45f;
                    armorBonus += 14f;
                    rt.SteamEntered = true;
                }

                // Riftbeast growth layers (capped for PvP balance: +3.5% ATK per layer, max 12)
                if (u.UnitKey == "B22" && u.RiftbeastLayers > 0)
                    atkPct += Mathf.Clamp(u.RiftbeastLayers, 0, 12) * 0.035f;

                // Expedition pack (EE) accumulated stacks (+3% MaxHP per stack, up to 10)
                if (u.ExpeditionStacks > 0)
                    hpPct += Mathf.Clamp(u.ExpeditionStacks, 0, 10) * 0.03f;

                // Talulah enhanced lock bonus
                if (u.UnitKey == "TAL" && u.TalulahEnhanced)
                {
                    atkPct += 0.16f;
                    powerBonus += 0.20f;
                }

                // Faction & Style static bonuses
                if (sarkaz >= 10)
                {
                    hpPct += 0.80f;
                    atkPct += 0.85f;
                }
                else if (sarkaz >= 2 && u.Tags.Contains("萨卡兹"))
                {
                    bool dualPact = sarkaz >= 6;
                    bool heavy = dualPact || team.SarkazPact == 2 || (team.SarkazPact == 0 && !team.SarkazBloodPact);
                    bool blood = dualPact || !heavy;
                    if (blood)
                    {
                        hpPct -= 0.12f;
                        atkPct += sarkaz >= 6 ? 0.50f : sarkaz >= 4 ? 0.32f : 0.20f;
                    }
                    if (heavy)
                    {
                        u.Interval *= 1.15f;
                        rt.BaseInterval = u.Interval;
                        hpPct += sarkaz >= 6 ? 0.62f : sarkaz >= 4 ? 0.40f : 0.25f;
                    }
                }

                // Iberia B23 / B25 reciprocity
                if (iberia >= 2)
                {
                    if (u.UnitKey == "B25") asBonus += 0.15f;
                    if (u.UnitKey == "B23") armorBonus += 8f;
                }

                if (swift >= 2 && u.Tags.Contains("迅攻"))
                    asBonus += swift >= 6 ? 0.50f : swift >= 4 ? 0.30f : 0.15f;

                if (revival >= 2 && u.Tags.Contains("复苏"))
                    rt.HealReceivedBonus += revival >= 6 ? 0.40f : revival >= 4 ? 0.25f : 0.15f;

                if (mudrock >= 2 && u.Tags.Contains("泥岩"))
                    rt.ShieldPowerBonus += mudrock >= 5 ? 0.40f : mudrock >= 3 ? 0.25f : 0.15f;

                if (abyssal >= 2 && u.Tags.Contains("海嗣"))
                    drBonus += abyssal >= 6 ? 0.22f : abyssal >= 4 ? 0.15f : 0.10f;

                if (iberia >= 2 && team.IberiaChoice == "狂信")
                    asBonus += u.Tags.Contains("伊比利亚") ? 0.35f : 0.20f;

                // PvP Augments static bonuses
                if (team.Augments.Contains("PVP_S2")) { hpPct += 0.10f; armorBonus += 8f; mrBonus += 8f; }
                if (team.Augments.Contains("PVP_S3")) { asBonus += 0.14f; rt.BaseSpeed *= 1.12f; }
                if (team.Augments.Contains("PVP_S4")) { rt.HealReceivedBonus += 0.15f; }
                if (team.Augments.Contains("PVP_S6")) { startManaPct += 0.25f; }
                if (team.Augments.Contains("PVP_G3")) { rt.DamageAmp += 0.12f; }
                if (team.Augments.Contains("PVP_G4")) { powerBonus += 0.22f; manaRegenBonus += 1.5f; }
                if (team.Augments.Contains("PVP_G6"))
                {
                    hpPct += 0.16f;
                    if (u.Range <= 1.55f) { armorBonus += 18f; mrBonus += 18f; }
                }
                if (team.Augments.Contains("PVP_P3")) { atkPct += 0.25f; powerBonus += 0.30f; asBonus += 0.18f; }
                if (team.Augments.Contains("PVP_P5")) { hpPct += 0.25f; }

                rt.AttackPct = atkPct;
                rt.Power = powerBonus;
                rt.AttackSpeedBonus = asBonus;
                rt.DamageReduction = Mathf.Clamp(drBonus, 0f, 0.60f);
                rt.NaturalManaRate += manaRegenBonus;

                u.MaxHealth = Mathf.Round(rt.BaseMaxHealth * (1f + hpPct));
                u.Health = u.MaxHealth;
                u.Attack = Mathf.Round(rt.BaseAttack * (1f + atkPct));
                u.Armor = rt.BaseArmor + armorBonus;
                u.MagicResistance = rt.BaseMR + mrBonus;
                u.MoveSpeed = rt.BaseSpeed;
                if (u.SkillRequired > 0f && startManaPct > 0f)
                    u.SkillCharge = Mathf.Min(u.SkillRequired, u.SkillCharge + u.SkillRequired * startManaPct);
            }
        }

        void FinalizeSetup()
        {
            Units.Sort((a, b) => a.Id.CompareTo(b.Id));
        }

        void ApplyBattleStartTriggers()
        {
            for (int t = 0; t < 2; t++)
            {
                var team = Teams[t];
                if (team.IsCreepTeam) continue;

                // Ride synergy ("搭个便车" 2/4/6): pair small/medium Ride passengers with Heavy carriers
                int rideLv = SynergyLevel(team, "便车");
                if (rideLv >= 2)
                {
                    int maxPairs = rideLv >= 6 ? 2 : 1;
                    int made = 0;
                    var used = new HashSet<int>();
                    var passengers = Units.Where(u => u.Side == team.Side && !u.IsSummon && u.Tags.Contains("便车") &&
                        FormationCampaignRules.Find(u.ArtId)?.Size != "重").ToArray();
                    foreach (var p in passengers)
                    {
                        if (made >= maxPairs || used.Contains(p.Id)) break;
                        var carrier = Units.Where(u => u.Side == team.Side && !u.IsSummon && u != p && !used.Contains(u.Id) &&
                            FormationCampaignRules.Find(u.ArtId)?.Size == "重")
                            .OrderBy(u => (u.Position - p.Position).sqrMagnitude).ThenBy(u => u.Id).FirstOrDefault();
                        if (carrier == null) continue;
                        runtime[p.Id].RidingCarrierId = carrier.Id;
                        runtime[carrier.Id].PassengerId = p.Id;
                        used.Add(p.Id);
                        used.Add(carrier.Id);
                        made++;
                        if (rideLv >= 4)
                        {
                            carrier.MaxHealth = Mathf.Round(carrier.MaxHealth * 1.20f);
                            carrier.Health = carrier.MaxHealth;
                        }
                        if (rideLv >= 6)
                            runtime[p.Id].DamageAmp += 0.25f;
                        p.Position = carrier.Position;
                    }
                }

                // Mudrock Colossus summon (XP + natural star sum + count driven, tiers I..V matching PvE)
                int mudrock = SynergyLevel(team, "泥岩");
                if (mudrock >= 2)
                {
                    var nativeMudrock = Units.Where(u => u.Side == team.Side && !u.IsSummon &&
                        FormationCampaignRun.HasNativeTrait(u.ArtId, "泥岩")).ToArray();
                    var mudrockUnits = nativeMudrock.Length > 0 ? nativeMudrock
                        : Units.Where(u => u.Side == team.Side && !u.IsSummon && u.Tags.Contains("泥岩")).ToArray();
                    if (mudrockUnits.Length > 0)
                    {
                        int starSum = mudrockUnits.Sum(u => u.Star);
                        int count = team.SynergyCounts.TryGetValue("泥岩", out int c) ? c : mudrockUnits.Length;
                        int xp = team.MudrockXp;
                        int tier = xp >= 80 && starSum >= 9 && count >= 5 && team.Level >= 9 ? 5
                            : xp >= 50 && starSum >= 7 && count >= 3 ? 4
                            : xp >= 24 && starSum >= 5 && count >= 3 ? 3
                            : xp >= 8 && starSum >= 3 && count >= 2 ? 2 : 1;
                        team.GolemTier = tier;
                        float avgHp = mudrockUnits.Average(u => u.MaxHealth);
                        float avgAtk = mudrockUnits.Average(u => u.Attack);
                        float hpMult = tier == 5 ? 4.2f : (1.25f + tier * 0.35f);
                        float atkMult = tier == 5 ? 2.4f : (0.85f + tier * 0.22f);
                        Vector2 spawn = mudrockUnits[0].Position + (team.Side == PvpSide.Blue ? new Vector2(0.8f, 0f) : new Vector2(-0.8f, 0f));
                        SpawnSummon(mudrockUnits[0], "GOLEM", $"泥岩巨像 {tier}阶", spawn,
                            avgHp * hpMult, avgAtk * atkMult,
                            52f + tier * 8f, 44f + tier * 6f, 1.3f, 1.65f, 0.9f, double.PositiveInfinity);
                        if (tier >= 5)
                        {
                            foreach (var ally in Units.Where(u => u.Side == team.Side && !u.IsSummon))
                                runtime[ally.Id].ShieldPowerBonus += 0.15f;
                            team.NextGolemVShieldAt = 0.01;
                        }
                    }
                }

                foreach (var u in Units.ToArray())
                {
                    if (u.Side != team.Side || u.IsSummon) continue;
                    if (team.CarryId == u.Id && Units.Any(a => a.Side == u.Side && a.UnitKey == "M17"))
                        runtime[u.Id].AttackSpeedBonus += .12f;
                    // Unit passive battle-start shields
                    if (u.UnitKey == "M27") GrantShield(u, u, u.MaxHealth * 0.22f, 8.0, "m27_start");
                    if (HasItem(u, "CD")) GrantShield(u, u, u.MaxHealth * 0.18f, 12.0, "item_cd");
                    if (team.Augments.Contains("PVP_S4")) GrantShield(u, u, u.MaxHealth * 0.10f, 8.0, "aug_s4");
                    if (u.UnitKey == "M03") GainMana(u, 20f);
                }
            }
        }

        public void Advance(float realDt)
        {
            if (Paused || !Running || float.IsNaN(realDt) || float.IsInfinity(realDt) || realDt <= 0f) return;
            accumulator += realDt * Mathf.Clamp(Speed, 0.25f, 4f);
            while (Running)
            {
                double remaining = FormationPvpRules.MaxCombatSeconds - Clock;
                if (remaining <= 1e-8)
                {
                    ResolveTimeout();
                    break;
                }
                double step = Math.Min(StepSeconds, remaining);
                if (accumulator + 1e-6 < step) break;
                accumulator = Math.Max(0, accumulator - step);
                Clock += step;
                Tick((float)step);
                CheckResolution();
            }
        }

        public void SimulateToCompletion()
        {
            Paused = false;
            if (Phase == FormationPhase.Preparation) StartBattle();
            int guard = 0;
            while (Running && guard++ < 5000)
            {
                double remaining = FormationPvpRules.MaxCombatSeconds - Clock;
                if (remaining <= 1e-8)
                {
                    ResolveTimeout();
                    break;
                }
                double step = Math.Min(StepSeconds, remaining);
                Clock += step;
                Tick((float)step);
                CheckResolution();
            }
        }

        void Tick(float dt)
        {
            // Run scheduled delayed impacts (multi-hit skills, delayed AoEs)
            if (scheduled.Count > 0)
            {
                scheduled.Sort((a, b) =>
                {
                    int cmp = a.At.CompareTo(b.At);
                    return cmp != 0 ? cmp : a.Order.CompareTo(b.Order);
                });
                while (scheduled.Count > 0 && scheduled[0].At <= Clock + 1e-8)
                {
                    var item = scheduled[0];
                    scheduled.RemoveAt(0);
                    var prevAction = activeAction;
                    activeAction = item.Action;
                    item.Run?.Invoke();
                    FinishEchoIfReady();
                    activeAction = prevAction;
                }
            }

            // Mudrock Colossus V periodic team shield (every 8s, 20% MaxHP shield for 8s)
            for (int t = 0; t < 2; t++)
            {
                var team = Teams[t];
                if (team.GolemTier >= 5 && Clock >= team.NextGolemVShieldAt)
                {
                    team.NextGolemVShieldAt = Clock + 8.0;
                    var golem = Units.FirstOrDefault(u => u.Side == team.Side && u.Alive && u.ArtId == "GOLEM");
                    if (golem != null)
                        foreach (var ally in Units.Where(a => a.Side == team.Side && a.Alive && !a.IsSummon))
                            GrantShield(golem, ally, ally.MaxHealth * 0.20f, 8.0, "golem_v");
                }
            }

            // Update Ride ("搭个便车") passengers to follow their living carrier (dismount if carrier dies)
            for (int i = 0; i < Units.Count; i++)
            {
                var p = Units[i];
                var prt = runtime[p.Id];
                if (prt.RidingCarrierId < 0) continue;
                var carrier = Units.FirstOrDefault(a => a.Id == prt.RidingCarrierId);
                if (carrier == null || !carrier.Alive)
                {
                    if (carrier != null && runtime.TryGetValue(carrier.Id, out var crt)) crt.PassengerId = -1;
                    prt.RidingCarrierId = -1;
                }
                else if (p.Alive && !IsCrowdControlled(prt))
                {
                    p.Position = carrier.Position;
                }
            }

            // 6-Yeti periodic global chill pulse
            if (Clock >= nextSnowPulseAt)
            {
                nextSnowPulseAt += 8.0;
                for (int t = 0; t < 2; t++)
                {
                    if (SynergyLevel(Teams[t], "雪怪") < 6) continue;
                    var enemies = LivingEnemies((PvpSide)t);
                    for (int i = 0; i < enemies.Length; i++) ApplyCold(enemies[i]);
                }
            }

            // Tick all units in deterministic Id order
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                var rt = runtime[u.Id];

                // Phase-2 revival wake-up
                if (!u.Alive && rt.SecondLifeStage == 1 && Clock >= rt.Phase2WakeAt)
                {
                    CompletePhase2Revive(u, rt);
                    continue;
                }
                if (!u.Alive) continue;

                // Summon expiration
                if (u.IsSummon && Clock >= rt.SummonExpireAt)
                {
                    u.Alive = false;
                    u.Health = 0;
                    u.LastDeathAt = Clock;
                    continue;
                }

                // Expire buffs & shields
                ExpireShieldsAndBuffs(u, rt);

                // Periodic DOTs (burn / eternal burn) & periodic regen (EE, Iberia, M21)
                TickPeriodicEffects(u, rt, dt);
                if (!u.Alive) continue;

                // Elemental bar decay after 4s idle
                if (rt.BurnMeter > 0f && Clock - rt.LastBurnMeterAt >= 4.0)
                    rt.BurnMeter = Mathf.Max(0f, rt.BurnMeter - 5f * dt);
                if (rt.NervousMeter > 0f && Clock - rt.LastNervousMeterAt >= 4.0)
                    rt.NervousMeter = Mathf.Max(0f, rt.NervousMeter - 5f * dt);

                // Natural mana regen
                if (u.SkillRequired > 0f)
                {
                    float regen = rt.NaturalManaRate + Stack(rt, "cc_mana") * 0.35f + BuffValue(rt, "yi_mana") + BuffValue(rt, "wk_mana");
                    if (OvertimeActive) regen *= 1.5f;
                    GainMana(u, regen * dt);
                }

                // Herald passive heal pulse every 4s
                if (u.UnitKey == "M17" && Clock >= rt.NextM17PulseAt)
                {
                    rt.NextM17PulseAt = Clock + 4.0;
                    var injured = LowestHealthAllies(u.Side, 1, u.Position, 3.5f);
                    if (injured.Length > 0)
                        ApplyHeal(u, injured[0], u.Attack * 0.80f + injured[0].MaxHealth * 0.02f);
                }

                // Stunned / Frozen cannot act or move
                if (IsCrowdControlled(rt))
                {
                    u.IsMoving = false;
                    continue;
                }

                // Wait for ongoing cast/attack action animation lock
                if (Clock < u.ActionUntil)
                {
                    u.IsMoving = false;
                    continue;
                }

                // Select target (or ally for pure healers)
                var target = SelectEnemyTarget(u);
                if (target == null)
                {
                    u.IsMoving = false;
                    u.TargetId = -1;
                    continue;
                }
                u.TargetId = target.Id;

                // Cast skill when mana is full
                bool canCast = u.SkillRequired > 0f && u.SkillCharge + 1e-4f >= u.SkillRequired;
                float distToTarget = Vector2.Distance(u.Position, target.Position);
                bool inCastRange = u.DamageType == "治疗" || u.UnitKey is "M17" or "M18" or "M20" or "M25" or "M32" or "B09" or "B10" or "B11" or "B13" or "B21"
                    || distToTarget <= u.Range + 0.45f;

                if (canCast && inCastRange)
                {
                    u.IsMoving = false;
                    FaceToward(u, target.Position);
                    if (u.IsCreep)
                        CastCreepSkill(u, rt, target);
                    else
                        CastPvpUnitSkill(u, rt, target);
                    continue;
                }

                // Pure healers heal lowest ally when in range instead of marching into melee
                if (u.DamageType == "治疗" && u.Interval > 0f)
                {
                    var injured = LowestHealthAllies(u.Side, 1, u.Position, u.Range + 1.2f);
                    var healTarget = injured.Length > 0 ? injured[0] : LowestHealthAllies(u.Side, 1, u.Position, 20f).FirstOrDefault();
                    if (healTarget != null)
                    {
                        float healDist = Vector2.Distance(u.Position, healTarget.Position);
                        if (healDist <= u.Range + 0.35f)
                        {
                            u.IsMoving = false;
                            FaceToward(u, healTarget.Position);
                            if (Clock >= u.NextAttackAt) PerformBasicHeal(u, rt, healTarget);
                            continue;
                        }
                        if (!u.IsCreep) MoveToward(u, rt, healTarget.Position, dt);
                        else u.IsMoving = false;
                        continue;
                    }
                }

                // Passive no-basic-attack units (M33, B21) still position gently
                if (u.Interval <= 0.05f)
                {
                    float desiredDist = u.UnitKey == "M33" ? 1.4f : 3.2f;
                    if (!u.IsCreep && distToTarget > desiredDist) MoveToward(u, rt, target.Position, dt);
                    else u.IsMoving = false;
                    continue;
                }

                // Creeps follow PvE rules: stay stationary and attack enemies that enter their range
                if (u.IsCreep)
                {
                    u.IsMoving = false;
                    if (distToTarget <= u.Range + 0.25f)
                    {
                        FaceToward(u, target.Position);
                        if (Clock >= u.NextAttackAt) PerformBasicAttack(u, rt, target);
                    }
                    continue;
                }

                // Move into attack range or perform basic attack
                float approach = u.Range;
                if (rt.PassengerId >= 0 && u.MoveSpeed > 0 && u.UnitKey is not ("B14" or "B21"))
                {
                    var rider = Units.FirstOrDefault(a => a.Id == rt.PassengerId && a.Alive);
                    if (rider != null && rider.Range > 0 && rider.Interval > .05f && rider.DamageType != "治疗")
                        approach = Mathf.Min(approach, rider.Range);
                }
                if (distToTarget > approach + 0.12f)
                {
                    if (rt.RidingCarrierId < 0) MoveToward(u, rt, target.Position, dt);
                    else u.IsMoving = false;
                }
                else
                {
                    u.IsMoving = false;
                    FaceToward(u, target.Position);
                    ApplySoftSeparation(u, dt * 0.45f);
                    if (Clock >= u.NextAttackAt)
                        PerformBasicAttack(u, rt, target);
                }
            }
        }

        void MoveToward(FormationPvpUnit u, UnitRuntime rt, Vector2 dest, float dt)
        {
            Vector2 delta = dest - u.Position;
            float mag = delta.magnitude;
            if (mag < 0.001f) { u.IsMoving = false; return; }
            float speed = u.MoveSpeed * (OvertimeActive ? 1f + FormationPvpRules.OvertimeMoveSpeedBonus : 1f);
            if (BuffValue(rt, "move_boost") > 0f) speed *= 1f + BuffValue(rt, "move_boost");
            if (BuffValue(rt, "slow") > 0f) speed *= Mathf.Max(0.4f, 1f - BuffValue(rt, "slow"));
            Vector2 step = delta / mag * Mathf.Min(mag, speed * dt);
            u.Position = ClampBoard(u.Position + step);
            ApplySoftSeparation(u, dt);
            u.IsMoving = true;
            u.GroundDistanceTravelled += step.magnitude;
            FaceToward(u, dest);
        }

        void ApplySoftSeparation(FormationPvpUnit u, float dt)
        {
            Vector2 push = Vector2.zero;
            for (int i = 0; i < Units.Count; i++)
            {
                var other = Units[i];
                if (other == u || !other.Alive) continue;
                Vector2 diff = u.Position - other.Position;
                float dist = diff.magnitude;
                if (dist >= PersonalSpace) continue;
                Vector2 dir = dist > 0.001f ? diff / dist : new Vector2(u.Id > other.Id ? 0.5f : -0.5f, u.Id % 2 == 0 ? 0.5f : -0.5f);
                push += dir * ((PersonalSpace - dist) / PersonalSpace);
            }
            if (push.sqrMagnitude > 0.0001f)
                u.Position = ClampBoard(u.Position + Vector2.ClampMagnitude(push, 1.5f) * (dt * 1.4f));
        }

        static Vector2 ClampBoard(Vector2 pos) =>
            new Vector2(Mathf.Clamp(pos.x, 0.25f, FormationBattleModel.Width - 1.25f),
                        Mathf.Clamp(pos.y, 0.25f, FormationBattleModel.Height - 1.25f));

        static void FaceToward(FormationPvpUnit u, Vector2 targetPos)
        {
            Vector2 d = targetPos - u.Position;
            if (Mathf.Abs(d.x) > 0.02f) u.Facing = d.x >= 0f ? Vector2.right : Vector2.left;
        }

        FormationPvpUnit SelectEnemyTarget(FormationPvpUnit u)
        {
            PvpSide enemySide = Opposite(u.Side);
            FormationPvpUnit taunter = null;
            float taunterDist = float.MaxValue;
            FormationPvpUnit current = null;
            FormationPvpUnit nearest = null;
            float nearestDist = float.MaxValue;

            for (int i = 0; i < Units.Count; i++)
            {
                var e = Units[i];
                if (e.Side != enemySide || !e.Alive) continue;
                // Ride passengers cannot be directly targeted by melee units while mounted
                if (u.Range <= 1.55f && runtime[e.Id].RidingCarrierId >= 0) continue;
                float dist = (e.Position - u.Position).sqrMagnitude;
                if (Clock < runtime[e.Id].TauntUntil && dist < taunterDist)
                {
                    taunter = e;
                    taunterDist = dist;
                }
                if (e.Id == u.TargetId && dist <= (u.Range + 0.65f) * (u.Range + 0.65f))
                    current = e;
                if (dist < nearestDist)
                {
                    nearest = e;
                    nearestDist = dist;
                }
            }
            if (runtime[u.Id].RidingCarrierId >= 0 && nearestDist <= (u.Range + .12f) * (u.Range + .12f))
            {
                float reach = (u.Range + .12f) * (u.Range + .12f);
                if (taunterDist > reach) taunter = null;
                if (current != null && (current.Position - u.Position).sqrMagnitude > reach) current = null;
            }
            if (taunter != null) return taunter;
            if (current != null) return current;
            if (nearest != null) return nearest;
            // Fallback: if all remaining enemies are mounted passengers, allow targeting them
            for (int i = 0; i < Units.Count; i++)
            {
                var e = Units[i];
                if (e.Side != enemySide || !e.Alive) continue;
                float dist = (e.Position - u.Position).sqrMagnitude;
                if (dist < nearestDist) { nearest = e; nearestDist = dist; }
            }
            return nearest;
        }

        FormationPresentationAction RecordPresentationAction(FormationPvpUnit u, FormationPvpUnit target, bool isSkill, bool isHeal, double duration, string anim)
        {
            float dist = target != null ? Vector2.Distance(u.Position, target.Position) : 0f;
            bool ranged = u.Range > 1.75f && dist > 1.3f;
            double windup = Math.Min(duration * 0.25, 0.16);
            double flight = ranged ? Math.Min(0.32, dist * 0.045) : 0.0;
            string resolvedAnim = anim;
            if (isSkill && (string.IsNullOrEmpty(anim) || anim == "cast"))
                resolvedAnim = ResolvePvpSkillAnimation(u);
            else if (!isSkill && (string.IsNullOrEmpty(anim) || anim == "attack") && u.UnitKey == "B22")
                resolvedAnim = "Attack";

            bool hasProjectile = FormationProjectileProfiles.TryFor(u.ArtId, u.NativePhase, out var projectile);
            var action = new FormationPresentationAction
            {
                Sequence = ++presentationSequence,
                ActorId = u.Id,
                TargetId = target?.Id ?? -1,
                At = Clock,
                LaunchedAt = Clock + windup,
                ContactAt = Clock + windup + flight,
                EndAt = Clock + duration,
                From = u.Position,
                To = target != null ? target.Position : u.Position + u.Facing * 2f,
                Skill = isSkill,
                Heal = isHeal,
                Rate = 2f,
                Animation = resolvedAnim,
                ProjectileMovement = hasProjectile ? projectile.MovementClass : null,
                ProjectileRaiseHeight = hasProjectile ? projectile.RaiseHeight : (ranged ? 0.32f : 0f),
                NativePhase = u.NativePhase
            };
            PresentationActions.Add(action);
            if (PresentationActions.Count > 240) PresentationActions.RemoveRange(0, 60);
            return action;
        }

        static string ResolvePvpSkillAnimation(FormationPvpUnit u)
        {
            if (u == null) return "cast";
            return u.UnitKey switch
            {
                "TAL" => u.TalulahCost <= 3
                    ? (u.NativePhase > 0 ? "Skill_1_B" : "Skill_1_A")
                    : (u.NativePhase > 0 ? "Skill_2_B" : "Skill_2_A"),
                "WIS" => u.WisadelSkill == 1 ? "Skill_1" : u.WisadelSkill == 2 ? "Skill_2_Begin" : "Skill_3_Begin",
                "B04" => u.NativePhase > 0 ? "Skill_2" : "Skill_1",
                "B21" => "Skill_Begin_A",
                "STEAM" => "Skill_1_Begin_A",
                _ => "cast"
            };
        }

        internal void AddVisualZone(FormationPvpUnit source, Vector2 center, float radius, double duration, string kind, IReadOnlyList<Vector2Int> cells = null)
        {
            VisualZones.Add(new FormationBattleModel.LegacyZoneSnapshot
            {
                SourceId = source.Id,
                Kind = kind,
                Center = center,
                At = Clock,
                Until = Clock + duration,
                Radius = radius,
                Cells = cells
            });
            if (VisualZones.Count > 80) VisualZones.RemoveAll(z => z.Until <= Clock);
        }

        void ApplyAutoBonuses(FormationPvpUnit u, UnitRuntime rt)
        {
            if (HasItem(u, "BC") && (rt.Autos == 1 || rt.Autos % 3 == 0))
                GainMana(u, FormationCampaignRules.Find(u.UnitKey)?.Recovery == "攻击" ||
                    u.UnitKey == "WIS" && u.WisadelSkill == 1 ? 1 : 3);
            if (rt.Autos != 1 || !u.Tags.Contains("迅攻")) return;
            int swift = SynergyLevel(Teams[(int)u.Side], "迅攻");
            if (swift >= 2) GiveBuff(rt, "swift_start", swift >= 6 ? .25f : swift >= 4 ? .20f : .15f, 6);
        }

        void PerformBasicHeal(FormationPvpUnit u, UnitRuntime rt, FormationPvpUnit ally)
        {
            float interval = EffectiveAttackInterval(u, rt);
            u.LastActionAt = Clock;
            u.NextAttackAt = Clock + interval;
            u.ActionUntil = Clock + Math.Min(0.45, interval * 0.55);
            u.PresentationAction = "attack";
            u.PresentationStartedAt = Clock;
            u.PresentationDuration = Math.Min(0.55, interval * 0.7);
            u.PresentationRate = 2f;
            rt.Autos++;

            activeAction = RecordPresentationAction(u, ally, isSkill: false, isHeal: true, u.PresentationDuration, "attack");
            float amount = EffectiveAttack(u, rt) * 1.15f + ally.MaxHealth * 0.03f;
            ApplyHeal(u, ally, amount);
            activeAction = null;
            ApplyAutoBonuses(u, rt);
            GainMana(u, FormationPvpRules.ManaPerAuto);
            AddResonanceBeat(Teams[(int)u.Side], 1f);
        }

        void PerformBasicAttack(FormationPvpUnit u, UnitRuntime rt, FormationPvpUnit target)
        {
            float interval = EffectiveAttackInterval(u, rt);
            u.LastActionAt = Clock;
            u.NextAttackAt = Clock + interval;
            u.ActionUntil = Clock + Math.Min(0.38, interval * 0.45);
            u.PresentationAction = "attack";
            u.PresentationStartedAt = Clock;
            u.PresentationDuration = Math.Min(0.52, interval * 0.65);
            u.PresentationRate = 2f;
            rt.Autos++;
            activeAction = RecordPresentationAction(u, target, isSkill: false, isHeal: false, u.PresentationDuration, "attack");

            // Swift 4-piece ramping AS on same target
            if (rt.LastTargetId == target.Id) rt.TargetSwitchHits = Math.Min(10, rt.TargetSwitchHits + 1);
            else { rt.LastTargetId = target.Id; rt.TargetSwitchHits /= 2; }

            int dmgType = DamageTypeCode(u.DamageType);
            float raw = EffectiveAttack(u, rt);

            // Unit-specific basic attack quirks
            if (u.UnitKey == "SLUG")
                raw += u.MaxHealth * 0.03f;
            if (u.UnitKey == "M13" && Clock < runtime[target.Id].FreezeUntil)
                raw *= 1.55f;
            if (u.UnitKey == "M30" && Stack(rt, "fireautos") > 0f)
            {
                AddStack(rt, "fireautos", -1f, 99f);
                raw *= 1.65f;
                ApplyElement(u, target, 24f, isFire: true);
            }
            if (u.UnitKey == "M28")
                AddStack(rt, "stone", 1f, 10f);
            if (u.UnitKey == "M29")
                DealDamage(u, target, EffectiveAttack(u, rt) * 0.45f, 1, isSkill: false, isNative: false);

            // Multi-target basic attacks (M16, M24, Wisadel S2)
            if (u.UnitKey == "M16")
            {
                var targets = NearbyEnemies(u.Side, target.Position, 2.5f, 2, target);
                for (int i = 0; i < targets.Length; i++)
                    DealNativeDamage(u, targets[i], raw * 0.72f, dmgType, isSkill: false, isArea: false);
            }
            else if (u.UnitKey == "M24")
            {
                var targets = NearbyEnemies(u.Side, target.Position, 1.8f, 3, target);
                bool hitAny = false;
                for (int i = 0; i < targets.Length; i++)
                    hitAny |= DealNativeDamage(u, targets[i], raw * 0.85f, 1, isSkill: false, isArea: false) > 0f;
                if (hitAny)
                {
                    var low = LowestHealthAllies(u.Side, 1, u.Position, 3.0f);
                    if (low.Length > 0) ApplyHeal(u, low[0], EffectiveAttack(u, rt) * 0.55f + low[0].MaxHealth * 0.02f);
                }
            }
            else if (u.UnitKey == "WIS" && rt.WisadelModeActive && Clock < rt.WisadelModeUntil)
            {
                var targets = NearbyEnemies(u.Side, target.Position, 2.6f, 3, target);
                for (int i = 0; i < targets.Length; i++)
                    DealNativeDamage(u, targets[i], raw * 1.15f, 0, isSkill: false, isArea: true);
            }
            else
            {
                DealNativeDamage(u, target, raw, dmgType, isSkill: false, isArea: false);
            }

            // Slug 4th auto splash
            if (u.UnitKey == "SLUG" && rt.Autos % 4 == 0)
            {
                foreach (var e in NearbyEnemies(u.Side, target.Position, 1.4f, 3, target))
                    if (e != target) DealDamage(u, e, raw * 0.55f, 0, isSkill: false, isNative: false);
            }

            // On-hit elemental/status passives
            if (u.UnitKey == "M35") ApplyElement(u, target, 10f, isFire: false);
            if (u.UnitKey == "M30") ApplyElement(u, target, 14f, isFire: true);
            if (u.UnitKey == "M34") ApplyElement(u, target, 12f, isFire: false);
            if (u.UnitKey == "M36") ApplyElement(u, target, 16f, isFire: false);
            if (u.UnitKey == "B14" && rt.Autos % 3 == 0 && CountSummonsOf(u.Id) < 2)
            {
                SpawnSummon(u, "P14H", "黑流猎犬", u.Position + u.Facing * 0.6f,
                    u.MaxHealth * 0.32f, EffectiveAttack(u, rt) * 0.68f, 22f, 18f, 1.0f, 1.15f, 1.45f, Clock + 10.0);
            }

            // Yeti 2pc: every 3rd auto applies Cold
            if (SynergyLevel(Teams[(int)u.Side], "雪怪") >= 2 && u.Tags.Contains("雪怪") && rt.Autos % 3 == 0)
                ApplyCold(target);

            // Item basic-attack triggers
            if (HasItem(u, "AB")) AddStack(rt, "ab_as", 1f, 12f);
            if (HasItem(u, "BF")) AddStack(rt, "bf_ap", 1f, 8f);
            if (HasItem(u, "BB") && rt.Autos % 3 == 0)
                DealDamage(u, target, EffectiveAttack(u, rt) * 0.85f, dmgType, isSkill: false, isNative: false, ignoreArmorFraction: 0.25f);


            // Swift 6pc: every 3rd auto +6 mana
            if (SynergyLevel(Teams[(int)u.Side], "迅攻") >= 6 && u.Tags.Contains("迅攻") && rt.Autos % 3 == 0)
                GainMana(u, 6f);

            // Standard TFT mana on auto (+10 mana; B22 gets extra +3)
            ApplyAutoBonuses(u, rt);
            GainMana(u, FormationPvpRules.ManaPerAuto + (u.UnitKey == "B22" ? 3f : 0f));
            AddResonanceBeat(Teams[(int)u.Side], 1f);
            activeAction = null;
        }

        void CastCreepSkill(FormationPvpUnit u, UnitRuntime rt, FormationPvpUnit target)
        {
            u.SkillCharge = 0f;
            u.LastActionAt = Clock;
            u.LastSkillAt = Clock;
            u.ActionUntil = Clock + rt.ActionSeconds;
            u.NextAttackAt = Math.Max(u.NextAttackAt, u.ActionUntil + 0.15);
            u.PresentationAction = "skill";
            u.PresentationStartedAt = Clock;
            u.PresentationDuration = rt.ActionSeconds;
            u.PresentationRate = 2f;
            rt.Casts++;
            activeAction = RecordPresentationAction(u, target, isSkill: true, isHeal: u.DamageType == "治疗", rt.ActionSeconds, "skill");

            if (u.DamageType == "治疗")
            {
                var low = LowestHealthAllies(u.Side, 2, u.Position, 5f);
                for (int i = 0; i < low.Length; i++)
                    ApplyHeal(u, low[i], u.Attack * 1.45f + low[i].MaxHealth * 0.05f);
                return;
            }
            int type = DamageTypeCode(u.DamageType);
            if (u.Range >= 3.0f)
            {
                var enemies = NearbyEnemies(u.Side, target.Position, 1.8f, 3, target);
                for (int i = 0; i < enemies.Length; i++)
                    DealDamage(u, enemies[i], u.Attack * 1.55f, type, isSkill: true, isNative: true);
            }
            else
            {
                GrantShield(u, u, u.MaxHealth * 0.16f, 5.0, "creep_shield");
                DealDamage(u, target, u.Attack * 1.65f, type, isSkill: true, isNative: true);
            }
        }

        float DealNativeDamage(FormationPvpUnit source, FormationPvpUnit target, float raw, int dmgType, bool isSkill, bool isArea, int coverage = 0)
        {
            if (source == null || target == null || !source.Alive || !target.Alive) return 0f;
            var srt = runtime[source.Id];
            var team = Teams[(int)source.Side];
            srt.NativeSegments++;

            float mult = 1f + srt.DamageAmp + BuffValue(srt, "dmg_amp");
            mult *= 1 + BuffValue(runtime[target.Id], "illuminated");
            if (isSkill)
            {
                mult *= (1f + EffectivePower(source, srt));
                if (isArea && source.Tags.Contains("爆破"))
                {
                    int blast = SynergyLevel(team, "爆破");
                    if (coverage == 1 && blast >= 2) mult *= blast >= 6 ? 1.45f : blast >= 4 ? 1.35f : 1.25f;
                    if (blast >= 6) mult *= 1.42f;
                    else if (blast >= 4) mult *= 1.28f;
                    else if (blast >= 2) mult *= 1.15f;
                    // Blast 4pc: +15% damage on 2nd and subsequent distinct targets per cast
                    if (blast >= 4)
                    {
                        int castSeq = activeAction?.Sequence ?? srt.Casts;
                        if (srt.LastCastSequenceForBlast != castSeq)
                        {
                            srt.LastCastSequenceForBlast = castSeq;
                            srt.BlastTargetsThisCast.Clear();
                        }
                        if (srt.BlastTargetsThisCast.Count > 0 && !srt.BlastTargetsThisCast.Contains(target.Id))
                            mult *= 1.15f;
                        srt.BlastTargetsThisCast.Add(target.Id);
                    }
                }
                // Revival 6pc: carry bonus skill amp when Revival shield was earned
                if (source.Id == team.CarryId && srt.RevivalShieldSkillStacks > 0)
                    mult *= 1f + srt.RevivalShieldSkillStacks * 0.12f;
            }
            // Kingdom 2pc: Black Snake (B24) deals +20% damage when inside Kingdom zone
            if (source.UnitKey == "B24" && SynergyLevel(team, "国度") >= 2 && IsInKingdomZone(source.Side, target.Position))
                mult *= 1.20f;
            // Abyssal 6pc: enemies standing on SeaCells take +30% damage
            if (SynergyLevel(team, "海嗣") >= 6 && IsOnTeamSeaCell(team, target.Position))
                mult *= 1.30f;
            if (OvertimeActive) mult *= 1f + FormationPvpRules.OvertimeDamageBonus;

            // Yeti bonus damage vs Cold / Frozen
            if (source.Tags.Contains("雪怪"))
            {
                int yeti = SynergyLevel(team, "雪怪");
                var trt = runtime[target.Id];
                if (yeti >= 4 && Clock < trt.FreezeUntil) mult *= 1.30f;
                else if (yeti >= 2 && Clock < trt.ColdUntil) mult *= 1.15f;
            }

            // Item AA armor penetration & saw bonus
            float armorIgnore = 0f;
            if (HasItem(source, "AA"))
            {
                if (srt.NativeSegments % 2 == 0) AddStack(srt, "aa_saw", 1f, 10f);
                float saw = Stack(srt, "aa_saw");
                armorIgnore += saw * 0.03f;
                mult *= 1f + saw * 0.015f;
            }

            // Item AD armor shred
            if (HasItem(source, "AD"))
            {
                var trt = runtime[target.Id];
                AddStack(trt, "ad_shred", 1f, 5f);
                GiveBuff(trt, "ad_shred_active", 1f, 6.0);
            }

            // Blast 6pc armor/MR shred
            if (isSkill && isArea && source.Tags.Contains("爆破") && SynergyLevel(team, "爆破") >= 6)
                GiveBuff(runtime[target.Id], "blast_shred", 15f, 6.0);

            float actual = DealDamage(source, target, raw * mult, dmgType, isSkill, isNative: true, ignoreArmorFraction: armorIgnore);

            // Yeti 4pc: every native main skill also applies Cold
            if (isSkill && source.UnitKey is not ("M11" or "M12" or "M14") && source.Tags.Contains("雪怪") && SynergyLevel(team, "雪怪") >= 4)
                ApplyCold(target);

            // Deep Pool burn + Ember (5/7pc also grants mana with 2s cooldown)
            int deep = SynergyLevel(team, "深池");
            if (deep >= 2 && source.Tags.Contains("深池"))
            {
                float dotPct = deep >= 5 ? 0.30f : deep >= 4 ? 0.20f : 0.12f;
                ApplyBurnDot(source, target, EffectiveAttack(source, srt) * dotPct, 4.0);
                if (deep >= 7) ApplyEternalBurn(source, target);
                GiveBuff(srt, "ember", deep >= 5 ? 0.35f : deep >= 4 ? 0.25f : 0.16f, 8.0);
                if (deep >= 5 && Clock - srt.LastEmberManaAt >= 2.0)
                {
                    srt.LastEmberManaAt = Clock;
                    GainMana(source, 8f);
                }
            }

            // Abyssal nervous buildup
            int abyssal = SynergyLevel(team, "海嗣");
            if (abyssal >= 2 && source.Tags.Contains("海嗣"))
                ApplyElement(source, target, abyssal >= 6 ? 14f : abyssal >= 4 ? 10f : 6f, isFire: false);

            // Saint bonus damage buff
            float saintBonus = BuffValue(srt, "saint_bonus");
            if (saintBonus > 0f && target.Alive)
                DealDamage(source, target, saintBonus, 2, isSkill, isNative: false);

            // Combo bonus strike
            int combo = SynergyLevel(team, "连击");
            if (combo >= 2 && source.Tags.Contains("连击"))
            {
                srt.ComboHits++;
                int need = combo >= 8 ? 3 : combo >= 6 ? 4 : combo >= 4 ? 5 : 6;
                if (srt.ComboHits >= need)
                {
                    srt.ComboHits -= need;
                    float ratio = combo >= 8 ? 1.45f : combo >= 6 ? 1.15f : combo >= 4 ? .95f : .75f;
                    var t2 = target.Alive ? target : SelectEnemyTarget(source);
                    if (t2 != null) DealDamage(source, t2, EffectiveAttack(source, srt) * ratio, dmgType, isSkill, isNative: false, ignoreArmorFraction: .30f);
                    if (combo >= 6) GainMana(source, combo >= 8 ? 8f : 4f);
                    AddResonanceBeat(team, 0.5f);
                }
            }

            // Iberia 2pc Judgement execute (<10% HP)
            if (SynergyLevel(team, "伊比利亚") >= 2 && team.IberiaChoice == "审判" && target.Alive &&
                target.Health < target.MaxHealth * 0.10f)
            {
                DealDamage(source, target, target.Health + 10f, 2, isSkill, isNative: false);
            }

            return actual;
        }

        float DealDamage(FormationPvpUnit source, FormationPvpUnit target, float raw, int dmgType, bool isSkill, bool isNative, float ignoreArmorFraction = 0f, bool replay = false)
        {
            if (target == null || !target.Alive || raw <= 0f) return 0f;
            var trt = runtime[target.Id];
            if (Clock < trt.InvulnUntil) return 0f;

            if (source != null && source.Side != target.Side)
            {
                if (!trt.ArmorTriggered && HasItem(target, "BD"))
                {
                    trt.ArmorTriggered = true;
                    GrantShield(target, target, target.MaxHealth * .14f, 6, "item_bd");
                }
                if (!target.IsSummon)
                    foreach (var guard in Units)
                        if (guard.Alive && guard.Side == target.Side && guard.UnitKey == "M18" &&
                            !runtime[guard.Id].GuardAlert && (guard.Position - target.Position).sqrMagnitude <= 9)
                        {
                            runtime[guard.Id].GuardAlert = true;
                            GainMana(guard, 6);
                        }
            }

            // Theater synergy damage redirect for chosen Lead (4s active window, 25%/40% redirect)
            var targetTeam = Teams[(int)target.Side];
            int theater = SynergyLevel(targetTeam, "剧场");
            if (!replay && theater >= 2 && target.Id == targetTeam.TheatreLeadId && !target.IsSummon)
            {
                if (Clock >= targetTeam.TheaterActiveUntil && target.Health <= target.MaxHealth * 0.40f &&
                    Clock - targetTeam.LastTheaterSaveAt >= 8.0)
                {
                    var helper = Units.Where(a => a.Side == target.Side && a.Alive && a.Id != target.Id && a.Tags.Contains("剧场") && !targetTeam.UsedTheaterAllies.Contains(a.Id))
                        .OrderBy(a => (a.Position - target.Position).sqrMagnitude).ThenBy(a => a.Id).FirstOrDefault();
                    if (helper != null)
                    {
                        targetTeam.LastTheaterSaveAt = Clock;
                        targetTeam.TheaterActiveUntil = Clock + 4.0;
                        targetTeam.TheaterHelperId = helper.Id;
                        targetTeam.UsedTheaterAllies.Add(helper.Id);
                        GiveBuff(trt, "dmg_amp", theater >= 4 ? 0.25f : 0.15f, 8.0);
                    }
                }
                if (Clock < targetTeam.TheaterActiveUntil && targetTeam.TheaterHelperId >= 0)
                {
                    var activeHelper = Units.FirstOrDefault(a => a.Id == targetTeam.TheaterHelperId && a.Alive);
                    if (activeHelper != null)
                    {
                        float redirect = theater >= 4 ? 0.40f : 0.25f;
                        DealDamage(source, activeHelper, raw * redirect, dmgType, isSkill, isNative: false);
                        raw *= 1f - redirect;
                    }
                }
            }

            // TFT hyperbolic defense mitigation
            float mitigated = raw;
            if (dmgType == 0) // Physical
            {
                float armor = EffectiveArmor(target, trt);
                if (armor > 0f && ignoreArmorFraction > 0f) armor *= 1f - Mathf.Clamp01(ignoreArmorFraction);
                mitigated = raw * FormationPvpRules.DefenseMultiplier(armor);
            }
            else if (dmgType == 1) // Magic
            {
                float mr = EffectiveMR(target, trt);
                mitigated = raw * FormationPvpRules.DefenseMultiplier(mr);
            }

            // Damage reduction & vulnerability (includes Sui Painting 10% DR aura within radius 3)
            float vuln = BuffValue(trt, "vuln");
            float suiAuraDr = !target.IsSummon && IsInsideAllySuiPainting(target) ? 0.10f : 0f;
            mitigated *= (1f + vuln) * (1f - Mathf.Clamp(trt.DamageReduction + BuffValue(trt, "dr_buff") + suiAuraDr, 0f, 0.70f));
            float finalDamage = replay ? raw : Mathf.Max(1f, Mathf.Floor(mitigated));

            // TFT Mana gained on taking damage
            if (!replay && target.SkillRequired > 0f)
                GainMana(target, Mathf.Min(FormationPvpRules.MaxManaPerHitTaken, raw * FormationPvpRules.DamageTakenManaRatio));

            // Absorb through shields first
            float remaining = finalDamage;
            float absorbed = 0f;
            for (int i = 0; i < trt.Shields.Count && remaining > 0f; i++)
            {
                float take = Mathf.Min(trt.Shields[i].Amount, remaining);
                trt.Shields[i].Amount -= take;
                remaining -= take;
                absorbed += take;
            }
            trt.Shields.RemoveAll(s => s.Amount <= 0.01f);
            RecalcShieldTotal(target, trt);

            if (absorbed > 0f)
            {
                trt.ShieldAbsorbedAccum += absorbed;
                trt.ReflectAbsorbed += absorbed;
                if (HasItem(target, "CD") && trt.ShieldAbsorbedAccum >= target.MaxHealth * 0.08f && Clock - trt.LastCurtainAt >= 3.0)
                {
                    trt.LastCurtainAt = Clock;
                    trt.ShieldAbsorbedAccum -= target.MaxHealth * .08f;
                    GainMana(target, 2.5f);
                }
                if (HasItem(target, "BD") && source != null && source.Alive && trt.ReflectAbsorbed >= target.MaxHealth * 0.12f && Clock - trt.LastArmorCounterAt >= 1.5)
                {
                    trt.LastArmorCounterAt = Clock;
                    trt.ReflectAbsorbed -= target.MaxHealth * .12f;
                    DealDamage(target, source, EffectiveAttack(target, trt) * 1.2f + target.MaxHealth * 0.08f, 1, isSkill: false, isNative: false);
                }
            }

            float hpLoss = Mathf.Min(target.Health, remaining);
            target.Health = Mathf.Max(0f, target.Health - hpLoss);
            target.LastHitAt = Clock;
            target.HealthLost += hpLoss;
            target.DamageBlocked += absorbed;
            if (isNative && isSkill && hpLoss > 0 && RecordingEcho(source))
                echoEffects.Add(() => DealDamage(source, target, hpLoss * .35f, dmgType, true, false, replay: true));

            // Reactive items on damage taken
            trt.DamageTakenAccum += hpLoss + absorbed;
            if (HasItem(target, "DD") && Clock - trt.LastDefStackAt >= 0.8)
            {
                trt.LastDefStackAt = Clock;
                AddStack(trt, "dd_def", 1f, 10f);
            }
            if (HasItem(target, "AE") && trt.DamageTakenAccum >= target.MaxHealth * 0.12f)
            {
                trt.DamageTakenAccum -= target.MaxHealth * 0.12f;
                AddStack(trt, "ae_atk", 1f, 6f);
            }
            if (HasItem(target, "DF") && hpLoss + absorbed >= target.MaxHealth * 0.08f)
                AddStack(trt, "df_ap", 1f, 6f);
            if (HasItem(target, "EF") && hpLoss >= target.MaxHealth * 0.12f)
                AddStack(trt, "ef_ap", 1f, 6f);

            // M33 passive burst every 15% HP lost
            if (target.UnitKey == "M33" && hpLoss > 0f && target.Alive)
            {
                AddStack(trt, "m33_loss", hpLoss, target.MaxHealth * 2f);
                if (Stack(trt, "m33_loss") >= target.MaxHealth * 0.16f && Clock - trt.LastReflectAt >= 0.9)
                {
                    trt.Stacks["m33_loss"] -= target.MaxHealth * 0.16f;
                    trt.LastReflectAt = Clock;
                    foreach (var e in NearbyEnemies(target.Side, target.Position, 2.2f, 4))
                    {
                        DealDamage(target, e, EffectiveAttack(target, trt) * 1.45f, 1, isSkill: true, isNative: false);
                        ApplyElement(target, e, 20f, isFire: false);
                    }
                }
            }

            // Low-HP triggers (BE item, PVP_P5 augment, B04 phase 2, DE ally rescue)
            if (target.Alive && target.Health <= target.MaxHealth * 0.50f && target.UnitKey == "B04" && trt.SecondLifeStage == 0)
            {
                trt.SecondLifeStage = 2;
                target.NativePhase = 1;
                GiveBuff(trt, "b04_as", 0.30f, 99.0);
                GainMana(target, 20f);
            }
            if (target.Alive && target.Health <= target.MaxHealth * 0.35f)
            {
                if (HasItem(target, "BE") && !trt.LowHpShieldUsed)
                {
                    trt.LowHpShieldUsed = true;
                    GrantShield(target, target, target.MaxHealth * 0.28f, 6.0, "item_be");
                    GiveBuff(trt, "move_boost", 0.35f, 4.0);
                    GainMana(target, 16f);
                }
                if (targetTeam.Augments.Contains("PVP_P5") && !trt.AugmentWillUsed)
                {
                    trt.AugmentWillUsed = true;
                    GrantShield(target, target, target.MaxHealth * 0.30f, 6.0, "aug_p5");
                    GainMana(target, 20f);
                }
                TriggerAllyRescue(target);
            }

            bool killed = false;
            if (target.Health <= 0.01f)
            {
                if (TryInterceptDeath(target, trt))
                {
                    killed = false;
                }
                else
                {
                    killed = true;
                    target.Alive = false;
                    target.Health = 0f;
                    target.LastDeathAt = Clock;
                    OnUnitKilled(source, target, trt);
                }
            }

            if (source != null) source.DamageDone += hpLoss + absorbed;

            Hits.Add(new FormationHit
            {
                At = Clock,
                From = source != null ? source.Position : target.Position,
                To = target.Position,
                FromId = source?.Id ?? -1,
                ToId = target.Id,
                Amount = hpLoss,
                Heal = false,
                Skill = isSkill,
                Killed = killed,
                Action = activeAction,
                ImpactIndex = activeImpactIndex,
                DamageType = dmgType,
                SourceArtId = source?.ArtId,
                Absorbed = absorbed > 0f && hpLoss < 0.01f,
                Secondary = !isNative,
                ExpectedDamage = source != null ? source.Attack : 60f,
                IsOutgoingDamage = source?.Side == PvpSide.Blue
            });
            return hpLoss + absorbed;
        }

        bool TryInterceptDeath(FormationPvpUnit unit, UnitRuntime rt)
        {
            if (unit.IsSummon || unit.IsCreep) return false;
            var team = Teams[(int)unit.Side];

            // Saint 3-star team death save (once per team in PvP, 40% HP)
            if (!team.SaintTeamSaveUsed && Units.Any(a => a.Side == unit.Side && a.Alive && a.UnitKey == "B13" && a.Star >= 3))
            {
                team.SaintTeamSaveUsed = true;
                unit.Health = unit.MaxHealth * 0.40f;
                rt.InvulnUntil = (float)(Clock + 0.8);
                return true;
            }

            // Iconic one-time Phase 2 revives (M14 FrostNova, B24 Black Snake, M32 Mandragora, M30 Fire Soldier, M20 Patriot)
            if (rt.SecondLifeStage == 0 && unit.UnitKey is "M14" or "B24" or "M32" or "M30" or "M20")
            {
                rt.SecondLifeStage = 1;
                unit.Alive = false;
                unit.Health = 0f;
                unit.NativePhase = 1;
                unit.NativePhaseChangedAt = Clock;
                double wait = unit.UnitKey == "M30" ? 1.8 : 2.0;
                unit.NativePhaseReturningUntil = Clock + wait;
                rt.Phase2WakeAt = Clock + wait;
                return true;
            }

            return false;
        }

        void CompletePhase2Revive(FormationPvpUnit u, UnitRuntime rt)
        {
            rt.SecondLifeStage = 2;
            u.Alive = true;
            float ratio = u.UnitKey switch
            {
                "M14" => 0.65f,
                "B24" => 0.60f,
                "M32" => 0.65f,
                "M20" => 0.60f,
                _ => 0.50f
            };
            u.Health = u.MaxHealth * ratio;
            rt.Shields.Clear();
            RecalcShieldTotal(u, rt);
            rt.StunUntil = -100f;
            rt.FreezeUntil = -100f;
            GainMana(u, 20f);
            TriggerHandoff(Teams[(int)u.Side], u);
            if (u.UnitKey == "M20")
            {
                foreach (var e in LivingEnemies(u.Side))
                    DealDamage(u, e, u.MaxHealth * 0.18f, 2, isSkill: true, isNative: false);
            }
        }

        void OnUnitKilled(FormationPvpUnit killer, FormationPvpUnit victim, UnitRuntime vrt)
        {
            var victimTeam = Teams[(int)victim.Side];
            TriggerHandoff(victimTeam, victim);
            TriggerAllyRescue(victim);

            // M31 death explosion
            if (victim.UnitKey == "M31")
            {
                foreach (var e in NearbyEnemies(victim.Side, victim.Position, 2.1f, 5))
                    DealDamage(victim, e, EffectiveAttack(victim, vrt) * 1.9f, 1, isSkill: true, isNative: false);
            }

            // Kingdom partner fall bonus
            if (SynergyLevel(victimTeam, "国度") >= 2 && victim.UnitKey is "B15" or "B24")
            {
                var partner = Units.FirstOrDefault(a => a.Side == victim.Side && a.Alive && a.UnitKey is "B15" or "B24" && a.Id != victim.Id);
                if (partner != null)
                {
                    GrantShield(partner, partner, partner.MaxHealth * 0.25f, 8.0, "kingdom_fall");
                    GainMana(partner, 22f);
                }
            }

            // Deep Pool: when a burning victim dies, nearest Deep Pool member on killer's side gains Ember (+SP at 5/7pc)
            if (Clock < vrt.BurnDotUntil)
            {
                var attackerSide = Opposite(victim.Side);
                var attackerTeam = Teams[(int)attackerSide];
                int deepLv = SynergyLevel(attackerTeam, "深池");
                if (deepLv >= 2)
                {
                    var receiver = Units.Where(a => a.Side == attackerSide && a.Alive && a.Tags.Contains("深池"))
                        .OrderBy(a => (a.Position - victim.Position).sqrMagnitude).ThenBy(a => a.Id).FirstOrDefault();
                    if (receiver != null)
                    {
                        var rrt = runtime[receiver.Id];
                        GiveBuff(rrt, "ember", deepLv >= 5 ? 0.50f : deepLv >= 4 ? 0.35f : 0.20f, 10.0);
                        if (deepLv >= 5 && Clock - rrt.LastEmberManaAt >= 2.0)
                        {
                            rrt.LastEmberManaAt = Clock;
                            GainMana(receiver, 8f);
                        }
                    }
                }
            }

            // Killer augment PVP_G3 (Thrill of the Hunt: heal 12% MaxHP on kill)
            if (killer != null && killer.Alive && Teams[(int)killer.Side].Augments.Contains("PVP_G3"))
                ApplyHeal(killer, killer, killer.MaxHealth * 0.12f);
        }

        void TriggerHandoff(TeamState team, FormationPvpUnit source)
        {
            int handoff = SynergyLevel(team, "接棒");
            int cap = handoff >= 6 ? 5 : handoff >= 4 ? 3 : 1;
            int receiverId = team.RelayReceiverId >= 0 ? team.RelayReceiverId : team.CarryId;
            if (handoff < 2 || source.Id == receiverId || team.HandoffTriggeredCount >= cap || !team.HandoffSources.Add(source.Id)) return;
            var receiver = Units.FirstOrDefault(a => a.Id == receiverId && a.Alive);
            if (receiver == null) return;
            team.HandoffTriggeredCount++;
            var crt = runtime[receiver.Id];
            float dmg = handoff >= 6 ? 0.18f : handoff >= 4 ? 0.12f : 0.08f;
            float asp = handoff >= 6 ? 0.15f : handoff >= 4 ? 0.10f : 0.06f;
            crt.DamageAmp += dmg;
            crt.AttackSpeedBonus += asp;
            BattleEvents.Add($"{Clock:0.00}:接棒:{source.Instance}->{receiver.Instance}:{team.HandoffTriggeredCount}");
        }

        void TriggerAllyRescue(FormationPvpUnit distressed)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var ally = Units[i];
                if (ally.Side != distressed.Side || !ally.Alive || ally.Id == distressed.Id || !HasItem(ally, "DE")) continue;
                var art = runtime[ally.Id];
                if (art.RescueUses >= 4 || Clock - art.LastRescueAt < 4.0) continue;
                art.LastRescueAt = Clock;
                art.RescueUses++;
                foreach (var target in LowestHealthAllies(ally.Side, 2, ally.Position, 20f))
                    ApplyHeal(ally, target, ally.MaxHealth * 0.14f);
            }
        }

        float ApplyHeal(FormationPvpUnit source, FormationPvpUnit target, float raw)
        {
            if (target == null || !target.Alive || raw <= 0f) return 0f;
            var trt = runtime[target.Id];
            if (RecordingEcho(source))
                echoEffects.Add(() => ApplyHeal(source, target, raw * .35f));
            float scale = 1f + trt.HealReceivedBonus + BuffValue(trt, "heal_boost");
            if (trt.EternalBurn && Clock < trt.EternalBurnUntil) scale *= 0.60f;
            if (OvertimeActive) scale *= FormationPvpRules.OvertimeHealShieldScale;
            float amount = Mathf.Max(0f, raw * scale);
            float missing = Mathf.Max(0f, target.MaxHealth - target.Health);
            float healed = Mathf.Min(missing, amount);
            target.Health += healed;
            if (source != null) source.HealingDone += healed;

            // Revival overheal to shield (+6pc carry skill damage stack)
            float overheal = amount - healed;
            var targetTeam = Teams[(int)target.Side];
            int revival = SynergyLevel(targetTeam, "复苏");
            if (overheal > 1f && revival >= 2 && target.Tags.Contains("复苏"))
            {
                float ratio = revival >= 6 ? 0.50f : revival >= 4 ? 0.35f : 0.20f;
                GrantShield(source ?? target, target, Mathf.Min(target.MaxHealth * 0.15f, overheal * ratio), 6.0, "revival_shield");
                if (revival >= 6 && target.Id == targetTeam.CarryId)
                    trt.RevivalShieldSkillStacks = Math.Min(2, trt.RevivalShieldSkillStacks + 1);
            }

            if (source != null && HasItem(source, "CE") && healed > 0f)
            {
                var srt = runtime[source.Id];
                srt.HealDoneAccum += healed;
                if (srt.HealDoneAccum >= source.MaxHealth * 0.10f && Clock - srt.LastHealManaAt >= 2.5)
                {
                    srt.HealDoneAccum = 0f;
                    srt.LastHealManaAt = Clock;
                    GainMana(source, 12f);
                }
            }

            if (healed >= 1f)
            {
                Hits.Add(new FormationHit
                {
                    At = Clock,
                    From = source != null ? source.Position : target.Position,
                    To = target.Position,
                    FromId = source?.Id ?? -1,
                    ToId = target.Id,
                    Amount = healed,
                    Heal = true,
                    Action = activeAction,
                    SourceArtId = source?.ArtId
                });
            }
            return healed;
        }

        void GrantShield(FormationPvpUnit source, FormationPvpUnit target, float raw, double duration, string key)
        {
            if (target == null || !target.Alive || raw <= 0f) return;
            var trt = runtime[target.Id];
            if (RecordingEcho(source) && key != "revival_shield" && !key.StartsWith("item_"))
                echoEffects.Add(() => GrantShield(source, target, raw * .35f, duration, "echo_" + key));
            float scale = 1f + trt.ShieldPowerBonus;
            if (OvertimeActive) scale *= FormationPvpRules.OvertimeHealShieldScale;
            float amount = raw * scale;
            var existing = trt.Shields.Find(s => s.Key == key);
            if (existing != null)
            {
                existing.Amount = Mathf.Max(existing.Amount, amount);
                existing.Until = Math.Max(existing.Until, Clock + duration);
            }
            else
            {
                trt.Shields.Add(new ShieldEntry { Key = key, Amount = amount, Until = Clock + duration });
            }
            // Cap total shield at 75% MaxHealth
            float cap = target.MaxHealth * 0.75f;
            float total = trt.Shields.Sum(s => s.Amount);
            if (total > cap && total > 0f)
            {
                float ratio = cap / total;
                for (int i = 0; i < trt.Shields.Count; i++) trt.Shields[i].Amount *= ratio;
            }
            RecalcShieldTotal(target, trt);
        }

        static void RecalcShieldTotal(FormationPvpUnit unit, UnitRuntime rt)
        {
            float sum = 0f;
            for (int i = 0; i < rt.Shields.Count; i++) sum += rt.Shields[i].Amount;
            unit.Shield = sum;
        }

        void GainMana(FormationPvpUnit unit, float amount)
        {
            if (unit == null || !unit.Alive || unit.SkillRequired <= 0f || amount <= 0f) return;
            unit.SkillCharge = Mathf.Min(unit.SkillRequired, unit.SkillCharge + amount);
        }

        void AddResonanceBeat(TeamState team, float beats)
        {
            int res = SynergyLevel(team, "同频");
            if (res < 2) return;
            var leader = Units.FirstOrDefault(u => u.Id == (team.ResonanceLeaderId >= 0 ? team.ResonanceLeaderId : team.CarryId) && u.Alive);
            if (leader == null) return;
            team.ResonanceBeats += beats;
            if (team.ResonanceBeats < 4f) return;
            team.ResonanceBeats -= 4f;
            float mana = res >= 5 ? 18f : res >= 4 ? 13f : res >= 3 ? 9f : 6f;
            GainMana(leader, mana);
            GiveBuff(runtime[leader.Id], "res_amp", 0.14f, 6.0);
            var partner = Units.FirstOrDefault(u => u.Id == team.ResonancePartnerId && u.Alive);
            if (partner != null)
            {
                if (partner.UnitKey == "B11") GainMana(leader, 5f);
                if (partner.UnitKey == "M32") GrantShield(partner, leader, leader.MaxHealth * 0.08f, 4.0, "resonance_shield");
            }
            BattleEvents.Add($"{Clock:0.00}:同频:{leader.Instance}");
        }

        void ApplyCold(FormationPvpUnit target)
        {
            if (target == null || !target.Alive) return;
            var trt = runtime[target.Id];
            if (Clock < trt.ColdUntil && Clock >= trt.FreezeImmuneUntil)
            {
                trt.ColdUntil = -100f;
                trt.FreezeUntil = (float)(Clock + 2);
                trt.FreezeImmuneUntil = (float)(Clock + 6);
            }
            else
            {
                trt.ColdUntil = (float)(Clock + 4.0);
            }
        }

        void ApplyStun(FormationPvpUnit target, double seconds)
        {
            if (target == null || !target.Alive) return;
            var trt = runtime[target.Id];
            trt.StunUntil = Mathf.Max(trt.StunUntil, (float)(Clock + seconds));
        }

        void ApplyElement(FormationPvpUnit source, FormationPvpUnit target, float points, bool isFire)
        {
            if (target == null || !target.Alive || points <= 0f) return;
            var trt = runtime[target.Id];
            if (isFire)
            {
                if (Clock < trt.BurnImmuneUntil) return;
                trt.BurnMeter += points;
                trt.LastBurnMeterAt = Clock;
                if (trt.BurnMeter >= 100f)
                {
                    trt.BurnMeter = 0f;
                    trt.BurnImmuneUntil = Clock + 2.5;
                    GiveBuff(trt, "burn_mr_shred", 12f, 6.0);
                    DealDamage(source, target, (source?.Attack ?? 70f) * 1.35f, 1, isSkill: false, isNative: false);
                }
            }
            else
            {
                if (Clock < trt.NervousImmuneUntil) return;
                trt.NervousMeter += points;
                trt.LastNervousMeterAt = Clock;
                if (trt.NervousMeter >= 100f)
                {
                    trt.NervousMeter = 0f;
                    trt.NervousImmuneUntil = Clock + 4.0;
                    ApplyStun(target, 1.2);
                    DealDamage(source, target, (source?.Attack ?? 70f) * 1.15f, 2, isSkill: false, isNative: false);
                    // Abyssal 4pc: expand SeaCells on each distinct natural Abyssal nervous burst (up to 3); 6pc: +35% AS after 4 species
                    if (source != null && FormationCampaignRun.HasNativeTrait(source.ArtId, "海嗣"))
                    {
                        var steam = Teams[(int)source.Side];
                        int seaLv = SynergyLevel(steam, "海嗣");
                        if (seaLv >= 4 && steam.NerveBurstSpecies.Add(source.UnitKey))
                        {
                            if (steam.SeaExpandedCount < 3)
                            {
                                steam.SeaExpandedCount++;
                                ExtendTeamSeaCell(steam);
                            }
                            if (seaLv >= 6 && !steam.SeaSixAttackSpeedGranted && steam.NerveBurstSpecies.Count >= 4)
                            {
                                steam.SeaSixAttackSpeedGranted = true;
                                foreach (var ally in Units.Where(a => a.Side == source.Side && a.Alive && a.Tags.Contains("海嗣")))
                                    runtime[ally.Id].AttackSpeedBonus += 0.35f;
                            }
                        }
                    }
                }
            }
        }

        void ApplyBurnDot(FormationPvpUnit source, FormationPvpUnit target, float dps, double duration)
        {
            var trt = runtime[target.Id];
            if (Clock >= trt.BurnDotUntil || dps >= trt.BurnDotDps)
            {
                trt.BurnDotDps = dps;
                trt.BurnDotSourceId = source.Id;
            }
            trt.BurnDotUntil = Math.Max(trt.BurnDotUntil, Clock + duration);
        }

        void ApplyEternalBurn(FormationPvpUnit source, FormationPvpUnit target)
        {
            var trt = runtime[target.Id];
            trt.EternalBurn = true;
            trt.EternalBurnUntil = Clock + 99.0;
            trt.EternalBurnSourceId = source.Id;
        }

        void TickPeriodicEffects(FormationPvpUnit u, UnitRuntime rt, float dt)
        {
            if (Clock >= rt.NextDotTickAt)
            {
                rt.NextDotTickAt = Clock + 1.0;
                if (Clock < rt.BurnDotUntil && rt.BurnDotDps > 0f)
                {
                    var src = Units.FirstOrDefault(a => a.Id == rt.BurnDotSourceId);
                    DealDamage(src, u, rt.BurnDotDps, 1, isSkill: false, isNative: false);
                }
                if (u.Alive && rt.EternalBurn && Clock < rt.EternalBurnUntil)
                {
                    var src = Units.FirstOrDefault(a => a.Id == rt.EternalBurnSourceId);
                    DealDamage(src, u, u.MaxHealth * 0.012f, 2, isSkill: false, isNative: false);
                }
            }

            if (u.Alive && Clock >= rt.NextTickHealAt)
            {
                rt.NextTickHealAt = Clock + 1.0;
                float regenPct = 0f;
                if (u.UnitKey == "M21") regenPct += 0.02f;
                if (HasItem(u, "EE")) regenPct += 0.015f;
                if (SynergyLevel(Teams[(int)u.Side], "伊比利亚") >= 2 && Teams[(int)u.Side].IberiaChoice == "赎罪")
                    regenPct += 0.014f;
                if (regenPct > 0f) ApplyHeal(u, u, u.MaxHealth * regenPct);
            }
        }

        void ExpireShieldsAndBuffs(FormationPvpUnit u, UnitRuntime rt)
        {
            bool changed = false;
            for (int i = rt.Shields.Count - 1; i >= 0; i--)
                if (Clock >= rt.Shields[i].Until) { rt.Shields.RemoveAt(i); changed = true; }
            if (changed) RecalcShieldTotal(u, rt);

            if (rt.Buffs.Count > 0)
            {
                List<string> expired = null;
                foreach (var pair in rt.Buffs)
                    if (Clock >= pair.Value.Until) (expired ??= new List<string>()).Add(pair.Key);
                if (expired != null)
                    foreach (var k in expired) rt.Buffs.Remove(k);
            }
        }

        void SpawnSummon(FormationPvpUnit owner, string artId, string name, Vector2 pos, float hp, float atk,
            float armor, float mr, float range, float interval, float speed, double expireAt)
        {
            int id = nextUnitId++;
            var summon = new FormationPvpUnit
            {
                Id = id,
                Instance = id,
                Side = owner.Side,
                IsSummon = true,
                Enabled = true,
                Alive = true,
                Name = name,
                ArtId = artId,
                UnitKey = artId,
                Cost = 1,
                Star = owner.Star,
                DamageType = "物",
                Spawn = ClampBoard(pos),
                Position = ClampBoard(pos),
                Facing = owner.Facing,
                MaxHealth = Mathf.Round(hp),
                Health = Mathf.Round(hp),
                Attack = Mathf.Round(atk),
                Armor = armor,
                MagicResistance = mr,
                Range = range,
                Interval = interval,
                MoveSpeed = speed,
                SkillRequired = 0f,
                SkillCharge = 0f
            };
            Units.Add(summon);
            runtime[id] = new UnitRuntime
            {
                BaseMaxHealth = summon.MaxHealth,
                BaseAttack = summon.Attack,
                BaseArmor = armor,
                BaseMR = mr,
                BaseInterval = interval,
                BaseSpeed = speed,
                BaseRange = range,
                SummonExpireAt = expireAt,
                SummonOwnerId = owner.Id,
                NextDotTickAt = Clock + 1.0,
                NextTickHealAt = Clock + 1.0
            };
        }

        int CountSummonsOf(int ownerId)
        {
            int c = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Alive && Units[i].IsSummon && runtime[Units[i].Id].SummonOwnerId == ownerId) c++;
            return c;
        }

        void Schedule(double at, Action action, FormationPresentationAction boundAction = null, bool periodic = false)
        {
            scheduled.Add(new ScheduledEffect { At = at, Order = ++scheduleOrder, Action = periodic ? null : boundAction ?? activeAction, Run = action });
        }

        void CheckResolution()
        {
            if (!Running) return;
            int blueLiving = LivingCombatantCount(PvpSide.Blue);
            int redLiving = LivingCombatantCount(PvpSide.Red);
            if (blueLiving > 0 && redLiving > 0) return;

            if (blueLiving > 0 && redLiving == 0)
            {
                WinnerSide = (int)PvpSide.Blue;
                Phase = FormationPhase.Won;
            }
            else if (redLiving > 0 && blueLiving == 0)
            {
                WinnerSide = (int)PvpSide.Red;
                Phase = FormationPhase.Lost;
            }
            else
            {
                WinnerSide = -1;
                Phase = FormationPhase.Lost;
            }
        }

        void ResolveTimeout()
        {
            int blue = LivingCombatantCount(PvpSide.Blue);
            int red = LivingCombatantCount(PvpSide.Red);
            if (blue > red) { WinnerSide = (int)PvpSide.Blue; Phase = FormationPhase.Won; return; }
            if (red > blue) { WinnerSide = (int)PvpSide.Red; Phase = FormationPhase.Lost; return; }

            float bluePct = TotalHealthFraction(PvpSide.Blue);
            float redPct = TotalHealthFraction(PvpSide.Red);
            if (bluePct > redPct + 0.005f) { WinnerSide = (int)PvpSide.Blue; Phase = FormationPhase.Won; return; }
            if (redPct > bluePct + 0.005f) { WinnerSide = (int)PvpSide.Red; Phase = FormationPhase.Lost; return; }

            WinnerSide = -1;
            Phase = FormationPhase.Lost;
        }

        public FormationPvpBattleSummary BuildSummary()
        {
            int blueRem = LivingCombatantCount(PvpSide.Blue);
            int redRem = LivingCombatantCount(PvpSide.Red);
            int dmgBlue = 0, dmgRed = 0;
            if (WinnerSide == (int)PvpSide.Blue)
                dmgRed = FormationPvpRules.ComputeRoundLossDamage(Round, blueRem);
            else if (WinnerSide == (int)PvpSide.Red)
                dmgBlue = FormationPvpRules.ComputeRoundLossDamage(Round, redRem);
            else
            {
                int drawDmg = FormationPvpRules.ComputeDrawDamage(Round);
                dmgBlue = drawDmg;
                dmgRed = drawDmg;
            }

            return new FormationPvpBattleSummary
            {
                Round = Round,
                BattleSeed = BattleSeed,
                WinnerSide = WinnerSide,
                BlueRemaining = blueRem,
                RedRemaining = redRem,
                DamageToBlue = dmgBlue,
                DamageToRed = dmgRed,
                DurationSeconds = (float)Clock,
                OvertimeTriggered = OvertimeActive,
                StateHash = ComputeResultHash()
            };
        }

        public string ComputeResultHash()
        {
            unchecked
            {
                uint h = 2166136261u;
                void Mix(int v) { h ^= (uint)v; h *= 16777619u; }
                Mix(Round);
                Mix(BattleSeed);
                Mix(WinnerSide);
                Mix((int)Math.Round(Clock * 40.0));
                for (int i = 0; i < Units.Count; i++)
                {
                    var u = Units[i];
                    if (u.IsSummon) continue;
                    Mix(u.Id);
                    Mix(u.Alive ? 1 : 0);
                    Mix(Mathf.RoundToInt(u.Health));
                    Mix(Mathf.RoundToInt(u.DamageDone));
                }
                return h.ToString("X8", CultureInfo.InvariantCulture);
            }
        }

        // Helpers
        static PvpSide Opposite(PvpSide side) => side == PvpSide.Blue ? PvpSide.Red : PvpSide.Blue;
        static int SynergyLevel(TeamState team, string id) => team.SynergyLevels.TryGetValue(id, out int lv) ? lv : 0;
        static bool HasItem(FormationPvpUnit u, string key) => u.Items != null && Array.IndexOf(u.Items, key) >= 0;
        static float Stack(UnitRuntime rt, string key) => rt.Stacks.TryGetValue(key, out float v) ? v : 0f;
        static void AddStack(UnitRuntime rt, string key, float delta, float cap)
        {
            float next = Mathf.Clamp(Stack(rt, key) + delta, 0f, cap);
            rt.Stacks[key] = next;
        }
        void GiveBuff(UnitRuntime rt, string key, float val, double duration)
        {
            if (rt.Buffs.TryGetValue(key, out var b))
            {
                b.Value = Mathf.Max(b.Value, val);
                b.Until = Math.Max(b.Until, Clock + duration);
            }
            else
            {
                rt.Buffs[key] = new BuffEntry { Value = val, Until = Clock + duration };
            }
        }
        float BuffValue(UnitRuntime rt, string key) =>
            rt.Buffs.TryGetValue(key, out var b) && Clock < b.Until ? b.Value : 0f;
        bool IsCrowdControlled(UnitRuntime rt) => Clock < rt.StunUntil || Clock < rt.FreezeUntil;
        static int DamageTypeCode(string dt) => dt == "法" ? 1 : dt == "真" ? 2 : 0;

        float EffectiveAttack(FormationPvpUnit u, UnitRuntime rt)
        {
            float pct = rt.AttackPct + Stack(rt, "ae_atk") * 0.05f + Stack(rt, "stone") * 0.04f + BuffValue(rt, "atk_buff");
            return Mathf.Max(1f, rt.BaseAttack * (1f + pct));
        }

        float EffectivePower(FormationPvpUnit u, UnitRuntime rt) =>
            rt.Power + Stack(rt, "bf_ap") * 0.05f + Stack(rt, "df_ap") * 0.05f + Stack(rt, "ef_ap") * 0.06f
            + Stack(rt, "af_ap") * 0.03f + Stack(rt, "cc_ap") * 0.025f + BuffValue(rt, "ap_buff") + BuffValue(rt, "ember") + BuffValue(rt, "res_amp");

        float EffectiveArmor(FormationPvpUnit u, UnitRuntime rt)
        {
            float a = u.Armor + Stack(rt, "dd_def") * 2f;
            if (BuffValue(rt, "ad_shred_active") > 0f) a -= Stack(rt, "ad_shred") * 4f;
            a -= BuffValue(rt, "blast_shred") + BuffValue(rt, "armor_shred");
            return a;
        }

        float EffectiveMR(FormationPvpUnit u, UnitRuntime rt)
        {
            float m = u.MagicResistance + Stack(rt, "dd_def") * 2f;
            m -= BuffValue(rt, "blast_shred") + BuffValue(rt, "mr_shred") + BuffValue(rt, "burn_mr_shred");
            var foeSide = Opposite(u.Side);
            if (SynergyLevel(Teams[(int)foeSide], "国度") >= 2 && IsInKingdomZone(foeSide, u.Position))
                m -= 15f;
            return m;
        }

        // === Synergy & VFX Read-Only Query Helpers (Shared with PvE Presentation Pipeline) ===
        bool IsInKingdomZone(PvpSide casterSide, Vector2 point)
        {
            for (int i = 0; i < VisualZones.Count; i++)
            {
                var z = VisualZones[i];
                if (z.Kind != "kingdom" || z.Until <= Clock) continue;
                var src = Units.FirstOrDefault(u => u.Id == z.SourceId);
                if (src == null || src.Side != casterSide) continue;
                if ((point - z.Center).sqrMagnitude <= z.Radius * z.Radius) return true;
            }
            return false;
        }

        static bool IsOnTeamSeaCell(TeamState team, Vector2 pos)
        {
            var cell = Vector2Int.RoundToInt(pos);
            for (int i = 0; i < team.SeaCells.Count; i++)
                if (Vector2Int.RoundToInt(team.SeaCells[i]) == cell) return true;
            return false;
        }

        void ExtendTeamSeaCell(TeamState team)
        {
            if (team.SeaCells.Count == 0) return;
            var occupied = new HashSet<Vector2Int>(team.SeaCells.Select(Vector2Int.RoundToInt));
            for (int x = 1; x < FormationBattleModel.Width - 1; x++)
            {
                for (int y = 0; y < FormationBattleModel.Height; y++)
                {
                    var p = new Vector2Int(x, y);
                    if (occupied.Contains(p)) continue;
                    if (occupied.Contains(p + Vector2Int.left) || occupied.Contains(p + Vector2Int.right) ||
                        occupied.Contains(p + Vector2Int.up) || occupied.Contains(p + Vector2Int.down))
                    {
                        var cell = new Vector2(x, y);
                        team.SeaCells.Add(cell);
                        if (!SeaCells.Contains(cell)) SeaCells.Add(cell);
                        return;
                    }
                }
            }
        }

        bool IsInsideAllySuiPainting(FormationPvpUnit unit)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var sui = Units[i];
                if (sui.Side != unit.Side || !sui.Alive || sui.UnitKey != "B21") continue;
                var srt = runtime[sui.Id];
                if (Clock >= srt.SuiManifestUntil) continue;
                if ((unit.Position - srt.SuiManifestCenter).sqrMagnitude <= 9.0f) return true;
            }
            return false;
        }

        internal IEnumerable<FormationBattleModel.LegacyZoneSnapshot> LegacyZones()
        {
            for (int i = 0; i < VisualZones.Count; i++)
                if (VisualZones[i].Until > Clock) yield return VisualZones[i];
        }

        internal double TalulahRainEnd(FormationActor actor)
        {
            if (actor is not FormationPvpUnit u || u.ArtId != "TALULAH_TRIAL" || u.TalulahCost != 5)
                return double.NegativeInfinity;
            double end = double.NegativeInfinity;
            for (int i = 0; i < VisualZones.Count; i++)
                if (VisualZones[i].SourceId == u.Id && VisualZones[i].Kind == "burn" && VisualZones[i].Until > end)
                    end = VisualZones[i].Until;
            return end;
        }

        internal float TalulahRainStopColumn(int row, PvpSide casterSide)
        {
            PvpSide enemySide = Opposite(casterSide);
            FormationPvpUnit blocker = null;
            for (int i = 0; i < Units.Count; i++)
            {
                var e = Units[i];
                if (e.Side != enemySide || !e.Alive) continue;
                if (Mathf.Clamp(Mathf.RoundToInt(e.Position.y), 0, FormationBattleModel.Height - 1) != row) continue;
                if (blocker == null ||
                    (casterSide == PvpSide.Blue ? e.Position.x < blocker.Position.x : e.Position.x > blocker.Position.x))
                    blocker = e;
            }
            if (blocker != null) return blocker.Position.x;
            return casterSide == PvpSide.Blue ? FormationBattleModel.Width - 0.5f : 0.5f;
        }

        internal FormationSuiClawStrike ActiveSuiClawStrike(FormationActor owner)
        {
            if (owner == null || !owner.Alive) return null;
            for (int i = SuiClawStrikes.Count - 1; i >= 0; i--)
            {
                var strike = SuiClawStrikes[i];
                if (strike.Cast.ActorId != owner.Id || strike.Cast.Cancelled) continue;
                double end = strike.LiftAt + FormationBattleModel.SuiClawLiftSourceSeconds / Math.Max(0.01, strike.Cast.Rate);
                if (Clock < end) return strike;
            }
            return null;
        }

        internal FormationPvpUnit PresentationCarrier(FormationActor actor)
        {
            if (actor == null || !runtime.TryGetValue(actor.Id, out var rt) || rt.RidingCarrierId < 0) return null;
            return Units.FirstOrDefault(u => u.Id == rt.RidingCarrierId && u.Alive);
        }

        internal float PresentationStack(FormationActor actor, string key)
        {
            if (actor == null || !runtime.TryGetValue(actor.Id, out var rt)) return 0f;
            if (key == "ramp") return rt.Casts;
            return Stack(rt, key);
        }

        internal float PresentationBuff(FormationActor actor, string key)
        {
            if (actor == null || !runtime.TryGetValue(actor.Id, out var rt)) return 0f;
            if (key == "wisadel") return rt.WisadelModeActive && Clock < rt.WisadelModeUntil ? 1f : 0f;
            if (key == "can_attack") return BuffValue(rt, "b10_can_attack");
            return BuffValue(rt, key);
        }

        internal double LegacyBuffUntil(FormationActor actor, string key)
        {
            if (actor == null || !runtime.TryGetValue(actor.Id, out var rt)) return double.NegativeInfinity;
            if (key == "wisadel") return rt.WisadelModeActive ? rt.WisadelModeUntil : double.NegativeInfinity;
            string mapped = key == "heal_received" ? "heal_boost" : key == "can_attack" ? "b10_can_attack" : key;
            return rt.Buffs.TryGetValue(mapped, out var b) ? b.Until : double.NegativeInfinity;
        }

        internal double LegacyReflectAt(FormationActor actor) =>
            actor != null && runtime.TryGetValue(actor.Id, out var rt) ? rt.LastReflectAt : double.NegativeInfinity;

        internal bool LegacyAwake(FormationActor actor) =>
            actor != null && runtime.TryGetValue(actor.Id, out var rt) && rt.AwakeActive;

        internal bool LegacyMandragoraShield(FormationActor actor) =>
            actor != null && runtime.TryGetValue(actor.Id, out var rt) &&
            rt.Shields.Any(s => s.Until > Clock && s.Amount > 0f && s.Key == "m32_shield");

        internal double LegacyNerveBurstAt(FormationActor actor) =>
            actor != null && runtime.TryGetValue(actor.Id, out var rt) && rt.NervousImmuneUntil > Clock - 4.0
                ? rt.NervousImmuneUntil - 4.0 : double.NegativeInfinity;

        internal double LegacyWisadelChannelUntil(FormationActor actor) =>
            actor != null && runtime.TryGetValue(actor.Id, out var rt) ? rt.WisadelChannelUntil : double.NegativeInfinity;

        float EffectiveAttackInterval(FormationPvpUnit u, UnitRuntime rt)
        {
            if (u.Interval <= 0.05f) return 999f;
            float bonus = rt.AttackSpeedBonus + BuffValue(rt, "swift_start") + BuffValue(rt, "messenger") + Stack(rt, "ab_as") * 0.04f + BuffValue(rt, "as_buff") + BuffValue(rt, "b04_as");
            if (SynergyLevel(Teams[(int)u.Side], "迅攻") >= 4 && u.Tags.Contains("迅攻"))
                bonus += rt.TargetSwitchHits * 0.03f;
            if (OvertimeActive) bonus += FormationPvpRules.OvertimeAttackSpeedBonus;
            if (Clock < rt.ColdUntil) bonus -= 0.20f;
            float speedScale = Mathf.Clamp(1f + bonus, 0.45f, 3.5f);
            return Mathf.Max(0.28f, u.Interval / speedScale);
        }

        FormationPvpUnit[] LivingEnemies(PvpSide side)
        {
            PvpSide foe = Opposite(side);
            return Units.Where(u => u.Side == foe && u.Alive).OrderBy(u => u.Id).ToArray();
        }

        FormationPvpUnit[] NearbyEnemies(PvpSide side, Vector2 center, float radius, int cap, FormationPvpUnit preferred = null)
        {
            PvpSide foe = Opposite(side);
            float r2 = radius * radius;
            return Units.Where(u => u.Side == foe && u.Alive && (u.Position - center).sqrMagnitude <= r2)
                .OrderBy(u => u == preferred ? 0 : 1)
                .ThenBy(u => (u.Position - center).sqrMagnitude)
                .ThenBy(u => u.Id)
                .Take(cap).ToArray();
        }

        FormationPvpUnit[] LowestHealthAllies(PvpSide side, int cap, Vector2 origin, float radius)
        {
            float r2 = radius * radius;
            return Units.Where(u => u.Side == side && u.Alive && (u.Position - origin).sqrMagnitude <= r2)
                .OrderBy(u => u.Health / Mathf.Max(1f, u.MaxHealth))
                .ThenBy(u => u.Id)
                .Take(cap).ToArray();
        }

        float AreaRadius(FormationPvpUnit u, float baseRadius)
        {
            if (!u.Tags.Contains("爆破")) return baseRadius;
            int blast = SynergyLevel(Teams[(int)u.Side], "爆破");
            float mult = blast >= 6 ? 1.32f : blast >= 4 ? 1.22f : blast >= 2 ? 1.12f : 1f;
            return baseRadius * mult;
        }
    }
}
