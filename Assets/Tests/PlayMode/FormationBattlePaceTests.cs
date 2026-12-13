using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Tests
{
    /// <summary>Opt-in probes on the real campaign board. Fixed fixtures and shop journeys are logged separately.</summary>
    public sealed class FormationBattlePaceTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        FormationBattleController controller;
        static readonly PropertyInfo Drive = typeof(FormationBalanceEvidence).GetProperty(nameof(FormationBalanceEvidence.Drives));
        static object Invoke(object o, string method, params object[] args) =>
            o.GetType().GetMethod(method, Instance).Invoke(o, args);
        static void Set(object o, string key, object value) =>
            o.GetType().GetProperty(key, Instance).SetValue(o, value);
        static T Field<T>(object o, string key) => (T)o.GetType().GetField(key, Instance).GetValue(o);
        static string Option(string key, string fallback) =>
            Environment.GetEnvironmentVariable("YC_PACE_" + key) is { Length: > 0 } s ? s : fallback;

        FormationShopSession originalSession;
        bool previouslyDriven;

        [SetUp]
        public void SaveSession()
        {
            originalSession = FormationShopSession.Current;
            previouslyDriven = FormationBalanceEvidence.Drives;
            controller = null;
        }

        [TearDown]
        public void Restore()
        {
            Drive.SetValue(null, previouslyDriven);
            typeof(FormationShopSession).GetProperty(nameof(FormationShopSession.Current)).SetValue(null, originalSession);
            if (controller != null && controller.Model != null) controller.Model.Paused = true;
        }

        static void Resolve(FormationCampaignRun run)
        {
            for (int i = 0; run.HasBlockingChoice; ++i)
            {
                Assert.That(i, Is.LessThan(100));
                Assert.That(run.Choose(0).Success, Is.True);
            }
        }

        static FormationShopSession Prepare(int seed, string stage, int offset, bool useCommander, string roster)
        {
            // Copy only the existing loadout. Use the ordinary campaign run and physical map for combat.
            var reference = roster is "H31" or "H42" or "HB23" or "FOUR" or "FIVE"
                ? (FormationShopSession)typeof(FormationShopSession).GetMethod("BalanceFixture",
                    BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { seed, stage, roster, true })
                : null;
            var session = FormationShopSession.StartNew(seed, true);
            var shop = session.Shop;
            shop.Preset(Array.Empty<ShopTrialModel.Piece>(), Array.Empty<string>(), 3, 0, 8);
            var run = new FormationCampaignRun(shop, seed);
            Set(session, "Run", run);
            Resolve(run);
            for (int i = 0; run.CurrentNode.Id != stage; ++i)
            {
                Assert.That(i, Is.LessThan(30), stage);
                if (!run.NodeSettled) run.SettleBattle(true, 1, 3, 0, false);
                Resolve(run);
                foreach (var drop in run.PendingBalls.ToArray())
                {
                    if (shop.Bench.Count(p => !shop.IsLineupInstance(p.Instance)) >= ShopSeatLayout.ReserveCapacity) break;
                    Assert.That(run.BeginBall(drop.Id), Is.Not.Null);
                    Assert.That(run.CompleteBall(drop.Id), Is.Not.Null);
                    Resolve(run);
                }
                Assert.That(run.AdvanceNode(), Is.True);
                Resolve(run);
            }
            Set(session, "Round", run.NodeIndex + 1);
            if (useCommander) run.SetCommander(FormationCommanderId.Haimao);
            string[] ids;
            string stars;
            string gear;
            switch (stage)
            {
                case "1-1": case "1-2":
                    ids = new[] { "B22", "B01", "M03" }; stars = "111"; gear = ""; break;
                case "1-3":
                    ids = new[] { "B22", "B01", "M03" }; stars = "121"; gear = "0DD 1AF"; break;
                case "1-4":
                    ids = new[] { "B22", "B01", "M03", "M21" }; stars = "1211"; gear = "0DD 1AF"; break;
                case "1-6": case "1-7": case "1-8": case "1-9":
                    ids = new[] { "M27", "M42", "B01", "M38", "M25" }; stars = "22211"; gear = "0DD 1AF 1CF"; break;
                case "2-1": case "2-2": case "2-4": case "2-5": case "2-6":
                    ids = new[] { "M27", "M42", "B01", "M38", "M25", "M24" }; stars = "222221"; gear = "0DD 1AF 1CF 2AC"; break;
                default:
                    ids = new[] { "M20", "WIS", "M28", "B08", "B13", "B11", "M25", "M32" };
                    stars = "22222222"; gear = "0DD 0DE 1AA 1AF 1CF 2CD 3AF 3CF 4CC 5CC 6CE"; break;
            }
            if (roster == "alternate")
            {
                if (stage is "1-3" or "1-4")
                {
                    ids = new[] { "M21", "M11", "M17", "B01" }; stars = "1211"; gear = "0DD 1AF";
                }
                else if (stage.StartsWith("1-", StringComparison.Ordinal))
                    ids = new[] { "M27", "M12", "M11", "M13", "M25" };
                else if (stage.StartsWith("2-", StringComparison.Ordinal))
                {
                    ids = new[] { "M18", "B23", "M12", "M13", "M25", "M14" };
                    stars = "222221"; gear = "0DD 1AF 1CF 2AC";
                }
                else
                {
                    ids = new[] { "M20", "B22", "B23", "B25", "B13", "M25", "M32", "B11" };
                    stars = "23222222"; gear = "0DD 0DE 1徽章:同频 1AC 1CF 2AA 2AF 4CC 5徽章:连击 5CE 7CC";
                }
            }
            // Optional per-slot comparisons. Example: rear|M18 B01 M17 M11 M25|22222|0BD 1AF
            // Keep the same campaign node, initiative, map, carry (slot 1) and spawn cells.
            if (roster.Contains("|"))
            {
                var spec = roster.Split('|');
                Assert.That(spec.Length, Is.EqualTo(4), roster);
                ids = spec[1].Split(' ');
                stars = spec[2];
                gear = spec[3];
                Assert.That(ids.Length, Is.InRange(2, 8), roster);
                Assert.That(stars.Length, Is.EqualTo(ids.Length), roster);
            }
            if (roster == "frozen")
            {
                ids = new[] { "B22", "B01", "M03" };
                stars = "111";
                gear = "";
            }
            if (reference != null)
            {
                Invoke(run, "ResetBalanceFixture");
                if (roster.StartsWith("H", StringComparison.Ordinal))
                    Assert.That(Invoke(run, "ApplyHero", roster), Is.True);
                ids = reference.Shop.Bench.Select(piece => FormationCampaignRules.Find(piece.Id).Id).ToArray();
                stars = string.Concat(reference.Shop.Bench.Select(piece => piece.Star.ToString()));
                gear = string.Join(" ", reference.Shop.Bench.SelectMany((p, index) =>
                    reference.Run.Equipment(p.Instance).Select(e => $"{index}{e.Key}")));
            }
            int talulahCost = int.Parse(Option("TAL_COST", "3"), System.Globalization.CultureInfo.InvariantCulture);
            if (ids.Contains("TAL"))
            {
                Assert.That(talulahCost, Is.InRange(3, 5));
                for (int cost = run.TalulahCost; cost < talulahCost; cost++)
                {
                    var grant = shop.GrantAtLeast(FormationCampaignRules.Find("TAL").CardId, 2);
                    Assert.That(grant.Success && shop.ResolveTalulah(true).Success, Is.True);
                }
            }
            shop.Preset(ids.Select((id, i) => new ShopTrialModel.Piece
                { Id = FormationCampaignRules.Find(id).CardId, Star = stars[i] - '0' }),
                Array.Empty<string>(), ids.Length, 0, 0);
            if (ids.Contains("TAL")) Assert.That(run.TalulahCost, Is.EqualTo(talulahCost));
            var pieces = shop.Bench.ToArray();
            Set(session, "Seats", new ShopSeatLayout(true));
            var lineup = Field<List<string>>(session, "lineup");
            lineup.Clear();
            lineup.AddRange(pieces.Select(piece => piece.Id));
            Invoke(session, "Synchronize");
            int carry = reference == null ? 1 : 0;
            run.MainCarryInstance = pieces[carry].Instance;
            if (roster == "alternate" && stage[0] == '3')
            {
                run.ResonanceLeaderInstance = pieces[1].Instance;
                run.ResonancePartnerInstance = pieces[4].Instance;
            }
            foreach (var pair in gear.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                Assert.That(run.Equip(run.AddItem(pair.Substring(1)).Instance, pieces[pair[0] - '0'].Instance).Success, Is.True, pair);
            var anchors = new[] { new Vector2(8, 2), new Vector2(6 + offset, 2), new Vector2(8, 4),
                new Vector2(6, 4), new Vector2(4, 2), new Vector2(4, 4), new Vector2(5, 6), new Vector2(7, 6) };
            if (carry == 0) (anchors[0], anchors[1]) = (anchors[1], anchors[0]);
            var positions = Field<Dictionary<int, Vector2>>(session, "instancePositions");
            bool mirror = Option("MIRROR", "0") == "1";
            for (int i = 0; i < ids.Length; i++)
            {
                if (mirror)
                    anchors[i].y = FormationBattleModel.Height - FormationUnitCatalog.Find(pieces[i].Id).Footprint.y - anchors[i].y;
                positions[pieces[i].Instance] = anchors[i];
            }
            return session;
        }

        IEnumerator Load(FormationShopSession session)
        {
            if (controller == null)
            {
                yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
                var deadline = Time.realtimeSinceStartupAsDouble + 120;
                while (Time.realtimeSinceStartupAsDouble < deadline)
                {
                    controller = Object.FindAnyObjectByType<FormationBattleController>();
                    if (controller != null && controller.Ready) break;
                    yield return null;
                }
                Assert.That(controller != null && controller.Ready, Is.True);
                // Keep all results, including real-time finale captures, out of the player's archive.
                Invoke(controller, "AttachMatchHistoryArchive", new FormationMatchHistoryArchive());
                Invoke(controller, "EndFormationBoardUnfold");
            }
            else
            {
                Set(controller, "Session", session);
                controller.seed = session.Seed;
                var map = (FormationBattleTerrainLayout)Invoke(controller, "SelectFormationTerrain", session.Run);
                var model = new FormationBattleModel(session.Seed, map);
                Set(controller, "Model", model);
                session.ApplyTo(model);
                Invoke(controller, "ResetFormationPreparation", "");
            }
            var end = Time.realtimeSinceStartupAsDouble + 90;
            while (!controller.RosterArtReady && Time.realtimeSinceStartupAsDouble < end) yield return null;
            Assert.That(controller.RosterArtReady, Is.True);
            yield return null;
            Invoke(controller, "RefreshFormationAnimationProfiles");
        }

        static T State<T>(object owner, string name) =>
            (T)owner.GetType().GetProperty(name, Instance).GetValue(owner);

        static void CaptureFrame(string path)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture(int.Parse(Option("SS", "1")));
            try
            {
                Assert.That(frame, Is.Not.Null);
                File.WriteAllBytes(path, path.EndsWith(".jpg", StringComparison.Ordinal)
                    ? frame.EncodeToJPG(95) : frame.EncodeToPNG());
            }
            finally { if (frame != null) Object.Destroy(frame); }
        }

#if UNITY_EDITOR
        // Send game-view coordinates, including any viewport bars.
        IEnumerator SendPointer(Vector2 center, EventType type)
        {
            var viewport = TacticalViewport.Current;
            Vector2 point = viewport.Offset + viewport.Scale * center;
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event
            {
                type = type, mousePosition = point, button = 0, clickCount = 1
            });
            yield return null;
            yield return new WaitForEndOfFrame();
        }

        IEnumerator Click(Vector2 center)
        {
            yield return SendPointer(center, EventType.MouseDown);
            yield return SendPointer(center, EventType.MouseUp);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ConvoyHudRespondsToBoardClicksWithoutLeakingIntoCommanderAim()
        {
            var folder = Option("HUD", "");
            if (folder.Length > 0) Directory.CreateDirectory(folder);
            void Record(string name)
            {
                if (folder.Length > 0) CaptureFrame(Path.Combine(folder, name + ".png"));
            }

            var session = Prepare(71, "3-5", 0, true, "default");
            session.Shop.AddGold(42);
            Assert.That(session.Shop.Refresh(true).Success, Is.True);
            yield return Load(session);
            while (Field<float>(controller, "startupLoadingFadeRemaining") > 0) yield return null;
            var atlas = Resources.Load<Texture2D>("UI/ConvoyHud");
            Assert.That(atlas, Is.Not.Null);
            Assert.That(new Vector2Int(atlas.width, atlas.height), Is.EqualTo(new Vector2Int(512, 384)));
            yield return new WaitForEndOfFrame();
            Record("01-prepare");
            var cameraPose = controller.battleCamera.transform.position;
            foreach (bool open in new[] { true, false })
            {
                yield return Click(FormationBattleController.FormationCoinRect.center);
                while (controller.ShopPanelTransitioning) yield return null;
                yield return new WaitForEndOfFrame();
                Assert.That(controller.MarketVisible, Is.EqualTo(open));
                Assert.That(controller.battleCamera.transform.position, Is.EqualTo(cameraPose));
                if (open)
                {
                    Rect tile = (Rect)Invoke(controller, "EquipmentTileOnScreen", 5);
                    Assert.That(tile.yMax, Is.LessThan(State<Rect>(controller, "VisibleScoutRect").yMin));
                    Assert.That((int)Invoke(controller, "EquipmentTileIndex", tile.center), Is.EqualTo(5));
                    Record("02-shop");
                }
            }
            yield return Click(FormationBattleController.FormationStartRect.center);
            while (State<bool>(controller, "FormationBattleOpeningActive")) yield return null;
            Assert.That(controller.CombatViewActive, Is.True);
            Assert.That(controller.MarketVisible, Is.False);
            yield return new WaitUntil(() => controller.Model.Clock >= 12);
            yield return new WaitForEndOfFrame();
            Record("03-combat");
            Rect Rank() => Field<Rect>(controller, "convoyRankingBounds");
            var compact = Rank();
            var toggle = new Vector2(compact.center.x, compact.y + 16);
            Assert.That((bool)Invoke(controller, "CombatHudBlocksAim", toggle), Is.True);
            Assert.That((bool)Invoke(controller, "CombatHudBlocksAim", new Vector2(640, 360)), Is.False);
            yield return Click(toggle);
            yield return new WaitForEndOfFrame();
            Assert.That(Field<bool>(controller, "convoyRankingExpanded"), Is.True);
            Assert.That(Rank().height, Is.GreaterThan(compact.height));
            Assert.That((bool)Invoke(controller, "CombatHudBlocksAim", Rank().max - Vector2.one), Is.True);
            Record("04-ranking");
            yield return Click(toggle);
            yield return new WaitForEndOfFrame();
            Assert.That(Rank(), Is.EqualTo(compact));
            var pause = new Vector2(1188, 35);
            yield return Click(pause);
            Assert.That(controller.Model.Paused, Is.True);
            var frozen = controller.Model.Clock;
            yield return new WaitForSecondsRealtime(.2f);
            yield return new WaitForEndOfFrame();
            Assert.That(controller.Model.Clock, Is.EqualTo(frozen));
            Record("05-paused");
            yield return Click(pause);
            Assert.That(controller.Model.Paused, Is.False);
        }

        static Rect MirrorRect => (Rect)typeof(FormationBattleController).GetField("FormationMirrorRect",
            BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        IEnumerator MirrorUsingBoard(string folder)
        {
            var model = controller.Model;
            var before = model.Units.Select(u => u.Spawn).ToArray();
            Assert.That(State<bool>(controller, "MirrorAvailable"), Is.True);
            Assert.That((bool)Invoke(controller, "OperationsBlocksPoint", MirrorRect.center), Is.True);
            // Release without a press to move the pointer without capturing the button.
            yield return SendPointer(MirrorRect.center, EventType.MouseUp);
            if (folder.Length > 0) CaptureFrame(Path.Combine(folder, "00-preview.png"));
            Assert.That(model.Units.Select(u => u.Spawn), Is.EqualTo(before));
            yield return SendPointer(MirrorRect.center, EventType.MouseDown);
            Assert.That(model.Units.Select(u => u.Spawn), Is.EqualTo(before));
            if (folder.Length > 0) CaptureFrame(Path.Combine(folder, "00-pressed.png"));
            yield return SendPointer(MirrorRect.center, EventType.MouseUp);
            Assert.That(controller.ViewingDefenders, Is.False);
            for (int i = 0; i < before.Length; i++)
            {
                var unit = model.Units[i];
                Assert.That(unit.Spawn.x, Is.EqualTo(before[i].x));
                Assert.That(unit.Spawn.y + before[i].y + unit.Footprint.y, Is.EqualTo(FormationBattleModel.Height));
                Assert.That(unit.Position, Is.EqualTo(unit.SpawnCenter));
            }
            Assert.That(State<bool>(controller, "MirroredRecently"), Is.True);
            if (folder.Length > 0) CaptureFrame(Path.Combine(folder, "00-flipped.png"));
            yield return SendPointer(new Vector2(1040, 590), EventType.MouseUp);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator BoardIsReadyWithCombatAndResultPanelsAlreadyCached()
        {
            yield return Load(Prepare(71, "3-5", 0, false, "default"));
            var chrome = typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.FormationHudChrome", true);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var cache = (Dictionary<string, Texture2D>)chrome.GetField("Cache", flags).GetValue(null);
            foreach (var key in new[] { "convoy-header", "convoy-x", "convoy-y", "convoy-corners",
                         "ranking-cw-bezel", "settlement-cw-bezel-v2", "practice-result-bezel-v2" })
            {
                Assert.That(cache.TryGetValue(key, out var texture) && texture != null, Is.True, key);
                Assert.That(texture.isReadable, Is.False, key);
            }
            var second = (IEnumerator)chrome.GetMethod("WarmCombatPanels", flags).Invoke(null, null);
            Assert.That(second.MoveNext(), Is.False, "A warm board should not start another rasterization job.");

            while (Field<float>(controller, "startupLoadingFadeRemaining") > 0) yield return null;
            var post = controller.battleCamera.GetComponent<FormationCombatPostProcess>();
            Assert.That(Invoke(controller, "StartFormationBattleOpening"), Is.True);
            Assert.That(State<bool>(controller, "FormationBattleOpeningActive"), Is.True);
            // Check synchronously, including the frame in which the button was pressed.
            while (State<bool>(controller, "FormationBattleOpeningActive"))
            {
                Assert.That(State<float>(post, "ActiveWeight"), Is.Zero);
                Assert.That(controller.Model.Clock, Is.Zero);
                yield return null;
            }
            Assert.That(State<float>(post, "ActiveWeight"), Is.EqualTo(1f));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator StartingAurasStayInactiveUntilTheirActualDeployment()
        {
            yield return Load(Prepare(71, "1-6", 0, false, "opening|M21 M11 M17 M25|1211|"));
            while (Field<float>(controller, "startupLoadingFadeRemaining") > 0) yield return null;
            var layer = Field<object>(controller, "formationAttackerNativeFx");
            var pending = Field<IDictionary>(layer, "prepared");
            var keys = new[] { "attacker/M17/sotidp_buff_01_range", "attacker/M25/mephi_buff_01_start" };
            var roots = new Dictionary<string, GameObject>();
            foreach (var key in keys)
            {
                Assert.That(pending.Contains(key), Is.True, key);
                var root = Field<GameObject>(pending[key], "Root");
                Assert.That(root.activeInHierarchy, Is.False, key);
                var tag = root.GetComponents<MonoBehaviour>().Single(x => x != null &&
                    x.GetType().Name == "OriginalNativeFxTag");
                Assert.That(Field<string>(tag, "InstanceId"), Is.Null.Or.Empty, key);
                Assert.That(Field<double>(tag, "SampleAge"), Is.Zero, key);
                roots.Add(key, root);
            }
            Assert.That(Invoke(controller, "StartFormationBattleOpening"), Is.True);
            foreach (var key in keys)
            {
                Assert.That(pending.Contains(key), Is.False, key);
                var root = roots[key];
                Assert.That(root.activeInHierarchy, Is.True, key);
                var tag = root.GetComponents<MonoBehaviour>().Single(x => x != null &&
                    x.GetType().Name == "OriginalNativeFxTag");
                Assert.That(Field<string>(tag, "Key"), Is.EqualTo(key));
                Assert.That(Field<double>(tag, "SampleAge"), Is.Zero, key);
                var fighter = controller.Model.Units.Single(u => u.ArtId == key.Split('/')[1] && u.Enabled);
                Assert.That(Field<string>(tag, "InstanceId"), Does.StartWith(fighter.Id + "/"));
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator MirrorButtonIsReversibleAndPreservesCompleteFootprintsAndLoadout()
        {
            var folder = Option("RESULTS", "");
            if (folder.Length > 0) Directory.CreateDirectory(folder);
            var session = Prepare(71, "3-5", 0, false, "default");
            yield return Load(session);
            while (Field<float>(controller, "startupLoadingFadeRemaining") > 0) yield return null;
            var model = controller.Model;
            var originals = model.Units.Select(u => u.Spawn).ToArray();
            var guards = model.Defenders.Select(d => (d.Id, d.Position, d.Health)).ToArray();
            var carrier = session.Run.MainCarryInstance;
            string Roster() => string.Join("|", session.Shop.Bench.Select(p =>
                $"{p.Instance} {p.Id} {p.Star} " + string.Join(",", session.Run.Equipment(p.Instance).Select(e => e.Instance))));
            string initial = Roster();
            int gold = session.Shop.Gold;
            Assert.That(model.Units.Any(u => u.Footprint.y == 2), Is.True);
            controller.SetFormationView(true, true);
            yield return null;
            yield return MirrorUsingBoard(folder);
            var saved = Field<Dictionary<int, Vector2>>(session, "instancePositions");
            foreach (var unit in model.Units) Assert.That(saved[unit.Instance], Is.EqualTo(unit.Spawn));
            Assert.That(session.Run.MainCarryInstance, Is.EqualTo(carrier));
            Assert.That(model.Defenders.Select(d => (d.Id, d.Position, d.Health)), Is.EqualTo(guards));
            Assert.That(Roster(), Is.EqualTo(initial));
            Assert.That(session.Shop.Gold, Is.EqualTo(gold));
            yield return Click(MirrorRect.center);
            Assert.That(model.Units.Select(u => u.Spawn), Is.EqualTo(originals));
            foreach (var unit in model.Units) Assert.That(saved[unit.Instance], Is.EqualTo(unit.Spawn));
            Assert.That(Roster(), Is.EqualTo(initial));
            controller.ToggleFormationMarket();
            Assert.That(State<bool>(controller, "MirrorAvailable"), Is.False);
            Invoke(controller, "MirrorLineup");
            Assert.That(model.Units.Select(u => u.Spawn), Is.EqualTo(originals));
            controller.ToggleFormationMarket();
            Assert.That(model.StartBattle(), Is.True);
            Assert.That((bool)Invoke(model, "TryMirrorDeployment"), Is.False);
            Assert.That(model.Units.Select(u => u.Spawn), Is.EqualTo(originals));
        }

        IEnumerator ClickReview(bool expected)
        {
            yield return Click(State<Rect>(controller, "BattleReviewToggleRect").center);
            for (int i = 0; i < 10 && Field<bool>(controller, "battleReviewOpen") != expected; i++)
                yield return null;
            Assert.That(Field<bool>(controller, "battleReviewOpen"), Is.EqualTo(expected));
            Assert.That(State<bool>(controller, "CampaignSettlementActionsVisible"), Is.True);
        }
#endif

        [UnityTest, Timeout(600000)]
        public IEnumerator ScoutAuthoredFormations()
        {
            var folder = Option("RESULTS", "");
            if (folder.Length == 0) Assert.Ignore("Set YC_PACE_RESULTS to inspect 30 defense layouts.");
            Drive.SetValue(null, true);
            Directory.CreateDirectory(folder);
            var names = new HashSet<string>();
            var issues = new List<string>();
            var wait = new WaitForEndOfFrame();
            using var log = new StreamWriter(Path.Combine(folder, "guards.tsv")) { AutoFlush = true };
            foreach (var node in new[] { "1-3", "1-4", "1-6" })
            foreach (int seed in new[] { 8213, 17414, 18800, 13281, 8537, 16864, 8231, 8607, 9549, 8095 })
            {
                yield return Load(Prepare(seed, node, 0, false, "default"));
                while (Field<float>(controller, "startupLoadingFadeRemaining") > 0) yield return null;
                controller.SetFormationView(true, true);
                yield return null;
                yield return wait;
                var m = controller.Model;
                string name = (string)typeof(FormationBattleModel).GetProperty("GuardFormationName", Instance).GetValue(m);
                Assert.That(names.Add(name), Is.True, name);
                var labels = Field<Dictionary<int, Rect>>(controller, "battleNameByActor");
                foreach (var guard in m.Defenders)
                {
                    if (!labels.TryGetValue(guard.Id, out var rect)) issues.Add(name + " missing " + guard.Name);
                    else if (labels.Any(p => p.Key != guard.Id && rect.Overlaps(p.Value))) issues.Add(name + " overlap " + guard.Name);
                    log.WriteLine($"{node}\t{seed}\t{name}\t{guard.Name}\t{guard.Position}\t{rect}");
                }
                var settled = new Dictionary<int, Rect>(labels);
                for (int frame = 0; frame < 5; ++frame)
                {
                    yield return wait;
                    foreach (var stamp in settled)
                        if (!labels.TryGetValue(stamp.Key, out var current) || (current.center - stamp.Value.center).sqrMagnitude > 4)
                            issues.Add(name + " unstable " + stamp.Key);
                }
                CaptureFrame(Path.Combine(folder, $"{node}-{seed}.png"));
            }
            Assert.That(issues, Is.Empty, string.Join(", ", issues));
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator ScoutPlaneBosses()
        {
            string folder = Option("RESULTS", "");
            if (folder.Length == 0) Assert.Ignore("Set YC_PACE_RESULTS to capture phase previews.");
            Directory.CreateDirectory(folder);
            var kinds = new List<string>();
            var wait = new WaitForEndOfFrame();
            foreach (int seed in new[] { 18, 12, 71 })
            {
                yield return Load(Prepare(seed, "3-7", 0, true, "default"));
                var model = controller.Model;
                string id = model.Defenders.Single().ArtId;
                kinds.Add(id);
                while (Field<float>(controller, "startupLoadingFadeRemaining") > 0) yield return null;
                controller.SetFormationView(true, true);
                for (int i = 0; i < 5; i++) yield return null;
                typeof(FormationBattleController).GetField("campaignScoutingOpen", Instance).SetValue(controller, true);
                yield return null;
                yield return wait;
                CaptureFrame(Path.Combine(folder, id + ".png"));
                Assert.That(model.Clock, Is.Zero);
                Assert.That(model.Phase, Is.EqualTo(FormationPhase.Preparation));
                var audio = typeof(FormationBattleController).GetProperty("BossOpeningAudio", Instance).GetValue(controller) as AudioSource;
                Assert.That(audio != null && audio.isPlaying, Is.False);
                Invoke(controller, "CloseCampaignPanels");
                yield return null;
            }
            Assert.That(kinds, Is.EquivalentTo(new[] { "D27", "D31", "D36" }));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CommanderMvpHasNoShopPriceAndSurvivesHistoryReload()
        {
            var session = Prepare(71, "1-1", 0, false, "default");
            session.Run.SetCommander(FormationCommanderId.PhaethonFairy);
            yield return Load(session);
            var board = controller.Model;
            controller.StartBattle();
            Assert.That(board.Phase, Is.EqualTo(FormationPhase.Fighting));
            // Aim Q at the closest pair on this low-health reward node.
            var aim = (from a in board.Defenders from b in board.Defenders
                       where a != b orderby (a.Position - b.Position).sqrMagnitude
                       select (a.Position + b.Position) * .5f).First();
            Assert.That(board.TryCastCommanderQ(aim), Is.True);
            Assert.That(board.CommanderDamageDone, Is.GreaterThanOrEqualTo(2));
            Assert.That(board.SkipToResolution(), Is.True);
            Assert.That(board.Phase, Is.EqualTo(FormationPhase.Won));
            Invoke(controller, "SyncActors");
            Invoke(controller, "TickCampaignSettlement");
            var deadline = Time.realtimeSinceStartupAsDouble + 20;
            while (!State<bool>(controller, "CampaignSettlementActionsVisible") &&
                   Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(State<bool>(controller, "CampaignSettlementActionsVisible"), Is.True);
            yield return new WaitForEndOfFrame();
            var folder = Environment.GetEnvironmentVariable("FORMATION_VFX_SHOT_DIR");
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                CaptureFrame(Path.Combine(folder, "commander-mvp.png"));
            }

            var record = (FormationMatchRecord)Invoke(controller, "BuildCurrentRunMatchRecord");
            var archive = new FormationMatchHistoryArchive();
            Assert.That(archive.Record(record), Is.True);
            var restored = FormationMatchHistoryArchive.FromJson(archive.ToJson());
            var rows = restored.Records.Single().FinalDamageRanking;
            var lead = rows[0];
            Assert.That(lead.CardId, Is.EqualTo("COMMANDER_phaethon"));
            Assert.That(lead.ArtId, Is.EqualTo(lead.CardId));
            Assert.That(lead.Shared, Is.True);
            Assert.That(lead.Cost, Is.Zero);
            Assert.That(lead.Star, Is.Zero);
            Assert.That(lead.Damage, Is.EqualTo(board.CommanderDamageDone).Within(.001f));
            Assert.That(rows.Count(r => !r.Shared), Is.EqualTo(3));
            Assert.That(rows.Where(r => !r.Shared).All(r => r.Star == 1 && r.Cost == 1), Is.True);
            var portrait = typeof(FormationBattleController).GetMethod("DamageRecordPortrait",
                BindingFlags.Static | BindingFlags.NonPublic);
            foreach (var commander in FormationCommanderCatalog.All)
            {
                var row = new FormationMatchDamageRecord { CardId = "COMMANDER_" + commander.Key };
                var result = portrait.Invoke(null, new object[] { row });
                Assert.That(result, Is.Not.Null);
                Assert.That(result, Is.SameAs(FormationCommanderArt.HudSprite(commander.Id)));
            }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator PlayCampaignFightAndReview()
        {
            var folder = Option("RESULTS", "");
            if (folder.Length == 0) Assert.Ignore("Set YC_PACE_RESULTS to capture a normal-speed fight.");
            var stage = Option("STAGE", "2-4");
            var seed = int.Parse(Option("SEED", "71"));
            var session = Prepare(seed, stage, 0, Option("COMMANDER", "1") == "1", Option("ROSTER", "default"));
            yield return Load(session);
            var m = controller.Model;
            Directory.CreateDirectory(folder);
            var frames = Path.Combine(folder, "frames");
            int rate = int.Parse(Option("FPS", "0"));
            if (rate > 0) Directory.CreateDirectory(frames);
            var wait = new WaitForEndOfFrame();
            while (Field<float>(controller, "startupLoadingFadeRemaining") > 0) yield return null;
            yield return wait;
#if UNITY_EDITOR
            if (Option("CLICK_MIRROR", "0") == "1")
            {
                Assert.That(Option("MIRROR", "0"), Is.EqualTo("0"));
                controller.SetFormationView(true, true);
                yield return null;
                yield return MirrorUsingBoard(folder);
            }
#endif
            CaptureFrame(Path.Combine(folder, "01-deployment.png"));
            controller.SetFormationView(true, true);
            for (int i = 0; i < 5; i++) yield return null;
            yield return wait;
            CaptureFrame(Path.Combine(folder, "02-defense.png"));
            typeof(FormationBattleController).GetField("campaignScoutingOpen", Instance).SetValue(controller, true);
            yield return null;
            yield return wait;
            CaptureFrame(Path.Combine(folder, "02b-scout.png"));
            Invoke(controller, "CloseCampaignPanels");
            yield return null;
            using var output = new StreamWriter(Path.Combine(folder, "view.tsv")) { AutoFlush = true };
            output.WriteLine("frame\twall\tclock\tphase\topening\tfov\tdim\tguards\tpopups\tvoiceCount\tbossBarY\tbossBarBottom\tbossLabelOverlaps\tevent");
            var started = Time.realtimeSinceStartupAsDouble;
            var elapsed = 0d;
            var opening = 0d;
            int frame = 0;
            bool paused = false, first = false, skill = false, kill = false, exit = false;
            int before = m.RemainingDefenders;
            float minFov = float.MaxValue;
#if UNITY_EDITOR
            bool testLens = Option("LENS", "0") == "1", lensChecked = false;
#endif
            var oldDelta = Time.captureDeltaTime;
            bool recording = false;
            long mixedSamples = 0;
            using var pcm = rate > 0 ? new BinaryWriter(File.Create(Path.Combine(folder,"audio.f32le"))) : null;
            using var trace = rate > 0 && Option("AUDIO_ONLY", "0") == "1"
                ? new StreamWriter(Path.Combine(folder, "voices.tsv")) : null;
            trace?.WriteLine("frame\tclock\tslot\tactor\tclip\tpriority\tstart\tposition\tpitch\tgain\tlevel\tbed\troom");
            var bank = trace == null ? null : Field<Array>(controller, "formationPlayingCues");
            var voices = Field<AudioSource[]>(controller, "formationCombatVoices");
            var post = controller.battleCamera.GetComponent<FormationCombatPostProcess>();
            try
            {
                if (rate > 0)
                {
                    Time.captureDeltaTime = 1f / rate;
                    recording = AudioRenderer.Start();
                    Assert.That(recording, Is.True, "Cannot capture the battle audio stream.");
                    File.WriteAllText(Path.Combine(folder, "audio.txt"),
                        $"{AudioSettings.outputSampleRate} {AudioSettings.speakerMode} {rate} {recording}");
                }
                Assert.That(Invoke(controller, "StartFormationBattleOpening"), Is.True);
                while (m.Phase is FormationPhase.Fighting or FormationPhase.Exiting)
                {
                    yield return wait;
                    bool intro = State<bool>(controller, "FormationBattleOpeningActive");
                    float fov = controller.battleCamera.fieldOfView;
                    float dim = State<float>(post, "DimAmount");
                    double wall = Time.realtimeSinceStartupAsDouble - started;
                    Assert.That(wall, Is.LessThan(900));
                    if (intro) opening = wall;
                    else minFov = Mathf.Min(minFov, fov);
                    int groups = Field<IList>(controller, "battlePopups").Count;
                    var area = Field<Rect>(controller, "bossLabelArea");
                    var occupied = Field<List<Rect>>(controller, "busyPopupAreas");
                    int firstPopup = Field<int>(controller, "firstPopupArea");
                    for (int i = firstPopup; i < occupied.Count; ++i)
                    for (int j = i + 1; j < occupied.Count; ++j)
                        if (occupied[i].Overlaps(occupied[j]))
                            Assert.Fail($"Damage popups overlap at {m.Clock:F3}: {occupied[i]} and {occupied[j]}");
                    int overlaps = 0;
                    if (!intro && m.Clock > 0 && m.Phase == FormationPhase.Fighting &&
                        m.Defenders.Any(d => d.Alive && (bool)Invoke(m, "IsBossDefender", d)))
                    {
                        Assert.That(area.width, Is.GreaterThan(0), $"Boss bar missing at {m.Clock:F3}");
                        Assert.That(area.yMin, Is.GreaterThanOrEqualTo(64), $"Boss bar overlaps HUD at {m.Clock:F3}");
                        for (int i = firstPopup; i < occupied.Count; ++i)
                            if (area.Overlaps(occupied[i])) ++overlaps;
                        if (overlaps != 0)
                            Assert.Fail($"Floating text crossed {area} at {m.Clock:F3}: " +
                                string.Join(", ", occupied.Skip(firstPopup).Where(rect => area.Overlaps(rect))));
                    }
                    var review = Field<object>(m, "Review");
                    var signal = (bool)Invoke(review, "SignalVisible", m.Clock)
                        ? Field<object>(review, "Current").ToString() : "";
                    if (signal == "PhaseChange" && (bool)review.GetType().GetProperty("BothChanging", Instance).GetValue(review))
                        signal = "DualPhase";
                    output.WriteLine($"{frame}\t{wall:F3}\t{m.Clock:F3}\t{m.Phase}\t{intro}\t{fov:F2}\t{dim:F3}\t{m.RemainingDefenders}\t{groups}\t{voices.Count(s => s != null && s.isPlaying)}\t{area.yMin:F1}\t{area.yMax:F1}\t{overlaps}\t{signal}");
                    if (rate > 0)
                    {
                        if (trace == null) CaptureFrame(Path.Combine(frames, $"{frame:D5}.jpg"));
                        else
                        {
                            // Inspect the same mix and audio clock without the cost of saving every GPU frame.
                            float bed = Field<float>(controller, "combatBed");
                            float room = Field<float>(controller, "combatHeadroom");
                            for (int i = 0; i < voices.Length; i++)
                            {
                                var src = voices[i];
                                if (src == null || !src.isPlaying) continue;
                                var cue = bank.GetValue(i);
                                var id = Field<int>(cue, "ActorId");
                                var rank = Field<int>(cue, "Priority");
                                var onset = Field<double>(cue, "At");
                                var gain = Field<float>(cue, "Gain");
                                trace.WriteLine(FormattableString.Invariant($"{frame}\t{m.Clock:F3}\t{i}\t{id}\t{src.clip.name}\t{rank}\t{onset:F3}\t{src.timeSamples}\t{src.pitch:F3}\t{gain:F3}\t{src.volume:F3}\t{bed:F3}\t{room:F3}"));
                            }
                        }
                        if (recording)
                        {
                            int samples = AudioRenderer.GetSampleCountForCaptureFrame();
                            // A 60 Hz capture frame is shorter than one 1024-sample DSP block.
                            // Pump the renderer even when no complete block is available yet.
                            int channels = AudioSettings.speakerMode switch
                            {
                                AudioSpeakerMode.Mono => 1, AudioSpeakerMode.Quad => 4, AudioSpeakerMode.Surround => 5,
                                AudioSpeakerMode.Mode5point1 => 6, AudioSpeakerMode.Mode7point1 => 8, _ => 2
                            };
                            using var buffer = new Unity.Collections.NativeArray<float>(samples * channels, Unity.Collections.Allocator.Temp);
                            Assert.That(AudioRenderer.Render(buffer), Is.True);
                            for (int sample = 0; sample < buffer.Length; ++sample) pcm.Write(buffer[sample]);
                            mixedSamples += samples;
                        }
                    }
                    frame++;
                    if (!first && m.Hits.Any(h => !h.Heal && h.Amount > 0))
                    { first = true; CaptureFrame(Path.Combine(folder, "03-first.png")); }
                    if (!skill && !intro && dim > .12f && m.SkillCasts.Count > 0)
                    { skill = true; CaptureFrame(Path.Combine(folder, "04-skill.png")); }
                    if (!kill && m.RemainingDefenders < before)
                    { kill = true; CaptureFrame(Path.Combine(folder, "05-break.png")); }
                    if (!exit && m.Phase == FormationPhase.Exiting)
                    { exit = true; CaptureFrame(Path.Combine(folder, "06-exit.png")); }
#if UNITY_EDITOR
                    if (testLens && !lensChecked && fov < 37.25f && !intro && m.Phase == FormationPhase.Fighting)
                    {
                        lensChecked = true;
                        var menu = new Vector2(1243, 31);
                        var toggle = new Vector2(1214, 125);
                        double at = m.Clock;
                        bool sound = Field<bool>(controller, "soundEnabled");
                        bool bloom = Field<bool>(controller, "bloomEnabled");
                        m.Paused = true;
                        yield return Click(menu);
                        Assert.That(Field<bool>(controller, "formationMenuOpen"), Is.True);
                        CaptureFrame(Path.Combine(folder,"lens-on.png"));
                        yield return Click(toggle);
                        yield return null;
                        yield return wait;
                        Assert.That(Field<bool>(controller, "skillCameraEnabled"), Is.False);
                        Assert.That(controller.battleCamera.fieldOfView, Is.EqualTo(40).Within(.01f));
                        Assert.That(Field<bool>(controller, "soundEnabled"), Is.EqualTo(sound));
                        Assert.That(Field<bool>(controller, "bloomEnabled"), Is.EqualTo(bloom));
                        CaptureFrame(Path.Combine(folder,"lens-off.png"));
                        yield return Click(toggle);
                        yield return Click(menu);
                        Assert.That(Field<bool>(controller, "formationMenuOpen"), Is.False);
                        Assert.That(controller.battleCamera.fieldOfView, Is.EqualTo(fov).Within(.03f));
                        Assert.That(m.Clock, Is.EqualTo(at));
                        m.Paused = false;
                    }
#endif
                    if (!paused && rate == 0 && m.Clock > 8 && m.Phase == FormationPhase.Fighting)
                    {
                        paused = true;
                        double frozen = m.Clock;
                        m.Paused = true;
                        for (int i = 0; i < 5; i++) yield return null;
                        Assert.That(m.Clock, Is.EqualTo(frozen));
                        Assert.That(controller.battleCamera.fieldOfView, Is.EqualTo(fov).Within(.03f));
                        m.Paused = false;
                    }
                }
                elapsed = Time.realtimeSinceStartupAsDouble - started;
                double timeout = Time.realtimeSinceStartupAsDouble + 25;
                while (!State<bool>(controller, "CampaignSettlementActionsVisible") &&
                       Time.realtimeSinceStartupAsDouble < timeout) yield return null;
                Assert.That(State<bool>(controller, "CampaignSettlementActionsVisible"), Is.True);
                yield return wait;
                CaptureFrame(Path.Combine(folder, "07-summary.png"));
#if UNITY_EDITOR
                yield return ClickReview(true);
#else
                typeof(FormationBattleController).GetField("battleReviewOpen", Instance).SetValue(controller, true);
#endif
                yield return null;
                yield return wait;
                CaptureFrame(Path.Combine(folder, "08-review.png"));
#if UNITY_EDITOR
                var rows = Field<List<FormationFighter>>(controller, "reviewRows");
                var box = Field<Rect>(controller, "reviewRowBounds");
                float height = Field<float>(controller, "reviewRowHeight");
                int chosen = rows.FindIndex(unit => unit.Instance != session.Run.MainCarryInstance && session.Run.Equipment(unit.Instance).Count > 0);
                if (Option("FOCUS", "") is { Length: > 0 } focusId)
                {
                    chosen = rows.FindIndex(unit => FormationCampaignRules.Find(unit.ArtId)?.Id == focusId);
                    Assert.That(chosen, Is.GreaterThanOrEqualTo(0), focusId);
                }
                if (chosen >= 0)
                {
                    Vector2 aim = new Vector2(box.x + 45, box.y + height * (chosen + .5f));
                    Assert.That(Invoke(controller, "ReviewSelectionAt", aim), Is.SameAs(rows[chosen]));
                    var viewport = TacticalViewport.Current;
                    Vector2 pixel = viewport.Offset + aim * viewport.Scale;
                    foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                    {
                        UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(new Event { type = type, mousePosition = pixel, button = 0, clickCount = 1 });
                        yield return null;
                        yield return wait;
                    }
                    Assert.That(Field<int>(controller, "reviewFocusInstance"), Is.EqualTo(rows[chosen].Instance));
                    CaptureFrame(Path.Combine(folder, "09-focus.png"));
                }
                yield return ClickReview(false);
#endif
                TestContext.WriteLine($"FIGHT {stage} seed {seed} outcome {m.Phase} clock {m.Clock:F3} opening {opening:F3} wall {elapsed:F3} casts {m.SkillCasts.Count} fov {minFov:F2} frames {frame}");
                Assert.That(first, Is.True);
                if (recording)
                {
                    double soundSeconds = mixedSamples / (double)AudioSettings.outputSampleRate;
                    Assert.That(soundSeconds, Is.EqualTo(frame / (double)rate).Within(.05),
                        "Recorded samples must cover the same clock as the video.");
                }
#if UNITY_EDITOR
                if (testLens) Assert.That(lensChecked, Is.True);
                Assert.That(Field<bool>(controller, "battleReviewOpen"), Is.False);
#endif
                if (Option("EXPECT", "") is { Length: > 0 } outcome)
                    Assert.That(m.Phase.ToString(), Is.EqualTo(outcome));
                if (m.Phase == FormationPhase.Won)
                    Assert.That(m.Units.Any(u => u.Enabled && u.Alive && u.Position.x >= FormationBattleModel.Width - 1 - .0001f), Is.True);
            }
            finally
            {
                if (recording) AudioRenderer.Stop();
                Time.captureDeltaTime = oldDelta;
            }
        }

        // A repeatable shopper to exercise the whole run without granting units, items, gold or wins.
        // It does not scout or use consumables. The optional priestess pilot is separate from the base cases.
        static void TakeRewards(FormationShopSession session)
        {
            var run = session.Run;
            for (int i = 0; i < 100; ++i)
            {
                if (run.HasBlockingChoice)
                    Assert.That(session.Choose(0).Success, Is.True, run.ChoiceTitle);
                else if (run.PendingRewardChoices > 0)
                    Assert.That(run.ChooseReward(0).Success, Is.True, run.RewardChoiceTitle);
                else if (run.PendingBalls.Count > 0 && run.BeginBall(run.PendingBalls[0].Id) != null)
                {
                    var id = run.PendingBalls[0].Id;
                    Assert.That(Invoke(session, "CompleteBall", id), Is.Not.Null);
                }
                else
                {
                    Invoke(session, "Synchronize");
                    return;
                }
            }
            Assert.Fail("Rewards failed to settle");
        }

        // Compare the same shop policy with a single change: when matching components
        // drop, assemble a recommended item on a fielded unit before the usual fallback.
        // Read the actual built-in guides. Never grant a component, strip a wearer or use a
        // custom recipe. Keep the guide order within each priority group to resolve ties.
        static Dictionary<string, string[]> GuideRecipes()
        {
            var catalog = typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.FormationLineupGuideCatalog");
            var guides = (IEnumerable)catalog.GetField("All", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            return guides.Cast<object>().SelectMany(g => Field<IEnumerable>(g, "Loadouts").Cast<object>())
                .GroupBy(e => Field<string>(e, "CardId"))
                .ToDictionary(g => g.Key, g => g.SelectMany(e => Field<string[]>(e, "ItemKeys"))
                    .Where(k => k.Length == 2 && k.All(c => "ABCDEF".Contains(c))).Distinct().ToArray());
        }

        static void AssembleGuideItems(FormationCampaignRun run, ShopTrialModel.Piece[] army,
            Dictionary<string, string[]> recipes)
        {
            foreach (var unit in army.OrderByDescending(p => p.Instance == run.MainCarryInstance))
            {
                string id = FormationCampaignRules.Find(unit.Id).Id;
                if (!recipes.TryGetValue(id, out var desired)) continue;
                foreach (string item in desired)
                {
                    if (run.Equipment(unit.Instance).Any(t => t.Key == item)) continue;
                    var first = run.Inventory.FirstOrDefault(t => t.Key == item[0].ToString());
                    if (first == null) continue;
                    var second = run.Inventory.FirstOrDefault(t => t.Instance != first.Instance && t.Key == item[1].ToString());
                    if (second == null) continue;
                    var preview = (ShopTrialModel.Result)Invoke(run, "PreviewCombineAndEquip",
                        first.Instance, second.Instance, unit.Instance, item);
                    if (!preview.Success) continue;
                    var result = (ShopTrialModel.Result)Invoke(run, "CombineAndEquip",
                        first.Instance, second.Instance, unit.Instance, item, 0);
                    Assert.That(result.Success, Is.True, result.Message);
                    Assert.That(run.Equipment(unit.Instance).Any(t => t.Key == item), Is.True, id + " " + item);
                }
            }
        }

        static void ShopAndDeploy(FormationShopSession session, Dictionary<string, string[]> recipes)
        {
            var s = session.Shop;
            var run = session.Run;
            int Cost(string id) => s.Definition(id).Cost;
            // Compare buying and fielding expensive late units with keeping cheap two-stars.
            // Reuse the exact same shop, reserve rules and starting choices through 2-4.
            bool late = run.CurrentNode.Plane == 3;
            bool pivotWindow = late || run.CurrentNode.Id is "2-5" or "2-6" or "2-7";
            bool pivot = pivotWindow && Option("PIVOT", "0") == "1";
            int PriceWeight(string id) => (pivot ? 2 : 1) * Cost(id);
            int Value(ShopTrialModel.Piece p) => p.Star * 3 + PriceWeight(p.Id);
            bool Active(ShopTrialModel.Piece p) => s.IsLineupInstance(p.Instance);
            bool FieldOne()
            {
                foreach (var p in s.Bench.Where(p => !Active(p)).OrderByDescending(Value))
                {
                    if (s.Bench.Any(other => Active(other) && other.Id == p.Id)) continue;
                    int seat = session.Seats.FirstEmpty(true, s.PopulationCap);
                    var worst = s.Bench.Where(Active).OrderBy(Value).FirstOrDefault();
                    bool replace = seat < 0 && worst != null && Value(p) >= Value(worst) + 2;
                    if (replace) seat = session.Seats.For(worst.Instance).Value.Index;
                    if (seat < 0 || !session.Move(p.Instance, true, seat).Success) continue;
                    if (pivot && replace)
                    {
                        Assert.That(Active(worst), Is.False);
                        Assert.That(session.Sell(worst.Instance).Success, Is.True);
                    }
                    return true;
                }
                return false;
            }
            // Prioritise merges and population. Keep interest until 2-5, roll down at the plane finales.
            bool levelFirst = Option("LEVELS", "0") == "1" && pivotWindow;
            int bank = run.CurrentNode.Kind == "首领" || run.CurrentNode.Id == "2-5" ? 0 : late ? 20 : 30;
            for (int action = 0; action < 120; ++action)
            {
                TakeRewards(session);
                if (FieldOne()) continue;
                var extras = s.Bench.Where(p => !Active(p)).OrderBy(p => s.Bench.Any(a => Active(a) && a.Id == p.Id))
                    .ThenBy(Value).ToArray();
                if (extras.Length >= 7 && session.Sell(extras[0].Instance).Success) continue;
                var on = s.Bench.Where(Active).ToArray();
                bool space = on.Length < s.PopulationCap;
                if (levelFirst && !space && s.Level < 8 && s.Gold >= 4 && session.BuyExperience().Success) continue;
                var choices = Enumerable.Range(0, 5).Where(i => s.PreviewPurchase(i).Success).Select(i =>
                {
                    string id = s.Offers[i];
                    var fielded = on.FirstOrDefault(p => p.Id == id);
                    int priority = s.PreviewOfferUpgrade(id) >= 2 ? 50 :
                        space && fielded == null ? 30 :
                        fielded != null && fielded.Star == 1 ? 20 :
                        fielded == null && on.Any(p => 3 + PriceWeight(id) >= Value(p) + 2) ? 10 : 0;
                    return (i, priority, cost: Cost(id));
                }).OrderByDescending(o => o.priority).ThenByDescending(o => o.cost).ToArray();
                if (choices.Length > 0 && choices[0].priority > 0 && session.Purchase(choices[0].i).Success) continue;
                int target = run.CurrentNode.Plane switch { 1 => 5, 2 => 7, _ => 9 };
                int reserve = s.Level < 5 ? 0 : bank;
                if (s.Level < target && s.Gold >= reserve + 4 && session.BuyExperience().Success) continue;
                if ((s.FreeRefreshes > 0 || s.Gold >= bank + 5) && session.Refresh().Success) continue;
                break;
            }
            TakeRewards(session);
            var army = s.Bench.Where(Active).OrderByDescending(Value).ToArray();
            Assert.That(army, Is.Not.Empty);
            var carry = army.OrderByDescending(p => Value(p) + (FormationCampaignRules.Find(p.Id).Range >= 2 ? 1 : 0)).First();
            run.MainCarryInstance = carry.Instance;
            if (recipes != null) AssembleGuideItems(run, army, recipes);
            while (run.Inventory.Where(t => t.Key.Length == 1 && "ABCDEF".Contains(t.Key)).Take(2).ToArray() is { Length: 2 } pair)
                Assert.That(run.Combine(pair[0].Instance, pair[1].Instance).Success, Is.True);
            foreach (var item in run.Inventory.OrderByDescending(t => t.Key.Length).ToArray())
            {
                if (item.Key.Length == 1 && !late) continue;
                foreach (var p in army.OrderByDescending(v => v.Instance == carry.Instance))
                    if (run.Equip(item.Instance, p.Instance).Success) break;
            }
            foreach (var p in army)
            {
                bool melee = FormationCampaignRules.Find(p.Id).Range < 2;
                var size = FormationUnitCatalog.Find(p.Id).Footprint;
                var cells = from x in Enumerable.Range(0, FormationBattleModel.DeploymentColumns - size.x + 1)
                    from y in Enumerable.Range(0, FormationBattleModel.Height - size.y + 1)
                    orderby Math.Abs(x + size.x - (melee ? 10 : 8)) * 2 + Math.Abs(y - 3)
                    select new Vector2Int(x, y);
                foreach (var pos in cells)
                {
                    var preview = session.PreviewDeploy(p.Instance, pos);
                    if (!preview.Valid || preview.SwapInstance != 0) continue;
                    Assert.That(session.TryDeploy(p.Instance, pos).Success, Is.True);
                    break;
                }
            }
            s.Validate();
        }

        // Test pilot only. Attempts use the existing eligibility, cooldown, resource and hit checks.
        // Pick the busiest group, preferring a medic when tied. Save for E as it comes off cooldown.
        static void TryPriestess(FormationBattleModel m, ref int qCount, ref int eCount)
        {
            if (!m.CanCastCommanderE && (!m.CanCastCommanderQ ||
                m.CommanderUltimateUnlocked && m.CommanderERemaining < 12)) return;
            float radius = m.CanCastCommanderE ? 3 : m.CommanderTier >= 3 ? 3.2f : 2.5f;
            var target = m.Defenders.Where(d => d.Alive)
                .OrderByDescending(d => m.Defenders.Count(other => other.Alive &&
                    Vector2.Distance(other.Position, d.Position) <= radius))
                .ThenByDescending(d => d.Healer).ThenBy(d => d.Health).FirstOrDefault();
            if (target == null) return;
            if (m.CanCastCommanderE)
            {
                if (m.TryCastCommanderE(target.Position, target.Id)) eCount++;
            }
            else if (m.TryCastCommanderQ(target.Position)) qCount++;
        }

        static FormationShopSession StartShopJourney(int seed)
        {
            int level = int.Parse(Option("DIFFICULTY", "1"));
            if (level == 1) return FormationShopSession.StartNew(seed, true);
            Assert.That(level, Is.InRange(2, FormationDifficulty.MaxLevel));

            // The fixture unlocks the requested tier only in this process. No attack bonuses
            // unless explicitly requested. All shops and battles at this tier run normally.
            var progress = new FormationDifficultyProgress();
            for (int i = 1; i < level; ++i)
                Invoke(progress, "Finish", i, true, 100, Array.Empty<FormationDifficultyTag>());
            Assert.That(progress.HighestUnlocked, Is.EqualTo(level));
            if (Option("TRAINING", "0") == "1")
            {
                for (int k = 0; k < FormationDifficultyProgress.MaxTrainingRank; ++k)
                    foreach (var stat in FormationDifficultyProgress.TrainingStats)
                        progress.TryUpgrade(stat);
            }
            Assert.That(progress.AvailablePoints, Is.GreaterThanOrEqualTo(0));
            var session = (FormationShopSession)typeof(FormationShopSession)
                .GetMethod("StartChallenge", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { seed, progress, level });
            Assert.That(session.Run.Difficulty, Is.EqualTo(level));
            Assert.That(session.Run.DifficultyTags.Count, Is.EqualTo(FormationDifficulty.Get(level).TagCount));
            Assert.That(session.Run.Training.AttackPercent, Is.EqualTo(progress.Training.AttackPercent));
            string ranks = string.Join(",", FormationDifficultyProgress.TrainingStats.Select(progress.Ranks));
            string tags = string.Join(",", session.Run.DifficultyTags.Select(t => t.Name));
            TestContext.WriteLine($"SHOP_TIER seed={seed} difficulty={level} ranks={ranks} tags={tags}");
            return session;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator MeasureShopCampaign()
        {
            var folder = Option("RESULTS", "");
            if (folder.Length == 0) Assert.Ignore("Set YC_PACE_RESULTS to run the end-to-end campaign sample.");
            Drive.SetValue(null, true);
            Directory.CreateDirectory(folder);
            using var output = new StreamWriter(Path.Combine(folder, "journey.tsv")) { AutoFlush = true };
            output.WriteLine("seed\tnode\tformation\tlevel\tgold\tlineup\tfirst\tclear\tend\tdeaths\twin\tprogress\thp\tgear\tmap\tq\te\tloadouts");
            var recipes = Option("GUIDE_ITEMS", "0") == "1" ? GuideRecipes() : null;
            bool withCommander = Option("PRIESTESS", "0") == "1";
            foreach (int seed in Option("SEEDS", "71,20261119,18").Split(',').Select(int.Parse))
            {
                var session = StartShopJourney(seed);
                var run = session.Run;
                if (withCommander) run.SetCommander(FormationCommanderId.Priestess);
                Assert.That(run.IsPractice, Is.False);
                Assert.That(session.Shop.UnlimitedGold, Is.False);
                Assert.That(Invoke(session, "CompleteOpeningDelivery"), Is.True);
                TakeRewards(session);
                yield return Load(session);
                var refresh = (Action)Delegate.CreateDelegate(typeof(Action), controller,
                    typeof(FormationBattleController).GetMethod("RefreshFormationAnimationProfiles", Instance));
                while (!run.Finished)
                {
                    TakeRewards(session);
                    string node = run.CurrentNode.Id;
                    if (run.CurrentNode.Kind != "补给")
                    {
                        ShopAndDeploy(session, recipes);
                        yield return Load(session);
                        var m = controller.Model;
                        var s = session.Shop;
                        int gold = s.Gold, level = s.Level, qCount = 0, eCount = 0;
                        var army = s.Bench.Where(p => s.IsLineupInstance(p.Instance)).ToArray();
                        string lineup = string.Join(" ", army.Select(p => FormationCampaignRules.Find(p.Id).Id + "-" + p.Star));
                        int gear = army.Sum(p => run.Equipment(p.Instance).Count);
                        string loadouts = string.Join(" ", army.Select(p =>
                            (run.MainCarryInstance == p.Instance ? "*" : "") + FormationCampaignRules.Find(p.Id).Id +
                            "=" + string.Join("+", run.Equipment(p.Instance).Select(t => t.Key))));
                        controller.StartBattle();
                        Assert.That(m.Phase, Is.EqualTo(FormationPhase.Fighting), seed + " " + node);
                        for (int tick = 1; m.Phase is FormationPhase.Fighting or FormationPhase.Exiting; ++tick)
                        {
                            if (tick > 8400) Assert.Fail("Timed combat did not end");
                            refresh();
                            if (withCommander && tick >= 240 && tick % 20 == 0)
                                TryPriestess(m, ref qCount, ref eCount);
                            m.Advance(.025f);
                            if (tick % 500 == 0) yield return null;
                        }
                        Assert.That(m.Phase, Is.EqualTo(FormationPhase.Won).Or.EqualTo(FormationPhase.Lost));
                        var review = Field<object>(m, "Review");
                        string formation = (string)typeof(FormationBattleModel).GetProperty("GuardFormationName", Instance).GetValue(m);
                        bool won = m.Phase == FormationPhase.Won;
                        var receipt = session.SettleBattle(won, m.EncounterProgress, m.InitialDefenderCount, m.RemainingDefenders, m.BossAlive);
                        Assert.That(receipt, Is.Not.Null, node);
                        output.WriteLine(FormattableString.Invariant($"{seed}\t{node}\t{formation}\t{level}\t{gold}\t{lineup}\t{Field<double>(review, "FirstDefeatAt"):F3}\t{Field<double>(review, "ClearedAt"):F3}\t{m.Clock:F3}\t{m.Units.Sum(u => u.Deaths)}\t{won}\t{m.EncounterProgress:F4}\t{run.SquadHP}\t{gear}\t{run.CurrentBoard}\t{qCount}\t{eCount}\t{loadouts}"));
                    }
                    if (run.Finished) break;
                    TakeRewards(session);
                    Assert.That(session.AdvanceNode(), Is.True, node);
                }
                var result = (FormationMatchRecord)Invoke(controller, "CaptureFinishedRunRecord", false);
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Seed, Is.EqualTo(seed));
                var rows = result.FinalDamageRanking;
                var last = controller.Model;
                if (last.CommanderDamageDone > 0)
                {
                    var commander = rows.Single(r => r.CardId == "COMMANDER_" + last.CommanderDef.Key);
                    Assert.That(commander.Damage, Is.EqualTo(last.CommanderDamageDone).Within(.01f));
                    Assert.That(commander.Shared && commander.Star == 0 && commander.Cost == 0, Is.True);
                }
                Assert.That(result.TotalFinalDamage, Is.EqualTo(rows.Sum(r => r.Damage)).Within(.01f));
                TestContext.WriteLine($"FINAL_RANKING seed {seed} rows {rows.Length} commander {last.CommanderDamageDone}");
            }
        }

        static void WritePositions(StreamWriter output, FormationBattleModel m, string stage, int seed, string team)
        {
            foreach (var u in m.Units)
            {
                if (!u.Enabled || !u.Alive) continue;
                var guard = m.Defenders.Find(d => d.Alive && d.Id == u.TargetId);
                if (guard == null && m.Defenders.Count == 1 && m.Defenders[0].Alive) guard = m.Defenders[0];
                if (guard == null) continue;
                var reach = (float)Invoke(m, "EffectiveAttackRange", u, guard);
                bool mounted = (bool)Invoke(m, "IsMountedOnCarrier", u);
                double path = Field<double>(u, "GroundDistanceTravelled");
                output.WriteLine(FormattableString.Invariant($"{stage}\t{seed}\t{team}\t{m.Clock:F3}\t{guard.ArtId}\t{guard.MakotoBossPhase}\t{u.ArtId}\t{u.Position.x:F3}\t{u.Position.y:F3}\t{u.Range:F2}\t{Vector2.Distance(u.Position, guard.Position):F3}\t{u.TargetId}\t{u.IsMoving}\t{mounted}\t{path:F3}\t{u.DamageDone:F1}\t{reach:F2}"));
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator MeasureCampaignFights()
        {
            var folder = Option("RESULTS", "");
            if (folder.Length == 0) Assert.Ignore("Set YC_PACE_RESULTS for the campaign pace sweep.");
            Directory.CreateDirectory(folder);
            Drive.SetValue(null, true);
            using var output = new StreamWriter(Path.Combine(folder, "pace.tsv"));
            using var actors = new StreamWriter(Path.Combine(folder, "actors.tsv")) { AutoFlush = true };
            using var effects = new StreamWriter(Path.Combine(folder, "effects.tsv")) { AutoFlush = true };
            using var spacing = Option("SPACING", "0") == "1" ? new StreamWriter(Path.Combine(folder, "spacing.tsv")) : null;
            spacing?.WriteLine("stage\tseed\tteam\tt\tguard\tphase\tunit\tx\ty\trange\tdistance\ttarget\tmoving\triding\ttravel\tdamage\tapproach");
            effects.WriteLine("node\tseed\toffset\troster\tunit\tgear\tcount\tresult");
            actors.WriteLine("node\tseed\toffset\troster\tunit\tstar\tfirstCast\tcasts\tdamage\theal\ttaken\tshield\tdeaths\tinitialGuard\tfirstThreat\tdefend\tpeakAt\tpeak");
            output.WriteLine("node\tseed\toffset\tmap\tformation\tfirst\toutgoing\tkill\tclear\tend\tdeaths\tcasts\toutcome\tprogress\tfirstDead\tcoreDamage\tmedicHealing\tcoreDeaths\troster\tmirror\tfirstCast\tcarryFirstCast\tchain\tpoint\tpointAt\tmedicAt\trunner\tattackers\tlastAlone\tencircled");
            foreach (var stage in Option("STAGES", "1-3,1-4,1-6,1-9,2-4,2-7,3-4,3-7").Split(','))
            foreach (int seed in Option("SEEDS", "71,20261119,18").Split(',').Select(int.Parse))
            foreach (var roster in Option("ROSTER", "default").Split(','))
            foreach (int offset in stage == "1-4" && roster != "frozen" ? new[] { 0, -1 } : new[] { 0 })
            {
                var session = Prepare(seed, stage, offset, Option("COMMANDER", "0") == "1", roster);
                yield return Load(session);
                controller.StartBattle();
                var m = controller.Model;
                Assert.That(m.Phase, Is.EqualTo(FormationPhase.Fighting), $"{stage} {seed}");
                Assert.That(m.Units.Count(u => u.Enabled), Is.EqualTo(session.Shop.Bench.Count));
                var carry = m.Units.Single(u => u.Instance == session.Run.MainCarryInstance);
                bool mirror = Option("MIRROR", "0") == "1";
                Assert.That(carry.Spawn, Is.EqualTo(new Vector2(6 + offset, mirror ? FormationBattleModel.Height - carry.Footprint.y - 2 : 2)));
                string lineup = string.Join(" ", m.Units.Where(u => u.Enabled).Select(u => $"{u.ArtId}@{u.Spawn.x:0},{u.Spawn.y:0}"));
                var point = m.Defenders.FirstOrDefault(d => Field<bool>(d, "ExposedPost"));
                double pointAt = -1, lastAlone = -1;
                FormationDefender lastGuard = null;
                var refresh = (Action)Delegate.CreateDelegate(typeof(Action), controller,
                    typeof(FormationBattleController).GetMethod("RefreshFormationAnimationProfiles", Instance));
                double first = -1, outgoing = -1, kill = -1, clear = -1;
                string victim = "-";
                int tick = 0;
                while (m.Phase is FormationPhase.Fighting or FormationPhase.Exiting)
                {
                    refresh();
                    m.Advance(.025f);
                    if (spacing != null && tick % 20 == 0)
                        WritePositions(spacing, m, stage, seed, roster.Split('|')[0]);
                    if (first < 0 && m.Hits.Any(h => !h.Heal && h.Amount > 0)) first = m.Clock;
                    if (outgoing < 0 && m.Units.Any(u => u.DamageDone > 0)) outgoing = m.Clock;
                    if (kill < 0 && m.Defenders.FirstOrDefault(d => !d.Alive) is { } dead)
                    { kill = m.Clock; victim = dead.Name; }
                    if (clear < 0 && m.RemainingDefenders == 0) clear = m.Clock;
                    if (pointAt < 0 && point is { Alive: false }) pointAt = m.Clock;
                    if (lastAlone < 0 && point != null && m.RemainingDefenders == 1)
                    {
                        lastAlone = m.Clock;
                        lastGuard = m.Defenders.Single(d => d.Alive);
                    }
                    if (++tick > 8400) Assert.Fail("No resolution in 210 simulation seconds");
                    if (tick % 500 == 0) yield return null;
                }
                Assert.That(m.Phase, Is.EqualTo(FormationPhase.Won).Or.EqualTo(FormationPhase.Lost));
                var name = typeof(FormationBattleModel).GetProperty("GuardFormationName", Instance).GetValue(m);
                var record = Field<object>(m, "Review");
                foreach (var unit in m.Units.Where(u => u.Enabled))
                {
                    var casts = m.SkillCasts.Where(c => c.Instance == unit.Instance).ToArray();
                    var cast = casts.Length == 0 ? -1 : casts[0].At;
                    float taken = Field<float>(unit, "HealthDamageTaken");
                    float absorbed = Field<float>(unit, "ShieldDamageTaken");
                    double firstDefeat = Field<double>(record, "FirstDefeatAt");
                    var moments = Invoke(m, "RoleMoments", unit);
                    double threat = Field<double>(moments, "FirstThreat");
                    double protect = Field<double>(moments, "Defend");
                    double peakAt = Field<double>(moments, "PeakAt");
                    float peak = Field<float>(moments, "Peak");
                    string id = FormationCampaignRules.Find(unit.ArtId)?.Id ?? unit.ArtId;
                    var items = (IReadOnlyDictionary<string, int>)Invoke(m, "WornInBattle", unit);
                    foreach (var item in items)
                    {
                        string detail = (string)Invoke(m, "BattleItemResult", unit, item.Key);
                        effects.WriteLine($"{stage}\t{seed}\t{offset}\t{roster}\t{id}\t{item.Key}\t{item.Value}\t{detail}");
                    }
                    actors.WriteLine(FormattableString.Invariant($"{stage}\t{seed}\t{offset}\t{roster}\t{id}\t{unit.Star}\t{cast:F3}\t{casts.Length}\t{unit.DamageDone:F1}\t{unit.HealingDone:F1}\t{taken:F1}\t{absorbed:F1}\t{unit.Deaths}\t{firstDefeat:F3}\t{threat:F3}\t{protect:F3}\t{peakAt:F3}\t{peak:F1}"));
                }
                var row = new object[] { stage, seed, offset, session.Run.CurrentBoard, name, first, outgoing, kill, clear,
                    m.Clock, m.Units.Sum(u => u.Deaths), m.SkillCasts.Count, m.Phase, m.EncounterProgress, victim,
                    carry.DamageDone, m.Defenders.Where(d => d.Healer).Sum(d => d.HealingDone), carry.Deaths, roster, mirror,
                    m.SkillCasts.Select(c => c.At).DefaultIfEmpty(-1).First(),
                    m.SkillCasts.Where(c => c.Instance == carry.Instance).Select(c => c.At).DefaultIfEmpty(-1).First(),
                    Field<int>(record, "LongestChain"), point?.Name, pointAt, Field<double>(record, "MedicDefeatAt"),
                    Field<FormationFighter>(record, "GateRunner")?.Name, lineup, lastAlone,
                    lastGuard == null ? -1d : (double)Invoke(m, "EncircledAt", lastGuard) };
                output.WriteLine(string.Join("\t", row.Select(v => v is float or double ?
                    Convert.ToDouble(v).ToString("F3", CultureInfo.InvariantCulture) : v?.ToString())));
                output.Flush();
            }
        }
    }
}
