using System;
using System.Collections.Generic;
using UnityEngine;
using Board = YesterdayConvoy.FormationBattleMaps.Board;

namespace YesterdayConvoy
{
    internal sealed class FormationAuthoredDefense
    {
        internal string Id { get; }
        internal string Name { get; }
        internal FormationGuardLayout Layout { get; }

        internal FormationAuthoredDefense(string id, string name, FormationGuardLayout layout)
        {
            Id = id;
            Name = name;
            Layout = layout;
        }
    }

    internal static class FormationAuthoredDefenseCatalog
    {
        // Zero-based board columns and rows. Guard IDs and held skill cells are fixed per formation.
        static readonly IReadOnlyDictionary<Board, IReadOnlyList<FormationAuthoredDefense>> ByBoard =
            new Dictionary<Board, IReadOnlyList<FormationAuthoredDefense>>
            {
                [Board.Canyon] = Array.AsReadOnly(new[]
                {
                    Create("Canyon-A", "桥后交叉",
                        front: new[] { ("D22", 15, 2), ("D02", 15, 3) },
                        ranged: new[] { ("D24", 17, 2), ("D09", 16, 3), ("D07", 15, 1) },
                        medic: ("D10", 18, 2)),
                    Create("Canyon-B", "岩肩收口",
                        front: new[] { ("D25", 17, 4), ("D04", 16, 5) },
                        ranged: new[] { ("D21", 18, 5), ("D08", 17, 3), ("D07", 18, 4) },
                        medic: ("D11", 18, 6)),
                    Create("Canyon-C", "两台错列",
                        front: new[] { ("D29", 15, 3), ("D01", 16, 6), ("D05", 17, 3) },
                        ranged: new[] { ("D33", 17, 2), ("D07", 18, 5), ("D08", 16, 3) },
                        medic: ("D23", 17, 5),
                        reconstruction: new Vector2Int(16, 5)),
                }),
                [Board.Street] = Array.AsReadOnly(new[]
                {
                    Create("Street-A", "沿街火墙",
                        front: new[] { ("D22", 15, 5), ("D03", 16, 5) },
                        ranged: new[] { ("D24", 16, 6), ("D09", 17, 5) },
                        medic: ("D10", 17, 6)),
                    Create("Street-B", "窄巷纵列",
                        front: new[] { ("D25", 15, 2), ("D05", 15, 0) },
                        ranged: new[] { ("D34", 16, 2), ("D07", 16, 1), ("D12", 17, 1) },
                        medic: ("D11", 18, 1)),
                    Create("Street-C", "花园双口",
                        front: new[] { ("D01", 15, 2), ("D29", 15, 5), ("D04", 17, 3) },
                        ranged: new[] { ("D33", 17, 2), ("D21", 16, 6), ("D07", 15, 1) },
                        medic: ("D10", 17, 5)),
                }),
                [Board.Hall] = Array.AsReadOnly(new[]
                {
                    Create("Hall-A", "双格门阵",
                        front: new[] { ("D25", 15, 3), ("D02", 15, 4) },
                        ranged: new[] { ("D24", 16, 2), ("D09", 16, 5) },
                        medic: ("D11", 17, 3)),
                    Create("Hall-B", "侧台偏防",
                        front: new[] { ("D29", 15, 2), ("D04", 14, 4) },
                        ranged: new[] { ("D21", 17, 1), ("D07", 15, 3), ("D12", 16, 3) },
                        medic: ("D10", 16, 2)),
                    Create("Hall-C", "内廊棋阵",
                        front: new[] { ("D22", 17, 3), ("D32", 17, 4), ("D03", 17, 5) },
                        ranged: new[] { ("D28", 18, 2), ("D07", 18, 6), ("D09", 18, 4) },
                        medic: ("D11", 18, 5),
                        chess: new Vector2Int(15, 3)),
                }),
                [Board.Ice] = Array.AsReadOnly(new[]
                {
                    Create("Ice-A", "冰道狙口",
                        front: new[] { ("D25", 16, 3), ("D02", 17, 3) },
                        ranged: new[] { ("D24", 19, 2), ("D09", 17, 2) },
                        medic: ("D11", 18, 2)),
                    Create("Ice-B", "冰脊折线",
                        front: new[] { ("D22", 17, 3), ("D05", 17, 4) },
                        ranged: new[] { ("D27", 18, 3), ("D24", 17, 2), ("D07", 19, 2) },
                        medic: ("D10", 18, 2)),
                    Create("Ice-C", "冰脊前哨",
                        front: new[] { ("D29", 14, 2), ("D03", 13, 4) },
                        ranged: new[] { ("D34", 15, 2), ("D33", 14, 1), ("D09", 15, 3), ("D07", 14, 3) },
                        medic: ("D11", 15, 1)),
                }),
                [Board.ElevatedInterchange] = Array.AsReadOnly(new[]
                {
                    Create("ElevatedInterchange-A", "桥腰交火",
                        front: new[] { ("D25", 14, 3), ("D06", 14, 4), ("D02", 15, 2) },
                        ranged: new[] { ("D24", 15, 3), ("D08", 15, 6) },
                        medic: ("D10", 16, 4)),
                    Create("ElevatedInterchange-B", "检修台反斜线",
                        front: new[] { ("D22", 15, 5), ("D03", 14, 4), ("D05", 15, 3) },
                        ranged: new[] { ("D21", 16, 6), ("D07", 15, 4), ("D28", 16, 3) },
                        medic: ("D11", 16, 4),
                        chess: new Vector2Int(13, 3)),
                    Create("ElevatedInterchange-C", "双台交叉",
                        front: new[] { ("D29", 16, 2), ("D01", 15, 5), ("D05", 16, 4) },
                        ranged: new[] { ("D24", 16, 1), ("D27", 16, 6), ("D09", 16, 5) },
                        medic: ("D11", 17, 4)),
                }),
                [Board.Saltworks] = Array.AsReadOnly(new[]
                {
                    Create("Saltworks-A", "双坑之间",
                        front: new[] { ("D29", 14, 3), ("D03", 14, 4) },
                        ranged: new[] { ("D21", 15, 1), ("D07", 15, 5), ("D12", 16, 3) },
                        medic: ("D10", 16, 4)),
                    Create("Saltworks-B", "盐脊侧射",
                        front: new[] { ("D02", 14, 5), ("D25", 15, 4), ("D30", 16, 3) },
                        ranged: new[] { ("D24", 15, 6), ("D09", 16, 4) },
                        medic: ("D11", 16, 5)),
                    Create("Saltworks-C", "采坑前折线",
                        front: new[] { ("D22", 15, 2), ("D01", 17, 3), ("D06", 16, 4) },
                        ranged: new[] { ("D27", 16, 1), ("D33", 17, 4), ("D08", 16, 2) },
                        medic: ("D11", 17, 2)),
                }),
                [Board.BasaltHeatExchange] = Array.AsReadOnly(new[]
                {
                    Create("BasaltHeatExchange-A", "北管与中轴",
                        front: new[] { ("D04", 14, 1), ("D22", 15, 2), ("D02", 15, 3) },
                        ranged: new[] { ("D24", 15, 1), ("D08", 16, 3) },
                        medic: ("D11", 17, 3)),
                    Create("BasaltHeatExchange-B", "南围检修火力",
                        front: new[] { ("D25", 15, 5), ("D03", 15, 4), ("D06", 15, 3) },
                        ranged: new[] { ("D27", 16, 6), ("D07", 16, 2), ("D12", 16, 4) },
                        medic: ("D10", 17, 4)),
                    Create("BasaltHeatExchange-C", "双热台夹击",
                        front: new[] { ("D29", 16, 3), ("D01", 15, 5), ("D26", 16, 4) },
                        ranged: new[] { ("D07", 16, 1), ("D21", 15, 6), ("D09", 17, 4) },
                        medic: ("D11", 17, 3)),
                }),
                [Board.StormSubstation] = Array.AsReadOnly(new[]
                {
                    Create("StormSubstation-A", "台下接火",
                        front: new[] { ("D25", 16, 1), ("D01", 15, 5) },
                        ranged: new[] { ("D24", 17, 0), ("D08", 16, 5), ("D07", 15, 6) },
                        medic: ("D10", 17, 2)),
                    Create("StormSubstation-B", "绕站前哨",
                        front: new[] { ("D22", 14, 5), ("D03", 14, 6), ("D04", 16, 2) },
                        ranged: new[] { ("D21", 15, 6), ("D12", 16, 5), ("D07", 16, 1) },
                        medic: ("D11", 17, 5)),
                    Create("StormSubstation-C", "绕站汇流",
                        front: new[] { ("D29", 17, 2), ("D32", 17, 5) },
                        ranged: new[] { ("D33", 18, 4), ("D07", 17, 1), ("D09", 18, 5) },
                        medic: ("D11", 18, 3)),
                }),
                [Board.SubterraneanArchive] = Array.AsReadOnly(new[]
                {
                    Create("SubterraneanArchive-A", "双道值守",
                        front: new[] { ("D22", 15, 3), ("D02", 15, 4) },
                        ranged: new[] { ("D24", 16, 2), ("D09", 16, 5) },
                        medic: ("D10", 17, 4)),
                    Create("SubterraneanArchive-B", "错肩分隔",
                        front: new[] { ("D34", 15, 3), ("D25", 14, 4) },
                        ranged: new[] { ("D07", 16, 3), ("D08", 15, 5) },
                        medic: ("D35", 16, 4)),
                    Create("SubterraneanArchive-C", "先哨后截",
                        front: new[] { ("D01", 13, 3), ("D26", 16, 4), ("D03", 16, 5) },
                        ranged: new[] { ("D21", 14, 2), ("D07", 16, 3), ("D12", 17, 5) },
                        medic: ("D11", 16, 2)),
                }),
                [Board.NightFreight] = Array.AsReadOnly(new[]
                {
                    Create("NightFreight-A", "双轨夹台",
                        front: new[] { ("D22", 15, 1), ("D03", 15, 4) },
                        ranged: new[] { ("D24", 15, 2), ("D08", 15, 3) },
                        medic: ("D10", 16, 3)),
                    Create("NightFreight-B", "轨边错峰",
                        front: new[] { ("D02", 14, 1), ("D25", 15, 4), ("D32", 16, 5) },
                        ranged: new[] { ("D07", 15, 2), ("D09", 16, 3) },
                        medic: ("D11", 17, 3)),
                    Create("NightFreight-C", "站台尾端",
                        front: new[] { ("D26", 17, 1), ("D29", 17, 4), ("D02", 17, 5) },
                        ranged: new[] { ("D08", 17, 3), ("D07", 17, 2) },
                        medic: ("D23", 18, 2),
                        reconstruction: new Vector2Int(16, 4)),
                }),
            };

        internal static IReadOnlyList<FormationAuthoredDefense> ForBoard(Board board) => ByBoard[board];

        static FormationAuthoredDefense Create(string id, string name,
            (string ArtId, int Column, int Row)[] front,
            (string ArtId, int Column, int Row)[] ranged,
            (string ArtId, int Column, int Row) medic,
            Vector2Int reconstruction = default, Vector2Int chess = default)
        {
            var frontCells = Array.ConvertAll(front, post => new Vector2Int(post.Column, post.Row));
            var rearCells = new Vector2Int[ranged.Length + 1];
            for (int index = 0; index < ranged.Length; index++)
                rearCells[index] = new Vector2Int(ranged[index].Column, ranged[index].Row);
            rearCells[^1] = new Vector2Int(medic.Column, medic.Row);

            var formation = new FormationCampaignRules.GuardFormation(frontCells, rearCells, reconstruction, chess);
            var slots = new FormationGuardSlot[frontCells.Length + rearCells.Length];
            for (int index = 0; index < front.Length; index++)
                slots[index] = new FormationGuardSlot(front[index].ArtId, frontCells[index], formation, true, false);
            for (int index = 0; index < ranged.Length; index++)
                slots[front.Length + index] = new FormationGuardSlot(ranged[index].ArtId, rearCells[index], formation, false, false);
            slots[^1] = new FormationGuardSlot(medic.ArtId, rearCells[^1], formation, false, false);
            return new FormationAuthoredDefense(id, name, new FormationGuardLayout(slots));
        }
    }
}
