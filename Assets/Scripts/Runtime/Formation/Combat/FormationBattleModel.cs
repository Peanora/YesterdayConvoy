using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public enum FormationPhase { Preparation, Fighting, Exiting, Won, Lost }

    // Shared actor state. A bound v0.7 campaign uses the dedicated event-driven kits;
    // the unbound historical demo retains its six prototype templates.
    public class FormationActor
    {
        public int Id, Kind;
        public string Name, ArtId;
        public Vector2 Position, Facing;
        public float Health, MaxHealth, Attack, Armor, Range, Interval, MoveSpeed;
        public float SkillCharge, SkillRequired, DamageDone, HealingDone;
        internal float HealthDamageTaken, ShieldDamageTaken;
        public float MagicResistance, Shield;
        public int PhaseStage;
        public string SkillAnimation;
        public string PresentationAction;
        public double PresentationStartedAt, PresentationDuration;
        public float PresentationRate = 1;
        public double PresentationMoveLockUntil;
        public double LastActionAt = -100, LastSkillAt = -100, LastHitAt = -100, LastDeathAt = -100;
        public bool Alive, IsMoving;
        public int TargetId = -1;
        internal double NextAttackAt, ActionUntil, BuffUntil;
    }

    public class FormationFighter : FormationActor
    {
        public int Slot, Instance, Star = 1, Deaths;
        public bool Enabled;
        public Vector2 Spawn;
        public Vector2Int Footprint => FormationUnitCatalog.Find(ArtId)?.Footprint ?? Vector2Int.one;
        public Vector2 SpawnCenter => FormationDeployment.Center(Spawn, Footprint);
        public RectInt DeploymentCells => FormationDeployment.Cells(Spawn, Footprint);
        internal Vector2 MirroredSpawn => new Vector2(Spawn.x, FormationBattleModel.Height - Spawn.y - Footprint.y);
        public float RespawnRemaining;
        public int NativePhase;
        public double NativePhaseChangedAt, NativePhaseReturningUntil;
        internal double RebornAt, GroundDistanceTravelled;
    }

    public sealed class FormationDefender : FormationActor
    {
        public bool Healer;
        public Vector2Int? SkillCell { get; internal set; }
        internal bool? FrontGuardPost { get; set; }
        internal bool ExposedPost;
        public bool IsSnowBoss { get; internal set; }
        public int SnowBossPhase { get; internal set; }
        public double SnowBossTransitionStartedAt { get; internal set; }
        public double SnowBossTransitionUntil { get; internal set; }
        public bool IsSupernovaBoss { get; internal set; }
        public int SupernovaBossPhase { get; internal set; }
        internal double SupernovaBossTransitionUntil { get; set; }
        public bool IsMakotoBoss { get; internal set; }
        public int MakotoBossPhase { get; internal set; }
        internal float MakotoHealthScale { get; set; } = 1f;
        internal double MakotoBossTransitionUntil { get; set; }
        internal double BossHealthRefillAt { get; set; } = double.NegativeInfinity;
        internal bool IsTwoPhaseBoss => IsSnowBoss || IsSupernovaBoss;
        internal bool HasBossHealthPhases => IsTwoPhaseBoss || IsMakotoBoss;
        internal int BossHealthPhaseCount => IsMakotoBoss ? 3 : IsTwoPhaseBoss ? 2 : 0;
        internal int BossHealthPhase => IsMakotoBoss ? MakotoBossPhase : IsSnowBoss ? SnowBossPhase : SupernovaBossPhase;
    }

    public sealed class FormationHit
    {
        public double At;
        public Vector2 From, To;
        public int FromId, ToId;
        public float Amount;
        public bool Heal, Skill, Killed;
        public FormationPresentationAction Action { get; internal set; }
        internal int DamageType { get; set; }
        public int ImpactIndex { get; internal set; }
        public string SourceArtId { get; internal set; }
        public bool Absorbed { get; internal set; }
        public bool Secondary { get; internal set; }
        internal float ExpectedDamage { get; set; }
        internal bool IsOutgoingDamage { get; set; }
        internal bool ShowPeriodicDamage { get; set; }
        internal bool ShowDamageNumber => !Heal && Amount > 0;
    }

    public sealed class FormationRosterEntry
    {
        public int Instance, Star = 1;
        public string ArtId;
        public Vector2 Spawn;
    }

    /// <summary>
    /// Pure formation combat state. No scene, asset, input, or wall-clock access.
    /// Cells are centred on integer coordinates. Only preparation accepts roster mutations.
    /// </summary>
    public sealed partial class FormationBattleModel
    {
        public const int Width = 22, Height = 8, DeploymentColumns = 10;
        public const float BattleAreaStart = DeploymentColumns + .5f;
        const double StepSeconds = .025;
        const float PersonalSpace = .95f;
        static readonly Vector2[] EngagementRingDirections =
        {
            new Vector2(-1f, 0f),
            new Vector2(-.70710678f, .70710678f),
            new Vector2(-.70710678f, -.70710678f),
            new Vector2(0f, 1f),
            new Vector2(0f, -1f),
            new Vector2(.70710678f, .70710678f),
            new Vector2(.70710678f, -.70710678f),
            new Vector2(1f, 0f)
        };
        readonly Dictionary<int, Vector2> engagementSlots = new Dictionary<int, Vector2>();
        readonly List<FormationFighter> separationScratch = new List<FormationFighter>(16);
        static readonly string[] FighterNames = { "重装防御者", "猎狗", "士兵", "弩手", "术师", "游击队传令兵" };
        static readonly string[] FighterArt = { "M10", "M02", "M07", "M08", "M09", "M17" };
        static readonly string[] DefenderNames = { "米格鲁", "卡缇", "斑点", "玫兰莎", "月见夜", "翎羽", "克洛丝", "史都华德", "炎熔", "芙蓉", "安赛尔", "梓兰" };
        static readonly int[] RoundCounts = { 4, 6, 9, 12, 16 };

        public readonly List<FormationFighter> Units = new List<FormationFighter>();
        public readonly List<FormationDefender> Defenders = new List<FormationDefender>();
        public readonly List<FormationHit> Hits = new List<FormationHit>();
        public FormationBattleTerrainLayout Terrain { get; private set; }
        public FormationPhase Phase { get; private set; }
        public int Round { get; private set; }
        public int Seed { get; private set; }
        public int Capacity { get; private set; }
        public double Clock { get; private set; }
        internal double MotionPresentationClock => Running ? Clock + Math.Min(accumulator, StepSeconds) : Clock;
        public double LimitSeconds = 90, ReviveSeconds = 8;
        public double TimeRemaining => Math.Max(0, LimitSeconds - Clock);
        public bool Paused;
        public float Speed = 1;
        public int EnabledCount
        {
            get { int count = 0; foreach (var unit in Units) if (unit.Enabled) count++; return count; }
        }
        public int RemainingDefenders
        {
            get { int count = 0; foreach (var defender in Defenders) if (defender.Alive) count++; return count; }
        }

        double accumulator;

        public FormationBattleModel(int seed = 20261117, FormationBattleTerrainLayout terrain = null)
        { Terrain = terrain; Reset(seed); }

        /// <summary>Imports owned lineup cards. The session remains the authority for money and stock.</summary>
        public bool ApplyRoster(IEnumerable<FormationRosterEntry> entries, int capacity)
        {
            if (Phase != FormationPhase.Preparation || !TryBuildRoster(entries, capacity, out var planned)) return false;
            Units.Clear(); Units.AddRange(planned); Capacity = capacity;
            if (Campaign != null) ConfigureCampaignTeam();
            return true;
        }

        internal static bool CanBuildRoster(IEnumerable<FormationRosterEntry> entries, int capacity) =>
            TryBuildRoster(entries, capacity, out _);

        static bool TryBuildRoster(IEnumerable<FormationRosterEntry> entries, int capacity, out List<FormationFighter> planned)
        {
            planned = new List<FormationFighter>();
            if (entries == null || capacity < 1 || capacity > 14) return false;
            var instances = new HashSet<int>();
            var kinds = new HashSet<string>(StringComparer.Ordinal);
            var occupied = new List<RectInt>();
            foreach (var entry in entries)
            {
                if (entry == null) return false;
                var definition = FormationUnitCatalog.Find(entry.ArtId);
                if (definition == null || (definition.Stats == null && FormationCampaignRules.Find(entry.ArtId) == null) || definition.TemplateKind < 0 || definition.TemplateKind > 5 ||
                    entry.Instance < 1 || !instances.Add(entry.Instance) || !kinds.Add(definition.ArtId) ||
                    entry.Star < 1 || entry.Star > ShopTrialModel.MaxStarForCost((FormationCampaignRules.Find(entry.ArtId) ?? FormationCampaignRules.Find("CARD_"+entry.ArtId))?.Cost ?? definition.Cost) ||
                    !FormationDeployment.TryCells(entry.Spawn, definition.Footprint, out var cells) ||
                    !FormationDeployment.IsFree(cells, occupied)) return false;
                occupied.Add(cells);
                planned.Add(new FormationFighter
                {
                    // Shop sequences can exceed 100 after many purchases. Keep friendly IDs disjoint from guards.
                    Id = -entry.Instance - 1, Slot = planned.Count, Instance = entry.Instance, Kind = definition.TemplateKind,
                    Name = definition.Name, ArtId = definition.ArtId, Star = entry.Star, Enabled = true, Spawn = entry.Spawn
                });
                if (planned.Count > capacity) return false;
            }
            foreach (var unit in planned) { ConfigureFighter(unit); ResetFighter(unit); }
            return true;
        }

        internal bool PrepareShopRound(int round)
        {
            if (Phase != FormationPhase.Preparation || round < 1 || round > (Campaign == null ? RoundCounts.Length : FormationCampaignRules.Nodes.Length)) return false;
            if (Round == round) return true;
            Round = round; PrepareRound(); return true;
        }

        public void Reset(int seed)
        {
            Seed = seed; Round = 1; Capacity = 4; Speed = 1; Paused = false;
            Units.Clear();
            Vector2[] positions = { new Vector2(DeploymentColumns - 1, 2), new Vector2(DeploymentColumns - 2, 5), new Vector2(DeploymentColumns - 2, 3), new Vector2(DeploymentColumns - 4, 3), new Vector2(DeploymentColumns - 4, 5), new Vector2(DeploymentColumns - 5, 2) };
            for (int i = 0; i < 6; i++)
                Units.Add(new FormationFighter { Id = i, Slot = i, Kind = i, Name = FighterNames[i], ArtId = FighterArt[i], Enabled = i < 4, Spawn = positions[i] });
            PrepareRound();
        }

        internal bool TryMirrorDeployment()
        {
            if (Phase != FormationPhase.Preparation || Campaign == null || Campaign.IsPvpMode || Units.Count == 0) return false;
            // Reflection of all complete footprints preserves their disjointness. Validate
            // first, then move existing bodies together so no intermediate swap can fail.
            foreach (var unit in Units)
                if (!unit.Enabled || !FormationDeployment.TryCells(unit.MirroredSpawn, unit.Footprint, out _)) return false;
            foreach (var unit in Units)
            {
                unit.Spawn = unit.MirroredSpawn;
                unit.Position = unit.SpawnCenter;
            }
            return true;
        }

        public bool TryPlace(int slot, int col, int row)
        {
            var preview = PlanPlace(slot, col, row, out var active);
            if (!preview.Valid) return false;
            var unit = FindSlot(slot);
            if (preview.SwapIndex >= 0)
            {
                var occupant = active[preview.SwapIndex];
                occupant.Spawn = new Vector2(preview.SwapCells.x, preview.SwapCells.y); occupant.Position = occupant.SpawnCenter;
            }
            unit.Spawn = new Vector2(col, row); unit.Position = unit.SpawnCenter;
            return true;
        }

        public FormationDeploymentPreview PreviewPlace(int slot, int col, int row) => PlanPlace(slot, col, row, out _);

        FormationDeploymentPreview PlanPlace(int slot, int col, int row, out List<FormationFighter> active)
        {
            active = Units.FindAll(unit => unit.Enabled);
            if (Phase != FormationPhase.Preparation) return FormationDeploymentPreview.Invalid("只能在战前调整站位");
            var cells = new List<RectInt>(); var instances = new List<int>(); int moving = -1;
            for (int i = 0; i < active.Count; i++)
            { cells.Add(active[i].DeploymentCells); instances.Add(active[i].Instance); if (active[i].Slot == slot) moving = i; }
            return FormationDeployment.Preview(cells, moving, new Vector2Int(col, row), instances);
        }

        public bool ToggleSlot(int slot)
        {
            if (Phase != FormationPhase.Preparation) return false;
            var unit = FindSlot(slot);
            if (unit == null || unit.Enabled && EnabledCount <= 1 || !unit.Enabled && EnabledCount >= Capacity) return false;
            if (!unit.Enabled)
            {
                Vector2 position = unit.Spawn;
                if (!CanUseAnchor(position, unit.Footprint, slot))
                {
                    bool found = false;
                    for (int x = DeploymentColumns - unit.Footprint.x; x >= 0 && !found; x--)
                        for (int y = 0; y <= Height - unit.Footprint.y; y++)
                            if (CanUseAnchor(new Vector2(x, y), unit.Footprint, slot)) { position = new Vector2(x, y); found = true; break; }
                    if (!found) return false;
                }
                unit.Spawn = position;
            }
            unit.Enabled = !unit.Enabled;
            ResetFighter(unit);
            return true;
        }

        public bool Upgrade(int slot)
        {
            if (Phase != FormationPhase.Preparation) return false;
            var unit = FindSlot(slot);
            if (unit == null || unit.Star >= 3) return false;
            unit.Star++; ConfigureFighter(unit); ResetFighter(unit);
            return true;
        }

        public bool Expand()
        {
            if (Phase != FormationPhase.Preparation || Capacity >= 6) return false;
            Capacity++; return true;
        }

        public bool StartBattle()
        {
            if (Phase != FormationPhase.Preparation || EnabledCount == 0 || Campaign != null &&
                (Campaign.HasBlockingChoice || Campaign.OpeningRewardsPending || Campaign.Finished || Campaign.NodeSettled ||
                 Campaign.Shop.ReserveOverflowCount > 0)) return false;
            if(Campaign!=null&&(Campaign.CurrentNode.Kind=="补给"||!ValidateSeaPlacement(out _)))return false;
            AchievementBattleEvidence = FormationAchievementBattleEvidence.None;
            Clock = 0; accumulator = 0; Hits.Clear(); engagementSlots.Clear(); ResetAnimationPresentation(); ResetCadejoBlinks(); Paused = false;
            foreach (var unit in Units) ResetFighter(unit);
            foreach (var defender in Defenders) ResetActor(defender, true, Vector2.left);
            if (Campaign != null) { Campaign.LockBattleLineup(); BeginCampaignBattle(); }
            Phase = FormationPhase.Fighting;
            return true;
        }

        public bool Retry()
        {
            Campaign?.BeginV08Preparation();
            PrepareRound(); return true;
        }

        internal void PrepareNextNode(FormationBattleTerrainLayout terrain)
        {
            Terrain = terrain;
            Retry();
        }

        public bool NextRound()
        {
            if (Phase != FormationPhase.Won || Round >= RoundCounts.Length) return false;
            Round++; PrepareRound(); return true;
        }

        public void Advance(float realDt)
        {
            if (Paused || !Running || float.IsNaN(realDt) || float.IsInfinity(realDt) || realDt <= 0 || float.IsNaN(Speed) || float.IsInfinity(Speed) || Speed <= 0) return;
            accumulator += realDt * (double)Mathf.Clamp(Speed, 0, 2);
            while (Running)
            {
                double remaining = LimitSeconds - Clock;
                if (remaining <= 1e-8)
                {
                    FinishIfAtGate();
                    if (Running) Phase = FormationPhase.Lost;
                    CancelPendingCadejoBlinks();
                    break;
                }
                double step = Math.Min(StepSeconds, remaining);
                // Inputs arrive as floats; decimal frame batches such as 7.95f can miss a tick by <1us.
                if (accumulator + 1e-6 < step) break;
                accumulator = Math.Max(0, accumulator - step);
                if (CommanderCountdownFrozen && !double.IsPositiveInfinity(LimitSeconds)) LimitSeconds += step;
                Clock += step;
                Tick((float)step);
                FinishIfAtGate();
                if (Running && Clock + 1e-8 >= LimitSeconds) Phase = FormationPhase.Lost;
                if (!Running) CancelPendingCadejoBlinks();
            }
        }

        public bool SkipToResolution(double maxSimulatedSeconds = 300.0)
        {
            if (!Running) return false;
            Paused = false;
            double elapsed = 0;
            while (Running && elapsed < maxSimulatedSeconds)
            {
                double remaining = LimitSeconds - Clock;
                if (remaining <= 1e-8)
                {
                    FinishIfAtGate();
                    if (Running) Phase = FormationPhase.Lost;
                    CancelPendingCadejoBlinks();
                    break;
                }
                double step = Math.Min(StepSeconds, remaining);
                if (CommanderCountdownFrozen && !double.IsPositiveInfinity(LimitSeconds)) LimitSeconds += step;
                Clock += step;
                elapsed += step;
                Tick((float)step);
                FinishIfAtGate();
                if (Running && Clock + 1e-8 >= LimitSeconds) Phase = FormationPhase.Lost;
                if (!Running) CancelPendingCadejoBlinks();
            }
            accumulator = 0;
            return !Running;
        }

        bool Running => Phase == FormationPhase.Fighting || Phase == FormationPhase.Exiting;

        void PrepareRound()
        {
            AchievementBattleEvidence = FormationAchievementBattleEvidence.None;
            Clock = 0; accumulator = 0; Hits.Clear(); engagementSlots.Clear(); ResetAnimationPresentation(); ResetCadejoBlinks(); Paused = false;
            foreach (var unit in Units) { ConfigureFighter(unit); ResetFighter(unit); }
            if (Campaign == null) BuildDefenders(); else { ConfigureCampaignTeam(); BuildCampaignDefenders(); }
            Phase = FormationPhase.Preparation;
        }

        static void ConfigureFighter(FormationFighter unit)
        {
            float[] hp = { 1100, 360, 680, 420, 380, 560 };
            float[] attack = { 58, 72, 88, 66, 80, 36 };
            float[] armor = { 20, 2, 9, 4, 3, 8 };
            float[] range = { .85f, .8f, .85f, 4.1f, 3.3f, 3.4f };
            float[] interval = { 1.2f, .7f, 1, 1.1f, 1.6f, 1.4f };
            float[] move = { 1.1f, 1.8f, 1.25f, 1.2f, 1.05f, 1.0f };
            float[] skill = { 8, 6, 8, 8, 10, 8 };
            float multiplier = unit.Star == 3 ? 2.6f : unit.Star == 2 ? 1.65f : 1;
            float healthMultiplier = unit.Star == 4 ? 4.25f : multiplier;
            float attackMultiplier = unit.Star == 4 ? 3 : multiplier;
            if (Array.IndexOf(FighterArt, unit.ArtId) < 0)
            {
                // Existing authored profiles scaled for this simplified automatic-skill prototype.
                // These are trial values, not a migration of the original character's complete kit.
                var stats = FormationUnitCatalog.Find(unit.ArtId).Stats;
                if (stats == null) { var spec = FormationCampaignRules.Find(unit.ArtId);
                    unit.MaxHealth = spec.Health * healthMultiplier; unit.Attack = spec.Attack * attackMultiplier;
                    unit.Armor=spec.Armor; unit.MagicResistance=spec.MagicResistance; unit.Range=spec.Range;
                    unit.Interval=spec.Interval; unit.MoveSpeed=spec.MoveSpeed;unit.SkillRequired=spec.RequiredSP;return; }
                unit.MaxHealth = Mathf.Max(1, stats.HP * 3) * healthMultiplier;
                unit.Attack = stats.Attack * 2.5f * attackMultiplier;
                unit.Armor = stats.Armor + (unit.Star - 1) * 4;
                unit.Range = Mathf.Max(.8f, stats.Range);
                unit.Interval = Mathf.Max(.45f, stats.Interval * .6f);
                unit.MoveSpeed = Mathf.Clamp(stats.Speed * 1.7f, .5f, 2.1f);
                unit.SkillRequired = skill[unit.Kind];
                return;
            }
            int k = unit.Kind;
            unit.MaxHealth = hp[k] * healthMultiplier; unit.Attack = attack[k] * attackMultiplier;
            unit.Armor = armor[k] + (unit.Star - 1) * 4; unit.Range = range[k];
            unit.Interval = interval[k]; unit.MoveSpeed = move[k]; unit.SkillRequired = skill[k];
        }

        void BuildDefenders()
        {
            Defenders.Clear();
            var rng = new FormationRandom(unchecked((uint)Seed ^ ((uint)Round * 0x9e3779b9u)));
            var cells = new List<Vector2>();
            for (int x = DeploymentColumns + 2; x < Width - 1; x++) for (int y = 0; y < Height; y++)
            {
                var cell = new Vector2(x, y);
                if (Terrain == null || Terrain.CanPlaceDefender(cell)) cells.Add(cell);
            }
            if (cells.Count < RoundCounts[Round - 1]) throw new InvalidOperationException("Terrain leaves too few legal guard cells.");
            for (int i = cells.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var temp = cells[i]; cells[i] = cells[j]; cells[j] = temp; }
            float healthScale = 1 + (Round - 1) * .26f, attackScale = 1 + (Round - 1) * .14f;
            for (int i = 0; i < RoundCounts[Round - 1]; i++)
            {
                // Most are ordinary melee/marksman guards. At most two medics prevents unbounded sustain.
                int kind = i == 5 || i == 12 ? 9 : new[] { 0, 3, 5, 6, 7, 11 }[rng.Next(6)];
                bool healer = kind == 9 || kind == 10;
                bool ranged = kind >= 6;
                int cellIndex = i;
                if (Terrain != null)
                {
                    // Ranged guards take platform seats first; melee guards stay on the floor.
                    // The shuffled order remains the tie breaker, so retry and seed replay agree.
                    for (int j = i; j < cells.Count; j++)
                        if ((Terrain.HeightAt(cells[j]) > 0) == ranged) { cellIndex = j; break; }
                    var swap = cells[i]; cells[i] = cells[cellIndex]; cells[cellIndex] = swap;
                }
                bool elite = Round >= 3 && i % 6 == 4;
                float hp = (kind <= 1 ? 620 : ranged ? 350 : 430) * healthScale * (elite ? 1.3f : 1);
                Defenders.Add(new FormationDefender
                {
                    Id = 100 + i, Kind = kind, Name = DefenderNames[kind] + (elite ? "·精英" : ""), ArtId = "D" + (kind + 1).ToString("00"),
                    Position = cells[i], MaxHealth = hp, Attack = (healer ? 32 : ranged ? 42 : 48) * attackScale * (elite ? 1.15f : 1),
                    Armor = (kind <= 1 ? 18 : 5) + Round * 2, Range = ranged ? 3.7f : 1.05f,
                    Interval = healer ? 2.4f : kind == 6 ? 1.0f : 1.3f, SkillRequired = 10 + i % 4, Healer = healer
                });
            }
            foreach (var defender in Defenders) ResetActor(defender, true, Vector2.left);
        }

        static void ResetActor(FormationActor actor, bool alive, Vector2 facing)
        {
            actor.Health = alive ? actor.MaxHealth : 0; actor.Alive = alive; actor.IsMoving = false; actor.Facing = facing;
            actor.SkillCharge = 0; actor.DamageDone = 0; actor.HealingDone = 0; actor.TargetId = -1;
            actor.HealthDamageTaken = actor.ShieldDamageTaken = 0;
            actor.LastActionAt = actor.LastSkillAt = actor.LastHitAt = actor.LastDeathAt = -100;
            actor.NextAttackAt = actor.ActionUntil = actor.BuffUntil = 0;
        }

        static void ResetFighter(FormationFighter unit)
        {
            unit.Position = unit.SpawnCenter; unit.Deaths = 0; unit.RespawnRemaining = 0; unit.RebornAt = 0;
            ResetActor(unit, unit.Enabled, Vector2.right);
        }

        void Tick(float dt)
        {
            if (Campaign != null)
            {
                TickCampaign(dt);
                FinishCadejoBlinkTick();
                return;
            }
            Hits.RemoveAll(hit => hit.At < Clock - 3);
            foreach (var unit in Units)
            {
                unit.IsMoving = false;
                if (!unit.Enabled) continue;
                if (!unit.Alive)
                {
                    unit.RespawnRemaining = (float)Math.Max(0, unit.RebornAt - Clock);
                    if (Clock + 1e-8 >= unit.RebornAt)
                    {
                        unit.Alive = true; unit.Health = unit.MaxHealth; unit.Position = unit.SpawnCenter;
                        unit.ActionUntil = Clock + .2; unit.NextAttackAt = Math.Max(unit.NextAttackAt, Clock + .2);
                        unit.TargetId = -1; unit.Facing = Vector2.right;
                        // Charge is preserved on death and does not grow during the respawn wait.
                    }
                    continue;
                }
                unit.SkillCharge = Mathf.Min(unit.SkillRequired, unit.SkillCharge + dt);
            }
            if (Phase == FormationPhase.Fighting)
            {
                foreach (var unit in Units) if (unit.Enabled && unit.Alive) TickFighter(unit, dt);
                ApplyCombatSeparation(dt, false);
                foreach (var defender in Defenders) if (defender.Alive) TickDefender(defender, dt);
                if (RemainingDefenders == 0)
                {
                    Phase = FormationPhase.Exiting;
                    engagementSlots.Clear();
                    foreach (var unit in Units) unit.TargetId = -1;
                }
            }
            if (Phase == FormationPhase.Exiting)
            {
                foreach (var unit in Units)
                    if (unit.Enabled && unit.Alive && Clock >= unit.ActionUntil)
                        Move(unit, new Vector2(Width - 1, unit.Position.y), dt, false);
            }
        }

        static bool HasEnteredBattleArea(FormationFighter unit) => unit.Position.x >= BattleAreaStart;

        void TickFighter(FormationFighter unit, float dt)
        {
            // Preparation and combat are independent visible areas. Every body must finish its
            // timed approach into the guard view before acquiring a target or using an attack.
            // The same check applies after revival, preserving the saved deployment anchor.
            if (!HasEnteredBattleArea(unit))
            {
                unit.TargetId = -1;
                if (Clock >= unit.ActionUntil)
                    Move(unit, new Vector2(DeploymentColumns + 1, unit.Position.y), dt, true);
                return;
            }
            var target = FighterTarget(unit);
            unit.TargetId = target != null ? target.Id : -1;
            if (target == null || Clock < unit.ActionUntil) return;
            float engageRange = EffectiveAttackRange(unit, target);
            float distance = Vector2.Distance(unit.Position, target.Position);
            if (distance > engageRange)
            {
                MoveTowardDefender(unit, target, dt, engageRange); return;
            }
            engagementSlots[unit.Id] = unit.Position;
            Face(unit, target.Position);
            if (unit.SkillCharge + 1e-5f >= unit.SkillRequired && TryFighterSkill(unit, target)) return;
            if (Clock + 1e-8 < unit.NextAttackAt) return;
            unit.LastActionAt = Clock; unit.ActionUntil = Clock + Math.Min(.36, unit.Interval * .45);
            unit.NextAttackAt = Clock + unit.Interval;
            float multiplier = unit.Kind == 2 && unit.BuffUntil > Clock ? 1.6f : 1;
            Damage(unit, target, unit.Attack * multiplier, unit.Kind == 4, false);
        }

        FormationDefender FighterTarget(FormationFighter unit)
        {
            // A passenger cannot leave its carrier to chase a previous target.
            bool riding = AssaultLoadout && IsMountedOnCarrier(unit);
            FormationDefender bestGuard = null;
            float bestScore = float.MaxValue;
            foreach (var defender in Defenders)
            {
                if (!defender.Alive) continue;
                float dSqr = (defender.Position - unit.Position).sqrMagnitude;
                if (dSqr > unit.Range * unit.Range && (riding || Terrain != null &&
                    !Terrain.TryApproach(unit.Position, defender.Position, unit.Range, out _, out _))) continue;
                if (defender.Id == unit.TargetId) return defender;
                float distance = Mathf.Sqrt(dSqr);
                int assignedAllies = 0;
                foreach (var other in ActiveAlliedBodies())
                    if (other != unit && other.TargetId == defender.Id && !IsMountedOnCarrier(other))
                        assignedAllies++;
                // Spread new melee/frontline acquisitions across nearby defenders instead of dogpiling one guard.
                float crowdBias = assignedAllies * 1.45f;
                float score = distance + crowdBias;
                if (score < bestScore - 1e-4f || Mathf.Abs(score - bestScore) < 1e-4f && (bestGuard == null || defender.Id < bestGuard.Id))
                {
                    bestGuard = defender;
                    bestScore = score;
                }
            }
            return bestGuard;
        }

        bool TryFighterSkill(FormationFighter unit, FormationDefender target)
        {
            if (unit.Kind == 5)
            {
                FormationFighter wounded = MostWoundedFighter(unit.Position, 4.5f);
                if (wounded == null || wounded.Health > wounded.MaxHealth * .85f) return false;
                UseSkill(unit, .65); Heal(unit, wounded, wounded.MaxHealth * .32f, true); return true;
            }
            UseSkill(unit, unit.Kind == 0 ? .3 : .65);
            switch (unit.Kind)
            {
                case 0: unit.BuffUntil = Clock + 4; break;
                case 1:
                    Damage(unit, target, unit.Attack * 1.45f, false, true);
                    if (target.Alive) Damage(unit, target, unit.Attack * 1.45f, false, true);
                    break;
                case 2:
                    unit.BuffUntil = Clock + 4;
                    Damage(unit, target, unit.Attack * 1.6f, false, true); break;
                case 3:
                    for (int i = 0; i < 3 && target.Alive; i++) Damage(unit, target, unit.Attack * 1.15f, false, true);
                    break;
                case 4:
                    Vector2 centre = target.Position;
                    foreach (var defender in Defenders)
                        if (defender.Alive && (defender.Position - centre).sqrMagnitude <= 1.5f * 1.5f)
                            Damage(unit, defender, unit.Attack * 2.2f, true, true);
                    break;
            }
            return true;
        }

        void UseSkill(FormationActor actor, double duration)
        {
            actor.SkillCharge = Mathf.Max(0, actor.SkillCharge - actor.SkillRequired);
            actor.LastSkillAt = actor.LastActionAt = Clock; actor.ActionUntil = Clock + duration;
            actor.NextAttackAt = Math.Max(actor.NextAttackAt, Clock + duration);
        }

        void TickDefender(FormationDefender defender, float dt)
        {
            defender.IsMoving = false;
            defender.SkillCharge = Mathf.Min(defender.SkillRequired, defender.SkillCharge + dt);
            if (Clock < defender.ActionUntil || Clock + 1e-8 < defender.NextAttackAt) return;
            if (defender.Healer)
            {
                FormationDefender wounded = null; float proportion = .96f;
                foreach (var other in Defenders)
                    if (other.Alive && Vector2.Distance(defender.Position, other.Position) <= defender.Range && other.Health / other.MaxHealth < proportion)
                    { wounded = other; proportion = other.Health / other.MaxHealth; }
                if (wounded == null) return;
                bool skill = defender.SkillCharge + 1e-5f >= defender.SkillRequired;
                if (skill) UseSkill(defender, .5);
                defender.LastActionAt = Clock; defender.ActionUntil = Clock + .4; defender.NextAttackAt = Clock + defender.Interval;
                Face(defender, wounded.Position); Heal(defender, wounded, defender.Attack * (skill ? 2 : 1), skill); return;
            }
            FormationFighter target = null;
            // Keep a legal target to make a front liner's initial contact protect the rear line.
            foreach (var unit in Units)
                if (unit.Id == defender.TargetId && LegalTarget(defender, unit)) { target = unit; break; }
            if (target == null)
            {
                float best = float.MaxValue;
                foreach (var unit in Units)
                {
                    if (!LegalTarget(defender, unit)) continue;
                    float d = (unit.Position - defender.Position).sqrMagnitude;
                    if (d < best - 1e-5f || Mathf.Abs(d - best) < 1e-5f && (target == null || unit.Id < target.Id)) { target = unit; best = d; }
                }
            }
            defender.TargetId = target != null ? target.Id : -1;
            if (target == null) return;
            bool empowered = defender.SkillCharge + 1e-5f >= defender.SkillRequired;
            if (empowered) UseSkill(defender, .5);
            defender.LastActionAt = Clock; defender.ActionUntil = Clock + .35; defender.NextAttackAt = Clock + defender.Interval;
            Face(defender, target.Position);
            bool arts = defender.Kind == 4 || defender.Kind == 7 || defender.Kind == 8 || defender.Kind == 11;
            if (defender.Kind == 8)
            {
                Vector2 centre = target.Position;
                foreach (var unit in Units)
                    if (unit.Enabled && unit.Alive && HasEnteredBattleArea(unit) && (unit.Position - centre).sqrMagnitude <= 1.2f * 1.2f)
                        Damage(defender, unit, defender.Attack * (empowered ? 1.6f : 1), true, empowered);
            }
            else Damage(defender, target, defender.Attack * (empowered ? 1.6f : 1), arts, empowered);
        }

        static bool LegalTarget(FormationDefender source, FormationFighter target) => target.Enabled && target.Alive && HasEnteredBattleArea(target) && (source.Position - target.Position).sqrMagnitude <= source.Range * source.Range;

        FormationFighter MostWoundedFighter(Vector2 centre, float range)
        {
            FormationFighter result = null; float proportion = 1;
            foreach (var unit in Units)
                if (unit.Enabled && unit.Alive && HasEnteredBattleArea(unit) && Vector2.Distance(centre, unit.Position) <= range && unit.Health / unit.MaxHealth < proportion)
                { result = unit; proportion = unit.Health / unit.MaxHealth; }
            return result;
        }

        void Damage(FormationActor source, FormationActor target, float raw, bool arts, bool skill)
        {
            if (!source.Alive || !target.Alive) return;
            float reduction = 1;
            var fighter = target as FormationFighter;
            if (fighter != null && fighter.Kind == 0 && fighter.BuffUntil > Clock) reduction = .45f;
            float amount = Mathf.Min(target.Health, Mathf.Max(1, raw - target.Armor * (arts ? .2f : 1)) * reduction);
            target.Health = Mathf.Max(0, target.Health - amount); source.DamageDone += amount; target.LastHitAt = Clock;
            bool killed = target.Health <= 0;
            if (killed)
            {
                target.Alive = false; target.IsMoving = false; target.LastDeathAt = Clock; target.TargetId = -1; target.BuffUntil = 0;
                if (fighter != null)
                {
                    fighter.Deaths++; fighter.RebornAt = Clock + Math.Max(0, ReviveSeconds);
                    fighter.RespawnRemaining = (float)Math.Max(0, ReviveSeconds);
                }
            }
            Hits.Add(new FormationHit { At = Clock, From = source.Position, To = target.Position, FromId = source.Id, ToId = target.Id,
                Amount = amount, Skill = skill, Killed = killed, IsOutgoingDamage = source is FormationFighter && target is FormationDefender,
                ExpectedDamage = Mathf.Max(1, source.Attack - target.Armor * (arts ? .2f : 1)) });
        }

        void Heal(FormationActor source, FormationActor target, float raw, bool skill)
        {
            if (!source.Alive || !target.Alive) return;
            float amount = Mathf.Min(raw, target.MaxHealth - target.Health);
            if (amount <= 0) return;
            target.Health += amount; source.HealingDone += amount;
            Hits.Add(new FormationHit { At = Clock, From = source.Position, To = target.Position, FromId = source.Id, ToId = target.Id, Amount = amount, Heal = true, Skill = skill });
        }

        static float EffectivePersonalSpace(FormationFighter a, FormationFighter b)
        {
            float extraA = a != null && (a.Footprint.x > 1 || a.Footprint.y > 1) ? .24f : 0f;
            float extraB = b != null && (b.Footprint.x > 1 || b.Footprint.y > 1) ? .24f : 0f;
            return PersonalSpace + extraA + extraB;
        }

        IEnumerable<FormationFighter> ActiveAlliedBodies()
        {
            foreach (var u in Units)
                if (u.Enabled && u.Alive) yield return u;
            if (Campaign != null)
                foreach (var summon in Summons)
                    if (summon.Enabled && summon.Alive) yield return summon;
        }

        bool IsMountedOnCarrier(FormationFighter unit) =>
            Campaign != null && combat.TryGetValue(unit.Id, out var state) && state.RidingCarrier != 0;

        float EngagementCrowdPenalty(FormationFighter unit, Vector2 candidate)
        {
            float penalty = 0f;
            foreach (var other in ActiveAlliedBodies())
            {
                if (other == unit || IsMountedOnCarrier(other)) continue;
                float minSpace = EffectivePersonalSpace(unit, other);
                float bodyDist = Vector2.Distance(candidate, other.Position);
                if (bodyDist < minSpace)
                {
                    float r = 1f - bodyDist / minSpace;
                    penalty += 5.5f * r * r;
                }
                if (engagementSlots.TryGetValue(other.Id, out var slot))
                {
                    float slotDist = Vector2.Distance(candidate, slot);
                    if (slotDist < minSpace)
                    {
                        float r = 1f - slotDist / minSpace;
                        penalty += 7.5f * r * r;
                    }
                }
            }
            return penalty;
        }

        bool IsLegalEngagementSlot(FormationFighter unit, FormationDefender target, Vector2 candidate, float engageRange)
        {
            if (float.IsNaN(candidate.x) || float.IsNaN(candidate.y)) return false;
            float minX = HasEnteredBattleArea(unit) ? BattleAreaStart : 0f;
            if (candidate.x < minX || candidate.x > Width - 1f || candidate.y < 0f || candidate.y > Height - 1f) return false;
            if (Vector2.Distance(candidate, target.Position) > engageRange - .01f) return false;
            foreach (var defender in Defenders)
                if (defender.Alive && (candidate - defender.Position).sqrMagnitude < .39f * .39f) return false;
            if (Terrain == null) return true;
            return Terrain.IsWalkable(candidate) && Terrain.TryApproach(unit.Position, candidate, .05f, out _, out _);
        }

        void MoveTowardDefender(FormationFighter unit, FormationDefender target, float dt, float engageRange)
        {
            if (TryResolveEngagementSlot(unit, target, engageRange, out var slot))
            {
                engagementSlots[unit.Id] = slot;
                Move(unit, slot, dt, true, .05f);
                return;
            }
            engagementSlots.Remove(unit.Id);
            Move(unit, target.Position, dt, true, engageRange);
        }

        bool TryResolveEngagementSlot(FormationFighter unit, FormationDefender target, float engageRange, out Vector2 bestSlot)
        {
            bestSlot = default;
            if (target == null || engageRange <= .42f) return false;
            bool hasPrev = engagementSlots.TryGetValue(unit.Id, out var prevSlot);
            float bestScore = float.PositiveInfinity;
            Vector2 chosen = default;
            bool found = false;

            void EvaluateCandidate(Vector2 candidate, float extraCost)
            {
                if (!IsLegalEngagementSlot(unit, target, candidate, engageRange)) return;
                float score = Vector2.Distance(unit.Position, candidate) + extraCost + EngagementCrowdPenalty(unit, candidate);
                if (hasPrev && Vector2.Distance(prevSlot, candidate) < .18f) score -= .35f;
                if (score < bestScore - 1e-4f)
                {
                    bestScore = score;
                    chosen = candidate;
                    found = true;
                }
            }

            if (engageRange > 1.55f)
            {
                // As a shooter turns a corner, the row offsets move with it. Keep the actual
                // destination in the competition so a small step cannot flip the route every tick.
                if (hasPrev) EvaluateCandidate(prevSlot, 0f);
                // Ranged bodies preserve their deployment row whenever possible instead of clumping on the guard's centerline.
                float desiredRadius = Mathf.Max(1.05f, engageRange - .14f);
                float side = unit.Position.x <= target.Position.x ? -1f : 1f;
                float[] laneOffsets = { 0f, .78f, -.78f, 1.52f, -1.52f };
                foreach (float offset in laneOffsets)
                {
                    float candY = Mathf.Clamp(unit.Position.y + offset, 0f, Height - 1f);
                    float dy = candY - target.Position.y;
                    if (Mathf.Abs(dy) > desiredRadius - .05f) continue;
                    float dx = Mathf.Sqrt(Mathf.Max(0f, desiredRadius * desiredRadius - dy * dy));
                    var candidate = new Vector2(Mathf.Clamp(target.Position.x + side * dx, BattleAreaStart + .04f, Width - 1f), candY);
                    EvaluateCandidate(candidate, Mathf.Abs(offset) * .35f);
                }
                if (found) { bestSlot = chosen; return true; }
            }

            bool targetOnGround = Terrain == null || Terrain.IsWalkable(target.Position);
            if (targetOnGround)
            {
                float ringRadius = Mathf.Clamp(engageRange - .03f, .54f, engageRange > 1.55f ? engageRange - .12f : 1.05f);
                for (int i = 0; i < EngagementRingDirections.Length; i++)
                    EvaluateCandidate(target.Position + EngagementRingDirections[i] * ringRadius, 0f);
                bestSlot = chosen;
                return found;
            }

            // Target stands on a high platform: fan out along reachable platform perimeter edges using exact geometric span.
            foreach (var region in Terrain.Regions)
            {
                if (!region.allowDefender) continue;
                var cells = region.cells;
                if (target.Position.x < cells.xMin - .5f || target.Position.x > cells.xMax - .5f ||
                    target.Position.y < cells.yMin - .5f || target.Position.y > cells.yMax - .5f) continue;
                float xMin = cells.xMin - .5f - FormationBattleTerrainLayout.BodyClearance;
                float xMax = cells.xMax - .5f + FormationBattleTerrainLayout.BodyClearance;
                float yMin = cells.yMin - .5f - FormationBattleTerrainLayout.BodyClearance;
                float yMax = cells.yMax - .5f + FormationBattleTerrainLayout.BodyClearance;
                float reach = engageRange - .02f;

                void SampleVerticalEdge(float edgeX)
                {
                    float dx = Mathf.Abs(target.Position.x - edgeX);
                    if (dx >= reach) return;
                    float span = Mathf.Sqrt(Mathf.Max(0f, reach * reach - dx * dx));
                    float[] fracs = { 0f, -1f, 1f, -.5f, .5f };
                    foreach (float f in fracs)
                        EvaluateCandidate(new Vector2(edgeX, Mathf.Clamp(target.Position.y + span * f, yMin, yMax)), 0f);
                }

                void SampleHorizontalEdge(float edgeY)
                {
                    float dy = Mathf.Abs(target.Position.y - edgeY);
                    if (dy >= reach) return;
                    float span = Mathf.Sqrt(Mathf.Max(0f, reach * reach - dy * dy));
                    float[] fracs = { 0f, -1f, 1f, -.5f, .5f };
                    foreach (float f in fracs)
                        EvaluateCandidate(new Vector2(Mathf.Clamp(target.Position.x + span * f, xMin, xMax), edgeY), 0f);
                }

                SampleVerticalEdge(xMin);
                SampleVerticalEdge(xMax);
                SampleHorizontalEdge(yMin);
                SampleHorizontalEdge(yMax);
                break;
            }
            bestSlot = chosen;
            return found;
        }

        void ApplyCombatSeparation(float dt, bool campaignMode)
        {
            if (Phase != FormationPhase.Fighting || dt <= 0) return;
            separationScratch.Clear();
            foreach (var body in ActiveAlliedBodies()) separationScratch.Add(body);
            if (separationScratch.Count < 2) return;
            for (int i = 0; i < separationScratch.Count; i++)
            {
                var unit = separationScratch[i];
                if (unit.IsMoving || unit.MoveSpeed <= 0 || !HasEnteredBattleArea(unit)) continue;
                if (SnowBossFreezeRemaining(unit) > 0) continue;
                if (campaignMode)
                {
                    if (unit.ArtId == "B21" || IsMountedOnCarrier(unit)) continue;
                    if (Buff(unit, "stun") > 0 || Buff(unit, "freeze") > 0 || TalulahRainEnd(unit) + 1e-8 >= Clock) continue;
                }
                bool backline = campaignMode && UsesMakotoFiringLine && unit.Range > MakotoHumanRange && unit.TargetId >= 0;
                Vector2 push = Vector2.zero;
                float maxOverlap = 0f;
                for (int j = 0; j < separationScratch.Count; j++)
                {
                    if (i == j) continue;
                    var other = separationScratch[j];
                    if (!HasEnteredBattleArea(other) || IsMountedOnCarrier(other)) continue;
                    float minSpace = EffectivePersonalSpace(unit, other) * (backline ? BossBacklineSpacingScale : .94f);
                    Vector2 apart = unit.Position - other.Position;
                    float dist = apart.magnitude;
                    if (dist >= minSpace) continue;
                    if (dist < .001f)
                    {
                        float angle = (unit.Id * 1.6180339f + other.Id * .7548776f) * Mathf.PI * 2f;
                        apart = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    }
                    else apart /= dist;
                    float overlap = minSpace - dist;
                    maxOverlap = Mathf.Max(maxOverlap, overlap);
                    push += apart * (overlap / minSpace);
                }
                if (push.sqrMagnitude < 1e-6f) continue;

                float step = Mathf.Min(maxOverlap * .55f, unit.MoveSpeed * dt * 1.15f);
                if (step <= 1e-5f) continue;
                Vector2 before = unit.Position;
                Vector2 next = before + push.normalized * step;
                next.x = Mathf.Clamp(next.x, BattleAreaStart + .02f, Width - 1f);
                next.y = Mathf.Clamp(next.y, 0f, Height - 1f);

                // Keep engaged fighters strictly inside their target's attack range by orbiting tangentially around the target.
                FormationDefender target = null;
                if (unit.TargetId >= 0)
                    foreach (var d in Defenders) if (d.Id == unit.TargetId && d.Alive) { target = d; break; }
                if (target != null)
                {
                    float engageRange = EffectiveAttackRange(unit, target);
                    float currentDist = Vector2.Distance(before, target.Position);
                    if (currentDist <= engageRange + 1e-4f)
                    {
                        float maxAllowed = backline ? engageRange - .015f :
                            Mathf.Min(engageRange - .015f, Mathf.Max(currentDist, .45f));
                        // Give the front rank room. A neighbour's soft push may spread a
                        // firing line sideways, but shouldn't drive it into the boss.
                        float minAllowed = backline ? Mathf.Min(currentDist, engageRange * BossBacklineRadiusFraction) : 0f;
                        Vector2 fromTarget = next - target.Position;
                        float radius = fromTarget.magnitude;
                        if ((radius > maxAllowed || radius < minAllowed) && fromTarget.sqrMagnitude > 1e-6f)
                        {
                            next = target.Position + fromTarget.normalized * Mathf.Clamp(radius, minAllowed, maxAllowed);
                            next.x = Mathf.Clamp(next.x, BattleAreaStart + .02f, Width - 1f);
                            next.y = Mathf.Clamp(next.y, 0f, Height - 1f);
                        }
                    }
                }

                bool blockedByDefender = false;
                foreach (var defender in Defenders)
                    if (defender.Alive && (next - defender.Position).sqrMagnitude < .36f * .36f)
                    { blockedByDefender = true; break; }
                if (blockedByDefender) continue;
                if (Terrain != null && !Terrain.CanTravel(before, next))
                {
                    // Slide cleanly along platform or cover walls if diagonal separation clips a wall.
                    var slideY = new Vector2(before.x, next.y);
                    var slideX = new Vector2(next.x, before.y);
                    bool canY = Mathf.Abs(next.y - before.y) > 1e-4f && Terrain.CanTravel(before, slideY) &&
                        (target == null || Vector2.Distance(slideY, target.Position) <= EffectiveAttackRange(unit, target) - .01f);
                    bool canX = Mathf.Abs(next.x - before.x) > 1e-4f && Terrain.CanTravel(before, slideX) &&
                        (target == null || Vector2.Distance(slideX, target.Position) <= EffectiveAttackRange(unit, target) - .01f);
                    if (canY) next = slideY;
                    else if (canX) next = slideX;
                    else continue;
                }
                unit.Position = next;
                engagementSlots[unit.Id] = next;
            }
        }

        void Move(FormationFighter unit, Vector2 goal, float dt, bool avoid, float? approachRange = null)
        {
            if (SnowBossFreezeRemaining(unit) > 0) return;
            if (Terrain != null)
            {
                Vector2 waypoint;
                bool reachable = avoid && !HasEnteredBattleArea(unit) ? Terrain.TryEnterBattleArea(unit.Position, out waypoint) :
                    avoid ? Terrain.TryApproach(unit.Position, goal, approachRange ?? unit.Range, out waypoint, out _) :
                    Terrain.TryExit(unit.Position, out waypoint);
                if (!reachable) return;
                goal = waypoint;
            }
            if (!avoid && Campaign != null && unit.ArtId == "B14")
            {
                AdvanceCadejoExit(unit, goal, dt);
                return;
            }
            Vector2 delta = goal - unit.Position;
            // Static corner turns must finish even the last sub-millimetre segment before turning.
            if (delta.sqrMagnitude < (Terrain == null ? .000001f : 1e-10f)) return;
            Vector2 routeHeading = delta.normalized;
            Vector2 direction = routeHeading;
            float travel = unit.MoveSpeed * dt;
            // The approach march is outside the visible fighting area. Return to normal speed at its boundary.
            if (avoid && !HasEnteredBattleArea(unit) && IsCampaignAssault)
                travel *= 1.55f;
            if (avoid && travel < delta.magnitude)
            {
                Vector2 separation = Vector2.zero;
                foreach (var other in ActiveAlliedBodies())
                {
                    if (other == unit || IsMountedOnCarrier(other)) continue;
                    float space = EffectivePersonalSpace(unit, other);
                    Vector2 apart = unit.Position - other.Position; float distance = apart.magnitude;
                    if (distance >= space) continue;
                    if (distance < .001f) apart = new Vector2(0, unit.Id < other.Id ? -1 : 1);
                    else apart /= distance;
                    separation += apart * ((space - distance) / space);
                }
                // Steer sideways around friends without reversing the route when crowded.
                Vector2 sideways = Vector2.Perpendicular(routeHeading);
                float slide = Mathf.Clamp(Vector2.Dot(separation, sideways) * 1.85f, -1, 1);
                direction = (routeHeading + sideways * slide).normalized;
                if (Terrain != null && direction != routeHeading &&
                    !Terrain.AdvancesAlongRoute(unit.Position, unit.Position + direction * travel, goal))
                    direction = routeHeading;
            }
            Vector2 before = unit.Position;
            travel = Mathf.Min(travel, delta.magnitude);
            Vector2 next = before + direction * travel;
            next.x = Mathf.Clamp(next.x, 0, Width - 1); next.y = Mathf.Clamp(next.y, 0, Height - 1);
            if (avoid)
            {
                foreach (var defender in Defenders)
                {
                    if (!defender.Alive) continue;
                    Vector2 away = next - defender.Position;
                    if (away.sqrMagnitude >= .36f * .36f) continue;
                    next = defender.Position + (away.sqrMagnitude > .00001f ? away.normalized : -direction) * .36f;
                }
            }
            next.x = Mathf.Clamp(next.x, 0, Width - 1); next.y = Mathf.Clamp(next.y, 0, Height - 1);
            if (Terrain != null && !Terrain.CanTravel(before, next))
            {
                // Local separation may point into a wall. Follow the already-clear static segment
                // for this tick instead; never let a crowd push a body through the saved terrain.
                next = before + routeHeading * travel;
                if (!Terrain.CanTravel(before, next)) next = before;
            }
            unit.Position = next; unit.IsMoving = (next - before).sqrMagnitude > .0000001f;
            if (unit.IsMoving)
            {
                unit.GroundDistanceTravelled += Vector2.Distance(before, next);
                // Little horizontal side steps along a vertical leg should not flip the body.
                if (Mathf.Abs(routeHeading.x) >= .01f) unit.Facing = routeHeading;
            }
        }

        float EffectiveAttackRange(FormationFighter unit, FormationDefender target)
        {
            if (target == null) return unit.Range;
            bool CanCloseTo(float range) => Terrain == null ||
                (target.Position - unit.Position).sqrMagnitude <= range * range ||
                Terrain.TryApproach(unit.Position, target.Position, range, out _, out _);

            if (AssaultLoadout && combat.TryGetValue(unit.Id, out var state))
            {
                if (state.RidingCarrier != 0) return unit.Range;
                // Only walking carriers can adjust their stop. Never invalidate a teleport or
                // claw landing, or hold up the carrier at a platform its passenger cannot reach.
                if (state.Passenger != 0 && unit.ArtId != "B14" && unit.ArtId != "B21")
                    foreach (var rider in Units)
                        if (rider.Id == state.Passenger && rider.Enabled && rider.Alive &&
                            State(rider).RidingCarrier == unit.Id && rider.Range < unit.Range &&
                            CanCloseTo(rider.Range)) return rider.Range;
            }

            float desired = Mathf.Min(unit.Range, Mathf.Max(1f, target.Range));
            if (desired >= unit.Range - 1e-4f || HasMakotoFrontliner(unit, target)) return unit.Range;
            return CanCloseTo(desired) ? desired : unit.Range;
        }

        static void Face(FormationActor actor, Vector2 target)
        {
            Vector2 difference = target - actor.Position;
            if (difference.sqrMagnitude <= .00001f) return;
            Vector2 direction = difference.normalized;
            if (Mathf.Abs(direction.x) < .05f)
            {
                float sign = actor.Facing.x < -.01f ? -1f : actor.Facing.x > .01f ? 1f : actor is FormationDefender ? -1f : 1f;
                direction = new Vector2(sign * .05f, direction.y).normalized;
            }
            actor.Facing = direction;
        }

        void FinishIfAtGate()
        {
            if (Phase != FormationPhase.Exiting) return;
            foreach (var unit in Units)
                if (unit.Enabled && unit.Alive && unit.Position.x >= Width - 1 - .0001f)
                {
                    if (Campaign != null) Review.GateRunner = unit;
                    if (Campaign != null && IsMech(unit)) AchievementBattleEvidence |= FormationAchievementBattleEvidence.SteamEnteredBlueGate;
                    Phase = FormationPhase.Won;
                    return;
                }
        }

        FormationFighter FindSlot(int slot)
        {
            foreach (var unit in Units) if (unit.Slot == slot) return unit;
            return null;
        }

        bool CanUseAnchor(Vector2 anchor, Vector2Int footprint, int exceptSlot)
        {
            if (!FormationDeployment.TryCells(anchor, footprint, out var cells)) return false;
            foreach (var unit in Units)
                if (unit.Slot != exceptSlot && unit.Enabled && cells.Overlaps(unit.DeploymentCells)) return false;
            return true;
        }

        // Explicit PRNG avoids framework-specific System.Random sequence changes in recorded seeds.
        struct FormationRandom
        {
            uint state;
            public FormationRandom(uint seed) { state = seed == 0 ? 0x6d2b79f5u : seed; }
            public int Next(int maximum)
            {
                state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                return (int)(state % (uint)maximum);
            }
        }
    }
}
