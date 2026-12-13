using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal static readonly Rect FormationTitleCompendiumButtonRect = new Rect(55, 443, 235, 49);
        const FormationCompendiumDiscoveryState MinimumCompendiumDisplayState = FormationCompendiumDiscoveryState.Acquired;
        static readonly string[] CompendiumTabs = { "角色", "羁绊", "装备", "战略战备", "战略预案" };
        static readonly string[] CompendiumOwnershipLabels = { "全部", "已获取", "未获取" };
        static readonly Color CompendiumWash = new Color32(219, 202, 169, 255);
        static readonly Color CompendiumHover = new Color32(231, 211, 172, 255);
        static readonly Color CompendiumGray = new Color32(211, 211, 205, 255);
        static readonly Color CompendiumGrayInk = new Color32(84, 84, 79, 255);
        static readonly Color[] CompendiumStrategyColors =
        {
            new Color32(153, 103, 47, 255), new Color32(98, 117, 131, 255),
            new Color32(162, 116, 43, 255), new Color32(126, 76, 129, 255)
        };
        static readonly Color[] CompendiumPlanColors =
        {
            new Color32(158, 112, 51, 255), new Color32(140, 83, 56, 255), new Color32(82, 115, 91, 255),
            new Color32(110, 98, 78, 255), new Color32(63, 101, 130, 255), new Color32(103, 78, 119, 255)
        };
        static readonly Rect CompendiumIndex = new Rect(55, 185, 700, 480);
        static readonly Rect CompendiumDetail = new Rect(776, 164, 449, 501);
        enum CompendiumOwnership { All, Acquired, Missing }

        FormationCompendiumSection formationCompendiumTab;
        FormationCompendiumEntry[] compendiumEntries = Array.Empty<FormationCompendiumEntry>();
        FormationCompendiumEntry compendiumSelected;
        string[] compendiumFilters = Array.Empty<string>();
        string compendiumFilter, compendiumQuery = string.Empty;
        Vector2 compendiumIndexScroll, compendiumDetailScroll;
        GUIStyle compendiumSearchStyle;
        CompendiumLocation? compendiumPrevious;
        CompendiumOwnership compendiumOwnership;
        int compendiumTalulahCost;
        const int CompendiumMembersPerRow = 5;

        readonly struct CompendiumLocation
        {
            internal readonly FormationCompendiumEntry Entry;
            internal readonly string Filter, Query;
            internal readonly Vector2 IndexScroll, DetailScroll;
            internal readonly int TalulahCost;
            internal readonly CompendiumOwnership Ownership;

            internal CompendiumLocation(FormationCompendiumEntry entry, string filter, string query,
                Vector2 indexScroll, Vector2 detailScroll, int talulahCost, CompendiumOwnership ownership)
            {
                Entry = entry;
                Filter = filter;
                Query = query;
                IndexScroll = indexScroll;
                DetailScroll = detailScroll;
                TalulahCost = talulahCost;
                Ownership = ownership;
            }
        }

        void OpenFormationCompendium()
        {
            compendiumPrevious = null;
            SelectFormationCompendiumTab(FormationCompendiumSection.Characters);
            formationStartPage = FormationStartPage.Compendium;
        }

        void CloseFormationCompendium()
        {
            ReleaseCompendiumArtwork();
            formationStartPage = FormationStartPage.Title;
        }

        void SelectFormationCompendiumTab(FormationCompendiumSection section)
        {
            formationCompendiumTab = section;
            compendiumFilter = null;
            compendiumQuery = string.Empty;
            compendiumOwnership = CompendiumOwnership.All;
            compendiumFilters = FormationCompendiumCatalog.For(section).Select(entry => entry.Filter)
                .Where(filter => !string.IsNullOrEmpty(filter)).Distinct().ToArray();
            RefreshCompendiumIndex();
        }

        void RefreshCompendiumIndex(string selectedId = null)
        {
            string query = compendiumQuery.Trim();
            compendiumEntries = FormationCompendiumCatalog.For(formationCompendiumTab)
                .Where(entry => MatchesCompendiumFilter(entry, query))
                .ToArray();
            compendiumIndexScroll = Vector2.zero;
            SelectCompendiumEntry(compendiumEntries.FirstOrDefault(entry => entry.Id == selectedId) ??
                compendiumEntries.FirstOrDefault());
        }

        void SelectCompendiumEntry(FormationCompendiumEntry entry)
        {
            compendiumSelected = entry;
            compendiumDetailScroll = Vector2.zero;
            compendiumTalulahCost = 3;
        }

        FormationCompendiumDiscoveryState CompendiumDiscovery(FormationCompendiumEntry entry)
        {
            // Preview collection states without recording acquisitions in the player's save.
            var state = GetFormationCompendiumDiscovery(entry.Section, entry.Id);
            return state < MinimumCompendiumDisplayState ? MinimumCompendiumDisplayState : state;
        }

        bool MatchesCompendiumFilter(FormationCompendiumEntry entry, string query)
        {
            if (compendiumFilter != null && entry.Filter != compendiumFilter) return false;
            var state = CompendiumDiscovery(entry);
            return MatchesCompendiumOwnership(state) &&
                (query.Length == 0 || state != FormationCompendiumDiscoveryState.Unknown && entry.Matches(query));
        }

        bool MatchesCompendiumOwnership(FormationCompendiumDiscoveryState state) => compendiumOwnership switch
        {
            CompendiumOwnership.Acquired => state == FormationCompendiumDiscoveryState.Acquired,
            CompendiumOwnership.Missing => state != FormationCompendiumDiscoveryState.Acquired,
            _ => true
        };

        void FollowCompendiumLink(FormationCompendiumEntry next)
        {
            if (next == null || next == compendiumSelected) return;
            compendiumPrevious = new CompendiumLocation(compendiumSelected, compendiumFilter,
                compendiumQuery, compendiumIndexScroll, compendiumDetailScroll, compendiumTalulahCost, compendiumOwnership);
            GUI.FocusControl(null);
            SelectFormationCompendiumTab(next.Section);
            RefreshCompendiumIndex(next.Id);
            var (columns, rowHeight) = CompendiumGrid(next.Section);
            int row = Array.IndexOf(compendiumEntries, compendiumSelected) / columns;
            compendiumIndexScroll.y = Mathf.Max(0, row * rowHeight + rowHeight - CompendiumIndex.height);
        }

        void ReturnToCompendiumEntry()
        {
            if (compendiumPrevious is not { } previous) return;
            compendiumPrevious = null;
            SelectFormationCompendiumTab(previous.Entry.Section);
            compendiumFilter = previous.Filter;
            compendiumQuery = previous.Query;
            compendiumOwnership = previous.Ownership;
            RefreshCompendiumIndex(previous.Entry.Id);
            compendiumIndexScroll = previous.IndexScroll;
            compendiumDetailScroll = previous.DetailScroll;
            compendiumTalulahCost = previous.TalulahCost;
        }

        void DrawFormationCompendium()
        {
            FormationPrint.Page();
            if (FormationPrint.Action(new Rect(55, 17, 132, 44), "‹  返回开始", 17, FormationPrint.Ink))
            {
                GUI.FocusControl(null);
                CloseFormationCompendium();
                return;
            }
            FormationPrint.Text(new Rect(199, 12, 200, 54), "图鉴", 36, FormationPrint.Ink, true);
            if (compendiumPrevious.HasValue &&
                FormationPrint.Action(new Rect(973, 18, 252, 42), "‹  返回上条记录", 16, FormationPrint.Blue,
                    align: TextAnchor.MiddleRight))
                ReturnToCompendiumEntry();
            FormationPrint.RuleLine(55, 65, 1170, 2);
            FormationPrint.RuleLine(55, 69, 1170);

            for (int i = 0; i < CompendiumTabs.Length; i++)
            {
                var section = (FormationCompendiumSection)i;
                var tab = new Rect(55 + i * 142, 78, 128, 39);
                if (CompendiumButton(tab, CompendiumTabs[i], section == formationCompendiumTab, 18))
                {
                    GUI.FocusControl(null);
                    compendiumPrevious = null;
                    SelectFormationCompendiumTab(section);
                }
            }

            DrawCompendiumFilters();
            DrawCompendiumIndex();
            DrawCompendiumDetail();
        }

        void DrawCompendiumFilters()
        {
            float step = Mathf.Min(77, 698f / (compendiumFilters.Length + 1));
            for (int i = 0; i <= compendiumFilters.Length; i++)
            {
                string filter = i == 0 ? null : compendiumFilters[i - 1];
                if (CompendiumButton(new Rect(55 + i * step, 125, step - 4, 29), filter ?? "全部",
                    filter == compendiumFilter, 14))
                {
                    compendiumFilter = filter;
                    RefreshCompendiumIndex(compendiumSelected?.Id);
                }
            }

            var search = new Rect(776, 84, 449, 32);
            FormationPrint.Panel(search);
            FormationPrint.Text(new Rect(search.x + 10, search.y, 54, search.height), "搜索", 15, FormationPrint.Blue, true);
            if (compendiumSearchStyle == null)
            {
                compendiumSearchStyle = ApprovedUi.Text(null, 16, TextAnchor.MiddleLeft, FormationPrint.Ink);
                compendiumSearchStyle.padding = new RectOffset(3, 3, 0, 0);
                compendiumSearchStyle.hover.textColor = FormationPrint.Ink;
                compendiumSearchStyle.active.textColor = FormationPrint.Ink;
                compendiumSearchStyle.focused.textColor = FormationPrint.Ink;
            }
            GUI.SetNextControlName("FormationCompendiumSearch");
            string next = GUI.TextField(new Rect(search.x + 59, search.y + 1, search.width - 102, search.height - 2),
                compendiumQuery, 40, compendiumSearchStyle);
            if (compendiumQuery.Length != 0 &&
                FormationPrint.Action(new Rect(search.xMax - 40, search.y, 31, search.height), "×", 20,
                    FormationPrint.Red, align: TextAnchor.MiddleCenter))
            {
                next = string.Empty;
                GUI.FocusControl("FormationCompendiumSearch");
            }
            if (next != compendiumQuery)
            {
                compendiumQuery = next;
                RefreshCompendiumIndex(compendiumSelected?.Id);
            }
            for (int i = 0; i < CompendiumOwnershipLabels.Length; i++)
            {
                if (!CompendiumButton(new Rect(776 + i * 96, 125, 89, 29), CompendiumOwnershipLabels[i],
                    (int)compendiumOwnership == i, 14)) continue;
                compendiumOwnership = (CompendiumOwnership)i;
                RefreshCompendiumIndex(compendiumSelected?.Id);
            }
            var catalog = FormationCompendiumCatalog.For(formationCompendiumTab);
            int acquired = catalog.Count(entry => CompendiumDiscovery(entry) == FormationCompendiumDiscoveryState.Acquired);
            FormationPrint.Text(new Rect(55, 157, 700, 24), $"显示  {compendiumEntries.Length}  ·  已获取  {acquired} / {catalog.Count}",
                14, FormationPrint.Muted);
            FormationPrint.RuleLine(55, 179, 698);
        }

        static (int columns, int rowHeight) CompendiumGrid(FormationCompendiumSection section) => section switch
        {
            FormationCompendiumSection.Characters => (5, 113),
            FormationCompendiumSection.Equipment => (4, 75),
            _ => (3, 75)
        };

        void DrawCompendiumIndex()
        {
            if (compendiumEntries.Length == 0)
            {
                FormationPrint.Text(new Rect(55, 236, 680, 56), "没有找到符合条件的条目", 21, FormationPrint.Muted,
                    align: TextAnchor.MiddleCenter);
                return;
            }

            var (columns, rowHeight) = CompendiumGrid(formationCompendiumTab);
            int rows = (compendiumEntries.Length + columns - 1) / columns;
            float width = CompendiumIndex.width - 17;
            float step = width / columns;
            compendiumIndexScroll = BeginGuideBookScroll(CompendiumIndex, compendiumIndexScroll,
                new Rect(0, 0, width, rows * rowHeight), dragBody: false);
            for (int i = 0; i < compendiumEntries.Length; i++)
            {
                var entry = compendiumEntries[i];
                var tile = new Rect(i % columns * step, i / columns * rowHeight, step - 7, rowHeight - 7);
                if (DrawCompendiumTile(tile, entry)) SelectCompendiumEntry(entry);
            }
            GUI.EndScrollView();
        }

        bool DrawCompendiumTile(Rect tile, FormationCompendiumEntry entry)
        {
            if (Event.current.type == EventType.Repaint &&
                (tile.yMax <= compendiumIndexScroll.y || tile.yMin >= compendiumIndexScroll.y + CompendiumIndex.height))
                return GUI.Button(tile, GUIContent.none, GUIStyle.none);

            var state = CompendiumDiscovery(entry);
            var color = CompendiumColor(entry);
            DrawCompendiumEntrySurface(tile, state, color, entry == compendiumSelected);
            if (state == FormationCompendiumDiscoveryState.Unknown)
            {
                DrawCompendiumPlaceholder(tile, entry, color);
                return GUI.Button(tile, GUIContent.none, GUIStyle.none);
            }

            var ink = state == FormationCompendiumDiscoveryState.Seen ? CompendiumGrayInk : FormationPrint.Ink;
            if (entry.Section == FormationCompendiumSection.Characters)
            {
                Fill(new Rect(tile.x + 5, tile.y + 5, 31, 20), state == FormationCompendiumDiscoveryState.Seen ? ink : color);
                FormationPrint.Text(new Rect(tile.x + 5, tile.y + 5, 31, 20), entry.Filter,
                    12, FormationPrint.PanelPaper, true, TextAnchor.MiddleCenter);
                DrawCompendiumPortrait(new Rect(tile.x + 19, tile.y + 6, tile.width - 33, tile.height - 31), entry.Unit.CardId, state);
                FormationPrint.Text(new Rect(tile.x + 2, tile.yMax - 26, tile.width - 4, 24), entry.Name,
                    entry.Name.Length > 8 ? 12 : 14, ink, true, TextAnchor.MiddleCenter);
            }
            else
            {
                var icon = new Rect(tile.x + 8, tile.y + 12, 39, 39);
                DrawCompendiumIcon(icon, entry, state);
                float x = icon.xMax + 7;
                bool strategy = entry.Section is FormationCompendiumSection.Augments or FormationCompendiumSection.Preplans;
                var nameRect = new Rect(x, strategy ? tile.y + 3 : tile.y + 5, tile.xMax - x - 5, strategy ? tile.height - 6 : 34);
                FormationPrint.Text(nameRect, entry.Name, entry.Name.Length > 7 ? 13 : 16, ink, true, wrap: true);
                if (!strategy)
                    FormationPrint.Text(new Rect(x, tile.y + 36, tile.xMax - x - 3, 26),
                        entry.Section == FormationCompendiumSection.Traits ? entry.Caption : entry.Filter, 12, ink,
                        align: TextAnchor.UpperLeft, wrap: true);
            }
            return GUI.Button(tile, GUIContent.none, GUIStyle.none);
        }

        void DrawCompendiumDetail()
        {
            FormationPrint.Panel(CompendiumDetail);
            if (compendiumSelected == null) return;
            var entry = compendiumSelected;
            var state = CompendiumDiscovery(entry);
            var color = CompendiumColor(entry);
            var stateInk = state == FormationCompendiumDiscoveryState.Seen ? CompendiumGrayInk : color;
            Fill(new Rect(CompendiumDetail.x, CompendiumDetail.y, 4, CompendiumDetail.height), stateInk);
            float x = CompendiumDetail.x + 17;
            float width = CompendiumDetail.width - 34;
            float y = CompendiumDetail.y + 15;
            if (state == FormationCompendiumDiscoveryState.Unknown)
            {
                DrawCompendiumUnknownDetail(entry, color, new Rect(x, y, width, 86));
                return;
            }
            Fill(new Rect(x, y, width, 79), state == FormationCompendiumDiscoveryState.Seen
                ? CompendiumGray : Color.Lerp(FormationPrint.PanelPaper, color, .22f));
            DrawCompendiumIcon(new Rect(x + 3, y + 3, 73, 73), entry, state);
            string subtitle = entry.Section switch
            {
                FormationCompendiumSection.Characters => $"{(entry.Id == "TAL" ? compendiumTalulahCost : entry.Unit.Cost)}费  /  {entry.Unit.Role}",
                FormationCompendiumSection.Traits => entry.Filter + "羁绊",
                FormationCompendiumSection.Equipment => entry.Filter,
                _ => entry.Caption
            };
            string status = state == FormationCompendiumDiscoveryState.Seen ? "未获取" : "已获取";
            FormationPrint.Text(new Rect(x + 92, y + 3, width - 99, 25), subtitle + "  ·  " + status, 14, stateInk, true);
            FormationPrint.Text(new Rect(x + 92, y + 29, width - 92, 43), entry.Name, 27, FormationPrint.Ink, true);
            FormationPrint.RuleLine(x, y + 86, width);

            var viewport = new Rect(x, y + 97, width, CompendiumDetail.yMax - y - 107);
            var traits = entry.Unit?.Factions.Concat(entry.Unit.Styles)
                .Select(id => FormationCompendiumCatalog.Find(FormationCompendiumSection.Traits, id))
                .Where(trait => trait != null).ToArray();
            var members = entry.Section == FormationCompendiumSection.Traits ? FormationCompendiumCatalog.Members(entry.Id) :
                Array.Empty<FormationCompendiumEntry>();
            var related = CompendiumRelatedEntry(entry);
            string description = CompendiumDescription(entry);
            float bodyWidth = viewport.width - 18;
            float textHeight = Mathf.Max(31, FormationPrint.WrappedTextHeight(description, 17, bodyWidth) + 8);
            int memberRows = (members.Count + CompendiumMembersPerRow - 1) / CompendiumMembersPerRow;
            float factsHeight = entry.Section switch
            {
                FormationCompendiumSection.Characters => (entry.Id == "TAL" ? 113 : 80) + 32 * (((traits?.Length ?? 0) + 2) / 3),
                FormationCompendiumSection.Traits => 53,
                FormationCompendiumSection.Augments => 32,
                _ => 0
            };
            float total = factsHeight + 29 + textHeight + (entry.Ingredients.Count > 0 ? 79 : 0)
                + (members.Count > 0 ? 34 + 74 * memberRows : 0) + (related == null ? 0 : 37);
            compendiumDetailScroll = BeginGuideBookScroll(viewport, compendiumDetailScroll,
                new Rect(0, 0, bodyWidth, total), dragBody: false);

            FormationCompendiumEntry linked = null;
            if (entry.Unit != null) linked = DrawCompendiumCharacter(entry, traits, bodyWidth);
            else if (entry.Section == FormationCompendiumSection.Traits) DrawCompendiumThresholds(entry, bodyWidth);
            else if (entry.Section == FormationCompendiumSection.Augments)
                DrawCompendiumAugmentAvailability(entry, related, bodyWidth);

            float position = factsHeight;
            if (entry.Ingredients.Count > 0)
                linked = DrawCompendiumIngredients(entry, bodyWidth, ref position) ?? linked;
            if (members.Count > 0)
            {
                linked = DrawCompendiumMembers(members, bodyWidth, position) ?? linked;
                position += 34 + 74 * memberRows;
            }
            if (related != null)
            {
                string label = CompendiumTabs[(int)related.Section];
                bool known = CompendiumDiscovery(related) != FormationCompendiumDiscoveryState.Unknown;
                if (CompendiumButton(new Rect(0, position, bodyWidth, 29),
                    known ? $"查看{label}  ·  {related.Name}  ›" : $"{label}尚未发现  ›", false, 14))
                    linked = related;
                position += 37;
            }

            var effect = new Rect(0, position, bodyWidth, 24);
            CompendiumHeading(effect, entry.Unit == null ? "效果" : "技能");
            FormationPrint.Text(new Rect(0, effect.yMax + 5, bodyWidth, textHeight), description,
                17, FormationPrint.Ink, align: TextAnchor.UpperLeft, wrap: true);
            GUI.EndScrollView();
            FollowCompendiumLink(linked);
        }

        static void DrawCompendiumAugmentAvailability(FormationCompendiumEntry entry, FormationCompendiumEntry hero, float width)
        {
            var planes = entry.Record.Planes.Where(plane => plane != 1 || hero == null || hero.Unit.Cost < 3);
            string requirement = hero == null ? "" : "  ·  需已拥有对应角色";
            FormationPrint.Text(new Rect(0, 0, width, 25),
                $"{entry.Filter}档  ·  第 {string.Join(" / ", planes)} 位面{requirement}", 15, FormationPrint.Blue, true);
        }

        FormationCompendiumEntry DrawCompendiumCharacter(FormationCompendiumEntry entry, FormationCompendiumEntry[] traits, float width)
        {
            var unit = entry.Unit;
            int cost = unit.Cost;
            float y = 0;
            if (entry.Id == "TAL")
            {
                for (int fee = 3; fee <= 5; fee++)
                    if (CompendiumButton(new Rect((fee - 3) * 78, 0, 71, 27), $"{fee}费形态", fee == compendiumTalulahCost, 14))
                        compendiumTalulahCost = fee;
                cost = compendiumTalulahCost;
                y = 33;
            }

            CompendiumHeading(new Rect(0, y, width, 19), "一星基础面板");
            var (attack, armor, resistance) = entry.Id == "TAL" && cost > 3
                ? cost == 5 ? (FormationBalanceV09.Towards(560, 500), 26f, 40f) : (310f, 18f, 30f)
                : (unit.Attack, unit.Armor, unit.MagicResistance);
            float hp = FormationCampaignRules.BaseHealthAtStar(unit, 1, cost);
            string[] readings = { $"生命  {hp:0}", $"攻击  {attack:0}", $"护甲  {armor:0}", $"法抗  {resistance:0}" };
            for (int i = 0; i < readings.Length; i++)
                FormationPrint.Text(new Rect(i * width / 4, y + 22, width / 4, 22), readings[i], 15, FormationPrint.Ink, true);
            string attackType = unit.Interval > 0 ? $"{unit.DamageType}  ·  攻距 {unit.Range:0.#}格  ·  间隔 {unit.Interval:0.##}秒" : "无常规普攻";
            FormationPrint.Text(new Rect(0, y + 44, width, 17), attackType, 14, FormationPrint.Muted);
            FormationPrint.Text(new Rect(0, y + 61, width, 18), GuideSkillCharge(unit, cost), 14, FormationPrint.Blue);

            for (int i = 0; i < traits.Length; i++)
            {
                float step = width / 3;
                var trait = traits[i];
                string label = CompendiumDiscovery(trait) == FormationCompendiumDiscoveryState.Unknown
                    ? "未发现羁绊" : trait.Name;
                if (CompendiumButton(new Rect(i % 3 * step, y + 81 + i / 3 * 32, step - 6, 26),
                    label + "  ›", false, 13))
                    return trait;
            }
            return null;
        }

        static void DrawCompendiumThresholds(FormationCompendiumEntry entry, float width)
        {
            CompendiumHeading(new Rect(0, 0, width, 23), "激活档位");
            var levels = entry.Record.Levels;
            for (int i = 0; i < levels.Length; i++)
            {
                var tier = new Rect(i * 64, 24, 56, 23);
                Fill(tier, i == levels.Length - 1 && i > 0 ? FormationPrint.Red : FormationPrint.Blue);
                FormationPrint.Text(tier, $"{levels[i]} 人", 14, FormationPrint.PanelPaper, true, TextAnchor.MiddleCenter);
            }
        }

        FormationCompendiumEntry DrawCompendiumIngredients(FormationCompendiumEntry entry, float width, ref float y)
        {
            CompendiumHeading(new Rect(0, y, width, 24), "合成配方");
            y += 25;
            FormationCompendiumEntry linked = null;
            for (int i = 0; i < entry.Ingredients.Count; i++)
            {
                var material = FormationCompendiumCatalog.Find(FormationCompendiumSection.Equipment, entry.Ingredients[i]);
                if (material == null) continue;
                var state = CompendiumDiscovery(material);
                float step = width / 2;
                var tile = new Rect(i * step, y, step - 12, 43);
                DrawCompendiumEntrySurface(tile, state, CompendiumColor(material), false);
                var icon = new Rect(tile.x + 6, tile.y + 5, 33, 33);
                if (state == FormationCompendiumDiscoveryState.Unknown)
                    FormationPrint.Text(icon, "？", 19, CompendiumColor(material), true, TextAnchor.MiddleCenter);
                else DrawCompendiumIcon(icon, material, state);
                string name = state == FormationCompendiumDiscoveryState.Unknown ? "未发现材料" : material.Name;
                FormationPrint.Text(new Rect(tile.x + 44, y, tile.width - 48, 43), name + "  ›", 15, FormationPrint.Ink, true);
                if (GUI.Button(tile, GUIContent.none, GUIStyle.none)) linked = material;
            }
            FormationPrint.Text(new Rect(width / 2 - 12, y, 12, 43), "+", 15, FormationPrint.Red, true, TextAnchor.MiddleCenter);
            y += 54;
            return linked;
        }

        FormationCompendiumEntry DrawCompendiumMembers(IReadOnlyList<FormationCompendiumEntry> members,
            float width, float y)
        {
            CompendiumHeading(new Rect(0, y, width, 26), $"天然成员  ·  {members.Count}");
            float step = width / CompendiumMembersPerRow;
            for (int i = 0; i < members.Count; i++)
            {
                var member = members[i];
                var tile = new Rect(i % CompendiumMembersPerRow * step, y + 29 + i / CompendiumMembersPerRow * 74, step - 5, 68);
                var state = CompendiumDiscovery(member);
                var color = CompendiumColor(member);
                DrawCompendiumEntrySurface(tile, state, color, false);
                var icon = new Rect(tile.x + 5, tile.y + 2, tile.width - 10, 42);
                bool unknown = state == FormationCompendiumDiscoveryState.Unknown;
                if (unknown) FormationPrint.Text(icon, "？", 23, color, true, TextAnchor.MiddleCenter);
                else DrawCompendiumPortrait(icon, member.Unit.CardId, state);
                FormationPrint.Text(new Rect(tile.x + 2, tile.y + 44, tile.width - 4, 23), unknown ? member.Filter : member.Name,
                    11, FormationPrint.Ink, true, TextAnchor.MiddleCenter, true);
                if (GUI.Button(tile, GUIContent.none, GUIStyle.none)) return member;
            }
            return null;
        }

        static FormationCompendiumEntry CompendiumRelatedEntry(FormationCompendiumEntry entry) => entry.Section switch
        {
            FormationCompendiumSection.Traits => FormationCompendiumCatalog.Find(FormationCompendiumSection.Equipment, "徽章:" + entry.Id),
            FormationCompendiumSection.Equipment when FormationCampaignRun.BadgeTrait(entry.Id) is { } trait =>
                FormationCompendiumCatalog.Find(FormationCompendiumSection.Traits, trait),
            FormationCompendiumSection.Augments when entry.Record.Kind == "专属" =>
                FormationCompendiumCatalog.Find(FormationCompendiumSection.Characters, entry.Record.Extra),
            _ => null
        };

        string CompendiumDescription(FormationCompendiumEntry entry)
        {
            if (entry.Section == FormationCompendiumSection.Equipment)
            {
                string effect = CampaignItemDescription(entry.ItemKey);
                return entry.ItemKey != entry.Id ? effect + "\n\n合成获得时继承上述基础件属性。直接获得的徽章只提供羁绊标签。" : effect;
            }
            if (entry.Unit != null)
            {
                if (entry.Id != "TAL") return FormationAssaultTuning.Describe(entry.Id, entry.Unit.Effect);
                return compendiumTalulahCost switch
                {
                    3 => "点燃对半径 2 格内最多 5 名守军造成 500% 攻击力法伤，并施加 6 秒灼烧，每秒造成 20% 攻击力法伤。首次二星可升至四费一星，或锁定三费。锁费后攻击 +20%，主技伤害 +25%，所需技力从 22 降至 18。",
                    4 => "焚城对半径 2.5 格内最多 6 名守军造成 3 段各 280% 攻击力法伤，并施加 6 秒灼烧，每秒造成 35% 攻击力法伤。首次二星可升至五费一星，或锁定四费。锁费后追加一段，并获得 20% 最大生命护盾，持续 8 秒。",
                    _ => "火雨分 6 波落下，每波造成 200% 攻击力法伤，并施加 8 秒灼烧，每秒造成 40% 攻击力法伤。每行命中最前方存活守军。三星每波改为 2500% 攻击力真伤，首次施法免伤。五费首次三星会直接将其他整合成员补至三星（不卡牌库库存，不移除商店在售牌），每局一次。"
                };
            }

            return entry.Section == FormationCompendiumSection.Traits ? CompendiumTraitDescription(entry) : entry.Record.Effect;
        }

        static string CompendiumTraitDescription(FormationCompendiumEntry entry)
        {
            var record = entry.Record;
            string extra = record.Extra == "v0.8" ? "" : record.Extra;
            string effect = FormationAssaultTuning.Describe(record.Id, record.Effect);
            switch (entry.Id)
            {
                case "整合":
                    effect = "按开战时档位获得希望。3／5／7／9 档分别获得 4／8／16／32 希望，每场胜利额外获得 2 希望，奖励战也计入。希望累计后自动领取门槛奖励。";
                    break;
                case "雪怪":
                    effect = effect.Replace("2/4档原效果保留。",
                        "2 档：成员每第 3 次普攻附加 4 秒寒冷，对寒冷目标伤害 +15%。\n4 档：主技额外给当前目标施加寒冷，对冻结目标伤害 +30%。凿冰人击碎冻结时，全体雪怪成员获得 3 技力，对同一目标每 4 秒一次。\n");
                    break;
                case "深池":
                    effect += "\n正在燃烧的初始守军阵亡时，最近的存活深池成员获得余烬。";
                    break;
                case "爆破":
                    extra = "目标上限不变。";
                    break;
                case "同频":
                    extra = extra.Replace("，见专页", "") +
                        "\n\n伴奏者效果\n梅菲斯特：领奏者主技后回复 4% 最大生命，每秒至多一次。\n酒神：领奏者下一技能结束时回放 30% 整套伤害。\n蔓德拉：异响给领奏者 8% 最大生命护盾，持续 4 秒，每 2 秒至多一次。\n巫王：异响额外给领奏者 1 自然技力。\n圣徒：领奏者原生主技每个独立伤害段计 1 拍，每次技能至多 6 拍。";
                    break;
            }
            return string.IsNullOrWhiteSpace(extra) ? effect : effect + "\n\n" + extra;
        }

        void DrawCompendiumIcon(Rect rect, FormationCompendiumEntry entry, FormationCompendiumDiscoveryState state)
        {
            if (Event.current.type != EventType.Repaint || state == FormationCompendiumDiscoveryState.Unknown) return;
            if (entry.Unit != null)
            {
                DrawCompendiumPortrait(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 8), entry.Unit.CardId, state);
            }
            else if (entry.Section == FormationCompendiumSection.Equipment)
            {
                var trait = CompendiumRelatedEntry(entry);
                var mark = trait == null ? null : SynergyBadgePresentation.IconFor(trait.Name);
                var icon = SupplyItemArt(entry.ItemKey);
                if (mark != null && mark == icon)
                {
                    Fill(rect, state == FormationCompendiumDiscoveryState.Seen ? CompendiumGrayInk : FormationPrint.Blue);
                    rect = new Rect(rect.x + 5, rect.y + 5, rect.width - 10, rect.height - 10);
                }
                if (icon != null) DrawCompendiumTexture(rect, icon, state);
                else FormationPrint.Text(rect, "◆", Mathf.RoundToInt(rect.height * .46f), FormationPrint.Muted,
                    true, TextAnchor.MiddleCenter);
            }
            else if (entry.Section is FormationCompendiumSection.Augments or FormationCompendiumSection.Preplans)
            {
                var hero = CompendiumRelatedEntry(entry);
                if (hero != null && CompendiumDiscovery(hero) != FormationCompendiumDiscoveryState.Unknown)
                    DrawCompendiumPortrait(rect, hero.Unit.CardId, state);
                else
                {
                    strategyProps ??= Resources.Load<Texture2D>("UI/Strategy/props");
                    int art = StrategyIllustration(entry.Id, entry.Record.Kind);
                    if (strategyProps != null)
                        DrawCompendiumTexture(rect, strategyProps, state, StrategyTile(art % 3, art / 3, 3, 2));
                }
            }
            else
            {
                var ink = state == FormationCompendiumDiscoveryState.Seen ? CompendiumGrayInk : FormationPrint.Blue;
                Fill(rect, ink);
                var icon = SynergyBadgePresentation.IconFor(entry.Name);
                if (icon != null) DrawCompendiumTexture(new Rect(rect.x + 5, rect.y + 5, rect.width - 10, rect.height - 10), icon, state);
                else
                {
                    FormationPrint.Text(rect, "绊", Mathf.RoundToInt(rect.height * .46f), FormationPrint.PanelPaper, true,
                        TextAnchor.MiddleCenter);
                }
            }
        }

        static Color CompendiumColor(FormationCompendiumEntry entry) => entry.Section switch
        {
            FormationCompendiumSection.Characters => ApprovedUi.Tier(entry.Unit.Cost),
            FormationCompendiumSection.Traits => CompendiumStrategyColors[Mathf.Clamp(entry.Record.Levels.Length - 1, 0, 3)],
            FormationCompendiumSection.Augments => CompendiumStrategyColors[entry.Filter == "彩" ? 3 : entry.Filter == "金" ? 2 : 1],
            FormationCompendiumSection.Preplans => CompendiumPlanColors[StrategyIllustration(entry.Id, entry.Record.Kind)],
            _ => entry.Filter switch
            {
                "进阶" => CompendiumStrategyColors[2],
                "人口" => FormationPrint.Red,
                "徽章" => CompendiumStrategyColors[3],
                "道具" => CompendiumPlanColors[2],
                _ => FormationPrint.Blue
            }
        };

        static string CompendiumPlaceholderLabel(FormationCompendiumEntry entry) =>
            entry.Section == FormationCompendiumSection.Augments ? entry.Filter + "档" : entry.Filter;

        static void DrawCompendiumEntrySurface(Rect rect, FormationCompendiumDiscoveryState state, Color color, bool selected)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool seen = state == FormationCompendiumDiscoveryState.Seen;
            Color face = state switch
            {
                FormationCompendiumDiscoveryState.Acquired => Color.Lerp(FormationPrint.PanelPaper, color, .32f),
                FormationCompendiumDiscoveryState.Seen => CompendiumGray,
                _ => Color.Lerp(FormationPrint.PanelPaper, color, .12f)
            };
            if (rect.Contains(Event.current.mousePosition)) face = Color.Lerp(face, seen ? CompendiumGrayInk : color, .09f);
            Fill(rect, face);
            ApprovedUi.Border(rect, selected ? FormationPrint.Red : Color.Lerp(face, seen ? CompendiumGrayInk : color, .28f));
            Fill(new Rect(rect.x, rect.y + 1, 3, rect.height - 2), seen ? CompendiumGrayInk : color);
        }

        static void DrawCompendiumPlaceholder(Rect tile, FormationCompendiumEntry entry, Color color)
        {
            bool role = entry.Section == FormationCompendiumSection.Characters;
            var glyph = role ? new Rect(tile.x, tile.y + 17, tile.width, tile.height - 42)
                : new Rect(tile.x + 10, tile.y + 12, 39, 39);
            FormationPrint.Text(glyph, "？", role ? 33 : 24, color, true, TextAnchor.MiddleCenter);
            var label = role ? new Rect(tile.x + 4, tile.yMax - 27, tile.width - 8, 23)
                : new Rect(glyph.xMax + 7, tile.y + 9, tile.xMax - glyph.xMax - 11, tile.height - 18);
            string rank = CompendiumPlaceholderLabel(entry);
            FormationPrint.Text(label, $"{rank} · 未发现", 13, FormationPrint.Muted, true,
                role ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
        }

        static void DrawCompendiumUnknownDetail(FormationCompendiumEntry entry, Color color, Rect header)
        {
            Fill(header, Color.Lerp(FormationPrint.PanelPaper, color, .15f));
            FormationPrint.Text(new Rect(header.x, header.y, 79, 79), "？", 42, color, true, TextAnchor.MiddleCenter);
            FormationPrint.Text(new Rect(header.x + 92, header.y + 4, header.width - 102, 25),
                CompendiumPlaceholderLabel(entry), 15, color, true);
            FormationPrint.Text(new Rect(header.x + 92, header.y + 30, header.width - 102, 42),
                "未发现", 27, FormationPrint.Ink, true);
            FormationPrint.RuleLine(header.x, header.yMax, header.width);
            FormationPrint.Text(new Rect(header.x, header.yMax + 15, header.width, 62),
                "在挑战中遇见后可查看条目详情。", 17, FormationPrint.Muted,
                align: TextAnchor.UpperLeft, wrap: true);
        }

        static void CompendiumHeading(Rect rect, string text) =>
            FormationPrint.Text(rect, text, 15, FormationPrint.Red, true);

        static void DrawCompendiumButtonSurface(Rect rect, bool selected)
        {
            if (Event.current.type != EventType.Repaint) return;
            Fill(rect, selected ? CompendiumWash : rect.Contains(Event.current.mousePosition) ? CompendiumHover : FormationPrint.PanelPaper);
            ApprovedUi.Border(rect, selected ? FormationPrint.Red : FormationPrint.Hairline);
            if (selected) Fill(new Rect(rect.x, rect.y, 3, rect.height), FormationPrint.Red);
        }

        static bool CompendiumButton(Rect rect, string label, bool selected, int size)
        {
            DrawCompendiumButtonSurface(rect, selected);
            return FormationPrint.Action(rect, label, size, selected ? FormationPrint.Red : FormationPrint.Ink,
                align: TextAnchor.MiddleCenter);
        }
    }
}
