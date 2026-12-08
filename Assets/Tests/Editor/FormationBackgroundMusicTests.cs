using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationBackgroundMusicTests
    {
        static readonly string[] ExpectedKeys =
        {
            "sixty-percent-daily",
            "sixty-percent-daily-freedom",
            "endless-construction-day",
            "last-surprise",
            "chaos-alpha",
            "meow",
            "four-armed-sword"
        };

        static string SelectTrack(string nodeKind, FormationBattleMaps.Board board)
        {
            var method = typeof(FormationBattleController).GetMethod(
                "SelectFormationBattleMusicKey",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(method, Is.Not.Null, "SelectFormationBattleMusicKey should exist on FormationBattleController.");
            return (string)method.Invoke(null, new object[] { nodeKind, board });
        }

        [Test]
        public void AllTenBoardsMapToExpectedNormalBattleTracks()
        {
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.BasaltHeatExchange), Is.EqualTo("endless-construction-day"));
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.NightFreight), Is.EqualTo("endless-construction-day"));
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.StormSubstation), Is.EqualTo("endless-construction-day"));
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.Saltworks), Is.EqualTo("endless-construction-day"));

            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.Street), Is.EqualTo("last-surprise"));
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.Hall), Is.EqualTo("last-surprise"));
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.ElevatedInterchange), Is.EqualTo("last-surprise"));

            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.SubterraneanArchive), Is.EqualTo("chaos-alpha"));
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.Ice), Is.EqualTo("chaos-alpha"));
            Assert.That(SelectTrack("普通", FormationBattleMaps.Board.Canyon), Is.EqualTo("chaos-alpha"));

            // Null / legacy demo node kinds fall back cleanly to board mapping.
            Assert.That(SelectTrack(null, FormationBattleMaps.Board.Street), Is.EqualTo("last-surprise"));
            Assert.That(SelectTrack("", FormationBattleMaps.Board.NightFreight), Is.EqualTo("endless-construction-day"));
        }

        [Test]
        public void SpecialNodeKindsOverrideBoardMapping()
        {
            foreach (FormationBattleMaps.Board board in Enum.GetValues(typeof(FormationBattleMaps.Board)))
            {
                Assert.That(SelectTrack("奖励", board), Is.EqualTo("meow"), $"Reward node on {board} should play Meow~");
                Assert.That(SelectTrack("遭遇", board), Is.EqualTo("four-armed-sword"), $"Encounter node on {board} should play Four-Armed Sword");
                Assert.That(SelectTrack("首领", board), Is.EqualTo("four-armed-sword"), $"Generic boss node on {board} should play Four-Armed Sword");
            }
        }

        [Test]
        public void AllSevenBackgroundMusicClipsExistAndStreamCleanly()
        {
            foreach (string key in ExpectedKeys)
            {
                string assetPath = $"Assets/Audio/BGM/Resources/FormationMusic/{key}.ogg";
                Assert.That(File.Exists(assetPath), Is.True, $"Missing audio asset: {assetPath}");

                var clip = Resources.Load<AudioClip>("FormationMusic/" + key);
                Assert.That(clip, Is.Not.Null, $"Resources.Load failed for FormationMusic/{key}");
                Assert.That(clip.length, Is.GreaterThan(60f), $"{key} should be a full soundtrack track");
                Assert.That(clip.channels, Is.EqualTo(2), $"{key} should be stereo");

                var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                Assert.That(importer, Is.Not.Null, $"AudioImporter missing for {assetPath}");
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.Streaming),
                    $"{key} should import as Streaming to match existing BGM tracks");
            }
        }

        [Test]
        public void SourceRecordDocumentsAllSevenTracks()
        {
            string recordPath = "docs/art/source-records/formation-background-music-2026-12-07.json";
            Assert.That(File.Exists(recordPath), Is.True, "Background music source record must exist.");
            string json = File.ReadAllText(recordPath);
            foreach (string key in ExpectedKeys)
                Assert.That(json, Does.Contain($"\"key\": \"{key}\""), $"Source record missing {key}");
        }
    }
}
