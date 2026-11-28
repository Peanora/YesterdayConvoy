using System;
using System.Collections.Generic;

namespace YesterdayConvoy
{
    internal readonly struct FormationDefenseChoice
    {
        internal string Id { get; }
        internal string Name { get; }
        internal int Weight { get; }
        internal float HealthScale { get; }
        internal float AttackScale { get; }

        internal FormationDefenseChoice(string id, string name, int weight, float healthScale, float attackScale)
        {
            Id = id;
            Name = name;
            Weight = weight;
            HealthScale = healthScale;
            AttackScale = attackScale;
        }
    }

    internal static class FormationRandomDefenseRules
    {
        internal const int FlexChance = 35;

        readonly struct NodeDefense
        {
            internal readonly int Health;
            internal readonly IReadOnlyList<FormationDefenseChoice> Choices;
            internal readonly string FlexFrom;
            internal readonly string FlexTo;

            internal NodeDefense(int health, IReadOnlyList<FormationDefenseChoice> choices,
                string flexFrom = null, string flexTo = "D06")
            {
                Health = health;
                Choices = choices;
                FlexFrom = flexFrom;
                FlexTo = flexTo;
            }
        }

        static readonly Dictionary<string, (string Name, float Health, float Attack)> Forms = new(StringComparer.Ordinal)
        {
            ["R1"] = ("前后哨", 1f, 1f),
            ["R2"] = ("单翼巡队", 1f, 1f),
            ["R3"] = ("双岗巡防", 1f, 1f),
            ["R4"] = ("外沿散哨", 1f, 1f),
            ["A"] = ("双翼均衡", 1f, 1f),
            ["B"] = ("主翼副哨", .98f, .96f),
            ["C"] = ("同翼错列", .97f, .94f),
            ["D"] = ("前哨牵制", .97f, 1f),
            ["E"] = ("医疗三角", .98f, .95f),
            ["F"] = ("交叉火力", .94f, .92f),
            ["G"] = ("远程据点", .97f, .95f),
            ["H"] = ("厚盾窄口", .95f, .94f),
            ["I"] = ("火墙护射", .96f, .95f),
            ["J"] = ("错峰纵深", 1f, .97f),
            ["K"] = ("重构救援", .98f, .96f),
            ["L"] = ("雪区封路", .95f, .92f),
            ["M"] = ("纵列拦截", .96f, .94f),
            ["N"] = ("十字棋阵", .96f, .94f),
            ["O"] = ("分翼追猎", .98f, .96f),
            ["P"] = ("双精英分翼", 1f, 1f),
            ["Q"] = ("前剑后炮", .96f, .94f),
            ["U"] = ("星熊守口", 1f, 1f),
            ["V"] = ("塞雷娅守备", 1f, 1f),
            ["W"] = ("初雪独守", 1f, 1f),
        };

        // Difficulty 1, encounter tier 1, with all boss phases counted.
        static readonly Dictionary<string, NodeDefense> Nodes = new(StringComparer.Ordinal)
        {
            ["1-1"] = new(3, Pool(("R1", 60), ("R2", 40))),
            ["1-2"] = new(4, Pool(("R1", 40), ("R3", 35), ("R4", 25))),
            ["1-3"] = new(4675, Pool(("A", 55), ("B", 30), ("C", 15))),
            ["1-4"] = new(7052, Pool(("E", 45), ("A", 35), ("D", 20)), "D05"),
            ["1-6"] = new(13987, Pool(("I", 55), ("B", 25), ("J", 20)), "D04"),
            ["1-7"] = new(14821, Pool(("H", 35), ("F", 35), ("A", 30)), "D05"),
            ["1-8"] = new(5, Pool(("R2", 40), ("R3", 35), ("R4", 25))),
            ["1-9"] = new(32976, Pool(("U", 65), ("B", 35)), "D05"),
            ["2-1"] = new(27846, Pool(("G", 45), ("F", 30), ("J", 25)), "D05"),
            ["2-2"] = new(43379, Pool(("I", 40), ("J", 35), ("B", 25)), "D03", "D04"),
            ["2-4"] = new(64752, Pool(("K", 50), ("E", 30), ("J", 20)), "D04"),
            ["2-5"] = new(84858, Pool(("L", 45), ("M", 35), ("A", 20)), "D05"),
            ["2-6"] = new(6, Pool(("R3", 40), ("R2", 30), ("R4", 30))),
            ["2-7"] = new(245300, Pool(("V", 65), ("J", 35)), "D05"),
            ["3-1"] = new(198248, Pool(("O", 55), ("J", 25), ("A", 20)), "D05"),
            ["3-2"] = new(257760, Pool(("M", 50), ("E", 25), ("J", 25))),
            ["3-4"] = new(443280, Pool(("N", 35), ("M", 25), ("A", 25), ("I", 15)), "D05"),
            ["3-5"] = new(514500, Pool(("P", 60), ("Q", 40))),
            ["3-6"] = new(6, Pool(("R3", 40), ("R2", 30), ("R4", 30))),
            ["3-7"] = new(1000000, Pool(("W", 100))),
        };

        internal static IReadOnlyList<FormationDefenseChoice> Choices(string nodeId) =>
            Nodes.TryGetValue(nodeId, out var rule) ? rule.Choices : Array.Empty<FormationDefenseChoice>();

        internal static int HealthBudget(string nodeId) => Nodes.TryGetValue(nodeId, out var rule) ? rule.Health : 0;

        internal static (string[] Front, string[] Rear) Compose(FormationCampaignRules.NodeDefinition node,
            string formId, bool flex)
        {
            var front = (string[])node.Front.Clone();
            var rear = (string[])node.Rear.Clone();

            if (node.Id == "3-4")
            {
                if (formId == "N") Replace(front, "D32", "D04");
                if (formId is "M" or "I") Replace(rear, "D28", "D09");
            }

            if (flex && Nodes.TryGetValue(node.Id, out var rule) && rule.FlexFrom != null)
                Replace(front, rule.FlexFrom, rule.FlexTo);

            return (front, rear);
        }

        static IReadOnlyList<FormationDefenseChoice> Pool(params (string Id, int Weight)[] entries) =>
            Array.AsReadOnly(Array.ConvertAll(entries, entry =>
            {
                var form = Forms[entry.Id];
                return new FormationDefenseChoice(entry.Id, form.Name, entry.Weight, form.Health, form.Attack);
            }));

        static void Replace(string[] guards, string previous, string replacement)
        {
            int index = Array.IndexOf(guards, previous);
            if (index >= 0) guards[index] = replacement;
        }
    }
}
