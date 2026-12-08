using System;
using System.Collections.Generic;
using System.Linq;

namespace YesterdayConvoy
{
    /// <summary>Local economic traits inspired by the earlier Garrison pact rules; no combat stat bonuses.</summary>
    public sealed partial class FormationEconomyV09
    {
        public const int MemberDiscountLayers=100, GlobalDiscountLayers=325, MiracleChainLayers=325, PromotionLayers=32;
        static readonly string[] foresight = { "M17", "M16", "B09", "B26", "B12" };
        static readonly string[] miracle = { "B01", "M38", "B23", "B25", "B13" };
        static readonly string[] previousForesight = { "M17", "M16", "B05", "B09", "B12" };
        static readonly string[] previousMiracle = { "B01", "B22", "M38", "B03", "B23" };
        static readonly Lazy<Dictionary<string,string>> identities=new Lazy<Dictionary<string,string>>(()=>FormationCampaignRules.AllUnits.SelectMany(u=>new[]{(u.Id,u.Id),(u.CardId,u.Id)}).ToDictionary(p=>p.Item1,p=>p.Item2));
        public static readonly FormationCampaignRules.DataRecord[] Traits = Array.Empty<FormationCampaignRules.DataRecord>();
        readonly ShopTrialModel shop;
        readonly int rulesVersion;
        bool previousRules => rulesVersion==2;
        bool currentRules => rulesVersion>=4;
        bool distributedRules => rulesVersion>=5;
        readonly HashSet<string> promotedKinds = new HashSet<string>();
        int MemberThreshold => previousRules?120:MemberDiscountLayers;
        int GlobalThreshold => previousRules?300:currentRules?GlobalDiscountLayers:240;
        int MiracleThreshold => previousRules?450:currentRules?MiracleChainLayers:360;
        readonly Random random;
        readonly HashSet<string> settled = new HashSet<string>();
        readonly HashSet<string> purchasedKinds = new HashSet<string>();
        string currentNode;
        public int ForesightLayers { get; private set; }
        public int MiracleLayers { get; private set; }
        public int EarnedGold { get; private set; }
        public int EarnedRefreshes { get; private set; }
        public bool Enabled => false;
        public static bool IsTrait(string trait) => false;
        public static bool Member(string id, string trait) => false;
        static bool Member(string id,string trait,bool distributed) => false;
        bool Belongs(string id,string trait)=>false;
        public int Count(string trait) => 0;
        public int Qualified(string trait) => 0;
        public int Level(string trait) => 0;
        public bool GlobalDiscountReady => false;
        public bool MemberDiscountReady => false;
        public bool MiracleChainReady => false;
        public float FreeChance => 0;
        public FormationEconomyV09(ShopTrialModel shop,int seed):this(shop,seed,5) {}
        // Explicit historical comparison only; normal campaigns always construct the current rules.
        internal FormationEconomyV09(ShopTrialModel shop,int seed,bool previousRules):this(shop,seed,previousRules?2:4) {}
        internal FormationEconomyV09(ShopTrialModel shop,int seed,int rulesVersion)
        {
            this.rulesVersion=rulesVersion;
            this.shop=shop; random=new Random(seed^0x725fc);
        }
        public void BeginNode(string node)
        {
            if(string.IsNullOrEmpty(node)||node==currentNode)return;
            currentNode=node;
        }
        int Gain(string trait) => Level(trait)>=3?2:Level(trait)>=2?1:0;
        void Add(string trait,int amount)
        {
            if(!Enabled || amount<=0 || Level(trait)<2)return;
            int old=trait=="远见"?ForesightLayers:MiracleLayers;
            int next=currentRules?Math.Min(trait=="远见"?GlobalDiscountLayers:MiracleChainLayers,old+amount):old+amount;
            if(trait=="远见")ForesightLayers=next;else MiracleLayers=next;
            int step=trait=="远见"?20:100, payout=trait=="远见"?2:10;
            int gold=(next/step-old/step)*payout;
            shop.AddGold(gold); EarnedGold+=gold;
        }
        void Purchased(string id)
        {
            if(!Enabled)return;
            ObservePromotions();
            if(purchasedKinds.Contains(currentNode+"|"+id))return;
            if(Belongs(id,"远见")&&Level("远见")>=2||Belongs(id,"奇迹")&&Level("奇迹")>=2)purchasedKinds.Add(currentNode+"|"+id);
            if(Belongs(id,"远见"))Add("远见",Gain("远见"));
            if(Belongs(id,"奇迹"))Add("奇迹",Gain("奇迹"));
        }
        public void ObservePromotions()
        {
            if(!Enabled||previousRules)return;
            foreach(string trait in new[]{"远见","奇迹"})
            {
                if(Level(trait)<2)continue;
                foreach(var piece in shop.Bench.Where(p=>p.Star>=3&&Belongs(p.Id,trait)))
                    if(promotedKinds.Add(trait+"|"+piece.Id))Add(trait,distributedRules?PromotionLayers+4*(shop.Definition(piece.Id).Cost-1):currentRules?PromotionLayers:trait=="远见"?24:36);
            }
        }
        void Refreshed()
        {
            if(!Enabled)return;
            if(random.NextDouble()<FreeChance){shop.FreeRefreshes++;EarnedRefreshes++;}
        }
        public void SettleCasts(string node, IEnumerable<FormationBattleModel.CastEvent> casts)
        {
            if(!Enabled || !settled.Add(node))return;
            ObservePromotions();
            var counted=new Dictionary<string,int>();
            foreach(var cast in casts)
            {
                // Only the real recruited body contributes. Hidden drivers and summons have no native cast event.
                var piece=shop.Bench.FirstOrDefault(p=>p.Instance==cast.Instance&&FormationCampaignRules.Find(p.Id)?.Id==cast.UnitId);
                if(!shop.IsLineupInstance(cast.Instance) || piece==null)continue;
                if(counted.GetValueOrDefault(cast.UnitId)>=(distributedRules?4:6))continue;
                counted[cast.UnitId]=counted.GetValueOrDefault(cast.UnitId)+1;
                foreach(string trait in new[]{"远见","奇迹"})
                    if(Belongs(cast.UnitId,trait))
                    {
                        int gain=Gain(trait)+(currentRules&&trait=="远见"&&Level(trait)>=2?1:0);
                        if(distributedRules)gain+=shop.Definition(piece.Id).Cost-1;
                        if(!previousRules&&counted[cast.UnitId]==1)Add(trait,piece.Star>=3?6:3);
                        Add(trait,gain+(!previousRules&&piece.Star>=3?(distributedRules?2:1):0));
                    }
            }
        }
        public string Summary => $"远见 {ForesightLayers}/{GlobalThreshold}层 · 奇迹 {MiracleLayers}/{MiracleThreshold}层 · 免费 {FreeChance:P1}";
        public string Detail(string trait) => trait=="远见"
            ? $"当前 {ForesightLayers}/{GlobalThreshold} 层 · 二星及以上成员 {Qualified("远见")}/3 · 累计返款 {EarnedGold} 金（含奇迹）。折扣 {(GlobalDiscountReady?"全商店−1":MemberDiscountReady?"远见牌−1":"未满足层数或练度")}；层数保留，折扣需维持对应练度。主技前4次按费用+1/2层，三星再+2；首技+3/6。首次三星按费用给32/36/40/44/48层，每种一次。"
            : $"当前 {MiracleLayers}/{MiracleThreshold} 层 · 不同成员 {Count("奇迹")}/2 · 免费概率 {FreeChance:P1} · 已触发 {EarnedRefreshes} 次。满层与2种成员即100%，星级不限。主技前4次按费用/费用+1层，三星再+2；首技+3/6。首次三星按费用给32/36/40/44/48层，每种一次，刷新不叠层。";
        internal static string[] Tags(string id,IEnumerable<string> tags) => tags.ToArray();
    }
}
