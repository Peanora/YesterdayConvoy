using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationVfxQualityTests
    {
        static Type CatalogType => typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.OriginalNativeFxCatalog");

        static object InvokeStatic(Type type, string name, params object[] args)
        {
            var method = type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, "Missing static method " + type.Name + "." + name);
            return method.Invoke(null, args);
        }

        [Test]
        public void NativeAttackersCatalogLoadsAllThreePrototypeUnitsWithSupportedShaders()
        {
            Assert.That(CatalogType, Is.Not.Null);
            var b08 = ((IEnumerable<string>)InvokeStatic(CatalogType, "KeysForAttacker", "B08")).ToArray();
            var b25 = ((IEnumerable<string>)InvokeStatic(CatalogType, "KeysForAttacker", "B25")).ToArray();
            var b26 = ((IEnumerable<string>)InvokeStatic(CatalogType, "KeysForAttacker", "B26")).ToArray();

            Assert.That(b08.Length, Is.EqualTo(26), "B08 should expose 26 original native prefabs.");
            Assert.That(b25.Length, Is.EqualTo(28), "B25 should expose 28 original native prefabs.");
            Assert.That(b26.Length, Is.EqualTo(12), "B26 should expose 12 original native prefabs.");

            // Defender catalog must remain intact alongside attacker catalog
            var d26 = ((IEnumerable<string>)InvokeStatic(CatalogType, "KeysFor", "D26")).ToArray();
            Assert.That(d26.Length, Is.GreaterThan(0), "NativeDefenders catalog must stay intact.");

            // Spot-check key previously unbound native prefabs are now supported
            foreach (string key in new[]
            {
                "attacker/B08/enemy_fthlgj_buff_1",
                "attacker/B08/enemy_fthlgj_phase_1_skill_2_lockon",
                "attacker/B08/enemy_fthlgj_phase_1_skill_1_hit",
                "attacker/B25/enemy_presaint_buff_a_01",
                "attacker/B25/enemy_presaint_boom_01",
                "attacker/B25/enemy_presaint_skill_01_hit",
                "attacker/B26/enemy_dylbhm_skill_2_start_01",
                "attacker/B26/enemy_dylbhm_buff_01"
            })
            {
                Assert.That((bool)InvokeStatic(CatalogType, "Supports", key), Is.True, "Expected native attacker key: " + key);
            }
        }

        [Test]
        public void AttackerNativeRoutingAndCombatPostProcessShaderAreAvailable()
        {
            var usesNative = typeof(FormationBattleController).GetMethod("UsesFormationAttackerNativeFx",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(usesNative, Is.Not.Null);
            Assert.That((bool)usesNative.Invoke(null, new object[] { "B08" }), Is.True);
            Assert.That((bool)usesNative.Invoke(null, new object[] { "B25" }), Is.True);
            Assert.That((bool)usesNative.Invoke(null, new object[] { "B26" }), Is.True);
            Assert.That((bool)usesNative.Invoke(null, new object[] { "SLUG" }), Is.False);

            var shader = Resources.Load<Shader>("FormationCombatPostProcess");
            Assert.That(shader, Is.Not.Null, "FormationCombatPostProcess shader must exist in Resources.");
        }

        [Test]
        public void GenericTenAttackersNowUseOriginalCommonVfxInsteadOfRawTriangles()
        {
            var go = new GameObject("VfxQualityTestController");
            try
            {
                var ctrl = go.AddComponent<FormationBattleController>();
                var hasImpact = typeof(FormationBattleController).GetMethod("FormationHasLegacyImpact",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var fallbackKeys = typeof(FormationBattleController).GetMethod("FormationCommonFallbackVfxKeys",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(hasImpact, Is.Not.Null);
                Assert.That(fallbackKeys, Is.Not.Null);

                var vfxArtType = typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.OriginalCombatVfxArt");
                Assert.That(vfxArtType, Is.Not.Null);
                var tryGet = vfxArtType.GetMethod("TryGet", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.That(tryGet, Is.Not.Null);

                foreach (string id in new[] { "SLUG", "M03", "M13", "M17", "M18", "M21", "M24", "M27", "M29", "M35" })
                {
                    Assert.That((bool)hasImpact.Invoke(ctrl, new object[] { id, false }), Is.True,
                        id + " should route through original common impact VFX.");
                    var keys = (string[])fallbackKeys.Invoke(null, new object[] { id });
                    Assert.That(keys.Length, Is.GreaterThan(0), id + " should declare common Arknights VFX preload keys.");
                    foreach (string k in keys)
                    {
                        var args = new object[] { k, null };
                        Assert.That((bool)tryGet.Invoke(null, args), Is.True, "Missing original common clip " + k);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
