using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignEvidence
    {
        static bool PlaneBossesRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-formationPlaneBossesSmokeTest") >= 0;

        [Serializable]
        sealed class PlaneBossOpening
        {
            public string node, board, artId, scoutSprite, firstHitMotion, music;
            public int seed, totalHealth;
            public float bodyScale, firstHitDamage;
            public double firstHitAt;
        }

        IEnumerator VerifyPlaneBosses()
        {
            result.scope = "Rendered Windows Player. Deterministic new formal campaigns use fixture wins for earlier nodes. " +
                "Legal preset attackers fight the real finale opening at 1x with no stats or hits injected. " +
                "Scouting, first damage, music and pause are checked for all nine boss and finale pairs. Wins and later phases are outside this fixture.";

            var nodes = FormationCampaignRules.Nodes.Where(node => node.Kind == "首领").ToArray();
            var covered = new HashSet<(string Node, string Boss)>();
            const int requiredPairs = 9;
            for (int attempt = 0; attempt < 32 && covered.Count < requiredPairs; attempt++)
            {
                if (attempt != 0) controller.ResetDemo();
                var run = controller.Campaign;
                int seed = run.DefenseSeed;
                var missing = nodes.Select(node => (Node: node, Plan: FormationPlaneBossPlan.Resolve(seed, node)))
                    .Where(entry => !covered.Contains((entry.Node.Id, entry.Plan.Boss.ArtId))).ToArray();
                if (missing.Length == 0) continue;

                Assert(!run.IsPractice && !controller.Shop.UnlimitedGold, $"Seed {seed} opens a finite formal challenge");
                yield return WaitForOpeningDelivery();
                yield return ResolveChoices();
                bool deployed = false;
                foreach (var entry in missing)
                {
                    yield return AdvanceFormalFinaleFixture(entry.Node.Id);
                    if (!deployed)
                    {
                        StageDefenseEvidenceRoster(entry.Node.Plane, false);
                        deployed = true;
                    }
                    yield return VerifyPlaneBossOpening(entry.Node, entry.Plan.Boss, entry.Plan.TotalHealth, seed);
                    covered.Add((entry.Node.Id, entry.Plan.Boss.ArtId));
                }
            }
            Assert(covered.Count == requiredPairs, $"Rendered all {requiredPairs} finale and boss combinations");
        }

        IEnumerator AdvanceFormalFinaleFixture(string target)
        {
            while (controller.Campaign.CurrentNode.Id != target)
            {
                var run = controller.Campaign;
                var node = run.CurrentNode;
                if (node.Kind == "补给") yield return ResolveChoices();
                else if (!run.NodeSettled)
                {
                    int count = run.DefenseCount(node);
                    Assert(run.SettleBattle(true, 1, count, 0, false) != null,
                        $"Fixture win receipt for {node.Id}");
                }
                yield return WaitForStrategyUi(() => run.CurrentNode != node || controller.ContinueCampaign(),
                    $"Advance past {node.Id} through the formal campaign controller");
                yield return ResolveChoices();
            }
        }

        IEnumerator VerifyPlaneBossOpening(FormationCampaignRules.NodeDefinition node,
            FormationCampaignRules.BossDefinition expected, int totalHealth, int seed)
        {
            var model = controller.Model;
            var board = FormationBattleMaps.ForNode(node.Id, node.Plane);
            var prefix = node.Id + "-" + expected.ArtId;
            result.node = node.Id;
            Assert(controller.maps.ActiveBoard == board && controller.maps.ActiveScene.path == FormationBattleMaps.ScenePath(board),
                $"{prefix} loads the authored formal map");
            Assert(controller.Campaign.DefenseCount(node) == 1 && model.Defenders.Count == 1 && model.GuardFormationId == expected.ArtId,
                $"{prefix} scouts a solo boss from this run's draw");
            var guard = model.Defenders.Single();
            var centre = new Vector2(FormationBattleModel.Width - 5, 4);
            Assert(guard.ArtId == expected.ArtId && model.IsBossDefender(guard) && model.BossAlive && guard.HasBossHealthPhases &&
                guard.BossHealthPhase == 1 && guard.Position == centre && model.Terrain.CanPlaceDefender(centre) &&
                model.Terrain.IsWalkable(centre) && model.Terrain.HeightAt(centre) == 0,
                $"{prefix} uses the full boss state and legal centre tile");
            Assert(Mathf.Approximately(guard.MaxHealth + model.GuardFutureHealth(guard), totalHealth) &&
                model.LimitSeconds == node.TimeLimit, $"{prefix} applies the finale's all-phase HP budget and timer");

            // A fixture can advance several nodes in one frame. Let the camera register this round before scouting.
            yield return null;
            yield return ReadyArt();
            controller.SetFormationView(true);
            yield return WaitForScoutingView(true);
            var body = PlaneBossBody(guard);
            float scale = expected.ArtId switch { "D27" => 3.65f, "D31" => 2.6f, _ => 2.2f };
            Assert(body != null && Mathf.Approximately(body.transform.localScale.x, scale),
                $"{prefix} renders the source body at giant boss scale during scouting");
            var sample = new PlaneBossOpening
            {
                node = node.Id, board = board.ToString(), artId = expected.ArtId, seed = seed, totalHealth = totalHealth,
                scoutSprite = body.sprite.name, bodyScale = body.transform.localScale.x,
            };
            result.planeBossOpenings.Add(sample);
            yield return Frame(prefix + "-scout");
            controller.SetFormationView(false);
            yield return WaitForScoutingView(false);

            controller.StartBattle();
            Assert(model.Phase == FormationPhase.Fighting && model.Speed == 1, $"{prefix} starts through the normal battle command at 1x");
            guard = model.Defenders.Single();
            Assert(guard.ArtId == expected.ArtId && guard.Position == centre && guard.BossHealthPhase == 1,
                $"{prefix} starts with the scouted boss and position");
            FormationHit firstHit = null;
            yield return WaitForStrategyUi(() =>
            {
                firstHit = model.Hits.FirstOrDefault(hit => hit.FromId == guard.Id && hit.Amount > 0 && hit.Action != null);
                return firstHit != null;
            }, $"{prefix} lands a real source action in combat", timeoutSeconds: 55);

            sample.firstHitAt = firstHit.At;
            sample.firstHitDamage = firstHit.Amount;
            sample.firstHitMotion = firstHit.Action.Animation;
            sample.music = controller.BossPhaseMusic?.clip?.name;
            Assert(!string.IsNullOrEmpty(sample.firstHitMotion) && !string.IsNullOrEmpty(sample.music) &&
                guard.BossHealthPhase == 1, $"{prefix} runs its first-stage motion and dedicated music");
            if (guard.IsSnowBoss)
                Assert(model.SnowBossSnow(guard).Count > 0 && SnowBossGroundIsLegal(model, guard),
                    $"{prefix} puts snow on real low, walkable terrain");

            model.Paused = true;
            yield return null;
            double heldAt = model.Clock;
            body = PlaneBossBody(guard);
            Assert(body != null && Mathf.Approximately(body.transform.localScale.x, scale),
                $"{prefix} renders the giant source body in battle");
            var heldSprite = body.sprite;
            yield return Frame(prefix + "-first-contact-paused");
            Assert(model.Paused && model.Clock == heldAt && PlaneBossBody(guard)?.sprite == heldSprite &&
                controller.maps.ActiveBoard == board, $"{prefix} holds the real body pose and scene while paused");
            result.battles++;
        }

        SpriteRenderer PlaneBossBody(FormationDefender guard) => guard.ArtId switch
        {
            "D27" => SnowBossBody(guard),
            "D31" => SupernovaBossBody(guard),
            _ => MakotoBossBody(guard),
        };
    }
}
