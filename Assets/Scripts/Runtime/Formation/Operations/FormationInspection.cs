using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float InspectionWidth = 362, InspectionHeight = 324;
        const float TraitInspectionWidth = 378, TraitInspectionHeight = 414;
        const float InspectionEquipmentTop = 173f, InspectionEquipmentSize = 34f;
        int formationInspectedInstance;
        string formationInspectionCard;
        bool formationInspectionFromTrait;
        Vector2 formationInspectionScroll;

        public string FormationInspectedCardId => FormationInspectionAvailable ? formationInspectionCard : null;

        bool FormationInspectionAvailable => Campaign != null && Model.Phase == FormationPhase.Preparation &&
            formationInspectionCard != null && (formationInspectionFromTrait
                ? formationInspectedTag != null : FormationInspectionTarget.width > 0);

        Rect FormationInspectionTarget => formationInspectionFromTrait
            ? FormationTraitDetailsRect : FormationPieceRect(formationInspectedInstance);

        Rect FormationInspectionRect
        {
            get
            {
                var anchor = FormationInspectionTarget;
                if (formationInspectionFromTrait)
                    return new Rect(anchor.xMax + 10, anchor.yMin, TraitInspectionWidth, TraitInspectionHeight);

                float x = anchor.center.x > 640 ? anchor.xMin - InspectionWidth - 9 : anchor.xMax + 9;
                float y = anchor.yMin >= FormationExperienceRect.yMin - 2 ? anchor.yMin - InspectionHeight - 9 : anchor.yMin + 4;
                return new Rect(Mathf.Clamp(x, 170, 1261 - InspectionWidth),
                    Mathf.Clamp(y, MarketVisible || ShopPanelTransitioning ? FormationMarketRect.yMax + 7 : FormationTraitDetailsRect.yMin,
                        FormationExperienceRect.yMin - InspectionHeight - 5), InspectionWidth, InspectionHeight);
            }
        }

        bool FormationInspectionBlocksPoint(Vector2 point) =>
            FormationInspectionAvailable && FormationInspectionRect.Contains(point);

        bool CloseFormationInspection()
        {
            if (formationInspectionCard == null) return false;
            CloseFormationEquipmentDetails();
            formationInspectionCard = null;
            formationInspectedInstance = 0;
            formationInspectionFromTrait = false;
            formationInspectionScroll = Vector2.zero;
            return true;
        }

        void ToggleFormationPieceInspection(int instance)
        {
            if (Campaign == null) return;
            var piece = Shop.Bench.FirstOrDefault(entry => entry.Instance == instance);
            if (FormationCampaignRules.Find(piece?.Id) == null) return;
            bool wasOpen = formationInspectedInstance == instance;
            CloseFormationInspection();
            if (wasOpen) return;
            OpenFormationInspection(piece.Id, instance);
        }

        bool IsFormationTraitMemberInspected(FormationTraitMemberView member) => formationInspectionFromTrait &&
            formationInspectionCard == member.CardId && formationInspectedInstance == member.Instance;

        internal void ToggleFormationTraitMemberInspection(FormationTraitMemberView member)
        {
            if (formationInspectedTag == null) return;
            bool wasOpen = IsFormationTraitMemberInspected(member);
            CloseFormationInspection();
            if (!wasOpen) OpenFormationInspection(member.CardId, member.Instance, fromTrait: true);
        }

        void OpenFormationInspection(string id, int instance, bool fromTrait = false)
        {
            CloseFormationRouteDetails();
            if (!fromTrait) CloseFormationTraitDetails();
            CancelFormationEquipmentInteraction();
            CloseFormationEquipmentDetails();
            formationInspectionCard = id;
            formationInspectedInstance = instance;
            formationInspectionFromTrait = fromTrait;
        }

        static Rect FormationInspectionEquipmentSlot(Rect panel, int index) =>
            new Rect(panel.x + 61 + index * 39, panel.y + InspectionEquipmentTop, InspectionEquipmentSize, InspectionEquipmentSize);

        internal bool TryFormationInspectedEquipmentSlot(int itemInstance, out Rect slot)
        {
            slot = default;
            if (!FormationInspectionAvailable || formationInspectedInstance <= 0) return false;
            var equipment = Campaign.Equipment(formationInspectedInstance);
            for (int i = 0; i < equipment.Count; i++)
            {
                if (equipment[i].Instance != itemInstance) continue;
                slot = FormationInspectionEquipmentSlot(FormationInspectionRect, i);
                return true;
            }
            return false;
        }

        string FormationInspectionSkill(FormationCampaignRules.UnitDefinition spec) => spec.Id switch
        {
            "TAL" when Campaign.TalulahCost == 4 =>
                "焚城：半径2.5内至多6人，3段各280%攻击力法伤；6秒灼烧，每秒35%。强化后4段并获得20%最大生命护盾8秒。",
            "TAL" when Campaign.TalulahCost == 5 =>
                "火雨：常规至多8人，6段各200%攻击力法伤；8秒每秒40%攻击法伤。三星五费：全敌6段各2500%攻击真伤，保留灼烧，首次施法免伤，整合三星奖励整局一次。",
            _ => FormationAssaultTuning.Describe(spec.Id, spec.Effect, PvpModeActive)
        };

        void DrawInspectionStat(float x, float y, string label, string value)
        {
            OperationsLabel(new Rect(x, y, 40, 22), label, 12, FormationHudChrome.MutedText);
            OperationsLabel(new Rect(x + 40, y, 69, 22), value, 15, FormationHudChrome.IvoryText, true);
        }

        void DrawFormationInspection()
        {
            if (!FormationInspectionAvailable) return;
            string card = formationInspectionCard;
            var spec = FormationCampaignRules.Find(card);
            var piece = Shop.Bench.FirstOrDefault(entry => entry.Instance == formationInspectedInstance);
            var actor = piece == null ? null : Model.Units.FirstOrDefault(unit => unit.Instance == piece.Instance);
            var r = FormationInspectionRect;
            int star = piece?.Star ?? 1;
            int cost = Shop.Definition(card).Cost;
            Color feeColor = FormationHudChrome.FeeColor(cost);

            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("unit-inspect-bezel", 378, 414, 4f, 14f, 4f, 14f);
                FormationHudChrome.DrawTinted(r, bezel, Color.white);
                Fill(new Rect(r.x + 1, r.y + 4, 3, r.height - 8), feeColor);
            }
            string location = piece == null ? "未拥有" : actor == null ? "备战席" : "已上阵";
            OperationsLabel(new Rect(r.x + 14, r.y + 8, r.width - 60, 22), $"{location} · {cost}费 · {spec.Role}", 13, feeColor, true);
            int nameSize = spec.Name.Length <= 10 ? 21 : 18;
            float starsWidth = piece == null ? 0 : piece.Star * 17 + 4;
            float nameWidth = Mathf.Min(r.width - 28 - starsWidth, spec.Name.Length * nameSize + 6);
            OperationsLabel(new Rect(r.x + 14, r.y + 29, nameWidth, 30), spec.Name, nameSize, FormationHudChrome.IvoryText, true);
            if (piece != null)
                OperationsLabel(new Rect(r.x + 14 + nameWidth, r.y + 30, starsWidth, 28), new string('★', piece.Star), 16, FormationHudChrome.WarmGold, true);
            if (FormationDetailClosePressed(r, "关闭"))
            { CloseFormationInspection(); return; }
            OperationsLabel(new Rect(r.x + 14, r.y + 59, r.width - 28, 21),
                string.Join(" / ", spec.Factions.Concat(spec.Styles)), 13, FormationHudChrome.TechCyan);
            FormationHudChrome.DrawDivider(r.x + 14, r.y + 83, r.width - 28);

            var portrait = new Rect(r.x + 14, r.y + 91, 86, 74);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(portrait, FormationHudChrome.BenchOccupiedBackdrop(cost, 172, 148), Color.white);
            DrawFormationPortrait(portrait, card);
            string hp = (actor?.MaxHealth ?? FormationCampaignRules.BaseHealthAtStar(spec, star, Campaign.TalulahCost)).ToString("0");
            bool riftbeast = spec.Id == "B22";
            float growthAttack = riftbeast ? Campaign.RiftbeastGrowthLayers * FormationBattleModel.RiftbeastAttackPerLayer : 0f;
            float baseAttack=spec.Id=="TAL"?(Campaign.TalulahCost==5?FormationBalanceV09.Towards(560,500):Campaign.TalulahCost==4?310:190):spec.Attack;
            bool finalFive=FormationCampaignRules.IsThreeStarFiveCost(spec,star,Campaign.TalulahCost);
            string attack = (actor?.Attack ?? baseAttack * FormationCampaignRules.AttackStarMultiplier(spec,star,Campaign.TalulahCost) * (1 + growthAttack)).ToString("0");
            string armor = (actor?.Armor ?? (spec.Id=="TAL"?(Campaign.TalulahCost==5?26:Campaign.TalulahCost==4?18:12):spec.Armor)+(finalFive?50:0)).ToString("0");
            string resist = (actor?.MagicResistance ?? Mathf.Min(80,(spec.Id=="TAL"?(Campaign.TalulahCost==5?40:Campaign.TalulahCost==4?30:25):spec.MagicResistance)+(finalFive?30:0))).ToString("0");
            DrawInspectionStat(r.x + 115, r.y + 90, "生命", hp);
            DrawInspectionStat(r.x + 228, r.y + 90, "攻击", attack);
            DrawInspectionStat(r.x + 115, r.y + 114, "护甲", armor);
            DrawInspectionStat(r.x + 228, r.y + 114, "法抗", resist);
            OperationsLabel(new Rect(r.x + 115, r.y + 138, r.width - 129, 23), spec.RequiredSP <= 0 ? spec.Recovery :
                $"技力 {actor?.SkillCharge ?? spec.InitialSP:0.#}/{actor?.SkillRequired ?? spec.RequiredSP:0.#} · {spec.Recovery}回复",
                12, FormationHudChrome.WarmGold);
            var equipped = piece == null ? null : Campaign.Equipment(piece.Instance);
            float offset = InspectionEquipmentTop;
            if (piece != null)
            {
                OperationsLabel(new Rect(r.x + 14, r.y + offset, 42, InspectionEquipmentSize), "装备", 13, FormationHudChrome.MutedText, true);
                for (int i = 0; i < 3; i++)
                {
                    var slot = FormationInspectionEquipmentSlot(r, i);
                    var item = i < equipped.Count ? equipped[i] : null;
                    DrawEquippedItemSlot(slot, item, item != null && item.Instance == FormationInspectedItemId, onPaper: false);
                    if (item != null && TraitHit(slot, item.Name))
                        ToggleFormationEquipmentDetails(item.Instance, slot);
                }
                if (riftbeast)
                    OperationsLabel(new Rect(r.x + 188, r.y + offset, r.width - 202, InspectionEquipmentSize),
                        $"成长 {Campaign.RiftbeastGrowthLayers}/12 · 攻击 +{growthAttack:P0}", 12, FormationHudChrome.TechCyan);
                offset += InspectionEquipmentSize + 10;
            }
            var area = new Rect(r.x + 14, r.y + offset, r.width - 28, r.height - offset - 10);
            FormationHudChrome.DrawDivider(area.x, area.y - 4, area.width);
            var style = new GUIStyle(approvedShop.LoopText(14, TextAnchor.UpperLeft, FormationHudChrome.IvoryText)){wordWrap=true,richText=true};
            var hero=FormationBalanceV09.Heroes.FirstOrDefault(entry=>entry.Id==Campaign.HeroAugment&&entry.Extra==spec.Id);
            string skill = FormationInspectionSkill(spec);
            int end = skill.IndexOf('：');
            if (end > 0 && end <= 8 && skill.IndexOfAny(new[] {'。', '，', '；'}, 0, end) < 0)
                skill = "<b><color=#" + ColorUtility.ToHtmlStringRGB(FormationHudChrome.WarmGoldLight) + ">" +
                    skill.Substring(0, end + 1) + "</color></b>" + skill.Substring(end + 1);
            var description = new GUIContent(skill+(hero==null?"":"\n\n专属战备 · "+hero.Name+"\n"+hero.Effect));
            float bodyWidth = area.width - 18;
            float moduleHeight = piece != null && Campaign.HasTrait(piece, "蒸汽") ? 46 : 0;
            float bodyHeight = Mathf.Max(area.height, moduleHeight + style.CalcHeight(description, bodyWidth) + 2);
            formationInspectionScroll = ApprovedUi.BeginDragScrollView(area, formationInspectionScroll,
                new Rect(0, 0, bodyWidth, bodyHeight));
            if (moduleHeight > 0)
            {
                int tier = Campaign.TraitCount("蒸汽");
                OperationsLabel(new Rect(0, 0, bodyWidth, 19), "机甲模块", 12, FormationHudChrome.WarmGold, true);
                string[] modules = { "蒸汽重拳", "高压护甲", "过载炉芯", "肩炮" };
                float step = bodyWidth / modules.Length;
                for (int index = 0; index < modules.Length; index++)
                    OperationsLabel(new Rect(index * step, 20, step, 21), modules[index], 12,
                        tier >= Mathf.Min(index + 1, 3) ? FormationHudChrome.TechCyan : FormationHudChrome.DimText, true);
            }
            GUI.Label(new Rect(0, moduleHeight, bodyWidth, bodyHeight - moduleHeight), description, style);
            GUI.EndScrollView();
        }
    }
}
