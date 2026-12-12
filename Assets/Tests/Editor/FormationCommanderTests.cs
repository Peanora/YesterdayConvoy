using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationCommanderTests
    {
        const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        static FormationShopSession CreatePracticeSession(int seed, int node)
        {
            var m = typeof(FormationShopSession).GetMethod("StartPractice", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(m, Is.Not.Null);
            return (FormationShopSession)m.Invoke(null, new object[] { seed, node });
        }

        static (FormationShopSession session, FormationBattleModel model) StartCommanderBattle(
            FormationCommanderId commander, int seed = 20261208, bool practiceTier3 = true)
        {
            int node = Array.FindIndex(FormationCampaignRules.Nodes, entry => entry.Id == "2-1");
            var session = practiceTier3
                ? CreatePracticeSession(seed, node)
                : FormationShopSession.StartNew(seed, fullCampaign: true);
            session.Run.SetCommander(commander);

            var completeOpening = typeof(FormationCampaignRun).GetMethod("CompleteOpeningDelivery", AnyInstance);
            if (session.Run.OpeningRewardsPending) completeOpening?.Invoke(session.Run, null);
            while (session.Run.HasBlockingChoice)
                session.Run.Choose(0);

            if (session.Shop.Bench.Count == 0)
            {
                session.Shop.AddGold(40);
                session.Shop.Refresh(true);
                for (int i = 0; i < session.Shop.Offers.Count && session.Shop.Bench.Count < 3; i++)
                    session.Purchase(i);
            }
            var model = new FormationBattleModel(seed);
            session.ApplyTo(model);
            if (model.EnabledCount == 0 && session.Shop.Bench.Count > 0)
            {
                int row = 2;
                foreach (var piece in session.Shop.Bench.Take(2).ToArray())
                {
                    session.TryDeploy(piece.Instance, new Vector2Int(8, row));
                    row += 2;
                }
                session.ApplyTo(model);
            }
            Assert.That(model.StartBattle(), Is.True, "Battle should start cleanly for " + commander);
            return (session, model);
        }

        static void GrantEnergy(FormationBattleModel model, float amount)
        {
            var m = typeof(FormationBattleModel).GetMethod("GainCommanderEnergy", AnyInstance);
            Assert.That(m, Is.Not.Null);
            m.Invoke(model, new object[] { amount });
        }

        [Test]
        public void AllSixCommandersLoadAllThirtySixV5ArtAssets()
        {
            Assert.That(FormationCommanderCatalog.All.Length, Is.EqualTo(6));
            foreach (var def in FormationCommanderCatalog.All)
            {
                Assert.That(FormationCommanderArt.Card(def.Id), Is.Not.Null, "Missing card art for " + def.Key);
                Assert.That(FormationCommanderArt.Dossier(def.Id), Is.Not.Null, "Missing dossier art for " + def.Key);
                Assert.That(FormationCommanderArt.Hud(def.Id), Is.Not.Null, "Missing hud art for " + def.Key);
                Assert.That(FormationCommanderArt.Cutin(def.Id), Is.Not.Null, "Missing cutin art for " + def.Key);
                Assert.That(FormationCommanderArt.QIcon(def.Id), Is.Not.Null, "Missing Q icon for " + def.Key);
                Assert.That(FormationCommanderArt.EIcon(def.Id), Is.Not.Null, "Missing E icon for " + def.Key);
            }
        }

        [Test]
        public void PlaneOneLocksUltimateAndPlaneTwoUnlocksIt()
        {
            var session = FormationShopSession.StartNew(20261208, fullCampaign: true);
            session.Run.SetCommander(FormationCommanderId.Priestess);
            var completeOpening = typeof(FormationCampaignRun).GetMethod("CompleteOpeningDelivery", AnyInstance);
            if (session.Run.OpeningRewardsPending) completeOpening?.Invoke(session.Run, null);
            while (session.Run.HasBlockingChoice)
                session.Run.Choose(0);
            var model = new FormationBattleModel(20261208);
            session.ApplyTo(model);
            if (model.EnabledCount == 0 && session.Shop.Bench.Count > 0)
            {
                session.TryDeploy(session.Shop.Bench[0].Instance, new Vector2Int(8, 2));
                session.ApplyTo(model);
            }
            Assert.That(model.StartBattle(), Is.True);
            Assert.That(model.CommanderTier, Is.EqualTo(1));
            Assert.That(model.CommanderUltimateUnlocked, Is.False);
            GrantEnergy(model, 100f);
            Assert.That(model.CanCastCommanderE, Is.False);
            Assert.That(model.CanCastCommanderQ, Is.True);
        }

        [Test]
        public void SilverWolf999OverflowMmrTopLootBoxesAndGodModeWork()
        {
            var (_, model) = StartCommanderBattle(FormationCommanderId.SilverWolf999, seed: 20261210);
            Assert.That(model.CommanderEnergy, Is.EqualTo(35f).Within(0.01f));
            Assert.That(model.CommanderOverflow, Is.EqualTo(0f));

            // Overflow beyond 100 up to 60
            GrantEnergy(model, 200f);
            Assert.That(model.CommanderEnergy, Is.EqualTo(100f).Within(0.01f));
            Assert.That(model.CommanderOverflow, Is.EqualTo(60f).Within(0.01f));

            // Cast [Q] Top Loot Box
            var target = model.Defenders.First(d => d.Alive);
            Assert.That(model.TryCastCommanderQ(target.Position), Is.True);
            Assert.That(model.CommanderDamageDone, Is.GreaterThan(0f));
            Assert.That(model.CommanderQRemaining, Is.GreaterThan(7.0));

            // Refill to 100 + 40 overflow and fire [E] God Mode ON!
            GrantEnergy(model, 100f);
            float dmgBefore = model.CommanderDamageDone;
            Assert.That(model.TryCastCommanderE(target.Position), Is.True);
            Assert.That(model.CommanderOverflow, Is.EqualTo(0f));
            Assert.That(model.CommanderLastCutinTitle, Is.EqualTo("神仙模式 ON！"));

            model.Advance(2.0f);
            Assert.That(model.CommanderDamageDone, Is.GreaterThan(dmgBefore), "God Mode bounce beams & free boxes should deal damage");
            Assert.That(model.BattleGold, Is.LessThanOrEqualTo(3), "Silver Wolf battle gold must respect hard cap of 3");
        }

        [Test]
        public void HaimaoMaintenanceFreezesCountdownAndGrantsDeduplicatedCompensationGold()
        {
            var (_, model) = StartCommanderBattle(FormationCommanderId.Haimao, seed: 20261211);
            GrantEnergy(model, 100f);
            double remainingBefore = model.TimeRemaining;
            Assert.That(model.TryCastCommanderE(Vector2.zero), Is.True);
            Assert.That(model.CommanderCountdownFrozen, Is.True);

            model.Advance(2.0f);
            Assert.That(model.TimeRemaining, Is.EqualTo(remainingBefore).Within(0.06), "Countdown must stay frozen during maintenance");

            // Advance past 5.0s maintenance completion (Tier 3)
            model.Advance(3.5f);
            Assert.That(model.CommanderCountdownFrozen, Is.False);
            Assert.That(model.BattleGold, Is.EqualTo(3), "First maintenance should grant 3 compensation gold");

            // Second maintenance in same battle must NOT duplicate gold
            GrantEnergy(model, 100f);
            model.Advance(35.0f);
            if (model.Phase == FormationPhase.Fighting && model.CanCastCommanderE)
            {
                model.TryCastCommanderE(Vector2.zero);
                model.Advance(5.5f);
                Assert.That(model.BattleGold, Is.EqualTo(3), "Compensation gold must be deduplicated per battle");
            }
        }

        [Test]
        public void PriestessTheresiaVertinPhaethonSkillsExecuteCleanly()
        {
            // Priestess
            var (_, priestess) = StartCommanderBattle(FormationCommanderId.Priestess, seed: 20261212);
            Assert.That(priestess.CommanderAnalyzedDefenderIds.Count, Is.GreaterThanOrEqualTo(1));
            GrantEnergy(priestess, 100f);
            var pTarget = priestess.Defenders.First(d => d.Alive);
            Assert.That(priestess.TryCastCommanderQ(pTarget.Position), Is.True);
            GrantEnergy(priestess, 100f);
            Assert.That(priestess.TryCastCommanderE(pTarget.Position, pTarget.Id), Is.True);
            Assert.That(priestess.CommanderDamageDone, Is.GreaterThan(0f));

            // Theresia
            var (_, theresia) = StartCommanderBattle(FormationCommanderId.Theresia, seed: 20261213);
            var ally = theresia.Units.First(u => u.Enabled && u.Alive);
            ally.Health = ally.MaxHealth * 0.4f;
            Assert.That(theresia.TryCastCommanderQ(ally.Position, ally.Id), Is.True);
            Assert.That(ally.Health, Is.GreaterThan(ally.MaxHealth * 0.6f));
            GrantEnergy(theresia, 100f);
            Assert.That(theresia.TryCastCommanderE(ally.Position, ally.Id), Is.True);

            // Vertin
            var (_, vertin) = StartCommanderBattle(FormationCommanderId.Vertin, seed: 20261214);
            GrantEnergy(vertin, 10f);
            var vAlly = vertin.Units.First(u => u.Enabled && u.Alive);
            Assert.That(vertin.TryCastCommanderQ(vAlly.Position, vAlly.Id), Is.True);
            Assert.That(vertin.CommanderVertinRank(vAlly), Is.GreaterThanOrEqualTo(1));
            GrantEnergy(vertin, 100f);
            Assert.That(vertin.TryCastCommanderE(Vector2.zero), Is.True);

            // Phaethon & Fairy
            var (_, phaethon) = StartCommanderBattle(FormationCommanderId.PhaethonFairy, seed: 20261215);
            var fTarget = phaethon.Defenders.First(d => d.Alive);
            Assert.That(phaethon.TryCastCommanderQ(fTarget.Position), Is.True);
            Assert.That(phaethon.CommanderDamageDone, Is.GreaterThan(0f));
            GrantEnergy(phaethon, 100f);
            Assert.That(phaethon.TryCastCommanderE(fTarget.Position, fTarget.Id), Is.True);
            Assert.That(phaethon.CommanderDefenderIsStaggered(fTarget), Is.True);
        }
    }
}
