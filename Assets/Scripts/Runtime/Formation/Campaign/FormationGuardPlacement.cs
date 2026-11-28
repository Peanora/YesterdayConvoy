using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    internal readonly struct FormationGuardSlot
    {
        internal string ArtId { get; }
        internal Vector2Int Cell { get; }
        internal FormationCampaignRules.GuardFormation Wing { get; }
        internal bool Front { get; }
        internal bool WatchesApproach { get; }

        internal FormationGuardSlot(string artId, Vector2Int cell, FormationCampaignRules.GuardFormation wing,
            bool front, bool watchesApproach)
        {
            ArtId = artId;
            Cell = cell;
            Wing = wing;
            Front = front;
            WatchesApproach = watchesApproach;
        }
    }

    internal sealed class FormationGuardLayout
    {
        internal IReadOnlyList<FormationGuardSlot> Guards { get; }

        internal FormationGuardLayout(FormationGuardSlot[] guards) => Guards = Array.AsReadOnly(guards);
    }

    internal static class FormationGuardPlacement
    {
        const int FirstGuardColumn = FormationBattleModel.DeploymentColumns + 2;
        const int BlueColumn = FormationBattleModel.Width - 1;
        const float MeleeApproachRange = .8f;

        enum Post { Front, Rear, AdvancedFront, DeepFront, DeepRear, OuterRear, EliteRear }

        static readonly Vector2Int[] ChessOffsets =
            { Vector2Int.zero, Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up };

        static readonly Vector2[] EntryPoints = Enumerable.Range(0, FormationBattleModel.Height)
            .Select(row => new Vector2(FirstGuardColumn - 1, row)).ToArray();

        internal static IReadOnlyList<FormationGuardLayout> Build(string formId, string[] front, string[] rear,
            FormationBattleTerrainLayout terrain)
        {
            var entries = EntryPoints.Where(cell => terrain == null || terrain.IsWalkable(cell)).ToArray();
            if (entries.Length == 0 || terrain != null && !entries.Any(cell => terrain.TryExit(cell, out _)))
                return Array.Empty<FormationGuardLayout>();

            if (formId == "W")
            {
                var cell = new Vector2Int(FormationBattleModel.Width - 5, 4);
                if (front.Length != 1 || rear.Length != 0 || !CanOccupy(cell, true, terrain, entries))
                    return Array.Empty<FormationGuardLayout>();
                return new[] { new FormationGuardLayout(new[] { new FormationGuardSlot(front[0], cell, null, true, false) }) };
            }

            var (frontPosts, rearPosts) = PostsFor(formId);
            if (front.Length > frontPosts.Length || rear.Length > rearPosts.Length)
                return Array.Empty<FormationGuardLayout>();

            var frontLine = OrderFront(formId, front);
            var rearLine = OrderRear(formId, rear);
            var north = terrain?.FirstGuardFormation ?? FormationCampaignRules.NorthGuardFormation;
            var south = terrain?.SecondGuardFormation ?? FormationCampaignRules.SouthGuardFormation;
            var layouts = new List<FormationGuardLayout>(2);
            foreach (bool northFirst in new[] { true, false })
            {
                var wings = northFirst ? new[] { north, south } : new[] { south, north };
                var placed = Place(frontLine, frontPosts, true).Concat(Place(rearLine, rearPosts, false)).ToArray();
                var occupied = placed.Select(guard => guard.Cell).ToHashSet();
                if (occupied.Count != placed.Length || placed.Any(guard => !CanOccupy(guard.Cell, guard.Front, terrain, entries)))
                    continue;
                if (!TryAssignSkills(placed, wings, occupied, terrain, entries, out var actualWings)) continue;

                var watchers = new HashSet<int>();
                var guards = placed.Select(guard => new FormationGuardSlot(guard.ArtId, guard.Cell, actualWings[guard.Wing],
                    guard.Front, !guard.Front && !formId.StartsWith("R", StringComparison.Ordinal) &&
                    actualWings[guard.Wing].Front.Length > 0 && Ranged(guard.ArtId) && watchers.Add(guard.Wing))).ToArray();
                if (layouts.Any(layout => layout.Guards.Select(guard => guard.Cell).SequenceEqual(guards.Select(guard => guard.Cell))))
                    continue;
                layouts.Add(new FormationGuardLayout(guards));

                IEnumerable<(string ArtId, Vector2Int Cell, int Wing, bool Front)> Place(string[] ids, Slot[] posts, bool isFront)
                {
                    for (int i = 0; i < ids.Length; i++)
                    {
                        var post = posts[i];
                        bool northSide = (post.Wing == 0) == northFirst;
                        yield return (ids[i], CellAt(post, wings[post.Wing], northSide), post.Wing, isFront);
                    }
                }
            }
            return layouts;
        }

        static bool Ranged(string artId) => FormationCampaignRules.DefenderByArtId(artId).Role is 3 or 4;

        static string[] OrderFront(string formId, string[] front) => formId switch
        {
            "D" => front.OrderBy(id => FormationCampaignRules.DefenderByArtId(id).Role).ToArray(),
            "H" => Prefer(front, id => FormationCampaignRules.DefenderByArtId(id).Role == 2),
            "I" => Prefer(front, id => id == "D22"),
            "M" => Prefer(front, id => id is "D26" or "D32" or "D34"),
            "O" => Prefer(front, id => id == "D30"),
            "P" or "Q" => Prefer(front, id => id == FormationCampaignRules.MakotoBossArtId),
            "U" => Prefer(front, id => id == "D25"),
            "V" => Prefer(front, id => id == "D29"),
            _ => front
        };

        static string[] OrderRear(string formId, string[] rear)
        {
            var rangedFirst = Prefer(rear, Ranged);
            return formId switch
            {
                "E" => Prefer(rangedFirst, id => FormationCampaignRules.DefenderByArtId(id).Role == 5),
                "K" => Prefer(rangedFirst, id => id == "D23"),
                "L" => Prefer(rangedFirst, id => id == "D27"),
                "N" => Prefer(rangedFirst, id => id == "D28"),
                "O" => Prefer(rangedFirst, id => id == "D21"),
                "P" or "Q" => Prefer(rangedFirst, id => id == "D31"),
                _ => rangedFirst
            };
        }

        static string[] Prefer(string[] ids, Func<string, bool> first) => ids.OrderByDescending(first).ToArray();

        readonly struct Slot
        {
            internal readonly int Wing, Index;
            internal readonly Post Type;
            internal Slot(int wing, Post type, int index = 0) { Wing = wing; Type = type; Index = index; }
        }

        static Slot F(int wing, int index = 0) => new Slot(wing, Post.Front, index);
        static Slot R(int wing, int index = 0) => new Slot(wing, Post.Rear, index);
        static Slot Advance(int wing) => new Slot(wing, Post.AdvancedFront);
        static Slot DeepFront(int wing, int index = 0) => new Slot(wing, Post.DeepFront, index);
        static Slot DeepRear(int wing, int index = 0) => new Slot(wing, Post.DeepRear, index);
        static Slot Outer(int wing) => new Slot(wing, Post.OuterRear);
        static Slot EliteRear(int wing, int depth = 0) => new Slot(wing, Post.EliteRear, depth);

        // Post lists follow the priority order for each form. 0 is the leading wing; 1 is the other wing.
        static (Slot[] Front, Slot[] Rear) PostsFor(string formId) => formId switch
        {
            "R1" => (new[] { Advance(0), F(0, 2), F(0, 1) }, new[] { R(0), R(0, 2), R(0, 1) }),
            "R2" => (new[] { F(0), F(0, 1), F(0, 2) }, new[] { R(0), R(0, 1), R(0, 2) }),
            "R3" or "A" => (new[] { F(0), F(1), F(0, 1), F(1, 1) },
                new[] { R(0), R(1), R(0, 1), R(1, 1), R(0, 2) }),
            "R4" => (new[] { F(0), F(1), F(0, 1) }, new[] { R(0), Outer(1), R(1) }),
            "B" => (new[] { F(0), F(1), F(1, 1), F(0, 1) },
                new[] { R(0), R(0, 1), R(1), R(0, 2), R(1, 1) }),
            "C" => (new[] { F(0), F(0, 3), F(0, 1) }, new[] { R(0), R(0, 2) }),
            "D" => (new[] { Advance(0), DeepFront(1), DeepFront(0), F(1, 1) },
                new[] { R(1), R(0), R(1, 1), R(0, 1), R(1, 2) }),
            "E" => (new[] { F(0), F(1), F(0, 1), F(1, 1) },
                new[] { R(0, 2), R(0), R(1), R(1, 1), R(0, 1) }),
            "F" => (new[] { F(0), F(1), DeepFront(0), DeepFront(1) },
                new[] { R(0, 2), R(1, 2), R(0), R(1), R(0, 3) }),
            "G" => (new[] { F(0), Advance(1), F(0, 1), F(1, 1) },
                new[] { DeepRear(0), R(1), R(0), R(1, 1), R(0, 1) }),
            "H" => (new[] { Advance(0), F(0, 1), F(1), F(1, 1) },
                new[] { R(0), R(1), R(0, 1), R(1, 1), R(0, 2) }),
            "I" => (new[] { F(0), Advance(1), F(0, 1), F(1, 1) },
                new[] { R(0), R(1), R(0, 2), R(1, 1), R(0, 1) }),
            "J" => (new[] { F(0), DeepFront(1), F(0, 1), DeepFront(1, 1) },
                new[] { R(0), DeepRear(1), R(0, 1), DeepRear(1, 1), R(0, 2) }),
            "K" => (new[] { F(0), F(1), F(0, 1), F(1, 1) },
                new[] { R(0, 1), R(0), R(1), R(0, 2), R(1, 1) }),
            "L" => (new[] { F(0), Advance(1), F(0, 1), F(1, 1) },
                new[] { R(0), R(1), R(0, 1), R(1, 1), R(0, 2) }),
            "M" => (new[] { Advance(0), F(1), F(0), F(1, 1) },
                new[] { R(0), R(1), R(0, 2), R(1, 1), R(1, 2) }),
            "N" => (new[] { F(0), F(1), F(0, 2), F(1, 2) },
                new[] { R(0, 4), Outer(0), R(1), R(1, 1), R(1, 2) }),
            "O" => (new[] { F(0), F(1), F(0, 1), F(1, 1) },
                new[] { R(1), R(0), R(0, 2), R(1, 1), R(0, 1) }),
            "P" => (new[] { F(0), F(1), F(0, 1), F(1, 1) },
                new[] { EliteRear(1), R(0), R(1, 1), R(0, 1), R(1, 2) }),
            "Q" => (new[] { Advance(0), DeepFront(1), F(0), F(1) },
                new[] { EliteRear(1, 1), R(0), R(1), R(0, 1), R(1, 1) }),
            "U" => (new[] { Advance(0), F(1), F(0, 1), F(1, 1) },
                new[] { R(0), R(1), R(0, 2), R(1, 1), R(0, 1) }),
            "V" => (new[] { F(0), F(1), F(0, 2), DeepFront(1) },
                new[] { R(1), R(0), R(1, 2), R(0, 2), R(1, 3) }),
            _ => (Array.Empty<Slot>(), Array.Empty<Slot>())
        };

        static Vector2Int CellAt(Slot post, FormationCampaignRules.GuardFormation wing, bool northSide) => post.Type switch
        {
            Post.Front => wing.Front[post.Index],
            Post.Rear => wing.Rear[post.Index],
            Post.AdvancedFront => wing.Front[0] + Vector2Int.left,
            Post.DeepFront => wing.Front.Skip(1).OrderByDescending(cell => cell.x).ElementAt(post.Index),
            Post.DeepRear => wing.Rear.Skip(1).OrderByDescending(cell => cell.x).ElementAt(post.Index),
            Post.OuterRear => new Vector2Int(BlueColumn - 1, northSide ? 4 : 3),
            Post.EliteRear => northSide ? new Vector2Int(BlueColumn - 2, 0) :
                post.Index == 0 ? wing.Rear[0] : new Vector2Int(BlueColumn - 1, 4),
            _ => throw new ArgumentOutOfRangeException(nameof(post))
        };

        static bool CanOccupy(Vector2Int cell, bool front, FormationBattleTerrainLayout terrain, Vector2[] entries)
        {
            if (cell.x < FirstGuardColumn || cell.x >= BlueColumn || cell.y < 0 || cell.y >= FormationBattleModel.Height)
                return false;
            return terrain == null || (terrain.CanPlaceDefender(cell) && (!front || IsLowGround(cell, terrain)) &&
                entries.Any(entry => terrain.TryApproach(entry, cell, MeleeApproachRange, out _, out _)));
        }

        static bool IsLowGround(Vector2Int cell, FormationBattleTerrainLayout terrain) => terrain == null ||
            terrain.CanPlaceDefender(cell) && terrain.HeightAt(cell) == 0 && terrain.IsWalkable(cell);

        static bool TryAssignSkills((string ArtId, Vector2Int Cell, int Wing, bool Front)[] placed,
            FormationCampaignRules.GuardFormation[] sources, HashSet<Vector2Int> occupied,
            FormationBattleTerrainLayout terrain, Vector2[] entries, out FormationCampaignRules.GuardFormation[] wings)
        {
            wings = new FormationCampaignRules.GuardFormation[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                var side = placed.Where(guard => guard.Wing == i).ToArray();
                var front = side.Where(guard => guard.Front).Select(guard => guard.Cell).ToArray();
                var rear = side.Where(guard => !guard.Front).Select(guard => guard.Cell).ToArray();
                var recon = sources[i].SkillCell("D23").Value;
                var chess = sources[i].SkillCell("D28").Value;
                if (side.Any(guard => guard.ArtId == "D23"))
                {
                    var lead = front.Length == 0 ? sources[i].Front[0] : front[0];
                    var contact = (Vector2)lead + Vector2.left * MeleeApproachRange;
                    var cell = SkillGround().Where(candidate => (candidate - recon).sqrMagnitude <= 9 &&
                            ((Vector2)candidate - contact).sqrMagnitude <= 1.4f * 1.4f && Available(candidate))
                        .OrderBy(candidate => (candidate - recon).sqrMagnitude).ThenBy(candidate => candidate.y).ThenBy(candidate => candidate.x)
                        .Select(candidate => (Vector2Int?)candidate).FirstOrDefault();
                    if (cell is not { } reconstruction) return false;
                    recon = reconstruction;
                    occupied.Add(recon);
                }
                if (side.Any(guard => guard.ArtId == "D28"))
                {
                    var lead = front.Length == 0 ? sources[i].Front[0] : front[0];
                    var cell = SkillGround().Where(candidate => candidate.x <= lead.x + 2 &&
                            ((candidate - chess).sqrMagnitude <= 16 || (candidate - lead).sqrMagnitude <= 16) &&
                            ChessOffsets.All(offset => Available(candidate + offset)))
                        .OrderBy(candidate => (candidate - lead).sqrMagnitude).ThenBy(candidate => (candidate - chess).sqrMagnitude)
                        .ThenBy(candidate => candidate.y).ThenBy(candidate => candidate.x)
                        .Select(candidate => (Vector2Int?)candidate).FirstOrDefault();
                    if (cell is not { } center) return false;
                    chess = center;
                    foreach (var offset in ChessOffsets) occupied.Add(chess + offset);
                }
                wings[i] = new FormationCampaignRules.GuardFormation(front, rear, recon, chess);
            }
            return true;

            bool Available(Vector2Int cell) => !occupied.Contains(cell) && IsLowGround(cell, terrain) &&
                CanOccupy(cell, true, terrain, entries);
        }

        static IEnumerable<Vector2Int> SkillGround()
        {
            for (int x = FirstGuardColumn; x < BlueColumn; x++)
                for (int y = 0; y < FormationBattleModel.Height; y++)
                    yield return new Vector2Int(x, y);
        }
    }
}
