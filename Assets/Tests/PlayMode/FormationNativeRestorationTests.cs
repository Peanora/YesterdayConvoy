using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Tests
{
    // Uses the production source reader, showcase fixture, timing bridge and effect presenter.
    // The fixture supplies targets/equipment; damage, SP, attacks and skills remain real events.
    public sealed class FormationNativeRestorationTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        FormationBattleController controller;
        float previousScale;
        bool previousEnabled;
        bool capturedDriver;

        [Test]
        public void SamePitchSameInstantClipsShareOneVoiceButKeepDifferentLayersAndFollowUps()
        {
            var owner = typeof(FormationBattleController);
            var type = owner.GetNestedType("FormationAudioCue", BindingFlags.NonPublic);
            var frame = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));
            var ctor = type.GetConstructors(Members).Single(c => c.GetParameters().Length == 11);
            var first = AudioClip.Create("Volley A", 256, 1, 48000, false);
            var second = AudioClip.Create("Volley B", 256, 1, 48000, false);
            try
            {
                void Add(int id, AudioClip clip, float gain = .4f, float pitch = 1f, int priority = 5, double at = 22.0)
                {
                    frame.Add(ctor.Invoke(new object[] { at, id, clip, gain, pitch, priority, "contact", 3, true, frame.Count, "contact" }));
                }
                Add(100, first);
                Add(100, first);
                Add(101, first);
                Add(102, second);
                Add(103, first, gain: .3f);
                Add(104, first, pitch: 1.1f);
                Add(105, first, priority: 3);
                Add(106, first, at: 22.025);
                owner.GetMethod("CoalesceIdenticalWaveforms", BindingFlags.NonPublic | BindingFlags.Static)
                    .Invoke(null, new object[] { frame });
                CollectionAssert.AreEqual(new[] { 100, 102, 103, 104, 105, 106 },
                    frame.Cast<object>().Select(cue => Field<int>(cue, "ActorId")));
            }
            finally
            {
                Object.Destroy(first);
                Object.Destroy(second);
            }
        }

        [SetUp] public void SaveClock() { previousScale = Time.timeScale;capturedDriver=false; }
        [TearDown] public void Freeze()
        {
            if (controller != null)
            {
                if (controller.Model != null) controller.Model.Paused = true;
                controller.enabled = previousEnabled;
            }
            Time.timeScale = previousScale;
        }

        static object Invoke(object owner, string name, params object[] arguments)
        {
            var method = owner.GetType().GetMethod(name, Members);
            Assert.That(method, Is.Not.Null, "Production method disappeared: " + name);
            return method.Invoke(owner, arguments);
        }
        static T Field<T>(object owner, string name)
        {
            var field = owner.GetType().GetField(name, Members);
            Assert.That(field, Is.Not.Null, "Production field disappeared: " + name);
            return (T)field.GetValue(owner);
        }
        static float Contact(FormationUnitArt source, string action) => (float)Invoke(source, "ContactTime", action);
        static void RequireGpu() => Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null),
            "These source-frame checks require the real GPU path; do not run with -nographics.");
        static IEnumerator WarmFrame(FormationUnitArt source, string action, double time, bool loop = false)
        {
            Assert.That(source.HasAction(action), Is.True, action);
            yield return (IEnumerator)Invoke(source, "WarmWindow", action, time, loop);
            Assert.That(source.Frame(action, time, loop), Is.Not.Null, "Production source window did not upload: " + action);
        }
        static void AssertPainted(Sprite sprite)
        {
            var visible = FormationArtAssertions.VisibleLocalBounds(sprite);
            Assert.That(visible.size.x, Is.GreaterThan(.01f), sprite.name);
            Assert.That(visible.size.y, Is.GreaterThan(.01f), sprite.name);
        }

        IEnumerator Fixture(string[] ids, int talulahCost = 3, int wisadelSkill = 1)
        {
            if (controller == null)
            {
                FormationShopSession.StartNew(20261118, fullCampaign: true);
                yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
                double deadline = Time.realtimeSinceStartupAsDouble + 600;
                while (Time.realtimeSinceStartupAsDouble < deadline)
                {
                    controller = Object.FindAnyObjectByType<FormationBattleController>();
                    if (controller != null && controller.Ready) break;
                    yield return null;
                }
                Assert.That(controller, Is.Not.Null);
                Assert.That(controller.Ready, Is.True);
            }
            if(!capturedDriver){previousEnabled=controller.enabled;capturedDriver=true;}
            // NUnit can reuse this test instance and scene. Re-disable the automatic
            // unscaled driver on every fixture, including after TearDown restored it.
            Invoke(controller, "EndFormationBoardUnfold");
            controller.enabled=false;
            yield return (IEnumerator)Invoke(controller, "PrepareShowcaseFixture", ids, talulahCost, wisadelSkill);
            Invoke(controller, "RefreshFormationAnimationProfiles");
        }
        void Begin()
        {
            Invoke(controller, "BeginShowcaseFixture");
            Invoke(controller, "RefreshFormationAnimationProfiles");
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
            Assert.That(controller.Model.Speed, Is.EqualTo(1));
        }
        void Step(float seconds)
        {
            Invoke(controller, "RefreshFormationAnimationProfiles");
            controller.Model.Advance(seconds);
            Invoke(controller, "SyncActors");
        }
        IEnumerator Until(Func<bool> condition, double seconds = 50)
        {
            double end = controller.Model.Clock + seconds;
            for (int tick = 0; !condition() && controller.Model.Clock < end; tick++)
            {
                Step(.025f);
                if (tick % 8 == 0) yield return null;
            }
            Assert.That(condition(), Is.True, "The real production event did not occur before the fixture deadline.");
        }
        FormationAnimationProfile Profile(string artId) =>
            (FormationAnimationProfile)Field<IDictionary>(controller.Model, "animationProfiles")[artId];
        SpriteRenderer Body(FormationActor actor) => Field<Dictionary<int, SpriteRenderer>>(controller, "bodies")[actor.Id];
        (string key, double age, bool loop) Selected(FormationUnitArt source, FormationActor actor, string logical)
        {
            object[] args = { source, actor, controller.Model.Clock, false, logical, 0d, false };
            Invoke(controller, "SelectNativeFormationMotion", args);
            return ((string)args[4], (double)args[5], (bool)args[6]);
        }

        [UnityTest] public IEnumerator LavaOriginalMarkerKeepsTheWindupAheadOfTheRealContact()
        {
            RequireGpu();
            yield return Fixture(new[] { "B10" });
            yield return (IEnumerator)Invoke(controller, "PrepareShowcaseRoleFixture", new[] { "B10" }, 3, 3, "D09", false, true, 1);
            Begin();
            var guard = controller.Model.Defenders.Single();
            yield return Until(() => controller.Model.PresentationActions.Any(action => action.ActorId == guard.Id && !action.Skill), 4);
            var cast = controller.Model.PresentationActions.First(action => action.ActorId == guard.Id && !action.Skill);
            Assert.That(cast.TargetId, Is.EqualTo(controller.Model.Units.Single().Id).And.LessThan(-1));
            Assert.That(cast.LaunchedAt - cast.At, Is.EqualTo(.833333313 / 2).Within(.0001));
            Assert.That(controller.Model.Hits.Any(hit => hit.Action == cast), Is.False, "The mirror of the original first attack starts with a windup.");
            yield return Until(() => controller.Model.Hits.Any(hit => hit.Action == cast), 2);
            var contact = controller.Model.Hits.First(hit => hit.Action == cast);
            Assert.That(contact.At, Is.InRange(cast.LaunchedAt - .0001, cast.LaunchedAt + .0251));
            SpriteRenderer floor = null;
            SpriteRenderer bodyHit = null;
            for (int sample = 0; sample < 14 && (floor == null || bodyHit == null); sample++)
            {
                var layers = LegacyLayers();
                floor = layers.FirstOrDefault(renderer => renderer.sprite.name.Contains("lava_attack_01_hit"));
                bodyHit = layers.FirstOrDefault(renderer => renderer.sprite.name.Contains("common_firemagic_hit_01"));
                if (floor == null || bodyHit == null) { Step(.025f); yield return null; }
            }
            Assert.That(floor, Is.Not.Null, "The original flame must render on a valid player target cell.");
            Assert.That(bodyHit, Is.Not.Null, "The original body impact is a separate layer.");
            Assert.That(Vector3.Distance(floor.transform.position, controller.ActorWorldPoint(contact.To) + Vector3.up * .025f),
                Is.LessThan(.001f));
            Assert.That(bodyHit.sortingOrder, Is.GreaterThan(floor.sortingOrder));
        }

        [UnityTest] public IEnumerator SixStarGuardUsesTheRestoredNativeMuzzleAndCalibratedBody()
        {
            RequireGpu();
            yield return Fixture(new[] { "B10" });
            yield return (IEnumerator)Invoke(controller, "PrepareShowcaseRoleFixture", new[] { "B10" }, 3, 3, "D24", false, true, 1);
            Begin();
            var guard = controller.Model.Defenders.Single();
            var body = Body(guard);
            Assert.That(body.transform.localScale.x, Is.InRange(1.35f, 1.66f));
            Transform native = null;
            yield return Until(() =>
            {
                native = controller.GetComponentsInChildren<Transform>().FirstOrDefault(node =>
                    node.name.StartsWith("Original Native FX / defender/D24/angel2_attack_loop_start_01 /", StringComparison.Ordinal));
                return native != null && native.GetComponentsInChildren<Renderer>().Any(renderer => renderer.enabled);
            }, 5);
            var tag = native.GetComponents<MonoBehaviour>().Single(component => component.GetType().Name == "OriginalNativeFxTag");
            double age = Field<double>(tag, "SampleAge");
            controller.Model.Paused = true;
            Step(.3f);
            Assert.That(Field<double>(tag, "SampleAge"), Is.EqualTo(age));
        }

        [UnityTest] public IEnumerator ChenUsesSourceOrdinaryCadenceAndRepeatsThreeRealSkillHits()
        {
            RequireGpu();
            yield return Fixture(new[] { "B10" });
            yield return (IEnumerator)Invoke(controller, "PrepareShowcaseRoleFixture", new[] { "B10" }, 3, 3, "D32", false, true, 1);
            Begin();
            var model = controller.Model;
            var guard = model.Defenders.Single();
            var target = model.Units.Single(unit => unit.Enabled);
            yield return Until(() => model.PresentationActions.Count(a => a.ActorId == guard.Id && a.Animation == "attack") >= 2, 3);
            var ordinary = model.PresentationActions.Where(a => a.ActorId == guard.Id && a.Animation == "attack").Take(2).ToArray();
            Assert.That(ordinary[1].At - ordinary[0].At, Is.EqualTo(1.25 / 1.13).Within(.025));
            Assert.That((ordinary[0].ContactAt - ordinary[0].At) * ordinary[0].Rate, Is.EqualTo(13d / 30).Within(.0001));
            Assert.That(model.Hits.Any(h => h.Action == ordinary[0] && h.ToId == target.Id && h.Amount > 0), Is.True);

            yield return Until(() => model.PresentationActions.Any(a => a.ActorId == guard.Id && a.Animation == "skill_begin"), 16);
            var cast = model.PresentationActions.Single(a => a.ActorId == guard.Id && a.Animation == "skill_begin");
            Assert.That(cast.LaunchedAt - cast.At, Is.EqualTo(13d / 60).Within(.0001));
            yield return Until(() => model.Hits.Any(h => h.Action == cast && h.ImpactIndex == 3 && h.ToId == target.Id), 2);
            yield return Until(() => model.Hits.Where(h => h.FromId == guard.Id && h.Action?.Animation == "skill_attack" &&
                h.ImpactIndex == 2).Select(h => h.Action.Sequence).Distinct().Count() >= 2, 3);
            var slashes = model.PresentationActions.Where(a => a.ActorId == guard.Id && a.Animation == "skill_attack").Take(2).ToArray();
            Assert.That(slashes[1].At - slashes[0].At, Is.EqualTo(1.25 / 1.13).Within(.025));
            foreach (var slash in slashes)
            {
                var beats = model.Hits.Where(h => h.Action == slash && h.ToId == target.Id).OrderBy(h => h.ImpactIndex).ToArray();
                Assert.That(beats.Select(h => h.ImpactIndex), Is.EqualTo(new[] { 0, 1, 2 }));
                foreach (var beat in beats)
                {
                    double at = slash.At + (16d + 2 * beat.ImpactIndex) / 30 / slash.Rate;
                    Assert.That(beat.At, Is.InRange(at - .0001, at + .0251));
                }
            }
            Assert.That(cast.At + 20 - model.Clock, Is.GreaterThan(15));

            // The native guard effects use the built-in particle shader on D3D11.
            var particles = Resources.FindObjectsOfTypeAll<Material>().Where(m => m != null &&
                m.name.StartsWith("Original Native / ", StringComparison.Ordinal) &&
                m.shader != null && m.shader.name == "Particles/Standard Unlit").ToArray();
            Assert.That(particles, Is.Not.Empty);
            foreach (var material in particles)
            {
                Assert.That(material.renderQueue, Is.EqualTo(3000));
                Assert.That(material.mainTexture, Is.Not.Null);
                Assert.That(material.IsKeywordEnabled("_ALPHABLEND_ON"), Is.True);
                Assert.That(material.GetFloat("_ZWrite"), Is.Zero);
            }
        }

        [UnityTest] public IEnumerator RestoredGuardCanBeSelectedAndRetriedOnTheCurrentBoard()
        {
            RequireGpu();
            yield return Fixture(new[] { "B10" });
            Invoke(controller, "SelectGuardTrial", "D34");
            Assert.That(controller.Model.Defenders.Single().ArtId, Is.EqualTo("D34"));
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Preparation));
            var previous = controller.Model;
            Invoke(controller, "ResetDemo");
            Assert.That(controller.Model, Is.Not.SameAs(previous));
            Assert.That(controller.Model.Defenders.Single().ArtId, Is.EqualTo("D34"));
            int node = Array.FindIndex(FormationCampaignRules.Nodes, entry => entry.Id == "3-7");
            Invoke(controller, "SelectPracticeBattle", node);
            Assert.That(controller.Model.Defenders.Single().IsSnowBoss, Is.True);
        }

        [UnityTest] public IEnumerator WangPlacesTheWholeCrossThenDetonatesEachStoneWhileTheBoardRemainsVisible()
        {
            RequireGpu();
            yield return Fixture(new[] { "B10" });
            yield return (IEnumerator)Invoke(controller, "PrepareShowcaseRoleFixture", new[] { "B10" }, 3, 3, "D28", false, true, 1);
            Begin();
            var model = controller.Model;
            var guard = model.Defenders.Single();
            Assert.That((Array)Invoke(model, "GuardChessPieces", guard), Is.Empty);
            Step(.025f);
            var pieces = ((Array)Invoke(model, "GuardChessPieces", guard)).Cast<object>().ToArray();
            Assert.That(pieces.Length, Is.EqualTo(5));
            var center = Field<Vector2>(pieces[0], "Origin");
            Assert.That(pieces.Select(piece => Field<Vector2>(piece, "Origin") - center),
                Is.EqualTo(new[] { Vector2.zero, Vector2.left, Vector2.right, Vector2.down, Vector2.up }));
            int Placed() => pieces.Count(piece => Field<double>(piece, "PlacedAt") <= model.Clock + 1e-7);
            int Detonated() => pieces.Count(piece => Field<string>(piece, "Kind") == "chess_hit");
            int Hits() => model.Hits.Count(hit => hit.FromId == guard.Id && hit.Skill);
            double cast = model.Clock;
            Assert.That(Placed(), Is.EqualTo(1));
            model.Paused = true;
            Step(.50f);
            Assert.That(model.Clock, Is.EqualTo(cast));
            Assert.That(Placed(), Is.EqualTo(1));
            model.Paused = false;

            for (int i = 1; i < pieces.Length; i++)
            {
                Step(.25f);
                Assert.That(Placed(), Is.EqualTo(i + 1));
                Assert.That(Detonated(), Is.Zero);
                Assert.That(Hits(), Is.Zero);
                yield return null;
            }
            Assert.That(NativeLayerIsVisible("D28", "wang_skill_03_range"), Is.True);

            for (int i = 0; i < pieces.Length; i++)
            {
                Step(.25f);
                Assert.That(Detonated(), Is.EqualTo(i + 1));
                Assert.That(Hits(), Is.EqualTo(i + 1));
                Assert.That(Field<double>(pieces[i], "ImpactAt"), Is.EqualTo(cast + 1.25 + i * .25).Within(.001));
                Assert.That(NativeLayerIsVisible("D28", "wang_skill_03_range"), Is.True);
                yield return null;
            }
            Step(.5f);
            Assert.That(Invoke(model, "GuardEffect", guard), Is.Not.Null);
            yield return Until(() => Invoke(model, "GuardEffect", guard) == null, 1);
        }

        [UnityTest] public IEnumerator MlynarKeepsRealSourceSlashesAcrossTheActiveSkill()
        {
            RequireGpu();
            yield return Fixture(new[] { "B10" });
            yield return (IEnumerator)Invoke(controller, "PrepareShowcaseRoleFixture", new[] { "B10" }, 3, 3, "D30", false, true, 1);
            Begin();
            var model = controller.Model;
            var guard = model.Defenders.Single();
            Assert.That(model.PresentationActions.Any(action => action.ActorId == guard.Id && !action.Skill), Is.False);
            yield return Until(() => (bool)Invoke(model, "GuardSkillActive", guard), 30);
            double start = model.Clock;
            var slashes = new List<FormationPresentationAction>();
            yield return Until(() =>
            {
                foreach (var action in model.PresentationActions)
                    if (action.ActorId == guard.Id && action.Animation == "skill_attack" &&
                        model.Hits.Any(hit => hit.Action == action) && !slashes.Contains(action))
                        slashes.Add(action);
                return !(bool)Invoke(model, "GuardSkillActive", guard);
            }, 27);
            Assert.That(model.Clock - start, Is.EqualTo(26).Within(.05));
            Assert.That(slashes.Count, Is.InRange(20, 22));
            Assert.That(slashes.Last().At - start, Is.GreaterThan(24));
            Assert.That(slashes[1].At - slashes[0].At, Is.EqualTo(1.2).Within(.03));
            Assert.That(slashes[0].ContactAt - slashes[0].At, Is.EqualTo(32d / 120).Within(.001));
        }

        [UnityTest] public IEnumerator ReconstructedMon3trSwingsAtTheArchivedCadenceAndSourceMarker()
        {
            RequireGpu();
            yield return Fixture(new[] { "B10" });
            yield return (IEnumerator)Invoke(controller, "PrepareShowcaseRoleFixture", new[] { "B10" }, 3, 3, "D23", false, true, 1);
            Begin();
            var guard = controller.Model.Defenders.Single();
            var attacks = new List<FormationPresentationAction>();
            bool sawReconstructedIdle = false;
            yield return Until(() =>
            {
                foreach (var action in controller.Model.PresentationActions)
                    if (action.ActorId == guard.Id && action.Animation == "skill_attack" && !attacks.Contains(action))
                        attacks.Add(action);
                if (attacks.Count == 1 && controller.Model.Clock >= attacks[0].EndAt + .05)
                {
                    var body = Body(guard);
                    string pose = body.sprite?.name;
                    Assert.That(body.enabled, Is.True);
                    Assert.That(pose, Does.Contain("skill_idle"), "The reconstructed body remains visible between real slashes.");
                    sawReconstructedIdle = true;
                }
                return attacks.Count >= 2;
            }, 40);
            Assert.That(sawReconstructedIdle, Is.True);
            Assert.That(attacks[1].At - attacks[0].At, Is.InRange(1.3499, 1.3751));
            Assert.That(attacks[0].ContactAt - attacks[0].At,
                Is.EqualTo((2d / 3) / attacks[0].Rate).Within(.00001));
        }

        bool NativeLayerIsVisible(string guard, string nativeClip) =>
            controller.GetComponentsInChildren<Transform>().Any(node =>
                node.name.StartsWith("Original Native FX / defender/" + guard + "/" + nativeClip + " /", StringComparison.Ordinal) &&
                node.GetComponentsInChildren<Renderer>().Any(renderer => renderer.enabled));

        [UnityTest] public IEnumerator CampaignContactAppliesGradedHitPulseToRecipientOnly()
        {
            RequireGpu();
            yield return Fixture(new[] { "B22" });
            Begin();
            var actor = controller.Model.Units.Single();
            yield return Until(() => controller.Model.Hits.Any(h => h.FromId == actor.Id && !h.Skill && h.Amount > 0));
            var hit = controller.Model.Hits.Last(h => h.FromId == actor.Id && !h.Skill);
            var recipient = controller.Model.Defenders.Single(guard => guard.Id == hit.ToId);
            var block = new MaterialPropertyBlock();
            float Pulse(FormationActor body)
            {
                Body(body).GetPropertyBlock(block);
                return block.GetVector("_ContactPulse").w;
            }
            Assert.That(Pulse(recipient), Is.GreaterThan(0f), "Campaign contact should drive graded recipient hit flash.");
            Assert.That(Pulse(actor), Is.Zero);
        }

        [UnityTest] public IEnumerator SourceRiftbeastImpactUsesResolvedContactsAndDoesNotRepeatAtItsBoundary()
        {
            RequireGpu();
            yield return Fixture(new[] { "B22" });
            Begin();
            var actor = controller.Model.Units.Single();
            yield return Until(() => controller.Model.Hits.Any(h => h.FromId == actor.Id && !h.Skill && h.Amount > 0));
            var hit = controller.Model.Hits.Last(h => h.FromId == actor.Id && !h.Skill);
            var type = typeof(FormationBattleController).GetNestedType("FormationAudioCue", BindingFlags.NonPublic);
            Assert.That(type, Is.Not.Null);
            var cues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));
            object[] WithSource(string name) => cues.Cast<object>()
                .Where(cue => ((AudioClip)Field<object>(cue, "Clip")).name == name).ToArray();
            const string name = "e_imp_orcstlbr_n_u";
            Invoke(controller, "CollectFormationAudio", hit.At - .1, hit.At - .00001, cues, false);
            Assert.That(WithSource(name), Is.Empty, "Impact audio cannot precede the damage event.");
            cues.Clear();
            Invoke(controller, "CollectFormationAudio", hit.At - .00001, hit.At, cues, false);
            var collected = WithSource(name);
            Assert.That(collected.Length, Is.EqualTo(1));
            Assert.That(Field<double>(collected.Single(), "At"), Is.EqualTo(hit.At));
            Assert.That(Field<string>(collected.Single(), "SourceEvent"),
                Is.EqualTo("battle.ON_ABILITY_HIT.enemy_1571_mirbst.combat.0"));
            Assert.That(cues.Cast<object>().Any(cue => ((AudioClip)Field<object>(cue, "Clip")).name.StartsWith("Formation ")),
                Is.False, "A normal campaign contact must never attach a synthesized substitute.");
            cues.Clear();
            Invoke(controller, "CollectFormationAudio", hit.At, hit.At + .01, cues, false);
            Assert.That(WithSource(name), Is.Empty, "A repeated read at exactly the previous end cannot replay the hit.");
            Invoke(controller, "UpdateFormationSounds");
            Assert.That(controller.GetComponents<AudioSource>().Any(source => source.clip != null && source.clip.name == name),
                Is.True, "The live mixer must bind the verified original clip as well.");
        }

        [UnityTest] public IEnumerator AprilOutfitExposesRealSkillAndDeathFramesWithOriginalMarkers()
        {
            RequireGpu();
            yield return Fixture(new[] { "WIS" }, wisadelSkill: 3);
            var source = FormationUnitArt.For("WISADEL_APRIL");
            Assert.That(source.Root, Is.EqualTo("BossRoster/WIS_APRIL_G9/main"));
            Assert.That(source.HasAction("walk"), Is.True, "The previous user-approved walk is layered onto the April outfit.");
            Assert.That(Contact(source, "attack"), Is.EqualTo(.600000024f).Within(.00001f));
            Assert.That(Contact(source, "Skill_1"), Is.EqualTo(.600000024f).Within(.00001f));
            Assert.That(Contact(source, "Skill_2_Loop"), Is.EqualTo(.266666681f).Within(.00001f));
            Assert.That(Contact(source, "Skill_3_Loop"), Is.EqualTo(.533333361f).Within(.00001f));
            Assert.That(float.IsNaN(Contact(source, "Skill_2_Begin")), Is.True);
            Assert.That(float.IsNaN(Contact(source, "Skill_3_Begin")), Is.True);
            Assert.That(Profile("WISADEL_APRIL").SkillContact,
                Is.EqualTo(source.Duration("Skill_3_Begin") + Contact(source, "Skill_3_Loop")).Within(.00001f),
                "The production S3 profile must include the genuine startup segment before its release marker.");
            foreach (string action in new[] { "Skill_1", "Skill_2_Loop", "Skill_3_Loop", "death" })
            {
                double time = action == "death" ? .5 : Contact(source, action);
                yield return WarmFrame(source, action, time);
                var frame = source.Frame(action, time, false);
                Assert.That(frame.texture.name.Replace('\\','/'), Does.StartWith("BossRoster/WIS_APRIL_G9/main/"));
                Assert.That(frame.texture.name, Does.Not.Contain("B20"));
                AssertPainted(frame);
            }
        }

        [UnityTest] public IEnumerator NaturalAprilAttackUsesTwoTimesSourceFramesAndSeparateLaunchImpact()
        {
            RequireGpu();
            yield return Fixture(new[] { "WIS" });
            Begin();
            var actor = controller.Model.Units.Single();
            var source = FormationUnitArt.For(actor.ArtId);
            Step(.35f);
            Assert.That(actor.IsMoving, Is.True);
            Assert.That(Selected(source, actor, "walk").key, Is.EqualTo("walk"));
            double walkAge=Field<double>(actor,"GroundDistanceTravelled")/.75;
            Assert.That(walkAge,Is.LessThan(controller.Model.Clock*2));
            Assert.That(Body(actor).sprite, Is.SameAs(source.Frame("walk",walkAge,true)));
            Assert.That(source.Frame("walk",0), Is.Not.SameAs(source.Frame("walk",.3)));
            yield return Until(() => controller.Model.PresentationActions.Any(a => a.ActorId == actor.Id && !a.Skill));
            var action = controller.Model.PresentationActions.First(a => a.ActorId == actor.Id && !a.Skill);
            Assert.That(action.Rate, Is.EqualTo(2).Within(.00001));
            Assert.That(controller.Model.Speed, Is.EqualTo(1));
            Assert.That(action.LaunchedAt - action.At, Is.EqualTo(.3).Within(.0001));
            Assert.That(action.ContactAt, Is.GreaterThan(action.LaunchedAt), "Windup and projectile travel are separate intervals.");
            Step(.1f);
            var motion = Selected(source, actor, "attack");
            Assert.That(motion.age, Is.EqualTo((controller.Model.Clock - action.At) * 2).Within(.0001));
            yield return WarmFrame(source, motion.key, motion.age, motion.loop);
            Invoke(controller, "SyncActors");
            Assert.That(Body(actor).sprite, Is.SameAs(source.Frame(motion.key, motion.age, motion.loop)));
            AssertPainted(Body(actor).sprite);
            Assert.That(controller.Model.Hits.Any(h => h.FromId == actor.Id), Is.False, "No damage exists before the real launch/impact.");
            bool VisibleLine(string name) => controller.GetComponentsInChildren<LineRenderer>().Any(line=>line.enabled&&line.name==name);
            yield return Until(()=>VisibleLine("April comic / approved ordinary shot"),1);
            Assert.That(controller.Model.Clock,Is.InRange(action.LaunchedAt,action.ContactAt));
            Assert.That(VisibleLine("April comic / approved black ink"),Is.False);
            Assert.That(controller.Model.Hits.Any(h=>h.FromId==actor.Id),Is.False);
            yield return Until(() => controller.Model.Hits.Any(h => h.FromId == actor.Id), 3);
            var hit = controller.Model.Hits.First(h => h.FromId == actor.Id);
            Assert.That(hit.At, Is.GreaterThanOrEqualTo(action.ContactAt - .0001));
            Assert.That(hit.Action, Is.SameAs(action), "The applied hit keeps its own release even when another action starts.");
            Assert.That(hit.Amount, Is.GreaterThan(0));
            Assert.That(VisibleLine("April comic / approved ordinary shot"),Is.False);
            Assert.That(VisibleLine("April comic / approved black ink"),Is.True);
            Assert.That(VisibleLine("April comic / approved yellow burst"),Is.True);
            Assert.That(LegacyLayers().Any(r=>r.sprite.name.Contains("wisdel_attack_")),Is.False);
        }

        [UnityTest] public IEnumerator AllThreeAprilSkillsDrawTheirOwnLayersDuringRealCombat()
        {
            RequireGpu();
            for (int skill=1;skill<=3;skill++)
            {
                yield return Fixture(new[]{"WIS"},wisadelSkill:skill);
                Begin();
                string mark="wisdel_skill_0"+skill;
                bool owner=false,impact=false,linked=false,headAtTarget=skill!=3,redTrail=false;
                FormationPresentationAction shell=null;
                yield return Until(()=>
                {
                    var layers=LegacyLayers().Where(r=>r.sprite.name.Contains(mark)).ToArray();
                    owner|=layers.Any(r=>(r.sprite.name.Contains("start")||r.sprite.name.Contains("buff"))&&HasPaint(r.sprite));
                    impact|=layers.Any(r=>r.sprite.name.Contains("hit")&&HasPaint(r.sprite));
                    if(skill==3&&!headAtTarget)
                    {
                        shell??=controller.Model.PresentationActions.FirstOrDefault(a=>a.ProjectileOnly);
                        if(shell!=null&&controller.Model.Clock>=shell.LaunchedAt&&controller.Model.Clock<shell.ContactAt)
                        {
                            redTrail|=layers.Any(r=>r.sprite.name.Contains("trail_game#9")&&HasPaint(r.sprite));
                            Assert.That(LegacyLayers().Any(r=>r.sprite.name.StartsWith("face-",StringComparison.Ordinal)),Is.False,
                                "The expression first appears at impact; only the projectile trail travels from the muzzle.");
                        }
                        if(shell!=null&&controller.Model.Clock>=shell.ContactAt)
                        {
                            var face=controller.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled&&
                                r.name=="Formation Wisadel / S3 impact face").ToArray();
                            if(face.Length>0)
                            {
                                var hit=controller.Model.Hits.First(h=>h.Action==shell&&!h.Secondary);
                                var target=controller.Model.Defenders.First(d=>d.Id==hit.ToId);
                                Vector3 point=(Vector3)Invoke(controller,"FormationFeedbackContactPoint",target,hit.To,.55f);
                                Assert.That(face.Length,Is.EqualTo(1),"One shell shows one target face, even when it hits several defenders.");
                                Assert.That(face[0].sprite.name,Does.StartWith("face-"));
                                Assert.That(face[0].sprite.bounds.size.y*face[0].transform.localScale.y,Is.GreaterThanOrEqualTo(1.6f));
                                Assert.That(controller.Model.Clock-hit.At,Is.InRange(.079,.451));
                                Assert.That(Vector3.Distance(face[0].transform.position,point),Is.LessThan(.01f));
                                Assert.That(redTrail,Is.True,"The current shell visibly travels before its actual damage and cut-in.");
                                headAtTarget=true;
                            }
                        }
                    }
                    linked|=controller.Model.Hits.Any(h=>!h.Heal&&h.SourceArtId=="WISADEL_APRIL"&&
                        (skill==2?h.Action!=null&&!h.Skill&&h.At>h.Action.At:h.Action?.ProjectileOnly==true));
                    return controller.Model.SkillCasts.Count>0&&owner&&impact&&linked&&headAtTarget;
                },60);
                if(skill==1)
                {
                    var cast=controller.Model.PresentationActions.Single(a=>a.Skill&&!a.ProjectileOnly&&a.Animation=="Skill_1");
                    yield return Until(()=>controller.Model.Clock>=cast.LaunchedAt+1,2);
                    var type=typeof(FormationBattleController).GetNestedType("FormationAudioCue",BindingFlags.NonPublic);
                    var cues=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));
                    Invoke(controller,"CollectFormationAudio",cast.At-.00001,controller.Model.Clock,cues,false);
                    var release=cues.Cast<object>().Single(cue=>Field<string>(cue,"SourceEvent")==
                        "battle.ON_ABILITY_ON.skchr_wisdel_1.1");
                    Assert.That(Field<double>(release,"At"),Is.EqualTo(cast.LaunchedAt).Within(.0001));
                }
            }
        }

        [UnityTest] public IEnumerator TalulahRendersNativeIgnitionExplosionAndScreenAttack()
        {
            RequireGpu();
            yield return Fixture(new[]{"TAL"},talulahCost:5);
            Begin();
            var model=controller.Model;
            var caster=model.Units.Single();
            SpriteRenderer LeftFire()=>controller.GetComponentsInChildren<SpriteRenderer>().SingleOrDefault(r=>
                r.enabled&&r.name=="Formation Talulah / left screen fire");
            Assert.That(LeftFire(),Is.Null);
            SpriteRenderer[] fire=Array.Empty<SpriteRenderer>();
            float first=float.PositiveInfinity,last=float.NegativeInfinity;
            double waveStart=double.PositiveInfinity;
            bool sawContact=false,sawExplosion=false;
            yield return Until(()=>
            {
                sawContact|=controller.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled&&
                    r.name=="Formation Talulah / rain impact"&&HasPaint(r.sprite))&&model.Hits.Any(h=>h.FromId==caster.Id&&h.Skill);
                sawExplosion|=model.PresentationActions.Any(a=>a.ActorId==caster.Id&&a.Skill&&model.Clock<a.ContactAt)&&
                    Native("TALULAH_TRIAL/enemy_bsnake_skill_02_hit", "/target/").Length >= 2;
                fire=LegacyLayers().Where(r=>r.sprite.name.Contains("original-fire-stream")).ToArray();
                if(fire.Length==0)return false;
                waveStart=Math.Min(waveStart,model.Clock);
                first=Mathf.Min(first,fire.Min(r=>r.transform.position.x));
                last=Mathf.Max(last,fire.Max(r=>r.transform.position.x));
                return fire.Length==2*FormationBattleModel.Height&&last-first>8&&fire.Any(r=>HasPaint(r.sprite))&&sawContact&&sawExplosion;
            },45);
            Assert.That(model.SkillCasts.Count,Is.EqualTo(1));
            Assert.That(model.Clock-waveStart,Is.InRange(.99,1.18),"The next front overlaps the first one second later at 2x.");
            var leftFire=LeftFire();
            Assert.That(leftFire,Is.Not.Null);
            Assert.That(leftFire.sprite.name,Does.StartWith("TalulahNative/original-fire-screen-left/"));
            var view=Field<Camera>(controller,"battleCamera");
            Vector3 leftViewportMin=view.WorldToViewportPoint(leftFire.transform.TransformPoint(leftFire.sprite.bounds.min));
            Vector3 leftViewportMax=view.WorldToViewportPoint(leftFire.transform.TransformPoint(leftFire.sprite.bounds.max));
            Assert.That(leftViewportMin.x,Is.InRange(-.03f,-.01f));
            Assert.That(leftViewportMax.x,Is.InRange(.30f,.395f));
            Assert.That(leftViewportMin.y,Is.GreaterThanOrEqualTo(.098f),"Leave the lower HUD clear.");
            Assert.That(leftViewportMax.y,Is.LessThanOrEqualTo(.902f),"Leave the upper HUD clear.");
            var leftFrame=leftFire.sprite;
            Assert.That(fire.All(r=>r.sharedMaterial.shader.name=="YesterdayConvoy/TalulahNative"&&r.color==Color.white),Is.True);
            Assert.That(fire.Max(r=>r.transform.position.z)-fire.Min(r=>r.transform.position.z),Is.EqualTo(7).Within(.01));
            foreach(var stream in fire)
            {
                var ground=stream.transform.position-Vector3.up*.025f;
                var cell=new Vector2(ground.x+(FormationBattleModel.Width-1)*.5f,ground.z+(FormationBattleModel.Height-1)*.5f);
                Assert.That(ground.y,Is.EqualTo(controller.ActorWorldPoint(cell).y).Within(.01));
            }
            Assert.That(controller.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled&&r.name=="Falling fire"),Is.False);
            Vector3 point=fire[0].transform.position;
            var sprite=fire[0].sprite;
            model.Paused=true;
            Step(.4f);
            Assert.That(fire[0].transform.position,Is.EqualTo(point));
            Assert.That(fire[0].sprite,Is.SameAs(sprite));
            Assert.That(LeftFire()?.sprite,Is.SameAs(leftFrame));
            model.Paused=false;
            var idleBody=Body(caster).sprite;
            yield return Until(()=>Body(caster).sprite!=idleBody,.6);
            Assert.That(LeftFire()?.sprite,Is.Not.SameAs(leftFrame));
            var cast=model.PresentationActions.Single(a=>a.ActorId==caster.Id&&a.Skill);
            double rainEnd=(double)Invoke(model,"TalulahRainEnd",caster);
            Assert.That(rainEnd-cast.ContactAt,Is.EqualTo(8).Within(.026));
            bool OrdinaryDuringRain() => model.PresentationActions.Any(a=>a.ActorId==caster.Id&&!a.Skill&&
                a.At>=cast.At&&a.At<rainEnd-1e-5);
            yield return Until(()=>
            {
                Assert.That(OrdinaryDuringRain(),Is.False);
                return model.Clock>=rainEnd;
            },10);
            Assert.That(LeftFire(),Is.Null);
            yield return Until(()=>model.PresentationActions.Any(a=>a.ActorId==caster.Id&&!a.Skill&&a.At>=rainEnd),5);

            yield return Fixture(new[]{"TAL"},talulahCost:4);
            Assert.That(fire.All(r=>r==null||!r.enabled),Is.True);
            Begin();
            yield return Until(() => Native("TALULAH_TRIAL/enemy_bsnake_skill_02_hit", "/target/").Length >= 2, 45);
            Step(.1f);
            Assert.That(Native("TALULAH_TRIAL/enemy_bsnake_skill_01_start"), Is.Empty);
            Assert.That(FormationNativeProbe.Pixels(controller,
                Native("TALULAH_TRIAL/enemy_bsnake_skill_02_hit", "/target/"), "talulah-explosion"), Is.GreaterThan(0));
            Assert.That(controller.Model.Clock,Is.LessThan(controller.Model.PresentationActions.Single(a=>a.Skill).ContactAt));
            Assert.That(LegacyLayers().Any(r=>r.sprite.name.Contains("original-energy-stream")||r.sprite.name.Contains("original-fire-stream")),Is.False);
            Assert.That(LeftFire(),Is.Null);

            yield return Fixture(new[]{"TAL"},talulahCost:3);
            Begin();
            yield return Until(() => Native("TALULAH_TRIAL/enemy_bsnake_skill_01_hit").Length > 0, 45);
            Step(.1f);
            Assert.That(Native("TALULAH_TRIAL/enemy_bsnake_skill_02_hit"), Is.Empty);
            Assert.That(FormationNativeProbe.Pixels(controller,
                Native("TALULAH_TRIAL/enemy_bsnake_skill_01_hit"), "talulah-ignite"), Is.GreaterThan(0));
            Assert.That(controller.Model.Clock,Is.GreaterThanOrEqualTo(controller.Model.PresentationActions.Single(a=>a.Skill).ContactAt));
        }

        [UnityTest] public IEnumerator FlamerazerUsesTheMatchingPoseAndMuzzleOnBothSides()
        {
            RequireGpu();
            foreach (var (delta, direction, x, y) in new[]
            {
                (new Vector2(1.45f, 1.3f), "up", 81f, 135f),
                (new Vector2(1.45f, -1.35f), "down", 88f, 31f),
                (new Vector2(-1.9f, 0), "front", 88f, 87f)
            })
            {
                yield return Fixture(new[] { "M31" });
                Begin();
                var model = controller.Model;
                var actor = model.Units.Single();
                var target = model.Defenders[0];
                actor.Position = new Vector2(15, 3.5f);
                target.Position = actor.Position + delta;
                target.Health = target.MaxHealth = 99999;
                foreach (var other in model.Defenders.Skip(1)) other.Position = new Vector2(21, 6);
                actor.SkillCharge = actor.SkillRequired;
                yield return Until(() => model.PresentationActions.Any(a => a.Skill && a.ActorId == actor.Id), 3);
                var cast = model.PresentationActions.First(a => a.Skill && a.ActorId == actor.Id);
                Assert.That(cast.TargetId, Is.EqualTo(target.Id));
                yield return Until(() => model.Clock >= cast.At + .8, 2);
                var source = FormationUnitArt.For(actor.ArtId);
                var motion = Selected(source, actor, "cast");
                Assert.That(motion.key, Is.EqualTo("extra_skill_" + direction + "_loop"));
                yield return WarmFrame(source, motion.key, motion.age, motion.loop);
                Invoke(controller, "SyncActors");
                var body = Body(actor);
                Assert.That(body.sprite, Is.SameAs(source.Frame(motion.key, motion.age, motion.loop)));
                Assert.That(body.flipX, Is.EqualTo(delta.x < 0));
                var muzzle = body.transform.TransformPoint(new Vector3(body.flipX ? -x : x, y, 0) / body.sprite.pixelsPerUnit);
                var end = (Vector3)Invoke(controller, "FormationFeedbackContactPoint", target, target.Position, .48f);
                var jet = Native("M31/enemy_duspfr_2_attack_01_front_start2", "/act/" + cast.Sequence + "/line/").Single();
                var beam = jet.GetComponentsInChildren<LineRenderer>().First(r => r.enabled);
                Assert.That(Vector3.Distance(beam.GetPosition(0), muzzle), Is.LessThan(.03f));
                Assert.That(Vector3.Distance(beam.GetPosition(1), end), Is.LessThan(.03f));
                Assert.That(FormationNativeProbe.Pixels(controller, new[] { jet }, "jet-" + direction), Is.GreaterThan(0));
            }
        }

        [UnityTest] public IEnumerator FlamerazerPaintsAContinuousJetDuringTheActualSkill()
        {
            RequireGpu();
            yield return Fixture(new[]{"M31"});
            Begin();
            var actor=controller.Model.Units.Single();
            // Let the flamer use its actual range so we can see the whole jet between actors.
            foreach (var target in controller.Model.Defenders) target.Range = 2.5f;
            const string key = "M31/enemy_duspfr_2_attack_01_front_start2";
            yield return Until(() => controller.Model.Hits.Any(hit => hit.FromId == actor.Id && hit.Skill), 45);
            var cast = controller.Model.PresentationActions.Single(a => a.ActorId == actor.Id && a.Skill);
            string id = "/act/" + cast.Sequence + "/line/";
            var firstFrame = Native(key, id).Single();
            double age = FormationNativeProbe.Age(firstFrame);
            var line = firstFrame.GetComponentsInChildren<LineRenderer>().First(r => r.enabled);
            Assert.That(line.positionCount, Is.GreaterThanOrEqualTo(2));
            // Body-to-contact distance still exercises long range. The visible beam
            // now starts out at the nozzle instead of inside the actor's torso.
            var targetActor = controller.Model.Defenders.Single(d => d.Id == cast.TargetId);
            Assert.That(Vector2.Distance(actor.Position, targetActor.Position), Is.GreaterThan(2.25f));
            var contact = (Vector3)Invoke(controller, "FormationFeedbackContactPoint", targetActor, targetActor.Position, .48f);
            Assert.That(Vector3.Distance(line.GetPosition(1), contact), Is.LessThan(.03f));
            Assert.That(Vector3.Distance(line.GetPosition(0), contact), Is.GreaterThan(1f));
            double sprayStart = controller.Model.Clock;
            // Check the first, middle and last portions of real, continuous emission.
            for (int sample = 0; sample < 3; ++sample)
            {
                double at = sprayStart + (cast.EndAt - sprayStart) * (.15 + .35 * sample);
                yield return Until(() => controller.Model.Clock >= at, 2);
                Assert.That(Native(key, id).Single(), Is.SameAs(firstFrame));
                Assert.That(FormationNativeProbe.Age(firstFrame), Is.GreaterThan(age));
                age = FormationNativeProbe.Age(firstFrame);
                Assert.That(FormationNativeProbe.Pixels(controller, new[]{firstFrame}, "flame-jet-" + sample), Is.GreaterThan(0));
            }
            Assert.That(controller.Model.Clock, Is.LessThan(cast.EndAt));
            yield return Until(() => controller.Model.Clock >= cast.EndAt, 4);
            // The actual line stops emitting after its 0.35 s tail, independent of the next attack.
            yield return Until(() => !Native(key, id).Any(root => !Field<bool>(root, "Stopped")), 1);
            var sprayHits=controller.Model.Hits.Where(hit=>hit.FromId==actor.Id&&hit.Skill&&hit.Action==cast).ToArray();
            Assert.That(sprayHits.Select(hit=>hit.ImpactIndex).Distinct().Count(),Is.GreaterThan(1));
            var type=typeof(FormationBattleController).GetNestedType("FormationAudioCue",BindingFlags.NonPublic);
            var cues=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));
            Invoke(controller,"CollectFormationAudio",cast.At-.00001,controller.Model.Clock,cues,false);
            var spray=cues.Cast<object>().Single(cue=>Field<string>(cue,"SourceEvent")==
                "battle.ON_PROJECTILE_HIT.projectile_enemy_duspfr");
            Assert.That(Field<double>(spray,"At"),Is.EqualTo(sprayHits[0].At).Within(.0001));
        }

        [UnityTest] public IEnumerator ProductionEquipmentSpeedsAprilFramesWithoutChangingBattleClockSpeed()
        {
            yield return Fixture(new[] { "WIS" });
            var piece = controller.Shop.Bench.Single();
            // Explicit equipment fixture: actual allocation and Equip transactions,
            // not a fabricated hit, forced skill charge or direct Interval assignment.
            for (int i = 0; i < 3; i++)
            {
                var item = controller.Campaign.AddItem("B");
                Assert.That(controller.Campaign.Equip(item.Instance, piece.Instance).Success, Is.True);
            }
            Begin();
            var actor = controller.Model.Units.Single();
            yield return Until(() => controller.Model.PresentationActions.Any(a => a.ActorId == actor.Id && !a.Skill));
            var action = controller.Model.PresentationActions.First(a => a.ActorId == actor.Id && !a.Skill);
            Assert.That(Profile(actor.ArtId).BaseRate, Is.EqualTo(2));
            Assert.That(action.Rate, Is.GreaterThan(2));
            Assert.That(actor.PresentationRate, Is.EqualTo(action.Rate));
            Assert.That(action.LaunchedAt - action.At, Is.EqualTo(.6 / action.Rate).Within(.0001));
            Assert.That(controller.Model.Speed, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator SameModelAprilStarChangeRefreshesTheTwelveShellSourceProfile()
        {
            yield return Fixture(new[] { "WIS" }, wisadelSkill: 3);
            var model = controller.Model;
            var actor = model.Units.Single();
            Assert.That(actor.Star, Is.EqualTo(1));
            float sixShellDuration = Profile(actor.ArtId).SkillDuration;
            // Explicit presentation metadata fixture: change only the source's shell
            // count input on this same actor/model. HP, attack, charge and cadence stay
            // untouched; the production profile refresh must invalidate its cache.
            actor.Star = 3;
            Invoke(controller, "RefreshFormationAnimationProfiles");
            Assert.That(controller.Model, Is.SameAs(model));
            Assert.That(Profile(actor.ArtId).SkillDuration - sixShellDuration,
                Is.EqualTo(6 * 1.1f * 2).Within(.0001f),
                "The twelve-shell body channel needs the six additional real loop intervals after an in-place star change.");
        }

        [UnityTest] public IEnumerator SuiUsesFixedCameraAndGroundsRealDamageAtItsOriginalStompContacts()
        {
            RequireGpu();
            yield return Fixture(new[] { "M03" });
            var camera = Field<Camera>(controller,"battleCamera");
            var normalPreparation = camera.transform.position;
            controller.SetFormationView(true, true);
            var normalScouting = camera.transform.position;
            Begin();
            var normalBattle = camera.transform.position;

            yield return Fixture(new[] { "B21" });
            var actor = controller.Model.Units.Single();
            var source = FormationUnitArt.For(actor.ArtId);
            Invoke(controller,"TickFormationCamera",0f);
            Assert.That(camera.transform.position,Is.EqualTo(normalPreparation));
            Assert.That(Body(actor).enabled, Is.True, "Preparation still shows the board's deployable claw.");
            AssertPainted(Body(actor).sprite);
            controller.SetFormationView(true, true);
            Assert.That(camera.transform.position,Is.EqualTo(normalScouting));
            yield return WarmFrame(source, "Skill_Begin_A", .13333333);
            Begin();
            Assert.That(camera.transform.position,Is.EqualTo(normalBattle));
            var model=controller.Model;
            actor=model.Units.Single();
            var effects=Field<Dictionary<string,SpriteRenderer>>(controller,"formationAuxBodies");
            object ActiveCue() => Invoke(model,"ActiveSuiClawStrike",actor);
            Assert.That(Body(actor).enabled, Is.False);
            Invoke(controller,"SetShowcaseTargetPressureInRange",150f,.85f,.85f);

            yield return Until(() => ActiveCue()!=null && Field<double>(ActiveCue(),"ImpactAt")-model.Clock<=.15);
            var opening=ActiveCue();
            Assert.That(Field<int>(opening,"Wave"),Is.Zero);
            double firstImpact=Field<double>(opening,"ImpactAt");
            Assert.That(firstImpact-Field<double>(opening,"WarningAt"),Is.GreaterThanOrEqualTo(.35));
            var drop=effects[actor.Id+"/sui/descent"];
            var shadow=effects[actor.Id+"/sui/impact"];
            var center=Field<Vector2>(opening,"Center");
            var landing=controller.ActorWorldPoint(center);
            var sourcePosition=actor.Position;
            var before=drop.transform.position;
            var guard=model.Defenders.Single(defender=>defender.Position==center);
            Assert.That(Vector2.Distance(sourcePosition,center),Is.GreaterThan(guard.Range));
            Assert.That(drop.enabled && shadow.enabled, Is.True);
            AssertPainted(drop.sprite);
            Assert.That(before.y - landing.y, Is.GreaterThan(1));
            model.Paused=true;
            Step(.2f);
            Assert.That(drop.transform.position, Is.EqualTo(before));
            Assert.That(Field<bool>(opening,"Resolved"), Is.False);
            Assert.That(camera.transform.position,Is.EqualTo(normalBattle));
            model.Paused=false;

            yield return Until(() => Field<bool>(opening,"Resolved"),1);
            Assert.That(Field<bool>(opening,"Landed"), Is.True);
            double resolved=Field<double>(opening,"ImpactAt");
            Assert.That(resolved,Is.EqualTo(firstImpact).Within(.026));
            Assert.That(drop.transform.position.y-landing.y, Is.InRange(0,.32f));
            var ground=controller.GetComponentsInChildren<SpriteRenderer>().Single(r=>r.enabled&&
                r.name=="Boss FX / boss/B21/enemy_dyshhj_skill_01_hit_01");
            Assert.That(ground.transform.position.y-landing.y,Is.InRange(.025f,.075f));
            Assert.That(HasPaint(ground.sprite),Is.True);
            Assert.That(actor.Position,Is.EqualTo(center));
            yield return Until(()=>model.Hits.Any(hit=>hit.FromId==guard.Id&&hit.ToId==actor.Id&&hit.Amount>0),1);
            Assert.That(model.Hits.Last(hit=>hit.FromId==guard.Id&&hit.ToId==actor.Id).To,Is.EqualTo(center));
            Assert.That(actor.Health,Is.LessThan(actor.MaxHealth));
            yield return Until(()=>model.Clock>=resolved+1,2);
            Assert.That(drop.sprite.texture.name,Does.Contain("Skill_Idle_A"));

            var contacts=(IReadOnlyList<float>)Invoke(source,"ContactTimes","Skill_Loop_A");
            yield return Until(()=>model.Hits.Count(hit=>hit.FromId==actor.Id&&hit.ToId==guard.Id&&hit.At>=resolved+3.9)==3,5);
            var stomps=model.Hits.Where(hit=>hit.FromId==actor.Id&&hit.ToId==guard.Id&&hit.At>=resolved+3.9).ToArray();
            Assert.That(drop.sprite.texture.name,Does.Contain("Skill_Loop_A"));
            Assert.That(controller.GetComponentsInChildren<SpriteRenderer>().Count(r=>r.enabled&&
                r.name=="Boss FX / boss/B21/enemy_dyshhj_skill_02_hit_01"),Is.GreaterThanOrEqualTo(3));
            Assert.That(stomps[0].At-resolved,Is.EqualTo(4).Within(.026));
            for(int i=0;i<contacts.Count;i++)
            {
                Assert.That(stomps[i].At-stomps[0].At,Is.EqualTo((contacts[i]-contacts[0])/2).Within(.026));
                // The v0.8 balance pass kept three source contacts but set the full pulse to 480%.
                Assert.That(stomps[i].Amount,Is.EqualTo(actor.Attack * 4.8f / 3).Within(.01));
            }
            Assert.That(model.Hits.Where(hit=>hit.FromId==actor.Id&&hit.At>=resolved+3.9).Count(),Is.EqualTo(3*model.Defenders.Count));
            double lift=Field<double>(opening,"LiftAt");
            Assert.That(lift-resolved,Is.EqualTo(6).Within(.026));
            yield return Until(()=>model.Clock>=lift-.05,2);
            Assert.That(drop.enabled,Is.True);
            Assert.That(actor.Position,Is.EqualTo(center));
            yield return Until(()=>drop.enabled&&drop.sprite.texture.name.Contains("Skill_End_A"),.5);
            Assert.That(Vector2.Distance(actor.Position,sourcePosition),Is.LessThan(.05f));
            yield return Until(() => !drop.enabled,1);
            yield return Until(() => ActiveCue()!=null&&Field<int>(ActiveCue(),"Wave")==2&&Field<bool>(ActiveCue(),"Landed"),3);
            Assert.That(Field<double>(ActiveCue(),"ImpactAt")-resolved,Is.EqualTo(8).Within(.026));
            Assert.That(model.SkillCasts.Count(c=>c.UnitId=="B21"),Is.EqualTo(1));
            Assert.That(camera.transform.position,Is.EqualTo(normalBattle));
            Invoke(controller,"SetShowcaseTargetPressureInRange",actor.MaxHealth*2,.85f,.85f);
            yield return Until(()=>!actor.Alive,1);
            Assert.That(ActiveCue(),Is.Null);
            Assert.That(drop.enabled,Is.False);
            Step(4.7f);
            Assert.That(model.Hits.Any(hit=>hit.FromId==actor.Id&&hit.At>=resolved+11.9),Is.False,
                "A guard that kills the planted claw interrupts the remaining stomps.");
        }

        [UnityTest] public IEnumerator NaturalAprilSecondSkillKeepsItsEightSecondBuffAndPaintsTheSourceEnding()
        {
            RequireGpu();
            yield return Fixture(new[] { "WIS" }, wisadelSkill: 2);
            Begin();
            var actor = controller.Model.Units.Single();
            var source = FormationUnitArt.For(actor.ArtId);
            yield return Until(() => controller.Model.PresentationActions.Any(a => a.ActorId == actor.Id && a.Skill), 40);
            var action = controller.Model.PresentationActions.First(a => a.ActorId == actor.Id && a.Skill);
            yield return Until(() => (float)Invoke(controller.Model, "PresentationBuff", actor, "wisadel") > 0, 3);
            yield return Until(() => controller.Model.PresentationActions.Any(a => a.ActorId == actor.Id && a.Animation == "Skill_2_Loop"), 5);
            var empowered = controller.Model.PresentationActions.First(a => a.ActorId == actor.Id && a.Animation == "Skill_2_Loop");
            Assert.That(empowered.ContactAt - empowered.LaunchedAt, Is.EqualTo(.1 / empowered.Rate).Within(.0001));
            Assert.That(empowered.ProjectileMovement, Is.Null);
            double buffEnd = action.ContactAt + 8;
            yield return Until(() => controller.Model.Clock >= buffEnd - .1, 10);
            Assert.That((float)Invoke(controller.Model, "PresentationBuff", actor, "wisadel"), Is.GreaterThan(0),
                "The real S2 buff must still exist near the end of all eight gameplay seconds.");
            Assert.That(action.EndAt, Is.GreaterThanOrEqualTo(buffEnd - .0001));
            yield return Until(() => controller.Model.Clock > buffEnd + .001, 1);
            Assert.That((float)Invoke(controller.Model, "PresentationBuff", actor, "wisadel"), Is.EqualTo(0));
            Assert.That(controller.Model.Clock, Is.LessThan(buffEnd + source.Duration("Skill_2_End") / 2));
            controller.Model.Paused=true;
            var ending = Selected(source, actor, "idle");
            Assert.That(ending.key, Is.EqualTo("Skill_2_End"));
            yield return WarmFrame(source, ending.key, ending.age);
            Invoke(controller, "SyncActors");
            Assert.That(Body(actor).sprite, Is.SameAs(source.Frame(ending.key, ending.age, false)));
        }

        [UnityTest] public IEnumerator RiftbeastUsesItsNativeHeightInsteadOfTheFormerSmallBodyClamp()
        {
            RequireGpu();
            var definition = FormationUnitCatalog.Find("B22");
            var source = FormationUnitArt.For("B22");
            Assert.That(definition.VisualHeight, Is.EqualTo(source.Height).Within(.00001f));
            Assert.That(definition.VisualHeight, Is.GreaterThan(2.5f), "The former 1.10-body normalization must not return.");
            yield return WarmFrame(source, "idle", .2, true);
            var bounds = FormationArtAssertions.VisibleLocalBounds(source.Frame("idle", .2, true));
            Assert.That(bounds.size.y, Is.GreaterThan(2), "Validate painted GPU pixels, not an empty atlas cell.");
        }

        [UnityTest] public IEnumerator AllFireUsesTheRecapturedHighDensityPageWithPaintedPixels()
        {
            RequireGpu();
            var source = FormationUnitArt.For("B08");
            yield return WarmFrame(source, "idle", .2, true);
            var frame = source.Frame("idle", .2, true);
            Assert.That(frame.texture.name.Replace('\\','/'), Does.Contain("/hq-A_Idle-"));
            Assert.That(frame.pixelsPerUnit, Is.GreaterThan(90), "The old globally empty viewport had PPU20.397.");
            var bounds = FormationArtAssertions.VisibleLocalBounds(frame);
            Assert.That(bounds.size.y, Is.GreaterThan(2), "The source idle body is about2.387 high;3.030 is the full motion envelope.");
            Assert.That(source.Height, Is.GreaterThan(3));
        }

        [UnityTest] public IEnumerator AllFireSecondaryBurnShowsTheExistingFireAtItsAppliedContact()
        {
            RequireGpu();
            yield return Fixture(new[] { "B08" });
            Begin();
            var actor = controller.Model.Units.Single();
            yield return Until(() =>
            {
                var model = controller.Model;
                var burn = model.Hits.LastOrDefault(hit => hit.FromId == actor.Id && hit.Skill && hit.Secondary && !hit.Heal);
                if (burn == null || model.Clock - burn.At >= .35) return false;
                var point = controller.ActorWorldPoint(burn.To);
                var layers = Native("B08/enemy_fthlgj_phase_1_skill_1_hit", "/burn/");
                return layers.Any(root => Vector2.Distance(
                    controller.battleCamera.WorldToViewportPoint(root.transform.position),
                    controller.battleCamera.WorldToViewportPoint(point)) < .04f && FormationNativeProbe.Age(root) > .1) &&
                    FormationNativeProbe.Pixels(controller, layers, "allfire-burn") > 0;
            }, 45);
        }

        [UnityTest] public IEnumerator PocketKingdomShowsEachActualCellAndClearsOnExpiry()
        {
            RequireGpu();
            yield return Fixture(new[] { "B15" });
            Begin();
            IReadOnlyList<Vector2Int> cells=null;
            SpriteRenderer[] Tiles()=>LegacyLayers().Where(renderer=>renderer.sprite.name.Contains("enemy_hlystp_skill01_range")).ToArray();
            yield return Until(()=>
            {
                var active=((IEnumerable)Invoke(controller.Model,"LegacyZones")).Cast<object>();
                var zone=active.FirstOrDefault(value=>Field<string>(value,"Kind")=="kingdom");
                if(zone==null)return false;
                cells=Field<IReadOnlyList<Vector2Int>>(zone,"Cells");
                return Tiles().Any(tile=>HasPaint(tile.sprite));
            },45);
            Assert.That(cells.Count,Is.EqualTo(7));
            var tiles=Tiles();
            Assert.That(tiles.Length,Is.EqualTo(cells.Count));
            foreach(var cell in cells)
            {
                var point=controller.ActorWorldPoint((Vector2)cell);
                Assert.That(tiles.Count(tile=>Vector3.Distance(tile.transform.position,point)<.04f),Is.EqualTo(1));
            }
            var frames=tiles.Select(tile=>tile.sprite).ToArray();
            controller.Model.Paused=true;
            Step(1);
            CollectionAssert.AreEqual(frames,Tiles().Select(tile=>tile.sprite));
            controller.Model.Paused=false;
            yield return Until(()=>Tiles().Length==0,11);
        }

        [UnityTest] public IEnumerator CrawlerPlaysItsOwnPulseOnActualRetaliation()
        {
            RequireGpu();
            yield return Fixture(new[] { "M33" });
            Begin();
            var actor=controller.Model.Units.Single();
            var guard=controller.Model.Defenders.First();
            // Place the actors in striking distance in this presentation fixture.
            // Actual damage and retaliation thresholds run through combat.
            actor.Position=guard.Position+Vector2.left;
            Invoke(controller,"SetShowcaseTargetPressure",actor.Armor+actor.MaxHealth*.26f,1.5f);
            yield return Until(() => controller.Model.Hits.Any(hit=>hit.FromId==actor.Id&&hit.ToId==guard.Id) &&
                Native("M33/enemy_dsurch_01_start", "/counter/").Length >= 2, 4);
            Step(.10f);
            var pulses = Native("M33/enemy_dsurch_01_start", "/counter/");
            Assert.That(pulses.All(root => Vector3.Distance(root.transform.position, controller.ActorWorldPoint(actor.Position)) < .15f), Is.True);
            Assert.That(FormationNativeProbe.Pixels(controller, pulses, "crawler"), Is.GreaterThan(0));
        }

        [UnityTest] public IEnumerator TalulahRealActionsShowRestoredLayersPauseAndClearThroughProductionReset()
        {
            RequireGpu();
            yield return Fixture(new[] { "TAL" }, talulahCost: 3);
            Begin();
            var actor = controller.Model.Units.Single();
            bool ordinary = false, ordinaryHit = false, caster = false, impact = false;
            yield return Until(() =>
            {
                // The live hit buffer holds only the last three seconds. Track the entire attack.
                ordinaryHit |= controller.Model.Hits.Any(h => h.FromId == actor.Id && !h.Skill && h.Amount > 0);
                ordinary |= Native("TALULAH_TRIAL/enemy_bsnake_attack_01_start").Length > 0;
                caster |= Native("TALULAH_TRIAL/enemy_bsnake_skill_01_start").Length > 0;
                impact |= Native("TALULAH_TRIAL/enemy_bsnake_skill_01_hit").Length > 0;
                return ordinary && caster && impact && controller.Model.Hits.Any(h => h.FromId == actor.Id && h.Skill);
            }, 45);
            Assert.That(controller.Model.PresentationActions.Any(a => a.ActorId == actor.Id && a.Skill), Is.True);
            Step(.12f);
            var layers = Native("TALULAH_TRIAL/");
            Assert.That(layers, Is.Not.Empty);
            Assert.That(FormationNativeProbe.Pixels(controller, layers, "talulah-pause"), Is.GreaterThan(0));
            var before = layers.ToDictionary(r => r, r => (age: FormationNativeProbe.Age(r), r.transform.position, r.transform.localScale));
            double clock = controller.Model.Clock;
            int actions = controller.Model.PresentationActions.Count, hits = controller.Model.Hits.Count;
            controller.Model.Paused = true;
            Step(1);
            yield return null;
            Assert.That(controller.Model.Clock, Is.EqualTo(clock));
            Assert.That(controller.Model.PresentationActions.Count, Is.EqualTo(actions));
            Assert.That(controller.Model.Hits.Count, Is.EqualTo(hits));
            foreach (var snapshot in before)
            {
                Assert.That(snapshot.Key.gameObject.activeInHierarchy, Is.True);
                Assert.That(FormationNativeProbe.Age(snapshot.Key), Is.EqualTo(snapshot.Value.age));
                Assert.That(snapshot.Key.transform.position, Is.EqualTo(snapshot.Value.position));
                Assert.That(snapshot.Key.transform.localScale, Is.EqualTo(snapshot.Value.localScale));
            }
            // A fully charged main cast can legitimately preempt the first ordinary hit.
            controller.Model.Paused = false;
            yield return Until(() => ordinaryHit || controller.Model.Hits.Any(h => h.FromId == actor.Id && !h.Skill && h.Amount > 0), 8);
            yield return Fixture(new[] { "TAL" }, talulahCost: 3);
            yield return null;
            Assert.That(layers.All(r => r == null || !r.gameObject.activeInHierarchy), Is.True, "Preparing the next fixture resets native emitters.");
            Assert.That(controller.Model.PresentationActions, Is.Empty);
            Assert.That(controller.Model.Hits, Is.Empty);
        }

        Component[] Native(string clip, string eventId = "") => FormationNativeProbe.Roots(controller, clip, eventId);

        SpriteRenderer[] LegacyLayers() => controller.GetComponentsInChildren<SpriteRenderer>()
            .Where(r => r.enabled && r.sprite != null && r.name.StartsWith("Formation original / ", StringComparison.Ordinal)).ToArray();
        static bool HasPaint(Sprite sprite)
        {
            try { return FormationArtAssertions.VisibleLocalBounds(sprite).size.sqrMagnitude > .0001f; }
            catch (InvalidOperationException) { return false; } // A genuine source effect may begin with a blank frame.
        }
    }
}
