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
    }
}
