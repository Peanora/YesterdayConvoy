using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationUiAudioTests
    {
        static Type UiSoundEnumType =>
            typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.FormationUiSound");

        [Test]
        public void AllTwentySixUiSoundSlotsLoadAndImportForLowLatency()
        {
            var enumType = UiSoundEnumType;
            Assert.That(enumType, Is.Not.Null, "FormationUiSound enum should exist.");
            var specMethod = typeof(FormationBattleController).GetMethod(
                "FormationUiSoundSpec",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(specMethod, Is.Not.Null, "FormationUiSoundSpec should exist.");

            var values = Enum.GetValues(enumType);
            Assert.That(values.Length, Is.EqualTo(26), "Expected 26 logical UI SFX slots.");

            foreach (var value in values)
            {
                var spec = specMethod.Invoke(null, new[] { value });
                string resource = (string)spec.GetType().GetField("Item1").GetValue(spec);
                float volume = (float)spec.GetType().GetField("Item2").GetValue(spec);

                Assert.That(volume, Is.InRange(.25f, .60f), $"{value} volume should stay in gentle UI range.");
                string assetPath = $"Assets/Audio/SFX/Resources/FormationUi/{resource}.wav";
                Assert.That(File.Exists(assetPath), Is.True, $"Missing UI SFX file: {assetPath}");

                var clip = Resources.Load<AudioClip>("FormationUi/" + resource);
                Assert.That(clip, Is.Not.Null, $"Resources.Load failed for FormationUi/{resource}");
                Assert.That(clip.length, Is.GreaterThan(.05f), $"{value} ({resource}) should contain audible audio.");
                Assert.That(clip.channels, Is.EqualTo(2), $"{value} ({resource}) should be stereo.");

                var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                Assert.That(importer, Is.Not.Null, $"AudioImporter missing for {assetPath}");
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad),
                    $"{resource} should import as DecompressOnLoad for low-latency UI playback.");
            }
        }

        [Test]
        public void MixBalanceMatchesConfirmedBgmAndCombatLevels()
        {
            const BindingFlags ConstFlags = BindingFlags.NonPublic | BindingFlags.Static;
            float lobby = (float)typeof(FormationBattleController).GetField("LobbyMusicVolume", ConstFlags).GetRawConstantValue();
            float prep = (float)typeof(FormationBattleController).GetField("PreparationMusicVolume", ConstFlags).GetRawConstantValue();
            float battle = (float)typeof(FormationBattleController).GetField("BattleMusicVolume", ConstFlags).GetRawConstantValue();
            float boss = (float)typeof(FormationBattleController).GetField("BossMusicVolume", ConstFlags).GetRawConstantValue();
            float combat = (float)typeof(FormationBattleController).GetField("FormationAudioVolume", ConstFlags).GetRawConstantValue();

            Assert.That(lobby, Is.EqualTo(.16f).Within(.001f));
            Assert.That(prep, Is.EqualTo(.16f).Within(.001f));
            Assert.That(battle, Is.EqualTo(.18f).Within(.001f));
            Assert.That(boss, Is.EqualTo(.20f).Within(.001f));
            Assert.That(combat, Is.EqualTo(.36f).Within(.001f));
            Assert.That(combat, Is.GreaterThan(boss), "Combat SFX should remain clearly above boss BGM.");
        }

        [Test]
        public void SourceRecordDocumentsAllTwentySixUiSlots()
        {
            string recordPath = "docs/art/source-records/formation-ui-sfx-2026-12-07.json";
            Assert.That(File.Exists(recordPath), Is.True, "UI SFX source record must exist.");
            string json = File.ReadAllText(recordPath);
            string[] expectedSlots =
            {
                "ui-hover", "ui-click", "ui-cancel", "ui-drawer-open", "ui-drawer-close", "ui-reject",
                "shop-refresh", "shop-buy", "shop-sell", "star-up-2", "star-up-3", "shop-lock", "shop-unlock",
                "board-pickup", "board-deploy", "board-bench", "equip-base", "equip-craft",
                "consumable-remover", "consumable-reforger", "consumable-duplicator",
                "decision-confirm", "reward-ball", "battle-start", "battle-victory", "battle-defeat"
            };
            foreach (string slot in expectedSlots)
                Assert.That(json, Does.Contain($"\"slot\": \"{slot}\""), $"UI SFX source record missing {slot}");
        }
    }
}
