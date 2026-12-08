using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationPvpTests
    {
        static FormationPvpUnitSnapshot MakeUnit(string artId, int star, float col, float row, int instance, string[] items = null, int talulahCost = 3)
        {
            var spec = FormationCampaignRules.Find(artId);
            Assert.That(spec, Is.Not.Null, "Unknown unit: " + artId);
            return new FormationPvpUnitSnapshot
            {
                Instance = instance,
                CardId = spec.CardId,
                ArtId = spec.Id == "TAL" ? "TALULAH_TRIAL" : spec.Id == "WIS" ? "WISADEL_APRIL" : spec.Id == "SLUG" ? "ORIGINIUM_SLUG" : spec.Id,
                Name = spec.Name,
                Star = star,
                SpawnX = col,
                SpawnY = row,
                Items = items ?? Array.Empty<string>(),
                TalulahCost = talulahCost,
                WisadelSkill = 3
            };
        }

        [Test]
        public void TftRulesStageScheduleCoversCreepsAugmentsAndDrafts()
        {
            // Stage 1: 1-1, 1-2, 1-3 are Creep rounds
            for (int r = 1; r <= 3; r++)
            {
                var e = FormationPvpRules.DescribeRound(r);
                Assert.That(e.Label, Is.EqualTo($"1-{r}"));
                Assert.That(e.Kind, Is.EqualTo(PvpRoundKind.Creep));
                Assert.That(FormationPvpRules.ComputeRoundLossDamage(r, 4), Is.EqualTo(0), "Creep rounds must not damage Tactician HP.");
                Assert.That(FormationPvpRules.BuildCreepSquad(r).Length, Is.GreaterThanOrEqualTo(2));
            }

            // 2-1, 3-2, 4-2 are Augment rounds (classic TFT)
            Assert.That(FormationPvpRules.DescribeRound(4).Label, Is.EqualTo("2-1"));
            Assert.That(FormationPvpRules.DescribeRound(4).HasAugment, Is.True);
            Assert.That(FormationPvpRules.DescribeRound(11).Label, Is.EqualTo("3-2"));
            Assert.That(FormationPvpRules.DescribeRound(11).HasAugment, Is.True);
            Assert.That(FormationPvpRules.DescribeRound(17).Label, Is.EqualTo("4-2"));
            Assert.That(FormationPvpRules.DescribeRound(17).HasAugment, Is.True);

            // 2-4, 3-4, 4-4 are Draft + PvP rounds
            Assert.That(FormationPvpRules.DescribeRound(7).Label, Is.EqualTo("2-4"));
            Assert.That(FormationPvpRules.DescribeRound(7).Kind, Is.EqualTo(PvpRoundKind.DraftAndPvp));
            Assert.That(FormationPvpRules.DescribeRound(13).Label, Is.EqualTo("3-4"));
            Assert.That(FormationPvpRules.DescribeRound(13).Kind, Is.EqualTo(PvpRoundKind.DraftAndPvp));

            // 2-6, 3-6, 4-6 are mid/late Creep rounds
            Assert.That(FormationPvpRules.DescribeRound(9).Label, Is.EqualTo("2-6"));
            Assert.That(FormationPvpRules.DescribeRound(9).Kind, Is.EqualTo(PvpRoundKind.Creep));
            Assert.That(FormationPvpRules.DescribeRound(15).Label, Is.EqualTo("3-6"));
            Assert.That(FormationPvpRules.DescribeRound(15).Kind, Is.EqualTo(PvpRoundKind.Creep));
            Assert.That(FormationPvpRules.DescribeRound(21).Label, Is.EqualTo("4-6"));
            Assert.That(FormationPvpRules.DescribeRound(21).Kind, Is.EqualTo(PvpRoundKind.Creep));

            // TFT Tactician damage & streak economy
            Assert.That(FormationPvpRules.ComputeRoundLossDamage(4, 3), Is.EqualTo(4 + 6)); // Stage 2 base 4 + 3*2
            Assert.That(FormationPvpRules.StreakBonusGold(1), Is.EqualTo(0));
            Assert.That(FormationPvpRules.StreakBonusGold(2), Is.EqualTo(1));
            Assert.That(FormationPvpRules.StreakBonusGold(4), Is.EqualTo(2));
            Assert.That(FormationPvpRules.StreakBonusGold(5), Is.EqualTo(3));

            // TFT hyperbolic defense formula
            Assert.That(FormationPvpRules.DefenseMultiplier(0f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(FormationPvpRules.DefenseMultiplier(100f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(FormationPvpRules.DefenseMultiplier(-25f), Is.EqualTo(1.2f).Within(0.001f));
        }

        [Test]
        public void AllFortySevenUnitsHaveBalancedTftPvpStats()
        {
            Assert.That(FormationCampaignRules.AllUnits.Length, Is.GreaterThanOrEqualTo(46));
            foreach (var unit in FormationCampaignRules.AllUnits)
            {
                var s1 = FormationPvpRules.StatsForUnit(unit.CardId, 1);
                var s2 = FormationPvpRules.StatsForUnit(unit.CardId, 2);
                var s3 = FormationPvpRules.StatsForUnit(unit.CardId, 3);

                Assert.That(s1.MaxHealth, Is.InRange(420f, 1850f), $"{unit.Name} 1* HP out of TFT bounds");
                Assert.That(s1.Attack, Is.InRange(34f, 145f), $"{unit.Name} 1* ATK out of TFT bounds");
                Assert.That(s2.MaxHealth / s1.MaxHealth, Is.EqualTo(1.8f).Within(0.05f), $"{unit.Name} 2* HP ratio");
                Assert.That(s2.Attack / s1.Attack, Is.EqualTo(1.5f).Within(0.05f), $"{unit.Name} 2* ATK ratio");
                Assert.That(s3.MaxHealth, Is.GreaterThan(s2.MaxHealth), $"{unit.Name} 3* HP must exceed 2*");
                Assert.That(s3.Attack, Is.GreaterThan(s2.Attack), $"{unit.Name} 3* ATK must exceed 2*");
            }
        }

        [Test]
        public void SymmetricMirrorDuelIsDeterministicAndProducesIdenticalHashes()
        {
            var blue = new FormationPvpRosterSnapshot
            {
                PlayerName = "蓝方",
                Side = 0,
                Round = 8,
                Units = new[]
                {
                    MakeUnit("M28", 2, 8, 3, 1, new[] { "DD", "EE" }),
                    MakeUnit("M14", 2, 2, 2, 2, new[] { "CF", "FF" }),
                    MakeUnit("M12", 2, 2, 5, 3, new[] { "AF" }),
                    MakeUnit("M25", 2, 1, 3, 4, new[] { "CE" }),
                    MakeUnit("B04", 2, 8, 5, 5, new[] { "AA", "AB" }),
                }
            };
            var red = blue.Clone();
            red.PlayerName = "红方";
            red.Side = 1;

            var modelA = new FormationPvpBattleModel();
            modelA.SetupPvpMatch(8, 20261208, blue, red);
            modelA.SimulateToCompletion();
            var sumA = modelA.BuildSummary();

            var modelB = new FormationPvpBattleModel();
            modelB.SetupPvpMatch(8, 20261208, blue, red);
            modelB.SimulateToCompletion();
            var sumB = modelB.BuildSummary();

            Assert.That(sumA.StateHash, Is.EqualTo(sumB.StateHash));
            Assert.That(sumA.WinnerSide, Is.EqualTo(sumB.WinnerSide));
            Assert.That(sumA.BlueRemaining, Is.EqualTo(sumB.BlueRemaining));
            Assert.That(sumA.RedRemaining, Is.EqualTo(sumB.RedRemaining));
            Assert.That(sumA.DurationSeconds, Is.EqualTo(sumB.DurationSeconds).Within(0.001f));
            Assert.That(sumA.DurationSeconds, Is.InRange(5.0f, 55.0f), "PvP battle duration should stay in crisp window.");
            Assert.That(modelA.PresentationActions.Count, Is.GreaterThan(0), "PvP attacks and skills must emit presentation actions for VFX and combat audio.");
            Assert.That(modelA.Hits.Any(h => !h.Heal && h.Amount > 0 && h.Action != null), Is.True, "PvP hits must carry damage numbers and action metadata.");
        }

        [Test]
        public void CreepRoundDefendersRemainStationaryLikePve()
        {
            var blue = new FormationPvpRosterSnapshot
            {
                PlayerName = "蓝方",
                Units = new[]
                {
                    MakeUnit("M29", 1, 8, 2, 1),
                    MakeUnit("M11", 1, 2, 5, 2)
                }
            };
            var battle = new FormationPvpBattleModel();
            battle.SetupCreepRound(1, 20261208, blue);
            var initialCreepPos = battle.Units.Where(u => u.IsCreep).ToDictionary(u => u.Id, u => u.Position);
            Assert.That(initialCreepPos.Count, Is.GreaterThanOrEqualTo(2));

            battle.StartBattle();
            for (int i = 0; i < 40; i++) battle.Advance(0.1f);

            foreach (var creep in battle.Units.Where(u => u.IsCreep))
                Assert.That(Vector2.Distance(creep.Position, initialCreepPos[creep.Id]), Is.LessThan(0.001f),
                    $"Creep {creep.Name} must stay stationary in PvE creep rounds.");
        }

        [Test]
        public void PvpBalanceVerifiesHigherStarWinsAndTtkAvoidsOneShotOrStall()
        {
            // 1) 2-star team cleanly beats identical 1-star team
            var oneStar = new FormationPvpRosterSnapshot
            {
                PlayerName = "一星队",
                Units = new[]
                {
                    MakeUnit("M29", 1, 8, 2, 1),
                    MakeUnit("M30", 1, 8, 5, 2),
                    MakeUnit("M31", 1, 2, 3, 3),
                    MakeUnit("M11", 1, 2, 5, 4),
                }
            };
            var twoStar = new FormationPvpRosterSnapshot
            {
                PlayerName = "二星队",
                Units = new[]
                {
                    MakeUnit("M29", 2, 8, 2, 11),
                    MakeUnit("M30", 2, 8, 5, 12),
                    MakeUnit("M31", 2, 2, 3, 13),
                    MakeUnit("M11", 2, 2, 5, 14),
                }
            };

            var starDuel = new FormationPvpBattleModel();
            starDuel.SetupPvpMatch(6, 1001, oneStar, twoStar);
            starDuel.SimulateToCompletion();
            Assert.That(starDuel.WinnerSide, Is.EqualTo((int)PvpSide.Red), "2-star squad must defeat identical 1-star squad.");
            Assert.That(starDuel.Clock, Is.GreaterThan(4.5), "Fight should not be an instant 1-second wipe.");

            // 2) Late-game 5-cost comp vs 5-cost comp should not one-shot in <4 seconds
            var lateBlue = new FormationPvpRosterSnapshot
            {
                PlayerName = "整合雪怪",
                Units = new[]
                {
                    MakeUnit("M20", 2, 9, 3, 1, new[] { "DD", "EE" }),
                    MakeUnit("M14", 2, 2, 2, 2, new[] { "CF", "AF" }),
                    MakeUnit("TAL", 2, 2, 5, 3, new[] { "FF", "CC" }, talulahCost: 5),
                    MakeUnit("M12", 2, 1, 3, 4),
                    MakeUnit("M13", 2, 8, 5, 5),
                    MakeUnit("M25", 2, 1, 5, 6),
                }
            };
            var lateRed = new FormationPvpRosterSnapshot
            {
                PlayerName = "泥岩深池",
                Units = new[]
                {
                    MakeUnit("M28", 2, 9, 3, 21, new[] { "DD", "EE" }),
                    MakeUnit("M27", 2, 8, 5, 22),
                    MakeUnit("M42", 2, 2, 2, 23, new[] { "CF" }),
                    MakeUnit("B08", 2, 2, 5, 24, new[] { "FF", "AF" }),
                    MakeUnit("M32", 2, 1, 3, 25),
                    MakeUnit("B10", 2, 1, 5, 26),
                }
            };
            var lateDuel = new FormationPvpBattleModel();
            lateDuel.SetupPvpMatch(16, 2002, lateBlue, lateRed);
            lateDuel.SimulateToCompletion();
            Assert.That(lateDuel.Clock, Is.InRange(5.0, 55.0), $"Late-game PvP fight duration was {lateDuel.Clock:0.0}s.");
            Assert.That(lateDuel.WinnerSide == (int)PvpSide.Blue || lateDuel.WinnerSide == (int)PvpSide.Red, Is.True, "Late-game duel should decisively resolve.");

            // 3) Pure tank + healer mirror triggers Overtime and resolves before hard cap
            var tankBlue = new FormationPvpRosterSnapshot
            {
                PlayerName = "铁桶蓝",
                Units = new[]
                {
                    MakeUnit("M18", 2, 8, 3, 31, new[] { "DD", "EE", "CD" }),
                    MakeUnit("M25", 2, 2, 3, 32, new[] { "CE", "CC" }),
                }
            };
            var tankRed = tankBlue.Clone();
            tankRed.PlayerName = "铁桶红";
            var tankDuel = new FormationPvpBattleModel();
            tankDuel.SetupPvpMatch(10, 3003, tankBlue, tankRed);
            tankDuel.SimulateToCompletion();
            Assert.That(tankDuel.Phase == FormationPhase.Won || tankDuel.Phase == FormationPhase.Lost, Is.True);
            Assert.That(tankDuel.Clock, Is.LessThanOrEqualTo(FormationPvpRules.MaxCombatSeconds + 0.05));
        }

        [Test]
        public void RoomCodeEncodesAndDecodesIpv4AndDirectAddresses()
        {
            string code = FormationPvpRoomCode.Encode("192.168.1.42", 27460);
            Assert.That(code, Does.StartWith("YC-"));
            Assert.That(FormationPvpRoomCode.TryDecode(code, 27460, out string ip, out int port), Is.True);
            Assert.That(ip, Is.EqualTo("192.168.1.42"));
            Assert.That(port, Is.EqualTo(27460));

            Assert.That(FormationPvpRoomCode.TryDecode("10.0.0.8:28000", 27460, out ip, out port), Is.True);
            Assert.That(ip, Is.EqualTo("10.0.0.8"));
            Assert.That(port, Is.EqualTo(28000));

            Assert.That(FormationPvpRoomCode.TryDecode("127.0.0.1", 27460, out ip, out port), Is.True);
            Assert.That(ip, Is.EqualTo("127.0.0.1"));
            Assert.That(port, Is.EqualTo(27460));

            Assert.That(FormationPvpRoomCode.TryDecode("not-a-valid-code", 27460, out _, out _), Is.False);
        }

        [Test]
        public void LanHostAndClientExchangeFullPvpRoundsOverLoopbackTcp()
        {
            using var host = new FormationPvpMatchSession();
            using var client = new FormationPvpMatchSession();

            var cfg = new FormationPvpConfig
            {
                RoomName = "LoopbackTest",
                StartingHp = 100,
                PrepSeconds = 0, // manual ready for crisp test control
                StartingGold = 10,
                MapBoard = (int)FormationBattleMaps.Board.Canyon
            };

            Assert.That(host.HostLanRoom("房主A", cfg, port: 0), Is.True);
            int port = host.Network.ListenPort;
            Assert.That(port, Is.GreaterThan(0));

            Assert.That(client.JoinLanRoom("访客B", $"127.0.0.1:{port}"), Is.True);

            // Wait for TCP handshake + Hello + LobbyState
            PumpBothUntil(host, client, () => host.OpponentConnected && client.OpponentConnected, 4000);
            Assert.That(host.OpponentConnected, Is.True);
            Assert.That(client.OpponentConnected, Is.True);

            client.ToggleGuestLobbyReady();
            PumpBothUntil(host, client, () => host.GuestLobbyReady, 2000);
            Assert.That(host.GuestLobbyReady, Is.True);

            // Start match on both
            Assert.That(host.HostStartLanMatch(seedOverride: 20261208), Is.True);
            PumpBothUntil(host, client, () => host.Phase == PvpMatchPhase.Preparation && client.Phase == PvpMatchPhase.Preparation, 3000);
            Assert.That(host.Round, Is.EqualTo(1));
            Assert.That(client.Round, Is.EqualTo(1));
            Assert.That(host.CurrentSchedule.Kind, Is.EqualTo(PvpRoundKind.Creep));

            // Verify opening delivery delivers 3 starters to bench (not auto-deployed to board)
            Assert.That(host.LocalSession.Run.OpeningRewardsPending, Is.True, "PvP match should start with opening delivery pending.");
            Assert.That(host.LocalSession.Shop.Bench.Count, Is.EqualTo(0));
            var completeOpening = typeof(FormationShopSession).GetMethod("CompleteOpeningDelivery",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            Assert.That(completeOpening, Is.Not.Null);
            Assert.That((bool)completeOpening.Invoke(host.LocalSession, null), Is.True);
            Assert.That(host.LocalSession.Shop.Bench.Count, Is.EqualTo(3), "Opening delivery must grant 3 starters to bench.");
            Assert.That(host.LocalSession.Seats.Lineup(host.LocalSession.Shop.Bench).Count(), Is.EqualTo(0), "Starters must land in bench, not auto-deployed.");
            Assert.That((bool)completeOpening.Invoke(client.LocalSession, null), Is.True);
            host.AutoDeployFromBenchIfEmpty();
            client.AutoDeployFromBenchIfEmpty();

            // Verify BOTH Host and Client can cancel Ready cleanly without premature launch!
            Assert.That(client.ToggleLocalReady(null), Is.True);
            Assert.That(client.Phase, Is.EqualTo(PvpMatchPhase.WaitingForOpponent));
            PumpBothUntil(host, client, () => host.OpponentReady, 2000);
            Assert.That(host.OpponentReady, Is.True);

            // Client cancels ready -> Host must clear guestPendingSnapshot and OpponentReady
            Assert.That(client.ToggleLocalReady(null), Is.True);
            Assert.That(client.LocalReady, Is.False);
            Assert.That(client.Phase, Is.EqualTo(PvpMatchPhase.Preparation));
            PumpBothUntil(host, client, () => !host.OpponentReady, 2000);
            Assert.That(host.OpponentReady, Is.False);

            // Now Host readies alone -> MUST stay in WaitingForOpponent (not launch with stale client lineup!)
            Assert.That(host.ToggleLocalReady(null), Is.True);
            Assert.That(host.Phase, Is.EqualTo(PvpMatchPhase.WaitingForOpponent));
            // Host cancels ready too
            Assert.That(host.ToggleLocalReady(null), Is.True);
            Assert.That(host.LocalReady, Is.False);
            Assert.That(host.Phase, Is.EqualTo(PvpMatchPhase.Preparation));

            // Play through Stage 1 Creeps (Rounds 1, 2, 3) into Stage 2-1 Augment + PvP!
            for (int r = 1; r <= 4; r++)
            {
                Assert.That(host.Round, Is.EqualTo(r));
                Assert.That(client.Round, Is.EqualTo(r));

                if (host.PendingAugments.Count > 0) host.ChooseAugment(0);
                if (client.PendingAugments.Count > 0) client.ChooseAugment(0);
                if (host.PendingDraftOptions.Count > 0) host.ChooseDraftOption(0);
                if (client.PendingDraftOptions.Count > 0) client.ChooseDraftOption(0);

                Assert.That(host.CommitLocalReady(null), Is.True);
                Assert.That(client.CommitLocalReady(null), Is.True);

                PumpBothUntil(host, client, () => host.Phase == PvpMatchPhase.Fighting && client.Phase == PvpMatchPhase.Fighting, 3000);
                Assert.That(host.Phase, Is.EqualTo(PvpMatchPhase.Fighting));
                Assert.That(client.Phase, Is.EqualTo(PvpMatchPhase.Fighting));

                // Fast-forward battle ticks cleanly
                PumpBothUntil(host, client, () =>
                    host.Phase is PvpMatchPhase.RoundSummary or PvpMatchPhase.MatchFinished &&
                    client.Phase is PvpMatchPhase.RoundSummary or PvpMatchPhase.MatchFinished, 6000, dt: 0.25f);

                if (r == 4) // 2-1 PvP round! Verify bit-for-bit hash & HP agreement!
                {
                    Assert.That(host.LastSummary, Is.Not.Null);
                    Assert.That(client.LastSummary, Is.Not.Null);
                    Assert.That(host.LastSummary.StateHash, Is.EqualTo(client.LastSummary.StateHash),
                        "Host and Client must compute identical deterministic PvP combat hashes.");
                    Assert.That(host.BlueHp, Is.EqualTo(client.BlueHp));
                    Assert.That(host.RedHp, Is.EqualTo(client.RedHp));
                    Assert.That(host.BlueHp + host.RedHp, Is.LessThan(200), "2-1 PvP round must deal Tactician HP damage.");
                }
                else
                {
                    // Creep rounds deal 0 Tactician HP damage and enqueue real 3D ground reward orbs!
                    Assert.That(host.BlueHp, Is.EqualTo(100));
                    Assert.That(client.RedHp, Is.EqualTo(100));
                    Assert.That(host.LocalSession.Run.PendingBalls.Count, Is.GreaterThanOrEqualTo(2),
                        "Creep round must drop clickable 3D ground reward orbs.");
                    int goldBeforeOrbs = host.LocalSession.Shop.Gold;
                    host.LocalSession.Run.CollectAllPendingPvpBalls();
                    Assert.That(host.LocalSession.Shop.Gold, Is.GreaterThan(goldBeforeOrbs), "Opening ground orbs must deliver loot gold.");
                    client.LocalSession.Run.CollectAllPendingPvpBalls();
                    host.AdvanceToNextRound();
                    client.AdvanceToNextRound();
                }
            }
        }

        [Test]
        public void LocalVsAiMatchPlaysCompleteTftGameToFinish()
        {
            using var session = new FormationPvpMatchSession();
            var cfg = new FormationPvpConfig
            {
                StartingHp = 60,
                PrepSeconds = 0,
                StartingGold = 8,
                MapBoard = (int)FormationBattleMaps.Board.Canyon
            };
            session.StartLocalVsAi("测试玩家", cfg, seedOverride: 998877);

            bool sawCreep = false, sawAugment = false, sawDraft = false, sawPvp = false;
            int safetySteps = 0;

            while (session.Phase != PvpMatchPhase.MatchFinished && safetySteps++ < 400 && session.Round <= 40)
            {
                if (session.Phase == PvpMatchPhase.Preparation)
                {
                    if (session.CurrentSchedule.Kind == PvpRoundKind.Creep) sawCreep = true;
                    if (session.CurrentSchedule.Kind == PvpRoundKind.Pvp) sawPvp = true;
                    if (session.PendingAugments.Count > 0)
                    {
                        sawAugment = true;
                        session.ChooseAugment(0);
                    }
                    if (session.PendingDraftOptions.Count > 0)
                    {
                        sawDraft = true;
                        session.ChooseDraftOption(0);
                    }
                    // Spend some gold leveling/buying so player competes realistically
                    var shop = session.LocalSession.Shop;
                    if (shop.Gold >= 14 && shop.Level < 8) shop.Upgrade();
                    for (int i = 0; i < 5; i++)
                        if (!string.IsNullOrEmpty(shop.Offers[i]) && shop.Gold >= shop.Price(shop.Offers[i]))
                        {
                            session.LocalSession.Purchase(i);
                            if (shop.PendingTalulahChoice != 0) shop.ResolveTalulah(true);
                        }
                    Assert.That(session.CommitLocalReady(null), Is.True);
                }
                else if (session.Phase == PvpMatchPhase.Fighting)
                {
                    session.ActiveBattle?.SimulateToCompletion();
                    session.Tick(0.05f, null);
                }
                else if (session.Phase == PvpMatchPhase.RoundSummary)
                {
                    session.AdvanceToNextRound();
                }
            }

            Assert.That(session.Phase, Is.EqualTo(PvpMatchPhase.MatchFinished), "Match should conclude with a winner within 40 rounds.");
            Assert.That(sawCreep, Is.True, "Should play Stage 1 Creep rounds.");
            Assert.That(sawAugment, Is.True, "Should trigger 2-1 Augment choice.");
            Assert.That(sawDraft, Is.True, "Should trigger 2-4 Draft choice.");
            Assert.That(sawPvp, Is.True, "Should play PvP rounds.");
            Assert.That(session.MatchWinnerSide == (int)PvpSide.Blue || session.MatchWinnerSide == (int)PvpSide.Red, Is.True);
            Assert.That(Math.Min(session.BlueHp, session.RedHp), Is.EqualTo(0));
        }

        static void PumpBothUntil(FormationPvpMatchSession host, FormationPvpMatchSession client, Func<bool> condition, int timeoutMs, float dt = 0.02f)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline && !condition())
            {
                host.Tick(dt, null);
                client.Tick(dt, null);
                Thread.Sleep(5);
            }
        }
    }
}
