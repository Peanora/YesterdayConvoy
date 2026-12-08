using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignEvidence
    {
        static bool MapVariantsRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-formationMapVariantsSmokeTest") >= 0;

        IEnumerator VerifyMapVariants()
        {
            result.scope = "Windows Player. The formal controller advances fixture settlements through all three planes. " +
                "All ten authored maps are deployed on and scouted in practice. Their preset armies fight at 1x through first contact and pause; " +
                "the remaining battle is advanced through clearance and entry into the blue gate.";
            AssertFormalBoard("1-1");
            yield return WaitForOpeningDelivery("00-opening");
            yield return ResolveChoices();
            DeployOpeningRecruits();
            var productionModel = controller.Model;
            var productionArmy = productionModel.Units.ToDictionary(unit => unit.Instance, unit => unit.Spawn);
            var firstBoard = controller.maps.ActiveBoard;
            yield return AdvanceFormalFinaleFixture("1-4");
            AssertFormalBoard("1-4");
            Assert(controller.maps.ActiveBoard == firstBoard && ArmyKept(),
                "Formal 1-4 retains the plane map, model and deployment");
            yield return AdvanceFormalFinaleFixture("2-1");
            AssertFormalBoard("2-1");
            var secondBoard = controller.maps.ActiveBoard;
            Assert(firstBoard != secondBoard && ArmyKept(), "Plane two draws a different map and retains deployment");
            yield return AdvanceFormalFinaleFixture("3-1");
            AssertFormalBoard("3-1");
            Assert(controller.maps.ActiveBoard != firstBoard && controller.maps.ActiveBoard != secondBoard && ArmyKept(),
                "Plane three draws its own map and retains deployment");

            bool ArmyKept() => controller.Model == productionModel &&
                productionModel.Units.Count == productionArmy.Count &&
                productionModel.Units.All(unit => productionArmy.TryGetValue(unit.Instance, out var start) && unit.Spawn == start);

            var samples = new[]
            {
                (node: "1-4", board: FormationBattleMaps.Board.Street, feature: new Vector2(15, 3)),
                (node: "2-1", board: FormationBattleMaps.Board.Hall, feature: new Vector2(13, 1)),
                (node: "3-1", board: FormationBattleMaps.Board.Ice, feature: new Vector2(15, 5))
            };
            foreach (var sample in samples)
            {
                result.node = sample.node;
                var oldSession = controller.Session;
                var oldArmy = controller.Model.Units.ToDictionary(unit => unit.Instance, unit => unit.Spawn);
                int node = Array.FindIndex(FormationCampaignRules.Nodes, entry => entry.Id == sample.node);
                controller.SelectPracticeBattle(node);
                Assert(controller.Campaign.CurrentNode.Id == sample.node && controller.maps.ActiveBoard == sample.board &&
                    controller.maps.ActiveScene.path == FormationBattleMaps.ScenePath(sample.board),
                    sample.node + " loads the matching authored map");
                if (oldSession.Run.IsDifficultyTrial)
                    Assert(controller.Session == oldSession && controller.Model.Units.Count == oldArmy.Count && controller.Model.Units.All(unit =>
                        oldArmy.TryGetValue(unit.Instance, out var previous) && previous == unit.Spawn),
                        sample.node + " retains the difficulty-trial roster and deployment while switching maps");
                var authoring = sample.board switch
                {
                    FormationBattleMaps.Board.Street => controller.maps.street,
                    FormationBattleMaps.Board.Hall => controller.maps.hall,
                    _ => controller.maps.ice
                };
                Assert(authoring.gameObject.activeInHierarchy && controller.maps.ActiveMap.gates.gameObject.activeInHierarchy &&
                    new[] { controller.maps.street, controller.maps.hall, controller.maps.ice }.Count(a => a.gameObject.activeInHierarchy) == 1 &&
                    !controller.terrain.gameObject.activeInHierarchy &&
                    controller.maps.canyonScenery.All(root => !root.activeInHierarchy), sample.node + " renders one terrain only, including raised surfaces");
                var model = controller.Model;
                Assert(!model.Terrain.IsWalkable(sample.feature) &&
                    model.Defenders.All(d => model.Terrain.CanPlaceDefender(d.Position) &&
                        (!d.SkillCell.HasValue || model.Terrain.IsWalkable(d.SkillCell.Value))),
                    sample.node + " blocking scenery and guard positions use the active geometry");
                var approach = new Vector2(11, sample.board == FormationBattleMaps.Board.Street ? 3 : 1);
                var destination = sample.board == FormationBattleMaps.Board.Street ? new Vector2(19, 3) : new Vector2(20, 3);
                Assert(UsesAuthoredCorridor(model.Terrain, authoring.preferredGround, approach, destination),
                    sample.node + " follows the authored corridor through the middle of the board");

                yield return ResolveChoices();
                StageDefenseEvidenceRoster(controller.Campaign.CurrentNode.Plane, false);
                yield return ReadyArt();
                controller.SyncActors();
                controller.SetFormationView(true);
                yield return WaitForScoutingView(true);
                yield return Frame(sample.node + "-scout");
                controller.SetFormationView(false);
                yield return WaitForScoutingView(false);
                yield return Frame(sample.node + "-deploy");
                controller.StartBattle();
                Assert(model.Phase == FormationPhase.Fighting && model.Speed == 1, sample.node + " starts at normal speed");
                yield return CaptureMapFirstContact(sample.node, sample.node + "-advance", 72);
                Assert(model.Clock > 0 &&
                    model.Units.Where(unit => unit.Enabled && unit.Alive).All(unit => model.Terrain.IsWalkable(unit.Position)),
                    sample.node + " reaches real combat without traversing blocked ground");
                yield return Frame(sample.node + "-battle");
                yield return CaptureInterfaceClip(sample.node + "-1x", 48, "-formationMapClips");
                model.Paused = true;
                double pausedAt = model.Clock;
                yield return Frame(sample.node + "-paused");
                Assert(model.Clock == pausedAt && controller.maps.ActiveBoard == sample.board, sample.node + " preserves its board while paused");
                while (model.Phase == FormationPhase.Fighting || model.Phase == FormationPhase.Exiting)
                {
                    model.Paused = false;
                    for (int step = 0; step < 20 && controller.CombatViewActive; step++) model.Advance(.025f);
                    yield return null;
                }
                Assert(model.Phase == FormationPhase.Won && model.Units.Any(unit =>
                    unit.Enabled && unit.Alive && unit.Position.x >= FormationBattleModel.Width - 1 - .001f),
                    sample.node + " clears the guards and a surviving fighter reaches the real blue gate");
                result.battles++;
                controller.ResetDemo();
                Assert(controller.Model.Phase == FormationPhase.Preparation && controller.maps.ActiveBoard == sample.board,
                    sample.node + " retries on the same terrain");
            }
            foreach (var board in new[]
            {
                FormationBattleMaps.Board.ElevatedInterchange, FormationBattleMaps.Board.Saltworks,
                FormationBattleMaps.Board.BasaltHeatExchange, FormationBattleMaps.Board.StormSubstation,
                FormationBattleMaps.Board.SubterraneanArchive, FormationBattleMaps.Board.NightFreight,
                FormationBattleMaps.Board.Canyon
            })
                yield return VerifyMapPractice(board);

            controller.SelectPracticeBattle(0);
            Assert(controller.maps.ActiveBoard == FormationBattleMaps.Board.Canyon &&
                controller.maps.ActiveScene.path == FormationBattleMaps.ScenePath(FormationBattleMaps.Board.Canyon) &&
                controller.terrain.gameObject.activeInHierarchy &&
                controller.maps.canyonScenery.All(root => root.activeInHierarchy), "Returning to 1-1 restores the Canyon scenery");
        }

        void AssertFormalBoard(string node)
        {
            var run = controller.Campaign;
            var expected = run.CurrentBoard;
            Assert(!run.IsPractice && run.CurrentNode.Id == node && controller.maps.ActiveBoard == expected &&
                controller.maps.ActiveScene.path == FormationBattleMaps.ScenePath(expected),
                $"{node} loads the formal draw {expected}");
        }

        IEnumerator VerifyMapPractice(FormationBattleMaps.Board board)
        {
            controller.SelectMapPractice(board);
            string name = board.ToString();
            result.node = name;
            var map = controller.maps.ActiveMap;
            var model = controller.Model;
            Assert(controller.Campaign.IsMapTrial && controller.maps.ActiveBoard == board &&
                controller.maps.ActiveScene.path == FormationBattleMaps.ScenePath(board) &&
                map.terrain.gameObject.activeInHierarchy && map.gates.gameObject.activeInHierarchy,
                $"{name} enables the selected saved scene and its gates");
            Assert(model.Defenders.Count > 0 && model.Defenders.All(guard => model.Terrain.CanPlaceDefender(guard.Position) &&
                (!guard.SkillCell.HasValue || model.Terrain.IsWalkable(guard.SkillCell.Value))),
                $"{name} scouts the authored guard layout");
            yield return ResolveChoices();
            StageDefenseEvidenceRoster(1, false);
            yield return ReadyArt();
            controller.SyncActors();
            controller.SetFormationView(false);
            yield return WaitForScoutingView(false);
            yield return Frame(name + "-deploy");
            controller.SetFormationView(true);
            yield return WaitForScoutingView(true);
            yield return Frame(name + "-scout");
            controller.SetFormationView(false);
            yield return WaitForScoutingView(false);

            controller.StartBattle();
            Assert(model.Phase == FormationPhase.Fighting && model.Speed == 1,
                $"{name} starts combat at 1x");
            yield return CaptureMapFirstContact(name, name + "-approach-1x", 48);
            yield return CaptureInterfaceClip(name + "-combat-1x", 48, "-formationMapClips");
            model.Paused = true;
            double pausedAt = model.Clock;
            yield return Frame(name + "-paused");
            Assert(model.Clock == pausedAt && controller.maps.ActiveBoard == board,
                $"{name} preserves the map and simulation clock while paused");

            model.Paused = false;
            while (model.Phase == FormationPhase.Fighting || model.Phase == FormationPhase.Exiting)
            {
                for (int step = 0; step < 20 && controller.CombatViewActive; step++) model.Advance(.025f);
                yield return null;
            }
            Assert(model.Phase == FormationPhase.Won && model.Units.Any(unit => unit.Enabled && unit.Alive &&
                unit.Position.x >= FormationBattleModel.Width - 1 - .001f),
                $"{name} completes after a surviving fighter enters the actual blue gate");
            yield return Frame(name + "-result");
            result.battles++;
            controller.ResetDemo();
            Assert(controller.Model.Phase == FormationPhase.Preparation && controller.maps.ActiveBoard == board,
                $"{name} retries on the selected scene");
        }

        IEnumerator CaptureMapFirstContact(string name, string approachClip, int approachFrames)
        {
            var model = controller.Model;
            int firstHitFrame = -1;
            bool HasDamage() => model.Hits.Any(hit => hit.Amount > 0);

            // Reuse the clip frame if damage lands during recording. Some Players
            // retain only one ScreenCapture request per rendered frame.
            yield return CaptureInterfaceClip(approachClip, approachFrames, "-formationMapClips", beforeFrame: index =>
            {
                if (firstHitFrame < 0 && HasDamage())
                    firstHitFrame = index;
            });
            double deadline = Time.realtimeSinceStartupAsDouble + 35;
            if (firstHitFrame >= 0)
            {
                string frame = Path.Combine(directory, approachClip, firstHitFrame.ToString("D3") + ".png");
                while ((!File.Exists(frame) || new FileInfo(frame).Length == 0) && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Assert(File.Exists(frame) && new FileInfo(frame).Length > 0, $"{name} reaches real first contact at 1x");
                File.Copy(frame, Path.Combine(directory, name + "-contact.png"), true);
                yield break;
            }
            while (!HasDamage() && Time.realtimeSinceStartupAsDouble < deadline)
            {
                model.Paused = false;
                yield return null;
            }
            Assert(HasDamage(), $"{name} reaches real first contact at 1x");
            yield return Frame(name + "-contact");
        }

        static bool UsesAuthoredCorridor(FormationBattleTerrainLayout layout, RectInt[] ground, Vector2 position, Vector2 goal)
        {
            int middleSteps = 0, onRoad = 0;
            for (int step = 0; step < 100 && position != goal; step++)
            {
                if (!layout.TryApproach(position, goal, .8f, out var waypoint, out _)) return false;
                Vector2 next = Vector2.MoveTowards(position, waypoint, .25f);
                if (!layout.CanTravel(position, next) || next == position) return false;
                position = next;
                if (position.x >= 13 && position.x <= 18)
                {
                    middleSteps++;
                    if (ground.Any(area => area.Contains(Vector2Int.RoundToInt(position)))) onRoad++;
                }
            }
            return position == goal && middleSteps > 0 && onRoad >= middleSteps * .70f;
        }
    }
}
