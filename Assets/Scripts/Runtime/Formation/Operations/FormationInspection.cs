using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float InspectionWidth = 300, InspectionHeight = 224, TraitInspectionHeight = 338;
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
                    return new Rect(anchor.xMax + 9, FormationStrategyHistoryAnchor.yMax + 8, InspectionWidth, TraitInspectionHeight);

                float x = anchor.center.x > 640 ? anchor.xMin - InspectionWidth - 9 : anchor.xMax + 9;
                float y = anchor.yMin >= FormationExperienceRect.yMin - 2 ? anchor.yMin - InspectionHeight - 9 : anchor.yMin + 4;
                return new Rect(Mathf.Clamp(x, 170, 1261 - InspectionWidth),
                    Mathf.Clamp(y, MarketVisible ? FormationMarketRect.yMax + 7 : 87,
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
            new Rect(panel.x + 52 + index * 30, panel.y + 139, 26, 26);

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
            "B21" => spec.Effect,
            _ => spec.Effect
        };

        void DrawInspectionStat(float x, float y, string label, string value)
        {
            OperationsLabel(new Rect(x, y, 31, 17), label, 11, FormationPrint.Muted);
            OperationsLabel(new Rect(x + 31, y, 60, 17), value, 14, FormationPrint.Ink, true);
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

            FormationPrint.Panel(r);
            Fill(new Rect(r.x, r.y, 3, r.height), FormationPrint.Red);
            string location = piece == null ? "未拥有 · 一星资料" : actor == null ? "备战席" : "已上阵";
            int cost = Shop.Definition(card).Cost;
            OperationsLabel(new Rect(r.x + 11, r.y + 6, 244, 17), $"{location} · {cost}费 · {spec.Role}", 11, FormationPrint.Muted);
            int nameSize = spec.Name.Length <= 10 ? 18 : 15;
            float nameWidth = piece == null ? 245 : Mathf.Min(245 - piece.Star * 16, spec.Name.Length * nameSize + 6);
            FormationPrint.Text(new Rect(r.x + 11, r.y + 22, nameWidth, 26), spec.Name, nameSize, FormationPrint.Ink, true);
            if (piece != null)
                OperationsLabel(new Rect(r.x + 11 + nameWidth, r.y + 23, 52, 25), new string('★', piece.Star), 14, FormationPrint.Red, true);
            if (FormationPrint.Action(new Rect(r.xMax - 31, r.y + 7, 23, 23), "×", 17, FormationPrint.Blue, true, TextAnchor.MiddleCenter))
            { CloseFormationInspection(); return; }
            OperationsLabel(new Rect(r.x + 11, r.y + 49, 275, 17),
                string.Join(" / ", spec.Factions.Concat(spec.Styles)), 11, FormationPrint.Blue);
            FormationPrint.RuleLine(r.x + 11, r.y + 69, r.width - 22);

            var portrait = new Rect(r.x + 11, r.y + 76, 62, 55);
            Fill(portrait, FormationPrint.Paper);
            DrawFormationPortrait(portrait, card);
            ApprovedUi.Border(portrait, FormationPrint.Rule);
            string hp = (actor?.MaxHealth ?? FormationCampaignRules.BaseHealthAtStar(spec, star, Campaign.TalulahCost)).ToString("0");
            bool riftbeast = spec.Id == "B22";
            float growthAttack = riftbeast ? Campaign.RiftbeastGrowthLayers * FormationBattleModel.RiftbeastAttackPerLayer : 0f;
            float baseAttack=spec.Id=="TAL"?(Campaign.TalulahCost==5?FormationBalanceV09.Towards(560,500):Campaign.TalulahCost==4?310:190):spec.Attack;
            bool finalFive=FormationCampaignRules.IsThreeStarFiveCost(spec,star,Campaign.TalulahCost);
            string attack = (actor?.Attack ?? baseAttack * FormationCampaignRules.AttackStarMultiplier(spec,star,Campaign.TalulahCost) * (1 + growthAttack)).ToString("0");
            string armor = (actor?.Armor ?? (spec.Id=="TAL"?(Campaign.TalulahCost==5?26:Campaign.TalulahCost==4?18:12):spec.Armor)+(finalFive?50:0)).ToString("0");
            string resist = (actor?.MagicResistance ?? Mathf.Min(80,(spec.Id=="TAL"?(Campaign.TalulahCost==5?40:Campaign.TalulahCost==4?30:25):spec.MagicResistance)+(finalFive?30:0))).ToString("0");
            DrawInspectionStat(r.x + 83, r.y + 75, "生命", hp);
            DrawInspectionStat(r.x + 180, r.y + 75, "攻击", attack);
            DrawInspectionStat(r.x + 83, r.y + 94, "护甲", armor);
            DrawInspectionStat(r.x + 180, r.y + 94, "法抗", resist);
            OperationsLabel(new Rect(r.x + 83, r.y + 113, 203, 17), spec.RequiredSP <= 0 ? spec.Recovery :
                $"技力 {actor?.SkillCharge ?? spec.InitialSP:0.#}/{actor?.SkillRequired ?? spec.RequiredSP:0.#} · {spec.Recovery}回复",
                11, FormationPrint.Blue);
            var equipped = piece == null ? null : Campaign.Equipment(piece.Instance);
            float offset = 139;
            if (piece != null)
            {
                OperationsLabel(new Rect(r.x + 11, r.y + offset, 40, 26), "装备", 11, FormationPrint.Blue);
                for (int i = 0; i < 3; i++)
                {
                    var slot = FormationInspectionEquipmentSlot(r, i);
                    var item = i < equipped.Count ? equipped[i] : null;
                    DrawEquippedItemSlot(slot, item, item != null && item.Instance == FormationInspectedItemId, onPaper: true);
                    if (item != null && TraitHit(slot, "查看 " + item.Name))
                        ToggleFormationEquipmentDetails(item.Instance, slot);
                }
                if (riftbeast)
                    OperationsLabel(new Rect(r.x + 148, r.y + offset, 139, 26),
                        $"成长 {Campaign.RiftbeastGrowthLayers}/12 · 攻击 +{growthAttack:P0}", 11, FormationPrint.Blue);
                offset += 32;
            }
            var area = new Rect(r.x + 11, r.y + offset, r.width - 22, r.height - offset - 8);
            FormationPrint.RuleLine(area.x, area.y - 3, area.width);
            var style = new GUIStyle(approvedShop.LoopText(12, TextAnchor.UpperLeft, FormationPrint.Ink)){wordWrap=true,richText=true};
            var hero=FormationBalanceV09.Heroes.FirstOrDefault(entry=>entry.Id==Campaign.HeroAugment&&entry.Extra==spec.Id);
            string skill = FormationInspectionSkill(spec);
            int end = skill.IndexOf('：');
            if (end > 0 && end <= 8 && skill.IndexOfAny(new[] {'。', '，', '；'}, 0, end) < 0)
                skill = "<b><color=#" + ColorUtility.ToHtmlStringRGB(FormationPrint.Red) + ">" +
                    skill.Substring(0, end + 1) + "</color></b>" + skill.Substring(end + 1);
            var description = new GUIContent(skill+(hero==null?"":"\n\n专属战备 · "+hero.Name+"\n"+hero.Effect));
            float bodyWidth = area.width - 18;
            float moduleHeight = piece != null && Campaign.HasTrait(piece, "蒸汽") ? 38 : 0;
            float bodyHeight = Mathf.Max(area.height, moduleHeight + style.CalcHeight(description, bodyWidth) + 2);
            formationInspectionScroll = ApprovedUi.BeginDragScrollView(area, formationInspectionScroll,
                new Rect(0, 0, bodyWidth, bodyHeight));
            if (moduleHeight > 0)
            {
                int tier = Campaign.TraitCount("蒸汽");
                OperationsLabel(new Rect(0, 0, bodyWidth, 16), "机甲模块 · 独立栏，不占装备格", 10, FormationPrint.Muted);
                string[] modules = { "蒸汽重拳", "高压护甲", "过载炉芯", "肩炮" };
                float step = bodyWidth / modules.Length;
                for (int index = 0; index < modules.Length; index++)
                    OperationsLabel(new Rect(index * step, 16, step, 19), modules[index], 10,
                        tier >= Mathf.Min(index + 1, 3) ? FormationPrint.Blue : FormationPrint.Muted);
            }
            GUI.Label(new Rect(0, moduleHeight, bodyWidth, bodyHeight - moduleHeight), description, style);
            GUI.EndScrollView();
        }
    }
}
