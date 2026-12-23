using System;
using System.Collections.Generic;
using System.Linq;

namespace YesterdayConvoy
{
    enum FormationBossTrial { None, Pramanix, Supernova, Makoto }

    /// <summary>One finite v0.7 challenge. Scene/UI only choose options; this owns rewards and their once-only keys.</summary>
    public sealed partial class FormationCampaignRun
    {
        static readonly FormationCampaignRules.NodeDefinition SupernovaTrialNode = new FormationCampaignRules.NodeDefinition
        {
            Id = FormationCampaignRules.SupernovaBossNodeId,
            Kind = "首领",
            Plane = 3,
            HealthScale = 1,
            AttackScale = 1,
            TimeLimit = 150,
            Front = new[] { "D31" }
        };

        static readonly FormationCampaignRules.NodeDefinition MakotoTrialNode = new FormationCampaignRules.NodeDefinition
        {
            Id = FormationCampaignRules.MakotoBossNodeId,
            Kind = "首领",
            Plane = 3,
            HealthScale = 1,
            AttackScale = 1,
            TimeLimit = 150,
            Front = new[] { FormationCampaignRules.MakotoBoss.ArtId }
        };

        public sealed class ChoiceOption
        {
            public string Id, Name, Description;
            internal string Outcome, Icon;
            internal int Cost;
            internal Action Apply;
            internal FormationCampaignRules.DataRecord Strategy;
            internal FormationCampaignRules.UnitDefinition SupplyUnit;
            internal string SupplyComponent;
        }
        sealed class Selection
        {
            public string Title;
            public List<ChoiceOption> Options;
            public Func<List<ChoiceOption>> Reroll;
            public bool Rerolled;
            public int Picks=1;
            public bool FirstSupplyComponentWithheld;
        }
        public sealed class ItemInstance
        {
            public int Instance, Stacks, Owner;
            public string Key;
            public string Name=>ItemName(Key);
        }
        public sealed class BallReward
        {
            public string Node { get; }
            public string Color { get; }
            public int Gold { get; }
            public int Refreshes { get; }
            public string Recruit { get; }
            public string Choice { get; }
            public IReadOnlyList<string> Items { get; }

            internal BallReward(string node, string color, int gold, int refreshes, string recruit, string choice, string[] items)
            {
                Node = node; Color = color; Gold = gold; Refreshes = refreshes;
                Recruit = recruit; Choice = choice; Items = Array.AsReadOnly(items);
            }
        }
        public sealed class RewardDrop
        {
            public int Id { get; }
            public string Node { get; }
            public string Color { get; }
            public string Component { get; }
            internal BallPayout Payout { get; }
            internal RewardDrop(int id,string node,string color,BallPayout payout,string component = null)
            { Id = id; Node = node; Color = color; Payout = payout; Component = component; }
        }
        internal sealed class BattleSettlement
        {
            internal string NodeId { get; }
            internal bool Won { get; }
            internal int SquadHPBefore { get; }
            internal int SquadHPAfter { get; }
            internal bool LastStandTriggered { get; }
            internal int BaseGold { get; }
            internal int Interest { get; }
            internal int Streak { get; }
            internal int SpecialtyStreakBonus { get; }
            internal int DebtPaid { get; }
            internal int BonusGold { get; }
            internal int Experience { get; }
            internal int Hope { get; }
            internal int[] HopeMilestones { get; }
            internal int Gold => BaseGold + Interest + Streak - DebtPaid + BonusGold;
            internal IReadOnlyList<RewardDrop> Drops { get; }

            internal BattleSettlement(string nodeId, ShopTrialModel.RoundReward receipt, int squadHPBefore,
                int squadHPAfter, bool lastStandTriggered, int debtPaid, int bonusGold, int bonusExperience, int hope,
                RewardDrop[] drops, int[] hopeMilestones = null)
            {
                NodeId = nodeId;
                Won = receipt.Won;
                SquadHPBefore = squadHPBefore;
                SquadHPAfter = squadHPAfter;
                LastStandTriggered = lastStandTriggered;
                BaseGold = receipt.Base + debtPaid;
                Interest = receipt.Interest;
                Streak = receipt.Streak;
                SpecialtyStreakBonus = receipt.SpecialtyStreakBonus;
                DebtPaid = debtPaid;
                BonusGold = bonusGold;
                Experience = receipt.Experience + bonusExperience;
                Hope = hope;
                HopeMilestones = hopeMilestones ?? Array.Empty<int>();
                Drops = Array.AsReadOnly(drops);
            }
        }
        internal sealed class ReunionHopeMilestoneGrant
        {
            internal int Threshold { get; }
            internal int Level { get; }
            internal int Gold { get; }
            internal int Experience { get; }
            internal int Refreshes { get; }
            internal bool Talulah { get; }
            internal string TalulahCardId { get; }
            internal int TalulahCost { get; }
            internal bool ComponentChoice { get; }
            internal IReadOnlyList<string> BallColors { get; }
            internal IReadOnlyList<int> DropIds { get; }
            internal IReadOnlyList<string> ItemKeys { get; }
            internal IReadOnlyList<int> ItemInstances { get; }
            internal string Summary { get; }

            internal ReunionHopeMilestoneGrant(int threshold, int level, int gold, int experience, int refreshes,
                bool talulah, string talulahCardId, int talulahCost, bool componentChoice,
                string[] ballColors, int[] dropIds, string[] itemKeys, int[] itemInstances, string summary)
            {
                Threshold = threshold;
                Level = level;
                Gold = gold;
                Experience = experience;
                Refreshes = refreshes;
                Talulah = talulah;
                TalulahCardId = talulahCardId;
                TalulahCost = talulahCost;
                ComponentChoice = componentChoice;
                BallColors = Array.AsReadOnly(ballColors ?? Array.Empty<string>());
                DropIds = Array.AsReadOnly(dropIds ?? Array.Empty<int>());
                ItemKeys = Array.AsReadOnly(itemKeys ?? Array.Empty<string>());
                ItemInstances = Array.AsReadOnly(itemInstances ?? Array.Empty<int>());
                Summary = summary ?? string.Empty;
            }
        }
        internal sealed class ReunionHopeFeedbackEvent
        {
            internal int HopeBefore { get; }
            internal int HopeAfter { get; }
            internal int StageBefore { get; }
            internal int StageAfter { get; }
            internal IReadOnlyList<ReunionHopeMilestoneGrant> Milestones { get; }
            internal bool StagePromoted => StageAfter > StageBefore;
            internal bool HasUpgrade => Milestones.Count > 0 || StagePromoted;

            internal ReunionHopeFeedbackEvent(int hopeBefore, int hopeAfter, ReunionHopeMilestoneGrant[] milestones)
            {
                HopeBefore = hopeBefore;
                HopeAfter = hopeAfter;
                StageBefore = HopeStageIndex(hopeBefore);
                StageAfter = HopeStageIndex(hopeAfter);
                Milestones = Array.AsReadOnly(milestones ?? Array.Empty<ReunionHopeMilestoneGrant>());
            }
        }
        public sealed class RewardRecruit
        {
            public string CardId { get; }
            public string Name { get; }
            public int Star { get; }
            internal ShopTrialModel.RewardReservation Reservation { get; }
            internal RewardRecruit(string cardId,string name,int star,ShopTrialModel.RewardReservation reservation = null)
            { CardId = cardId; Name = name; Star = star; Reservation = reservation; }
        }
        public sealed class BallPayout
        {
            public int Gold { get; internal set; }
            public int Refreshes { get; internal set; }
            public IReadOnlyList<RewardRecruit> Recruits => recruits;
            public IReadOnlyList<string> Items => items;
            internal readonly List<string> items = new List<string>();
            internal readonly List<RewardRecruit> recruits = new List<RewardRecruit>();
            internal string Choice;
            internal string[] BadgeOptions;
            internal int EquipmentValue => items.Sum(EquipmentWeight) + (Choice == "advanced" ? 2 : Choice == "component" ? 1 : 0);
        }
        sealed class Delivery
        {
            public string Id;
            public int Star=1, Remaining=1, SupplyPlane;
            public bool AtLeast, KeepWhenMax;
            public ShopTrialModel.RewardReservation Reservation;
        }
        readonly ShopTrialModel shop;
        readonly Random random;
        readonly FormationDifficultyProgress difficultyProgress;
        readonly Queue<Selection> selections=new Queue<Selection>();
        readonly Queue<Selection> rewardSelections=new Queue<Selection>();
        readonly List<ItemInstance> items=new List<ItemInstance>();
        readonly List<Delivery> waiting=new List<Delivery>();
        readonly List<string> augments=new List<string>();
        readonly List<string> openedBalls=new List<string>();
        readonly List<BallReward> ballRewards = new List<BallReward>();
        readonly List<RewardDrop> pendingBalls = new List<RewardDrop>();
        readonly Dictionary<int,RewardDrop> openingBalls = new Dictionary<int,RewardDrop>();
        IReadOnlyList<RewardRecruit> openingRecruits = Array.Empty<RewardRecruit>();
        string openingComponent;
        int ballSequence;
        readonly HashSet<string> settled=new HashSet<string>();
        static readonly int[] HopeMilestones = { 10, 25, 45, 75, 110, 150, 200, 260 };
        readonly HashSet<int> hopeClaims=new HashSet<int>();
        readonly Queue<ReunionHopeFeedbackEvent> pendingReunionFeedback = new Queue<ReunionHopeFeedbackEvent>();
        readonly HashSet<int> suppliedPlanes=new HashSet<int>();
        readonly HashSet<int> marchPlanes=new HashSet<int>();
        readonly HashSet<int> preplanSeen=new HashSet<int>();
        readonly HashSet<string> commanderIncomeNodes=new HashSet<string>();
        readonly Dictionary<string,int> veteranStacks=new Dictionary<string,int>();
        readonly Dictionary<string,int> modulus=new Dictionary<string,int>();
        readonly Dictionary<string,int> badgeCounts=new Dictionary<string,int>();
        int sequence, equipmentGranted, manualRefreshes, prepaidSupply, trainingStart=-1, trainingPays;
        int savings, lossCompensation, growthFund, plannedPurchases, doubleSupplies, inspectSupplies, debt;
        int longChipPlane, contractPays, procurementStart=-1;
        string contractId, veteranId;
        bool graduationPaid, talulahFinalReward, talulahFinalNoticePending, deferredAutoRefresh, deferredSupply, haimaoApologyGranted;
        public FormationCommanderId SelectedCommander { get; private set; } = FormationCommanderId.None;
        public int CommanderTier => SelectedCommander == FormationCommanderId.None ? 0
            : (IsStandaloneBossTrial || IsPractice || SynergyTrial != null || IsMapTrial) ? 3
            : Math.Max(1, Math.Min(3, CurrentNode.Plane));
        public void SetCommander(FormationCommanderId id) => SelectedCommander = id;
        int lockedReunionCount;
        bool synergyTrialSettled;
        bool lastStandUsed;
        IReadOnlyList<ChoiceOption> talulahThreeCostChoices, talulahFourCostChoices;
        public int NodeIndex {get;private set;}
        internal int DefenseSeed { get; }
        public int DefenseCount(FormationCampaignRules.NodeDefinition node) =>
            !IsPractice && node.Kind == "首领" ? 1 : AuthoredDefenseFor(node)?.Layout.Guards.Count ?? node.DefenderCount;
        public FormationCampaignRules.NodeDefinition CurrentNode => bossTrial switch
        {
            FormationBossTrial.Supernova => SupernovaTrialNode,
            FormationBossTrial.Makoto => MakotoTrialNode,
            _ => FormationCampaignRules.Nodes[NodeIndex]
        };
        public bool IsTutorial { get; }
        public bool IsPractice {get;}
        readonly FormationBattleMaps.Board[] campaignBoards;
        FormationBattleMaps.Board? practiceBoard;
        internal bool IsMapTrial => practiceBoard.HasValue;
        public FormationBattleMaps.Board CurrentBoard => IsPvpMode
            ? (practiceBoard ?? FormationBattleMaps.Board.Canyon)
            : !IsPractice ? campaignBoards[CurrentNode.Plane - 1]
            : practiceBoard ?? (GuardTrialArt != null || IsStandaloneBossTrial || SynergyTrial != null
                ? FormationBattleMaps.Board.Canyon
                : FormationBattleMaps.ForNode(CurrentNode.Id, CurrentNode.Plane));
        readonly FormationBossTrial bossTrial;
        public bool IsPramanixBossTrial => bossTrial == FormationBossTrial.Pramanix;
        public bool IsSupernovaBossTrial => bossTrial == FormationBossTrial.Supernova;
        public bool IsMakotoBossTrial => bossTrial == FormationBossTrial.Makoto;
        internal bool IsStandaloneBossTrial => IsSupernovaBossTrial || IsMakotoBossTrial;
        internal FormationCampaignRules.BossDefinition StandaloneBoss => bossTrial switch
        {
            FormationBossTrial.Supernova => FormationCampaignRules.SupernovaBoss,
            FormationBossTrial.Makoto => FormationCampaignRules.MakotoBoss,
            _ => null
        };
        internal string BossTrialName => bossTrial switch
        {
            FormationBossTrial.Pramanix => "圣聆初雪",
            FormationBossTrial.Supernova or FormationBossTrial.Makoto => StandaloneBoss.Name,
            _ => null
        };
        internal bool IsBossTrial => bossTrial != FormationBossTrial.None;
        internal bool IsDifficultyTrial => IsPractice && !IsMapTrial && !IsBossTrial && GuardTrialArt == null && SynergyTrial == null;
        public bool IsPvpMode { get; private set; }
        internal string GuardTrialArt { get; set; }
        public FormationSynergyTrial SynergyTrial { get; }
        public string LastTrialProgress { get; private set; }
        internal BattleSettlement LastBattleSettlement { get; private set; }
        internal bool ShowsHopeRewards => SynergyTrial?.Trait.Id == "整合";
        public int SquadHP {get;private set;}=100;
        public int Hope {get;private set;}
        internal int NextHopeMilestone => NextHopeMilestoneFor(Hope);
        internal static int NextHopeMilestoneFor(int hope) => Array.Find(HopeMilestones, milestone => milestone > hope);
        internal static int PreviousHopeMilestoneFor(int hope)
        {
            int previous = 0;
            for (int i = 0; i < HopeMilestones.Length; i++)
                if (HopeMilestones[i] <= hope) previous = HopeMilestones[i];
                else break;
            return previous;
        }
        internal static int HopeLevelIndex(int hope)
        {
            int level = 0;
            for (int i = 0; i < HopeMilestones.Length; i++)
                if (hope >= HopeMilestones[i]) level = i + 1;
            return level;
        }
        internal static int HopeStageIndex(int hope) => hope >= 100 ? 2 : hope >= 30 ? 1 : 0;
        internal static string HopeStageName(int hope) => hope >= 100 ? "新生" : hope >= 30 ? "切城" : "集结";
        internal bool HasPendingReunionFeedback => pendingReunionFeedback.Count > 0;
        internal int PendingReunionFeedbackCount => pendingReunionFeedback.Count;
        internal ReunionHopeFeedbackEvent DequeueReunionFeedback() =>
            pendingReunionFeedback.Count > 0 ? pendingReunionFeedback.Dequeue() : null;
        public bool Finished {get;private set;}
        public bool Won {get;private set;}
        public bool RankedDifficulty => difficultyProgress != null;
        internal FormationAchievementTracker AchievementTracker { get; private set; }

        internal void AttachAchievementArchive(FormationAchievementArchive archive)
        {
            if (RankedDifficulty && !IsPractice && AchievementTracker == null)
                AchievementTracker = new FormationAchievementTracker(this, shop, archive);
        }
        public int Difficulty { get; } = 1;
        public IReadOnlyList<FormationDifficultyTag> DifficultyTags { get; } = Array.Empty<FormationDifficultyTag>();
        public FormationTrainingBonuses Training { get; }
        public FormationDifficultyResult DifficultyResult { get; private set; }
        public bool NodeSettled=>settled.Contains(CurrentNode.Id);
        public int CurrentEncounterTier {get;set;}=1;
        public string PreplanId {get;private set;}
        public IReadOnlyList<string> AugmentIds=>augments;
        public IReadOnlyList<string> OpenedBalls=>openedBalls;
        public IReadOnlyList<BallReward> BallRewards => ballRewards;
        public IReadOnlyList<RewardDrop> PendingBalls => pendingBalls;
        public bool OpeningRewardsPending => openingComponent != null;
        internal IReadOnlyList<RewardRecruit> OpeningRecruits => openingRecruits;
        internal string OpeningComponent => openingComponent;
        public int PendingRewardChoices => rewardSelections.Count;
        public string RewardChoiceTitle => rewardSelections.Count == 0 ? null : rewardSelections.Peek().Title;
        public IReadOnlyList<ChoiceOption> RewardChoices => rewardSelections.Count == 0 ? Array.Empty<ChoiceOption>() : rewardSelections.Peek().Options;
        public int ExtraPopulation=>shop.ExtraPopulation;
        public int TalulahCost=>shop.TalulahId==null?3:shop.Definition(shop.TalulahId).Cost;
        public bool TalulahEnhanced=>shop.TalulahEnhanced;
        public int MainCarryInstance {get;set;}
        public int SecondCarryInstance {get;set;}
        public int ResonanceLeaderInstance {get;set;}
        public int ResonancePartnerInstance {get;set;}
        public int PromptPairA {get;set;}
        public int PromptPairB {get;set;}
        public int RelayReceiverInstance {get;set;}
        public int TheatreLeadInstance {get;set;}
        public int TheaterLeadInstance {get=>TheatreLeadInstance;set=>TheatreLeadInstance=value;}
        public int WisadelSkill {get;set;}=3;
        public int SarkazPact {get;set;}
        public int MudrockXP {get;private set;}
        internal int RiftbeastGrowthLayers { get; private set; }
        internal int LastRiftbeastGrowthAward { get; private set; }
        public bool SarkazBloodPact {get;set;}=true;
        public readonly Dictionary<int,int> RidePairs=new Dictionary<int,int>();
        public readonly List<int> SeaCellIds=new List<int>();
        public string LastSummary {get;private set;}="请选择开局装备与战略预案";
        public int FreeRefreshes=>shop.FreeRefreshes;
        public int PendingDeliveries=>waiting.Sum(x=>x.Remaining);
        internal int PendingTalulahChoiceFee => shop.PendingTalulahChoice;
        public bool HasBlockingChoice => PendingTalulahChoiceFee > 0 || selections.Count > 0;
        public string ChoiceTitle => PendingTalulahChoiceFee > 0
            ? "塔露拉升星抉择"
            : selections.TryPeek(out var selection) ? selection.Title : null;
        public IReadOnlyList<ChoiceOption> Choices => PendingTalulahChoiceFee switch
        {
            3 => talulahThreeCostChoices ??= CreateTalulahChoices(3, "焚城", "余烬之誓",
                "攻击 +20% · 技能伤害 +25%\n所需技力 20 → 16 · 本局锁定3费"),
            4 => talulahFourCostChoices ??= CreateTalulahChoices(4, "火雨", "焚城之心",
                "主技 3 段 → 4 段 · 本局锁定4费\n施法获得20%最大生命护盾，持续8秒"),
            _ => selections.TryPeek(out var selection) ? selection.Options : Array.Empty<ChoiceOption>()
        };

        static IReadOnlyList<ChoiceOption> CreateTalulahChoices(int currentFee, string nextSkill,
            string enhancement, string enhancementEffect)
        {
            int nextFee = currentFee + 1;
            return Array.AsReadOnly(new[]
            {
                new ChoiceOption
                {
                    Id = "tal-up", Name = "升费", Outcome = $"变为{nextFee}费一星", Icon = "ascend", Cost = nextFee,
                    Description = $"获得「{nextSkill}」 · 无需金币或希望\n在售同名卡同步改价"
                },
                new ChoiceOption
                {
                    Id = "tal-enhance", Name = enhancement, Outcome = $"保留{currentFee}费二星", Icon = "ember", Cost = currentFee,
                    Description = enhancementEffect
                }
            });
        }
        internal int SupplyPicksRemaining => shop.PendingTalulahChoice == 0 && selections.TryPeek(out var supply) &&
            supply.Options.Count > 0 && supply.Options[0].SupplyUnit != null ? supply.Picks : 0;
        internal bool SupplyEquipmentWithheld => SupplyPicksRemaining > 0 && selections.Peek().FirstSupplyComponentWithheld;
        public bool CanRerollChoice=>shop.PendingTalulahChoice==0&&selections.Count>0&&selections.Peek().Reroll!=null&&!selections.Peek().Rerolled;
        public IReadOnlyList<ItemInstance> Inventory=>items.Where(x=>x.Owner==0).ToArray();
        public IReadOnlyList<ItemInstance> AllEquipment=>items;
        public IReadOnlyList<ItemInstance> Equipment(int pieceInstance) => EquipmentWithIncoming(pieceInstance, null);
        internal IReadOnlyList<ItemInstance> EquipmentWithIncoming(int pieceInstance, ItemInstance incoming)
            => items.Where(item => item.Owner == pieceInstance || item == incoming).ToArray();
        public bool HasAugment(string id)=>augments.Contains(id);
        public int VeteranStacks(string unitId)=>veteranStacks.TryGetValue(UnitId(unitId),out var value)?value:0;
        public ShopTrialModel Shop=>shop;
        public FormationEconomyV09 Economy {get;private set;}

        public FormationCampaignRun(ShopTrialModel shop,int seed) : this(shop,seed,null) {}

        public FormationCampaignRun(ShopTrialModel shop, int seed, FormationDifficultyProgress difficultyProgress, int difficulty) :
            this(shop, seed, null, difficultyProgress: difficultyProgress, difficulty: difficulty) { }

        internal FormationCampaignRun(ShopTrialModel shop,int seed,int? practiceNode,FormationSynergyTrial trial=null,
            IReadOnlyList<string> openingStarters = null, FormationBossTrial bossTrial = FormationBossTrial.None,
            FormationDifficultyProgress difficultyProgress = null, int difficulty = 1, bool pvpMode = false, bool tutorial = false)
        {
            this.shop=shop??throw new ArgumentNullException(nameof(shop));random=new Random(seed^0x51f09);
            reforgeRandom = new Random(seed ^ 0x5ca91);
            DefenseSeed = seed;
            Economy=new FormationEconomyV09(shop,seed);
            SynergyTrial=trial;
            this.bossTrial = bossTrial;
            IsPvpMode = pvpMode;
            IsPractice=practiceNode.HasValue;
            if (!IsPractice && !IsPvpMode) campaignBoards = FormationBattleMaps.RollCampaignBoards(seed);
            if (!IsPractice && !IsBossTrial && !IsPvpMode && trial == null)
            {
                if (difficultyProgress == null ? difficulty != 1 : !difficultyProgress.CanPlay(difficulty))
                    throw new ArgumentOutOfRangeException(nameof(difficulty));
                if (difficultyProgress != null)
                {
                    this.difficultyProgress = difficultyProgress;
                    Difficulty = difficulty;
                    DifficultyTags = FormationDifficulty.Roll(difficulty, seed);
                    Training = difficultyProgress.Training;
                }
            }
            if(IsPractice&&!SelectPracticeNode(practiceNode.Value))throw new ArgumentOutOfRangeException(nameof(practiceNode));
            Economy.BeginNode(CurrentNode.Id);
            if (trial != null)
            {
                if (trial.IsRiftbeastTrial)
                {
                    MainCarryInstance = shop.Bench.Single(piece => piece.Id == FormationSynergyTrial.RiftbeastCardId).Instance;
                    if (trial.Id == FormationSynergyTrial.RiftbeastLinkId)
                    {
                        RiftbeastGrowthLayers = 12;
                        ResonanceLeaderInstance = MainCarryInstance;
                        ResonancePartnerInstance = shop.Bench.Single(piece => piece.Id == FormationSynergyTrial.SaintCardId).Instance;
                        EquipTrialBadge("同频", FormationSynergyTrial.RiftbeastCardId, countBudget: false);
                    }
                }
                foreach (string id in trial.BadgeWearers)
                    EquipTrialBadge(trial.Trait.Id, id, countBudget: !trial.IsRiftbeastTrial);
                if (trial.Trait.Id == "泥岩") MudrockXP = 74;
                if (trial.Trait.Id == "萨卡兹") { SarkazPact = 2; SarkazBloodPact = true; }
                return;
            }
            if (tutorial)
            {
                IsTutorial = true;
                AddItem("A", false);
                AddItem("D", false);
                AddItem(RemoverKey, false);
                LastSummary = "新手教程 · 招募第三只猎犬";
                return;
            }
            if (IsBossTrial) return;
            if (IsPvpMode)
            {
                if (openingStarters != null)
                {
                    PrepareOpeningDelivery(openingStarters);
                    LastSummary = "开局物资发放中";
                }
                return;
            }
            if (openingStarters != null)
            {
                PrepareOpeningDelivery(openingStarters);
                LastSummary = "开局物资发放中";
            }
            else
            {
                RequestComponents("开局基础装备 · 三选一",3);
                RequestPreplan();
            }
        }

        void EquipTrialBadge(string traitId, string cardId, bool countBudget)
        {
            var badge = AddItem("徽章:" + traitId, countBudget: countBudget);
            var result = Equip(badge.Instance, shop.Bench.Single(piece => piece.Id == cardId).Instance);
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }

        internal bool SelectPracticeNode(int node)
        {
            if (IsStandaloneBossTrial) return node == 0;
            if(!IsPractice||node<0||node>=FormationCampaignRules.Nodes.Length||FormationCampaignRules.Nodes[node].DefenderCount==0)return false;
            if (IsMapTrial && node != NodeIndex) return false;
            if (SynergyTrial != null && node != SynergyTrial.NodeIndex) return false;
            if (IsPramanixBossTrial && FormationCampaignRules.Nodes[node].Id != "3-7") return false;
            if(NodeIndex!=node)CurrentEncounterTier=1;
            NodeIndex=node;
            synergyTrialSettled=false;
            LastTrialProgress=null;
            return true;
        }

        internal void SetMapPracticeBoard(FormationBattleMaps.Board board) => practiceBoard = board;

        public ShopTrialModel.Result Choose(int index)
        {
            if(index<0||index>=Choices.Count)return Fail("无效选项");
            if (shop.PendingTalulahChoice > 0)
            {
                bool promote = index == 0;
                var result = shop.ResolveTalulah(promote);
                if (!result.Success) return result;
                if (promote) AchievementTracker?.RecordTalulahPromotion(result.Value);
                else if (result.Value is 3 or 4) AchievementTracker?.RecordTalulahEnhancement();
                OnShopChanged();
                return result;
            }
            if(selections.Count==0)return Fail("没有待选奖励");
            var selection=selections.Peek();var option=selection.Options[index];
            if (--selection.Picks <= 0) selections.Dequeue();
            else
            {
                selection.Options.RemoveAt(index);
                selection.FirstSupplyComponentWithheld = false;
            }
            option.Apply?.Invoke();OnShopChanged();return Ok("已选择："+option.Name);
        }
        public ShopTrialModel.Result ChooseReward(int index)
        {
            if (HasBlockingChoice || OpeningRewardsPending || openingBalls.Count != 0 || index < 0 || index >= RewardChoices.Count) return Fail("没有可领取的选项");
            var option = rewardSelections.Dequeue().Options[index];
            option.Apply?.Invoke(); OnShopChanged(); return Ok("已选择："+option.Name);
        }
        public bool RerollChoice()
        {if(!CanRerollChoice)return false;var s=selections.Peek();s.Options=s.Reroll();s.Rerolled=true;return true;}
        void Request(string title,IEnumerable<ChoiceOption> choices,Func<List<ChoiceOption>> reroll=null,int picks=1,
            bool firstSupplyComponentWithheld = false)
        {
            var options = choices.ToList();
            if (options.Count == 0) return;
            selections.Enqueue(new Selection
            {
                Title = title, Options = options, Reroll = reroll, Picks = Math.Min(picks, options.Count),
                FirstSupplyComponentWithheld = firstSupplyComponentWithheld
            });
        }
        ChoiceOption Option(string id,string name,string description,Action apply)=>new ChoiceOption{Id=id,Name=name,Description=description,Apply=apply};
        ChoiceOption StrategyOption(FormationCampaignRules.DataRecord record, Action apply) =>
            new ChoiceOption{Id=record.Id,Name=record.Name,Description=FormationBalanceV09.ChoiceText(record),Apply=apply,Strategy=record};
        ChoiceOption SupplyOption(FormationCampaignRules.UnitDefinition unit, string component, string description, Action apply) =>
            new ChoiceOption
            {
                Id = unit.Id, Name = component == null ? unit.Name : unit.Name + " + " + ItemName(component),
                Description = description, Apply = apply, SupplyUnit = unit, SupplyComponent = component
            };
        List<T> Shuffle<T>(IEnumerable<T> source)=>source.OrderBy(_=>random.Next()).ToList();
        string CardId(string id)=>FormationCampaignRules.Find(id)?.CardId??id;
        string UnitId(string id)=>FormationCampaignRules.Find(id)?.Id??id;
        void RequestPreplan()
        {
            List<ChoiceOption> Draw()
            {
                var choices=Shuffle(Enumerable.Range(0,FormationCampaignRules.AllPreplans.Length).Where(i=>!preplanSeen.Contains(i))).Take(3).ToArray();
                foreach(int i in choices)preplanSeen.Add(i);
                return choices.Select(i=>{var plan=FormationCampaignRules.AllPreplans[i];return StrategyOption(plan,()=>ApplyPreplan(plan.Id));}).ToList();
            }
            Request("开局投资环境 · 战略预案三选一",Draw(),Draw);
        }
        void ApplyPreplan(string id)
        {
            PreplanId=id;
            switch(id)
            {
                case "P01":shop.AddGold(6);break;
                case "P04":shop.AddGold(16);break;
                case "P06":shop.FreeRefreshes+=3;break;
                case "P07":
                    RequestAdvanced("军械预付", 3, afterGrant: item => AchievementTracker?.RecordPrepaidGear(item));
                    prepaidSupply = 2;
                    break;
                case "P11":
                    var roles=FormationCampaignRules.AllUnits.Where(x=>x.Cost==4).ToArray();
                    var selected=new List<FormationCampaignRules.UnitDefinition>();
                    selected.Add(Shuffle(roles.Where(x=>x.Role=="辅助")).First());selected.Add(Shuffle(roles.Where(x=>x.Role!="辅助")).First());
                    selected.Add(Shuffle(roles.Except(selected)).First());
                    Request("精英先遣 · 选择一名4费",selected.Select(x=>Option(x.Id,x.Name,x.Role+" · "+x.Effect,()=>Give(x.Id))));break;
                case "P12":var veteran=Shuffle(FormationCampaignRules.AllUnits.Where(x=>x.Cost==1&&x.Role!="辅助")).First();veteranId=veteran.Id;Give(veteran.Id,2);break;
                case "P13":RequestBadge();break;
                case "P15":Give("M17");Give("M25");break;
                case "P16":Give("M03");Give("M16");break;
            }
            shop.RecruitmentWeight=unit=>id=="P15"&&HasNativeTrait(unit,"整合")||id=="P16"&&HasNativeTrait(unit,"迅攻")?1.35:1;
        }
        public void OnManualRefresh()
        {manualRefreshes++;if(PreplanId=="P02"&&manualRefreshes==16){shop.AddGold(18);AddItem("复制器");}OnShopChanged();}
        public void OnPurchase(string id)
        {if(plannedPurchases>0&&NodeIndex>procurementStart&&shop.Definition(id).Cost>=3&&modulus.GetValueOrDefault("purchase-node",-1)!=NodeIndex){modulus["purchase-node"]=NodeIndex;shop.FreeRefreshes++;}OnShopChanged();}
        public void OnShopChanged() => OnShopChanged(observeAchievements: true);

        void OnShopChanged(bool observeAchievements)
        {
            Economy.ObservePromotions();
            foreach(var item in items.Where(x=>x.Owner!=0&&!shop.Bench.Any(p=>p.Instance==x.Owner)))item.Owner=0;
            if(PreplanId=="P03"&&shop.Level>=8&&trainingStart<0)trainingStart=NodeIndex;
            if(HasAugment("ES5")&&!graduationPaid&&shop.Level>=8){graduationPaid=true;shop.AddGold(18);}
            var cannott=shop.Bench.FirstOrDefault(p=>p.Star>=3&&FormationCampaignRules.Find(p.Id)?.Name=="坎诺特");
            if(cannott!=null)NotifyCannottThreeStar(cannott.Instance);
            RefreshV08Economy();
            DrainDeliveries();
            if(deferredAutoRefresh&&!shop.TransactionBlocked)
            {deferredAutoRefresh=false;if(!shop.Locked)shop.Refresh(true);DrainDeliveries();}
            if(deferredSupply&&!shop.TransactionBlocked){deferredSupply=false;RequestSupply();}
            if(!talulahFinalReward&&TalulahCost==5&&shop.Bench.Any(x=>x.Id==shop.TalulahId&&x.Star>=3))
            {
                talulahFinalReward=true;
                foreach(var unit in FormationCampaignRules.AllUnits.Where(x=>x.Factions.Contains("整合")&&x.Id!="TAL"))
                    GiveIndependentAtLeast(unit.Id,3);
                LastSummary="塔露拉终局奖励：全部整合成员已直接补至三星！";
                talulahFinalNoticePending=true;
            }
            if (observeAchievements) AchievementTracker?.ObserveEconomy();
        }
        internal bool ConsumeTalulahFinalNotice(out string summary)
        {
            if(!talulahFinalNoticePending){summary=null;return false;}
            talulahFinalNoticePending=false;
            summary=LastSummary;
            return true;
        }
        void GiveIndependentAtLeast(string id,int star)
        {
            id=CardId(id);if(!shop.Roles.Any(x=>x.Id==id))return;
            if(shop.Bench.Any(x=>x.Id==id&&x.Star>=star))return;
            var oldOwners=shop.Bench.Where(p=>p.Id==id).Select(p=>p.Instance).ToArray();
            var result=shop.GrantAtLeastIndependent(id,star);
            if(result.Success&&oldOwners.Length>0&&result.Instance>0)
                PreserveCopiedMergeEquipment(oldOwners,result.Instance);
        }
        public void Give(string id,int star=1,bool atLeast=false)
        {
            id=CardId(id);if(!shop.Roles.Any(x=>x.Id==id))return;
            if(atLeast&&shop.Bench.Any(x=>x.Id==id&&x.Star>=star))return;
            var result=atLeast?shop.GrantAtLeast(id,star):shop.Grant(id,star);
            if(!result.Success)waiting.Add(new Delivery{Id=id,Star=star,Remaining=1,AtLeast=atLeast});
        }
        void GiveSupplyRecruit(ShopTrialModel.RewardReservation ticket, int plane)
        {
            if (shop.GrantReserved(ticket).Success) AchievementTracker?.RecordSupply(plane, ticket.Id);
            else waiting.Add(new Delivery { Id = ticket.Id, Reservation = ticket, SupplyPlane = plane });
        }
        void DrainDeliveries()
        {
            if(shop.TransactionBlocked)return;
            foreach(var gift in waiting.ToArray())
            {
                if(gift.Reservation!=null)
                {
                    if (!shop.IsReservationActive(gift.Reservation)) waiting.Remove(gift);
                    else if (shop.GrantReserved(gift.Reservation).Success)
                    {
                        waiting.Remove(gift);
                        if (gift.SupplyPlane > 0) AchievementTracker?.RecordSupply(gift.SupplyPlane, gift.Id);
                    }
                    if(shop.TransactionBlocked)break;
                    continue;
                }
                if(shop.Bench.Any(x=>x.Id==gift.Id&&x.Star>=shop.MaxStar(gift.Id))){if(!gift.KeepWhenMax)waiting.Remove(gift);continue;}
                var result=gift.AtLeast?shop.GrantAtLeast(gift.Id,gift.Star):shop.Grant(gift.Id,gift.Star);
                if(result.Success&&--gift.Remaining==0)waiting.Remove(gift);
                if(shop.TransactionBlocked)break;
            }
        }
        public void LockBattleLineup()
        {
            lockedReunionCount = TraitCount("整合");
            v08BattleLocked = true;
            AchievementTracker?.CaptureLineup();
        }
        public int TraitCount(string trait)=>FormationEconomyV09.IsTrait(trait)?Economy.Count(trait):shop.Bench.Where(x=>shop.IsLineupInstance(x.Instance)&&HasTrait(x,trait)).Select(x=>x.Id).Distinct().Count();
        public bool HasTrait(ShopTrialModel.Piece piece,string trait)=>HasNativeTrait(piece.Id,trait)||Equipment(piece.Instance).Any(x=>BadgeTrait(x.Key)==trait);
        public static bool HasNativeTrait(string id,string trait)
        {var unit=FormationCampaignRules.Find(id);return unit!=null&&(unit.Factions.Contains(trait)||unit.Styles.Contains(trait));}
        public ShopTrialModel.RoundReward SettleBattle(bool won,float progress,int initialCount,int remainingCount,bool bossAlive) =>
            SettleBattle(won, progress, initialCount, remainingCount, bossAlive, 0);

        public ShopTrialModel.RoundReward SettleBattle(bool won,float progress,int initialCount,int remainingCount,bool bossAlive,
            IEnumerable<FormationBattleModel.CastEvent> economyCasts) =>
            SettleBattleWithEconomy(won, progress, initialCount, remainingCount, bossAlive, 0, economyCasts);

        internal ShopTrialModel.RoundReward SettleBattle(bool won,float progress,int initialCount,int remainingCount,bool bossAlive,
            int riftbeastGrowthGrade) =>
            SettleBattleWithEconomy(won, progress, initialCount, remainingCount, bossAlive, riftbeastGrowthGrade, null);

        internal ShopTrialModel.RoundReward SettleBattleWithEconomy(bool won,float progress,int initialCount,int remainingCount,
            bool bossAlive,int riftbeastGrowthGrade,IEnumerable<FormationBattleModel.CastEvent> economyCasts,
            FormationAchievementBattleEvidence achievementEvidence = default, double timeRemaining = double.PositiveInfinity)
        {
            string key=CurrentNode.Id;if(IsPractice||Finished||OpeningRewardsPending||CurrentNode.Kind=="补给")return null;
            if(!settled.Add(key))return null;
            int healthBefore = SquadHP;
            int previousDropSequence = ballSequence;
            bool reward=CurrentNode.Kind=="奖励";
            bool finalNode = NodeIndex == FormationCampaignRules.Nodes.Length - 1;
            int baseGold = (key == "1-1" ? 4 : CurrentNode.Plane <= 2 ? 5 : 6) + (won && !reward ? 1 : 0);
            int debtPaid = Math.Min(Math.Min(3, baseGold), debt);
            debt -= debtPaid;
            var receipt=shop.SettleRound("formation-v07-"+key,won,baseGold-debtPaid,2,!reward,Training.StreakBonus);
            Economy.SettleCasts(key,economyCasts??Array.Empty<FormationBattleModel.CastEvent>());
            int loss=won||reward?0:Math.Min(68,
                (CurrentNode.Plane==1?18:CurrentNode.Plane==2?30:44)
                +(int)Math.Ceiling((CurrentNode.Plane==1?10d:CurrentNode.Plane==2?14d:16d)*remainingCount/Math.Max(1,initialCount))
                +(bossAlive?(CurrentNode.Plane==1?4:CurrentNode.Plane==2?5:8):0));
            if(!won&&!reward&&PreplanId=="P14"&&CurrentNode.Kind=="遭遇")loss=Math.Min(74,loss+6);
            bool lastStandTriggered = Training.LastStand && !lastStandUsed && !finalNode && loss > 0 && loss >= healthBefore;
            lastStandUsed |= lastStandTriggered;
            SquadHP = lastStandTriggered ? 1 : Math.Max(0, healthBefore - loss);
            if(savings>0){shop.AddGold(2);savings--;}
            if(!won&&!reward&&lossCompensation>0){shop.AddGold(4);lossCompensation--;}
            int bonusExperience = 0;
            if (PreplanId=="P05" && won && (CurrentNode.Kind=="战斗" || CurrentNode.Kind=="战斗战备") && marchPlanes.Add(CurrentNode.Plane))
            {
                bonusExperience = 4;
                shop.AddGold(4);
                shop.AddExperience(bonusExperience);
            }
            int hopeClaimsBefore = hopeClaims.Count;
            int hopeFeedbackBefore = pendingReunionFeedback.Count;
            int gainedHope = AwardReunionHope(won);
            int[] crossedMilestones = hopeClaims.Count > hopeClaimsBefore
                ? HopeMilestones.Where(milestone => milestone <= Hope && milestone > Hope - gainedHope).ToArray()
                : Array.Empty<int>();
            if (pendingReunionFeedback.Count > hopeFeedbackBefore)
                bonusExperience += pendingReunionFeedback.Last().Milestones.Sum(milestone => milestone.Experience);
            if(reward)RewardNode(key);
            if(EarnedEncounterBalls(progress))
            {foreach(string ball in EncounterBalls(CurrentEncounterTier))OpenBall(ball);if(PreplanId=="P14")OpenBall("蓝");}
            foreach(var piece in shop.Bench.Where(p=>shop.IsLineupInstance(p.Instance)))
            {
                if(UnitId(piece.Id)==veteranId)veteranStacks[veteranId]=Math.Min(10,VeteranStacks(veteranId)+1);
                foreach(var item in Equipment(piece.Instance).Where(x=>x.Key=="EE"))item.Stacks=Math.Min(10,item.Stacks+1);
            }
            AwardMudrockExperience();
            // Cannott's legacy ID may differ; metadata name is the stable fallback for the economy payout.
            foreach(var piece in shop.Bench.Where(p=>p.Star>=3&&shop.IsLineupInstance(p.Instance)&&FormationCampaignRules.Find(p.Id)?.Name=="坎诺特"))
                if(commanderIncomeNodes.Add(key))shop.AddGold(30);
            LastRiftbeastGrowthAward = reward ? 0 : AwardRiftbeastGrowth(riftbeastGrowthGrade);
            LastSummary=$"{key} {(won?"胜利":"结算")} · {receipt.Total}金币 +2XP"+
                (lastStandTriggered ? " · 名刀触发，队伍生命保留 1 点" : loss>0?$" · 队伍生命−{loss}":"");
            OnShopChanged(observeAchievements: false);
            if(SquadHP==0){Finished=true;Won=false;}
            else if(finalNode){Finished=true;Won=won;}
            if (Finished && RankedDifficulty)
                DifficultyResult = difficultyProgress.Finish(Difficulty, Won, SquadHP, DifficultyTags);
            int bonusGold = shop.UnlimitedGold ? 0 : shop.Gold - receipt.GoldBefore - receipt.Total;
            LastBattleSettlement = new BattleSettlement(key, receipt, healthBefore, SquadHP, lastStandTriggered, debtPaid,
                bonusGold, bonusExperience, gainedHope, pendingBalls.Where(drop => drop.Id > previousDropSequence).ToArray(),
                crossedMilestones);
            AchievementTracker?.RecordBattle(receipt, achievementEvidence, timeRemaining);
            return receipt;
        }

        internal int SettlePvpRoundProgress(int round, bool won, int battleGold, out int mudrockGain, out int riftbeastGain)
        {
            string key = "pvp-" + round;
            int gainedHope = AwardReunionHope(won);
            mudrockGain = AwardMudrockExperience();
            riftbeastGain = 0;

            bool hasRiftbeast = false;
            foreach (var piece in shop.Bench.Where(p => shop.IsLineupInstance(p.Instance)))
            {
                foreach (var item in Equipment(piece.Instance).Where(x => x.Key == "EE"))
                    item.Stacks = Math.Min(10, item.Stacks + 1);
                var spec = FormationCampaignRules.Find(piece.Id);
                if (spec?.Id == "B22") hasRiftbeast = true;
                if (piece.Star >= 3 && spec?.Name == "坎诺特" && commanderIncomeNodes.Add(key))
                    shop.AddGold(30);
            }
            if (hasRiftbeast)
            {
                riftbeastGain = AwardRiftbeastGrowth(1);
                LastRiftbeastGrowthAward = riftbeastGain;
            }
            if (battleGold > 0) shop.AddGold(battleGold);
            OnShopChanged(observeAchievements: false);
            return gainedHope;
        }

        int AwardRiftbeastGrowth(int grade)
        {
            var (gain, cap) = grade switch
            {
                1 => (1, 4),
                2 => (2, 10),
                3 => (3, 12),
                _ => (0, 0)
            };
            int award = Math.Max(0, Math.Min(gain, cap - RiftbeastGrowthLayers));
            RiftbeastGrowthLayers += award;
            return award;
        }

        internal void SettleSynergyTrial(bool won)
        {
            if (SynergyTrial == null || synergyTrialSettled) return;
            synergyTrialSettled = true;
            if (ShowsHopeRewards)
            {
                int gained = AwardReunionHope(won);
                LastTrialProgress = $"本场希望 +{gained} · 累计 {Hope}";
            }
            if (SynergyTrial.Trait.Id == "泥岩")
            {
                int gained = AwardMudrockExperience();
                LastTrialProgress = $"本场培育经验 +{gained} · 累计 {MudrockXP} XP";
            }
            OnShopChanged(observeAchievements: false);
        }

        int AwardReunionHope(bool won)
        {
            if (lockedReunionCount < 3) return 0;
            int earned = lockedReunionCount >= 9 ? 32 : lockedReunionCount >= 7 ? 16 : lockedReunionCount >= 5 ? 8 : 4;
            if (won) earned += 2;
            AddHope(earned);
            return earned;
        }

        int AwardMudrockExperience()
        {
            int count = TraitCount("泥岩");
            if (count < 2) return 0;
            int stars = shop.Bench.Where(piece => shop.IsLineupInstance(piece.Instance) && HasNativeTrait(piece.Id, "泥岩")).Sum(piece => piece.Star);
            int cap = count >= 5 ? 99 : count >= 3 ? 79 : 23;
            int before = MudrockXP;
            MudrockXP = Math.Min(cap, before + (count + stars) / 2);
            return MudrockXP - before;
        }

        public bool AdvanceNode()
        {
            if(IsPractice||Finished||!NodeSettled||HasBlockingChoice||OpeningRewardsPending||openingBalls.Count!=0||NodeIndex+1>=FormationCampaignRules.Nodes.Length)return false;
            bool retainedShop = shop.Locked;
            int oldPlane=CurrentNode.Plane;NodeIndex++;CurrentEncounterTier=1;openedBalls.Clear();
            LastRiftbeastGrowthAward = 0;
            if(growthFund>0){shop.AddGold(3);growthFund--;}
            if(contractPays>0){Give(contractId);contractPays--;}
            if(plannedPurchases>0)plannedPurchases--;
            if (trainingStart >= 0 && NodeIndex > trainingStart && trainingPays < 3)
            {
                shop.AddExperience(12);
                trainingPays++;
                AchievementTracker?.RecordTrainingPayout();
            }
            if(CurrentNode.Plane!=oldPlane)
            {
                if(PreplanId=="P01")shop.AddGold(CurrentNode.Plane==2?10:14);
                if(PreplanId=="P06")shop.FreeRefreshes+=CurrentNode.Plane==2?4:5;
                if(longChipPlane!=0&&CurrentNode.Plane>longChipPlane){shop.AddGold(16);longChipPlane=0;}
                if (CurrentNode.Plane == 2)
                {
                    DropEquipmentTool(RemoverKey);
                    DropEquipmentTool(ReforgerKey);
                }
                if (CurrentNode.Plane == 3 && SelectedCommander == FormationCommanderId.Haimao && !haimaoApologyGranted)
                {
                    haimaoApologyGranted = true;
                    shop.FreeRefreshes += 1;
                    shop.AddGold(4);
                    LastSummary = "海猫络合物 · 策划致歉信：+1 免费刷新 + 4 金币";
                }
            }
            shop.BeginPreparation();if(!shop.Locked){if(shop.TransactionBlocked)deferredAutoRefresh=true;else shop.Refresh(true);}
            EnterNode();
            OnShopChanged();
            AchievementTracker?.RecordNodeAdvance(retainedShop);
            return true;
        }
        void EnterNode()
        {
            Economy.BeginNode(CurrentNode.Id);
            EnterV08Node();
            if(CurrentNode.Kind=="补给"){if(shop.TransactionBlocked)deferredSupply=true;else RequestSupply();}
            else if(CurrentNode.Kind=="战斗战备")RequestAugment();
        }
        void RequestSupply()
        {
            int plane=CurrentNode.Plane;
            var candidateList=new List<FormationCampaignRules.UnitDefinition>();
            var tickets=new Dictionary<string,ShopTrialModel.RewardReservation>();
            for(int i=0;i<5;i++)
            {
                int cost=random.Next(100)<(plane==1?70:60)?plane+1:plane+2;
                var pool=FormationCampaignRules.AllUnits.Where(x=>shop.Definition(x.CardId).Cost==cost&&shop.Available(x.CardId)>0&&!candidateList.Contains(x)).ToArray();
                if(pool.Length==0)pool=FormationCampaignRules.AllUnits.Where(x=>shop.Definition(x.CardId).Cost>=plane+1&&shop.Definition(x.CardId).Cost<=plane+2&&shop.Available(x.CardId)>0&&!candidateList.Contains(x)).ToArray();
                if(pool.Length>0)
                {
                    var unit=pool[random.Next(pool.Length)];var ticket=shop.ReserveRewardCandidate(unit.CardId);
                    if(ticket!=null){candidateList.Add(unit);tickets.Add(unit.Id,ticket);}
                }
            }
            var candidates=candidateList.ToArray();var picked=new HashSet<string>();
            int picks=doubleSupplies>0?2:1;if(doubleSupplies>0)doubleSupplies--;
            int componentForfeit=prepaidSupply>0?1:0;if(prepaidSupply>0)prepaidSupply--;
            int initialPicked=0;
            if(candidates.Length==0)
            {shop.AddGold(plane*4);if(componentForfeit==0)AddItem(RandomComponent());settled.Add(CurrentNode.Id);return;}
            bool inspect=inspectSupplies>0;if(inspect)inspectSupplies--;
            void FinishSupply()
            {
                foreach(var candidate in candidates.Where(unit=>!picked.Contains(unit.Id)))shop.ReleaseReservation(tickets[candidate.Id]);
                settled.Add(CurrentNode.Id);LastSummary="补给已领取";
            }
            void FinishMainChoices()
            {
                var remaining=candidates.Where(unit=>!picked.Contains(unit.Id)).ToArray();
                if(!inspect||remaining.Length==0){FinishSupply();return;}
                Request("入库抽检 · 额外选择一名角色",remaining.Select(unit=>SupplyOption(unit,null,"只领取角色，不领取装备；与主补给共用已预占的候选。",()=>
                {picked.Add(unit.Id);GiveSupplyRecruit(tickets[unit.Id], plane);FinishSupply();})));
            }
            var options=candidates.Select(unit=>
            {
                string component=RandomComponent();return SupplyOption(unit,component,$"{shop.Definition(unit.CardId).Cost}费一星 · {unit.Role}",()=>
                {picked.Add(unit.Id);GiveSupplyRecruit(tickets[unit.Id], plane);if(initialPicked++>0||componentForfeit==0)AddItem(component);if(initialPicked>=Math.Min(picks,candidates.Length))FinishMainChoices();});
            }).ToArray();
            Request("补给 · 五选"+(picks==2?"二":"一"),options,picks:picks,firstSupplyComponentWithheld:componentForfeit>0);
        }
        void RequestAugment()
        {
            int plane=CurrentNode.Plane,roll=random.Next(100);string tier=plane==1?(roll<70?"银":roll<98?"金":"彩"):plane==2?(roll<25?"银":roll<90?"金":"彩"):(roll<10?"银":roll<70?"金":"彩");
            if(PreplanId=="P09"&&plane==1&&tier=="银")tier="金";if(PreplanId=="P10"&&plane==3)tier="彩";
            List<ChoiceOption> Draw()
            {
                bool badgeTaken=augments.Any(IsBadgeAugment);
                var candidates=FormationCampaignRules.AllAugments.Where(a=>a.Tier==tier&&a.Planes.Contains(plane)&&!augments.Contains(a.Id)&&(!badgeTaken||!IsBadgeAugment(a.Id))&&!(a.Id=="EG2"&&HasAugment("EP4"))&&!(a.Id=="EP4"&&HasAugment("EG2"))&&
                    (a.Id!="EG3"||shop.Bench.Any(p=>shop.Definition(p.Id).Cost<=3))&&(a.Id!="EP3"||shop.Bench.Any(p=>shop.Definition(p.Id).Cost>=4))).ToArray();
                var picks=new List<FormationCampaignRules.DataRecord>();
                foreach(string kind in new[]{"经济","战力"})
                {
                    var pool=candidates.Where(a=>a.Kind==kind).ToArray();var ordinary=Shuffle(pool.Where(a=>!IsBadgeAugment(a.Id))).ToArray();var badge=Shuffle(pool.Where(a=>IsBadgeAugment(a.Id))).ToArray();
                    var choice=badge.Length>0&&random.NextDouble()<.08?badge[0]:ordinary.FirstOrDefault();if(choice!=null)picks.Add(choice);
                }
                var hero=Shuffle(EligibleHeroes(tier,plane)).FirstOrDefault();
                if(hero!=null){picks.Add(hero);return picks.Select(a=>StrategyOption(a,()=>ApplyAugment(a.Id))).ToList();}
                string thirdKind=random.Next(2)==0?"经济":"战力";
                var thirdPool=candidates.Except(picks).Where(a=>a.Kind==thirdKind).ToArray();
                var third=(random.NextDouble()<.08?Shuffle(thirdPool.Where(a=>IsBadgeAugment(a.Id))).FirstOrDefault():null)??Shuffle(thirdPool.Where(a=>!IsBadgeAugment(a.Id))).FirstOrDefault()??Shuffle(candidates.Except(picks).Where(a=>!IsBadgeAugment(a.Id))).FirstOrDefault();if(third!=null)picks.Add(third);
                return picks.Select(a=>StrategyOption(a,()=>ApplyAugment(a.Id))).ToList();
            }
            Request("战略战备 · "+tier+"档三选一",Draw(),Draw);
        }
        public static bool IsBadgeAugment(string id)=>new[]{"CG1","CG2","CP3","CP5"}.Contains(id);
        void ApplyAugment(string id)
        {
            if(FormationBalanceV09.Heroes.Any(hero=>hero.Id==id)){ApplyHero(id);return;}
            augments.Add(id);
            switch(id)
            {
                case "ES1":shop.AddGold(10);break;
                case "ES2":shop.AddGold(4);savings=4;break;
                case "ES3":shop.AddGold(4);lossCompensation=4;break;
                case "ES4":shop.FreeRefreshes+=8;break;
                case "ES5":shop.AddExperience(4);break;
                case "ES6":shop.AddGold(2);inspectSupplies=2;break;
                case "EG1":shop.AddGold(6);growthFund=6;break;
                case "EG2":shop.AddGold(10);shop.InterestCap=8;break;
                case "EG3":RequestContract(1,3);break;
                case "EG4":shop.AddExperience(8);shop.PurchasedXP=6;break;
                case "EG5":shop.FreeRefreshes+=8;longChipPlane=CurrentNode.Plane;break;
                case "EG6":shop.AddGold(10);plannedPurchases=7;procurementStart=NodeIndex;break;
                case "EP1":shop.AddGold(40);AddItem("复制器");AddItem("复制器");break;
                case "EP2":
                    AchievementTracker?.RecordLoan();
                    shop.AddGold(75);
                    debt = 36;
                    break;
                case "EP3":RequestContract(4,5);break;
                case "EP4":shop.AddGold(20);shop.InterestDivisor=8;shop.InterestCap=10;break;
                case "EP5":shop.AddGold(8);doubleSupplies=2;break;
                case "EP6":shop.AddGold(12);shop.RefreshPrice=1;break;
                case "CG1":AddItem("徽章:同频");Give("M25");break;
                case "CG2":AddItem("徽章:整合");Give("M25");AddHope(10);break;
                case "CP1":shop.ExtraPopulation=1;break;
                case "CP3":AddItem("徽章:同频");break;
                case "CP5":AddItem("徽章:接棒");break;
                case "CP6":Request("满载军械 · 第一件",Shuffle(FormationCampaignRules.AllItems).Take(3).Select(x=>Option(x.Id,x.Name,x.Effect,()=>{AddItem(x.Id);Request("满载军械 · 第二件",Shuffle(FormationCampaignRules.AllItems.Where(y=>y.Id!=x.Id)).Take(3).Select(y=>Option(y.Id,y.Name,y.Effect,()=>AddItem(y.Id))));})));break;
            }
        }
        void RequestContract(int min,int max)
        {
            var owned=shop.Bench.Select(p=>p.Id).Distinct().Where(id=>shop.Definition(id).Cost>=min&&shop.Definition(id).Cost<=max).ToArray();
            Request("供货合同 · 选择已拥有角色",owned.Select(id=>Option(id,shop.Definition(id).Name,"立即与随后三个新节点各领取一张，实际占库，缺货待领。",()=>{contractId=id;contractPays=3;Give(id);} )));
        }
        public void AddHope(int amount)
        {
            if (amount <= 0) return;
            int before = Hope;
            Hope += amount;
            var grants = new List<ReunionHopeMilestoneGrant>();
            for (int index = 0; index < HopeMilestones.Length; index++)
            {
                int threshold = HopeMilestones[index];
                if (Hope < threshold || !hopeClaims.Add(threshold)) continue;
                int gold = 0, experience = 0, refreshes = 0;
                bool talulah = false, componentChoice = false;
                string talulahCardId = null;
                int talulahCost = 0;
                var balls = new List<string>();
                var dropIds = new List<int>();
                var itemKeys = new List<string>();
                var itemInstances = new List<int>();
                void GrantBall(string color)
                {
                    int beforeDrops = pendingBalls.Count;
                    OpenBall(color);
                    balls.Add(color);
                    if (pendingBalls.Count > beforeDrops) dropIds.Add(pendingBalls[pendingBalls.Count - 1].Id);
                }
                void GrantItem(string key)
                {
                    var granted = AddItem(key);
                    itemKeys.Add(key);
                    itemInstances.Add(granted?.Instance ?? 0);
                }
                void GrantTalulah()
                {
                    talulah = true;
                    talulahCardId = shop.TalulahId ?? CardId("TAL");
                    talulahCost = TalulahCost;
                    Give("TAL");
                }
                string summary = string.Empty;
                switch (threshold)
                {
                    case 10:
                        gold = 6; refreshes = 2;
                        shop.AddGold(gold); shop.FreeRefreshes += refreshes;
                        summary = "6 金币 · 2 免费刷新";
                        break;
                    case 25:
                        gold = 4;
                        shop.AddGold(gold);
                        GrantTalulah();
                        summary = $"4 金币 · {talulahCost}费 1★ 塔露拉";
                        break;
                    case 45:
                        GrantBall("蓝"); gold = 10;
                        shop.AddGold(gold);
                        summary = "蓝球 ×1 · 10 金币";
                        break;
                    case 75:
                        experience = 12;
                        shop.AddExperience(experience);
                        componentChoice = true;
                        RequestComponents("75希望 · 基础装备自选", 6);
                        GrantTalulah();
                        summary = $"12 经验 · 基础装备自选 · {talulahCost}费 1★ 塔露拉";
                        break;
                    case 110:
                        gold = 10;
                        shop.AddGold(gold);
                        GrantBall("金"); GrantItem("徽章:整合");
                        summary = "10 金币 · 金球 ×1 · 整合徽章";
                        break;
                    case 150:
                        gold = 10; experience = 12;
                        shop.AddGold(gold); shop.AddExperience(experience);
                        GrantTalulah(); GrantItem("复制器");
                        summary = $"10 金币 · 12 经验 · {talulahCost}费 1★ 塔露拉 · 完美复制器";
                        break;
                    case 200:
                        GrantBall("金"); GrantBall("金"); gold = 16;
                        shop.AddGold(gold);
                        summary = "金球 ×2 · 16 金币";
                        break;
                    case 260:
                        GrantItem("复制器"); GrantItem("复制器"); gold = 32;
                        shop.AddGold(gold); GrantBall("彩");
                        summary = "完美复制器 ×2 · 32 金币 · 彩球";
                        break;
                }
                grants.Add(new ReunionHopeMilestoneGrant(threshold, index + 1, gold, experience, refreshes,
                    talulah, talulahCardId, talulahCost, componentChoice,
                    balls.ToArray(), dropIds.ToArray(), itemKeys.ToArray(), itemInstances.ToArray(), summary));
            }
            pendingReunionFeedback.Enqueue(new ReunionHopeFeedbackEvent(before, Hope, grants.ToArray()));
        }
        static int OpeningRewardBallCount(string id) => id switch { "1-1" => 2, "1-2" => 3, _ => 0 };

        void RewardNode(string id)
        {
            int[] counts={OpeningRewardBallCount("1-1"),OpeningRewardBallCount("1-2"),5,6,8};string[] ids={"1-1","1-2","1-8","2-6","3-6"};int[][] odds={new[]{70,28,2,0},new[]{55,40,5,0},new[]{40,46,13,1},new[]{30,48,19,3},new[]{20,46,29,5}};
            int index=Array.IndexOf(ids,id);if(index<0)return;
            for(int i=0;i<counts[index];i++){int roll=random.Next(100),sum=0;for(int k=0;k<4;k++){sum+=odds[index][k];if(roll<sum){OpenBall(new[]{"白","蓝","金","彩"}[k]);break;}}}
            if(PreplanId=="P08"&&new[]{"1-1","2-6","3-6"}.Contains(id)) DropRewardComponent(id);
            int floor = id == "1-1" ? 2 : id == "1-2" ? 3 : 0;
            int committed = equipmentGranted + pendingBalls.Sum(drop=>drop.Payout.EquipmentValue) +
                rewardSelections.Sum(selection=>selection.Options.Min(option=>EquipmentWeight(option.Id)));
            for (int missing = floor-committed; missing>0; missing--) DropRewardComponent(id);
        }
        void DropRewardComponent(string node)
        {
            string component = RandomComponent();
            var payout = new BallPayout();
            payout.items.Add(component);
            pendingBalls.Add(new RewardDrop(++ballSequence,node,"",payout,component));
        }

        void PrepareOpeningDelivery(IReadOnlyList<string> starterIds)
        {
            var recruits = new List<RewardRecruit>(starterIds.Count);
            foreach (string id in starterIds)
            {
                var ticket = shop.ReserveRewardCandidate(id);
                if (ticket == null) throw new InvalidOperationException("Missing stock for starter " + id);
                recruits.Add(new RewardRecruit(id, shop.Definition(id).Name, 1, ticket));
            }
            openingRecruits = recruits.AsReadOnly();
            openingComponent = Shuffle("ABCDEF").First().ToString();
        }

        internal bool CompleteOpeningDelivery()
        {
            if (!OpeningRewardsPending) return false;
            var delivered = new List<string>(openingRecruits.Count);
            foreach (var recruit in openingRecruits)
                if (DeliverRewardRecruit(recruit)) delivered.Add(recruit.CardId);
            AchievementTracker?.RecordOpeningRoster(delivered);
            AddItem(openingComponent);
            AddItem(RemoverKey, countBudget: false);
            openingRecruits = Array.Empty<RewardRecruit>();
            openingComponent = null;
            if (!IsPvpMode) RequestPreplan();
            LastSummary = "开局物资已入库";
            OnShopChanged();
            return true;
        }

        static int EquipmentWeight(string key) => key.Length == 1 && "ABCDEF".Contains(key) ? 1 :
            FormationCampaignRules.AllItems.Any(item=>item.Id==key) ? 2 : 0;

        public void OpenBall(string color)
        {
            if (IsPractice && !ShowsHopeRewards || color != "白" && color != "蓝" && color != "金" && color != "彩") return;
            string node = CurrentNode.Id;
            pendingBalls.Add(new RewardDrop(++ballSequence,node,color,RollBall(color,node=="1-1"||node=="1-2")));
        }

        public void EnqueuePvpRewardBall(string nodeLabel, string color, int gold, IEnumerable<string> itemKeys = null, string componentIcon = null)
        {
            var payout = new BallPayout { Gold = Math.Max(0, gold) };
            if (itemKeys != null)
            {
                foreach (string key in itemKeys)
                    if (!string.IsNullOrEmpty(key)) payout.items.Add(key);
            }
            if (payout.Gold <= 0 && payout.items.Count == 0 && payout.recruits.Count == 0) return;
            pendingBalls.Add(new RewardDrop(++ballSequence, nodeLabel ?? CurrentNode.Id, color ?? "", payout, componentIcon));
        }

        public void CollectAllPendingPvpBalls()
        {
            var ids = pendingBalls.Select(b => b.Id).ToArray();
            for (int i = 0; i < ids.Length; i++)
            {
                if (BeginBall(ids[i]) != null)
                    CompleteBall(ids[i]);
            }
        }

        public BallPayout BeginBall(int id)
        {
            if (HasBlockingChoice || OpeningRewardsPending || openingBalls.ContainsKey(id)) return null;
            var drop = pendingBalls.Find(ball => ball.Id == id);
            bool needsBench = IsPvpMode ? (drop != null && drop.Payout.Recruits.Count > 0) : !IsEquipmentTool(drop?.Component);
            if (drop == null || shop.ReserveFull && needsBench) return null;
            openingBalls.Add(id, drop);
            return drop.Payout;
        }

        BallPayout RollBall(string color,bool early)
        {
            var payout = new BallPayout();
            int roll = random.Next(100);
            if(color=="白")
            {
                if (roll < (early ? 40 : 50)) payout.Gold = 3;
                else if (roll < (early ? 60 : 75)) { payout.Gold = 2; payout.Refreshes = 1; }
                else if (roll < (early ? 80 : 87))
                {
                    payout.Gold = 1;
                    for(int pick=0;pick<3;pick++) RollBallRecruit(payout,1,1);
                }
                else if (roll < 90) { payout.Gold = 1; RollBallRecruit(payout,1,2); }
                else payout.items.Add(RandomComponent());
            }
            else if(color=="蓝")
            {
                if (roll < (early ? 45 : 53)) payout.items.Add(RandomComponent());
                else if (roll < (early ? 60 : 68)) { payout.items.Add(RandomComponent()); payout.Gold = 2; }
                else if (roll < (early ? 75 : 88)) payout.Gold = 6;
                else if (roll < (early ? 90 : 96))
                {
                    RollBallRecruit(payout,2,1); RollBallRecruit(payout,2,1); RollBallRecruit(payout,3,1);
                }
                else { RollBallRecruit(payout,2,2); RollBallRecruit(payout,2,1); }
            }
            else if(color=="金")
            {if(roll<35){payout.items.Add(RandomComponent());payout.items.Add(RandomComponent());}else if(roll<65)payout.items.Add(RandomAdvanced());else if(roll<85){payout.Gold=12;payout.Refreshes=2;}else if(roll<93){payout.Choice="component";payout.Gold=6;}else if(roll<98)payout.items.Add(random.Next(2)==0?"赤宝石":"蓝宝石");else{payout.Choice="badge";payout.Gold=6;}}
            else if(color=="彩")
            {if(roll<35){payout.Choice="advanced";payout.items.Add(RandomComponent());payout.items.Add(RandomComponent());}else if(roll<60){payout.items.Add(random.Next(2)==0?"赤宝石":"蓝宝石");payout.Gold=10;}else if(roll<70){payout.items.Add("复制器");payout.Gold=15;}else if(roll<90){payout.items.Add(RandomAdvanced());payout.items.Add(RandomAdvanced());}else{payout.Choice="badge";payout.Gold=10;}}
            if (payout.Choice == "badge")
            {
                payout.BadgeOptions = Shuffle(BadgeTraits).Where(trait=>badgeCounts.GetValueOrDefault(trait)<2).Take(3).ToArray();
                if (payout.BadgeOptions.Length==0) payout.Choice="component";
            }
            return payout;
        }

        public BallReward CompleteBall(int id)
        {
            if (!openingBalls.TryGetValue(id, out var drop)) return null;
            var payout = drop.Payout;
            openingBalls.Remove(id);
            pendingBalls.Remove(drop);
            int choiceCount = rewardSelections.Count;
            shop.AddGold(payout.Gold); shop.FreeRefreshes += payout.Refreshes;
            var recruits = new List<string>();
            foreach (var recruit in payout.Recruits)
            {
                bool granted = DeliverRewardRecruit(recruit);
                recruits.Add(recruit.Star+"★ "+recruit.Name+(granted?"":"（待领）"));
            }
            foreach (string key in payout.Items) AddItem(key);
            switch (payout.Choice)
            {
                case "component": DeferRewardChoice("金球 · 基础装备自选",ComponentRewardOptions()); break;
                case "advanced": DeferRewardChoice("彩球 · 进阶装备自选",FormationCampaignRules.AllItems.Select(item=>
                    Option(item.Id,item.Name,item.Effect,()=>AddItem(item.Id)))); break;
                case "badge":
                    if (payout.BadgeOptions.Length > 0)
                        DeferRewardChoice("徽章匣 · 自选",payout.BadgeOptions.Select(trait=>Option("徽章:"+trait,trait+"徽章",
                            "添加羁绊标签；若已达同名上限，改为基础装备自选。",()=>
                            {
                                if (badgeCounts.GetValueOrDefault(trait)>=2) DeferRewardChoice("重复徽章拆解 · 基础装备自选",ComponentRewardOptions());
                                else AddItem("徽章:"+trait);
                            })));
                    else DeferRewardChoice("重复徽章拆解 · 基础装备自选",ComponentRewardOptions());
                    break;
            }
            var reward = new BallReward(drop.Node, drop.Color, payout.Gold, payout.Refreshes,
                recruits.Count == 0 ? null : string.Join("、",recruits),
                rewardSelections.Count > choiceCount ? rewardSelections.Last().Title : null, payout.Items.ToArray());
            if (drop.Component == null && drop.Node == CurrentNode.Id) openedBalls.Add(drop.Color);
            ballRewards.Add(reward);
            OnShopChanged();
            return reward;
        }

        bool DeliverRewardRecruit(RewardRecruit recruit)
        {
            bool granted = (recruit.Reservation == null
                ? shop.Grant(recruit.CardId,recruit.Star)
                : shop.GrantReserved(recruit.Reservation)).Success;
            if (!granted) waiting.Add(new Delivery { Id=recruit.CardId, Star=recruit.Star, KeepWhenMax=true,
                Reservation=recruit.Reservation });
            return granted;
        }

        IEnumerable<ChoiceOption> ComponentRewardOptions() => "ABCDEF".Select(letter=>letter.ToString()).Select(key=>
            Option(key,ItemName(key),FormationCampaignRules.FindRecord(key)?.Effect??"基础装备",()=>AddItem(key)));

        void DeferRewardChoice(string title,IEnumerable<ChoiceOption> options) =>
            rewardSelections.Enqueue(new Selection {Title=title,Options=options.ToList()});

        void RollBallRecruit(BallPayout payout,int cost,int star)
        {
            var units = FormationCampaignRules.AllUnits.Where(unit=>shop.Definition(unit.CardId).Cost==cost &&
                payout.Recruits.All(recruit=>recruit.CardId!=unit.CardId)).ToArray();
            if (units.Length == 0) throw new InvalidOperationException("Reward pack has no distinct character at cost "+cost);
            var unit = units[random.Next(units.Length)];
            payout.recruits.Add(new RewardRecruit(unit.CardId,unit.Name,star));
        }
        static readonly string[][] encounterBalls = { new[]{"蓝"}, new[]{"蓝","蓝"}, new[]{"金","蓝"}, new[]{"金","金","彩"} };
        static string[] EncounterBalls(int tier) => encounterBalls[tier >= 1 && tier <= 4 ? tier - 1 : 0];
        bool EarnedEncounterBalls(float progress) => CurrentNode.Kind == "遭遇" && progress > .25f;

        internal int GuardRewardCueLimit(float encounterProgress, int initialGuardCount)
        {
            if (IsPractice || Finished || NodeSettled) return 0;
            if (CurrentNode.Kind == "奖励")
            {
                int openingCount = OpeningRewardBallCount(CurrentNode.Id);
                return openingCount > 0 ? Math.Min(initialGuardCount, openingCount) : initialGuardCount;
            }
            return EarnedEncounterBalls(encounterProgress)
                ? EncounterBalls(CurrentEncounterTier).Length + (PreplanId == "P14" ? 1 : 0)
                : 0;
        }
        string RandomComponent()=>"ABCDEF"[random.Next(6)].ToString();
        string RandomAdvanced()=>FormationCampaignRules.AllItems[random.Next(FormationCampaignRules.AllItems.Length)].Id;
        void RequestComponents(string title, int count, Action<ItemInstance> afterGrant = null)
        {
            Request(title, Shuffle("ABCDEF".Select(c => c.ToString())).Take(count).Select(key =>
                Option(key, ItemName(key), FormationCampaignRules.FindRecord(key)?.Effect ?? "基础装备", () =>
                {
                    var item = AddItem(key);
                    afterGrant?.Invoke(item);
                })));
        }

        void RequestAdvanced(string title, int count, Action<ItemInstance> afterGrant = null)
        {
            Request(title, Shuffle(FormationCampaignRules.AllItems).Take(count).Select(option =>
                Option(option.Id, option.Name, option.Effect, () =>
                {
                    var item = AddItem(option.Id);
                    afterGrant?.Invoke(item);
                })));
        }
        void RequestBadge()
        {Request("徽章匣 · 三选一",Shuffle(BadgeTraits).Where(t=>items.Count(x=>BadgeTrait(x.Key)==t)<2).Take(3).Select(t=>Option("徽章:"+t,t+"徽章","添加羁绊标签，占一格装备；无额外基础属性。",()=>AddItem("徽章:"+t))));}
        public static readonly string[] BadgeTraits={"整合","雪怪","泥岩","深池","萨卡兹","海嗣","连击","迅攻","复苏","接棒","同频","提词"};
        public ItemInstance AddItem(string key,bool countBudget=true)
            => AddItemWithOwner(key, countBudget, 0);

        ItemInstance AddItemWithOwner(string key, bool countBudget, int owner)
        {
            string badge=BadgeTrait(key);
            if(badge!=null)
            {
                int count=badgeCounts.GetValueOrDefault(badge);
                if(count>=2)
                {var parts=key.Split(':');if(parts.Length>=3)return AddItemWithOwner(parts[2],countBudget,owner);RequestComponents("重复徽章拆解 · 基础装备自选",6);return null;}
                badgeCounts[badge]=count+1;
            }
            var item = new ItemInstance { Instance = ++sequence, Key = key, Owner = owner };
            items.Add(item);
            if (countBudget) equipmentGranted += EquipmentWeight(key);
            RefreshV08Economy();
            AchievementTracker?.RecordGearAcquired(item);
            return item;
        }
        public static string BadgeTrait(string key)=>key!=null&&key.StartsWith("徽章:")?key.Split(':')[1]:null;
        public static string ItemName(string key)=>key.StartsWith("徽章:")?key.Split(':')[1]+"徽章":key==CopierKey?"完美复制器":key==RemoverKey?"装备拆卸器":FormationCampaignRules.FindRecord(key)?.Name??key;
        internal ShopTrialModel.Result PreviewEquip(int itemInstance, int pieceInstance)
            => ValidateEquip(itemInstance, pieceInstance, out _);

        public ShopTrialModel.Result Equip(int itemInstance, int pieceInstance)
        {
            var result = ValidateEquip(itemInstance, pieceInstance, out var item);
            if (result.Success && item.Owner != pieceInstance)
            {
                item.Owner = pieceInstance;
                RefreshV08Economy();
            }
            return result;
        }

        ShopTrialModel.Result ValidateEquip(int itemInstance, int pieceInstance, out ItemInstance item)
        {
            item = null;
            if (HasBlockingChoice) return Fail("请先完成待选事项");
            item = items.Find(x => x.Instance == itemInstance);
            var piece = shop.Bench.FirstOrDefault(x => x.Instance == pieceInstance);
            if (item == null || piece == null) return Fail("角色或装备不存在");
            if (IsTutorial && item.Key is "A" or "D") return Fail("教学关请先将钢刃拖到护甲板上合成破阵弹");
            if (item.Owner != 0 && item.Owner != pieceInstance)
                return Fail("请先使用装备拆卸器，再转交装备");
            return ValidateWear(piece, item.Key, item.Owner == pieceInstance);
        }

        ShopTrialModel.Result ValidateWear(ShopTrialModel.Piece piece, string key, bool alreadyWorn = false)
        {
            if (key.EndsWith("宝石") || IsConsumable(key)) return Fail("此道具不能装备，请对目标使用");
            if (alreadyWorn) return Ok("装备保持原位");
            if (IsTutorial && key == "AD")
            {
                bool firstEquip = items.Any(item => item.Key == RemoverKey);
                if (piece.Id != (firstEquip ? "CARD_M03" : "CARD_M16"))
                    return Fail(firstEquip ? "请先把破阵弹交给猎犬" : "请把拆下的破阵弹交给游击队狙击手");
            }
            var equipped = Equipment(piece.Instance);
            if (equipped.Count >= 3) return Fail("每名角色最多三件装备");
            string badge = BadgeTrait(key);
            if (badge != null && !BadgeTraits.Contains(badge))
                return Fail("该羁绊不提供转职徽章");
            if (badge != null && (HasNativeTrait(piece.Id, badge) || equipped.Any(x => BadgeTrait(x.Key) != null)))
                return Fail("已有该标签或已装备徽章");
            return Ok("装备已交给" + shop.Definition(piece.Id).Name);
        }
        public ShopTrialModel.Result Unequip(int itemInstance)
        {if(HasBlockingChoice)return Fail("请先完成待选事项");var item=items.Find(x=>x.Instance==itemInstance);if(item==null)return Fail("装备不存在");if(item.Owner==0)return Fail("此物品尚未装备");var remover=Inventory.FirstOrDefault(x=>x.Key==RemoverKey);return remover==null?Fail("需要装备拆卸器；对目标使用后卸下其全部装备"):UseRemover(remover.Instance,item.Owner);}

        internal ShopTrialModel.Result PreviewCombination(int a,int b,out string key)
            => ValidateCombination(items.Find(i=>i.Instance==a),items.Find(i=>i.Instance==b),out key);

        internal ShopTrialModel.Result PreviewCombineAndEquip(int firstItemInstance, int secondItemInstance,
            int pieceInstance, string expectedItemKey) =>
            ValidateCombineAndEquip(firstItemInstance, secondItemInstance, pieceInstance, expectedItemKey,
                out _, out _, out _);

        internal ShopTrialModel.Result CombineAndEquip(int firstItemInstance, int secondItemInstance,
            int pieceInstance, string expectedItemKey, out int equippedItemInstance)
        {
            equippedItemInstance = 0;
            var validation = ValidateCombineAndEquip(firstItemInstance, secondItemInstance, pieceInstance,
                expectedItemKey, out var first, out var second, out var key);
            if (!validation.Success) return validation;

            items.Remove(first);
            items.Remove(second);
            var equipped = AddItemWithOwner(key, countBudget: false, owner: pieceInstance);
            equippedItemInstance = equipped.Instance;
            AchievementTracker?.RecordCombination(equipped);
            return new ShopTrialModel.Result
            {
                Success = true, Message = $"已合成并装备：{equipped.Name}",
                Id = equipped.Key, Instance = equipped.Instance
            };
        }

        ShopTrialModel.Result ValidateCombineAndEquip(int firstItemInstance, int secondItemInstance,
            int pieceInstance, string expectedItemKey, out ItemInstance first, out ItemInstance second, out string key)
        {
            first = second = null;
            key = null;
            if (V08BattleLocked || Finished || NodeSettled || OpeningRewardsPending)
                return Fail("仅可在整备期间合成并装备");

            first = items.Find(item => item.Instance == firstItemInstance);
            second = items.Find(item => item.Instance == secondItemInstance);
            var combination = ValidateCombination(first, second, out key);
            if (!combination.Success) return combination;
            if (first.Owner != 0 || second.Owner != 0) return Fail("请使用装备栏内未穿戴的材料");
            if (key != expectedItemKey) return Fail("合成结果已变化，请重新选择");

            var piece = shop.Bench.FirstOrDefault(item => item.Instance == pieceInstance);
            return piece == null ? Fail("目标角色已离开队伍") : ValidateWear(piece, key);
        }

        public ShopTrialModel.Result Combine(int a,int b)
        {
            var x=items.Find(i=>i.Instance==a);
            var y=items.Find(i=>i.Instance==b);
            var validation=ValidateCombination(x,y,out string key);
            if(!validation.Success)return validation;
            int owner=x.Owner==y.Owner?x.Owner:0;
            items.Remove(x);items.Remove(y);var next=AddItem(key,false);
            var piece=shop.Bench.FirstOrDefault(p=>p.Instance==owner);
            if(owner!=0&&piece!=null&&Equipment(owner).Count<3&&
                (BadgeTrait(key)==null||!HasNativeTrait(piece.Id,BadgeTrait(key))&&!Equipment(owner).Any(i=>BadgeTrait(i.Key)!=null)))next.Owner=owner;
            RefreshV08Economy();
            AchievementTracker?.RecordCombination(next);
            return Ok("合成："+next.Name);
        }

        ShopTrialModel.Result ValidateCombination(ItemInstance x,ItemInstance y,out string key)
        {
            key=null;
            if(HasBlockingChoice)return Fail("请先完成待选事项");
            if(x==null||y==null||x==y)return Fail("选择两个不同物品");
            if(x.Owner!=y.Owner)return Fail("请先使用拆卸器，或选择同一角色身上的两件材料");
            string recipeKey = CombinationKey(x.Key, y.Key);
            if (recipeKey == null) return Fail("这两件物品没有合成配方");
            string badge = BadgeTrait(recipeKey);
            if (badge != null && badgeCounts.GetValueOrDefault(badge) >= 2) return Fail("同类徽章整局最多两枚");
            key = recipeKey;
            if(x.Owner!=0&&badge!=null&&shop.Bench.FirstOrDefault(p=>p.Instance==x.Owner) is { } wearer&&
                (HasNativeTrait(wearer.Id,badge)||Equipment(x.Owner).Except(new[]{x,y}).Any(i=>BadgeTrait(i.Key)!=null)))
                return Fail("该角色不能穿戴此徽章，请先使用拆卸器");
            return Ok(ItemName(key));
        }

        static readonly string[] RedGemTraits = { "整合", "雪怪", "泥岩", "深池", "萨卡兹", "海嗣" };
        static readonly string[] BlueGemTraits = { "连击", "迅攻", "复苏", "接棒", "同频", "提词" };

        internal static string CombinationKey(string first, string second)
        {
            const string componentKeys = "ABCDEF";
            bool IsComponent(string key) => key.Length == 1 && componentKeys.Contains(key);
            if (IsComponent(first) && IsComponent(second))
                return string.Concat(new[] { first[0], second[0] }.OrderBy(letter => letter));

            bool firstGem = first.EndsWith("宝石"), secondGem = second.EndsWith("宝石");
            if (firstGem && secondGem) return null;
            if (!firstGem && !secondGem) return null;

            string gem = firstGem ? first : second;
            string component = firstGem ? second : first;
            if (!IsComponent(component)) return null;

            string[] traits = gem == "赤宝石" ? RedGemTraits : BlueGemTraits;
            return "徽章:" + traits[componentKeys.IndexOf(component, StringComparison.Ordinal)] + ":" + component;
        }

        public ShopTrialModel.Result UseCopier(int itemInstance,int pieceInstance)
        {
            if(HasBlockingChoice)return Fail("请先完成待选事项");var item=items.Find(x=>x.Instance==itemInstance&&x.Key=="复制器");var piece=shop.Bench.FirstOrDefault(p=>p.Instance==pieceInstance);
            if(item==null||piece==null)return Fail("复制器或目标不存在");
            var oldOwners=shop.Bench.Where(p=>p.Id==piece.Id).Select(p=>p.Instance).ToArray();
            var result=shop.Duplicate(piece.Id);if(!result.Success)return result;
            PreserveCopiedMergeEquipment(oldOwners,result.Instance);
            items.Remove(item);
            AchievementTracker?.RecordCopier(result);
            OnShopChanged();
            return result;
        }
        public void NotifySkillCast(int pieceInstance)
        {
            var piece=shop.Bench.FirstOrDefault(p=>p.Instance==pieceInstance);if(piece==null||FormationCampaignRules.Find(piece.Id)?.Name!="坎诺特")return;
            string key="cannott-"+CurrentNode.Id;if(modulus.GetValueOrDefault(key)>0)return;modulus[key]=1;shop.AddGold(piece.Star==1?2:piece.Star==2?4:10);
        }
        public void NotifyCannottThreeStar(int pieceInstance)
        {if(!shop.Bench.Any(piece=>piece.Instance==pieceInstance&&piece.Star==3&&FormationCampaignRules.Find(piece.Id)?.Id=="B10"))return;
            if(modulus.GetValueOrDefault("cannott-3star")!=0)return;modulus["cannott-3star"]=1;modulus["v08-can-node-"+CurrentNode.Id]=1;shop.AddGold(300);}
        static ShopTrialModel.Result Ok(string message)=>new ShopTrialModel.Result{Success=true,Message=message};
        static ShopTrialModel.Result Fail(string message)=>new ShopTrialModel.Result{Message=message};
    }
}
