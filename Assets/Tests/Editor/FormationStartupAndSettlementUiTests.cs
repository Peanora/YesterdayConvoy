using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationStartupAndSettlementUiTests
    {
        const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        [Test]
        public void StartupArtDisplayNamesResolveAllUnitsAndDefendersWithoutRawIds()
        {
            var resolve = typeof(FormationBattleController).GetMethod("ResolveFormationArtDisplayName", AnyStatic);
            Assert.That(resolve, Is.Not.Null);

            foreach (var unit in FormationUnitCatalog.All)
            {
                string label = (string)resolve.Invoke(null, new object[] { unit.ArtId });
                Assert.That(label, Is.Not.Null.And.Not.Empty, $"Unit {unit.ArtId} should resolve to a display name.");
                Assert.That(label, Is.Not.EqualTo(unit.ArtId), $"Unit {unit.ArtId} must not expose raw internal ID.");
            }

            foreach (string defenderId in new[] { "D01", "D04", "D09", "D15", "D21", "D28", "D35" })
            {
                string label = (string)resolve.Invoke(null, new object[] { defenderId });
                Assert.That(label, Is.Not.Null.And.Not.Empty, $"Defender {defenderId} should resolve to a display name.");
                Assert.That(label, Is.Not.EqualTo(defenderId), $"Defender {defenderId} must not expose raw internal ID.");
            }
        }

        [Test]
        public void AllTenBoardsExposeDistinctChineseTerrainFlavor()
        {
            var flavorMethod = typeof(FormationBattleController).GetMethod("BoardTerrainFlavor", AnyStatic);
            Assert.That(flavorMethod, Is.Not.Null);

            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            var flavors = new HashSet<string>(StringComparer.Ordinal);
            foreach (var board in boards)
            {
                string flavor = (string)flavorMethod.Invoke(null, new object[] { board });
                Assert.That(flavor, Is.Not.Null.And.Not.Empty, $"Missing loading flavor for {board}.");
                Assert.That(flavors.Add(flavor), Is.True, $"Duplicate flavor text found for {board}.");
            }
            Assert.That(flavors.Count, Is.EqualTo(10));
        }

        [Test]
        public void BattleMapsLoadScenesKeepsParameterlessAndProgressOverloads()
        {
            var methods = typeof(FormationBattleMaps).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.Name == nameof(FormationBattleMaps.LoadScenes))
                .ToArray();
            Assert.That(methods.Any(m => m.GetParameters().Length == 0), Is.True);
            Assert.That(methods.Any(m => m.GetParameters().Length == 1), Is.True);
        }

        [Test]
        public void MatchHistoryArchivePersistsDeduplicatesCapsAndRoundTripsJson()
        {
            var archive = new FormationMatchHistoryArchive();
            var win = new FormationMatchRecord
            {
                Id = "run-win-1",
                FinishedAt = "2026-12-07 22:00",
                Won = true,
                Difficulty = 3,
                Grade = "S",
                SquadHP = 96,
                PointsAwarded = 10,
                FinalNodeId = "3-7",
                FinalNodeKind = "位面首领",
                FinalBoardName = "蓝冰雪谷",
                FinalBossName = "圣聆初雪",
                PreplanName = "后勤补给",
                AugmentNames = new[] { "全线强攻", "重装整备" },
                Lineup = new[]
                {
                    new FormationMatchUnitRecord
                    {
                        CardId = "CARD_B01", ArtId = "B01", Name = "塔露拉", Cost = 5, Star = 2,
                        EquipmentKeys = new[] { "AA", "BB", "CC" }
                    }
                },
                Traits = new[]
                {
                    new FormationMatchTraitRecord { Id = "整合", Name = "整合运动", Count = 5, ActiveLevel = 5, Grade = 3 }
                },
                FinalDamageRanking = new[]
                {
                    new FormationMatchDamageRecord
                    {
                        CardId = "CARD_B01", ArtId = "B01", Name = "塔露拉", Cost = 5, Star = 2, Damage = 148520f
                    }
                }
            };

            Assert.That(archive.Record(win), Is.True);
            Assert.That(archive.Record(win), Is.False, "Duplicate record ID must be ignored.");
            Assert.That(archive.Count, Is.EqualTo(1));
            Assert.That(archive.VictoryCount, Is.EqualTo(1));

            for (int i = 0; i < FormationMatchHistoryArchive.MaxRecords + 5; i++)
            {
                archive.Record(new FormationMatchRecord
                {
                    Id = "run-extra-" + i,
                    Won = i % 2 == 0,
                    Difficulty = 1,
                    FinalNodeId = "2-4"
                });
            }
            Assert.That(archive.Count, Is.EqualTo(FormationMatchHistoryArchive.MaxRecords));
            Assert.That(archive.Records[0].Id, Is.EqualTo("run-extra-" + (FormationMatchHistoryArchive.MaxRecords + 4)),
                "Newest record must appear first.");

            // Round-trip via JSON preserving full lineup, equipment, traits and damage ranking
            var small = new FormationMatchHistoryArchive();
            small.Record(win);
            var restored = FormationMatchHistoryArchive.FromJson(small.ToJson());
            Assert.That(restored.Count, Is.EqualTo(1));
            var r = restored.Records[0];
            Assert.That(r.Grade, Is.EqualTo("S"));
            Assert.That(r.FinalBossName, Is.EqualTo("圣聆初雪"));
            Assert.That(r.Lineup.Length, Is.EqualTo(1));
            Assert.That(r.Lineup[0].EquipmentKeys, Is.EqualTo(new[] { "AA", "BB", "CC" }));
            Assert.That(r.Traits.Length, Is.EqualTo(1));
            Assert.That(r.Traits[0].Grade, Is.EqualTo(3));
            Assert.That(r.FinalDamageRanking.Length, Is.EqualTo(1));
            Assert.That(r.FinalDamageRanking[0].Damage, Is.EqualTo(148520f).Within(.1f));
            Assert.That(r.TotalFinalDamage, Is.EqualTo(148520f).Within(.1f));
        }
    }
}
