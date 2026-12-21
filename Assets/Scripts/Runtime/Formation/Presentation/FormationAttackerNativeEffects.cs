using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>
    /// Unified real-time original Arknights Unity ParticleSystem / Mesh / Animator / Trail / Line / Torappu Shader
    /// VFX pipeline covering all 50 active attacker monsters and summons.
    /// Shares OriginalNativeFxLayer & 24 ported D3D11 Torappu shaders with the six-star defender system.
    /// </summary>
    public sealed partial class FormationBattleController
    {
        OriginalNativeFxLayer formationAttackerNativeFx;
        object formationAttackerNativeFxModel;

        internal static bool UsesFormationAttackerNativeFx(string artId) =>
            OriginalNativeFxCatalog.HasAttacker(artId);

        static string FormationAttackerNativeKey(string artId, string clip) =>
            "attacker/" + artId + "/" + clip;

        internal int FormationAttackerNativeVisibleCount => formationAttackerNativeFx?.VisibleCount ?? 0;

        void BeginFormationAttackerNativeFx(object identity, double now)
        {
            if (formationAttackerNativeFx == null)
                formationAttackerNativeFx = new OriginalNativeFxLayer(actorRoot);
            if (!ReferenceEquals(formationAttackerNativeFxModel, identity))
            {
                formationAttackerNativeFxModel = identity;
                formationAttackerNativeFx.Clear();
            }
            formationAttackerNativeFx.Begin(now, battleCamera);
        }

        void EndFormationAttackerNativeFx()
        {
            formationAttackerNativeFx?.End();
        }

        void HideFormationAttackerNativeFx()
        {
            formationAttackerNativeFx?.Clear();
        }

        void DisposeFormationAttackerNativeFx()
        {
            formationAttackerNativeFx?.Dispose();
            formationAttackerNativeFx = null;
            formationAttackerNativeFxModel = null;
        }

        bool ShowFormationAttackerNativeEffect(
            FormationActor actor,
            string artId,
            string clip,
            string instanceId,
            double age,
            Vector2 cell,
            float bodyScale,
            Vector2 direction,
            bool loop = false,
            bool flat = false,
            Vector3? pointOverride = null,
            bool projectile = false,
            int orderOffset = 20,
            FormationActor recipient = null,
            IReadOnlyList<Vector3> lineWorldPoints = null)
        {
            if (formationAttackerNativeFx == null || actor == null || string.IsNullOrEmpty(clip) || age < 0 || !FormationPointVisibleInView(cell))
                return false;
            string key = FormationAttackerNativeKey(artId, clip);
            if (!OriginalNativeFxCatalog.Supports(key)) return false;
            if (!OriginalNativeFxCatalog.TryPrepared(key, out var definition, out _) ||
                !OriginalNativeFxCatalog.TryGetPlacement(key, out var placement))
                return false;

            Vector2 displayFacing = DisplayBoardDelta(actor.Facing);
            Vector2 displayDir = DisplayBoardDelta(direction.sqrMagnitude > 1e-6f ? direction : actor.Facing);
            bool flip = !projectile && displayFacing.x < 0f;

            bool ground = lineWorldPoints == null && (flat || placement.UseBodyRotation || placement.SpawnLocation is 5 or 7 or 17 or 26);
            Quaternion rotation = ground ? Quaternion.Euler(90f, 0f, 0f) : battleCamera.transform.rotation;
            Vector3 aim = new Vector3(displayDir.x, 0f, displayDir.y);
            if (aim.sqrMagnitude < 1e-6f) aim = flip ? Vector3.left : Vector3.right;

            Vector3 anchor;
            if (pointOverride.HasValue)
            {
                anchor = pointOverride.Value;
            }
            else if (ground)
            {
                anchor = ActorWorldPoint(cell) + Vector3.up * 0.03f;
            }
            else if (placement.SpawnLocation == 2)
            {
                anchor = FormationFeedbackContactPoint(recipient, cell, 0.54f);
            }
            else if (placement.SpawnLocation == 3)
            {
                float muzzleSign = flip ? -1f : 1f;
                anchor = FormationFeedbackContactPoint(actor, cell, 0.56f) + battleCamera.transform.right * (0.28f * muzzleSign);
            }
            else if (placement.SpawnLocation is 8 or 9 or 13 or 14)
            {
                anchor = FormationFeedbackContactPoint(actor, cell, 0.52f);
            }
            else
            {
                anchor = (placement.HoldByOwner ? FormationDisplayPoint(actor) : ActorWorldPoint(cell)) + Vector3.up * 0.03f;
            }

            if (Mathf.Abs(placement.HeightOffset) > 0.001f && !pointOverride.HasValue)
                anchor += Vector3.up * placement.HeightOffset;

            // Pull non-ground attacker VFX forward toward the 60-deg camera so crowded melee sprites
            // and tilted ground tiles never slice through or bury player skill visuals.
            if (!ground)
            {
                float depthBias = orderOffset >= 100 ? 0.48f : orderOffset >= 60 ? 0.30f : 0.14f;
                anchor -= battleCamera.transform.forward * depthBias;
            }

            float finalScale = ground || projectile
                ? Mathf.Clamp(bodyScale * 1.16f, 0.95f, 1.65f)
                : Mathf.Clamp(bodyScale * 1.14f, 0.95f, 1.68f);
            if (placement.ScaleMultiplier > 0.01f && Mathf.Abs(placement.ScaleMultiplier - 1f) > 0.01f)
                finalScale *= placement.ScaleMultiplier;

            bool channelLine = artId == "M31" && lineWorldPoints is { Count: >= 2 };
            if (channelLine)
            {
                // The line renderers use world points. Its original particle emitter uses
                // local +X with no direction script. Align it to the same projected segment.
                var span = Quaternion.Inverse(rotation) * (lineWorldPoints[1] - lineWorldPoints[0]);
                rotation *= Quaternion.AngleAxis(Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg, Vector3.forward);
            }
            var pose = new OriginalNativeFxPose(anchor, rotation, aim, flip, Vector3.one * finalScale)
            {
                FormationSortingOrder = LegacyOrder(cell, ground ? -6 : orderOffset)
            };

            // M31's sourced line is a 3 s non-looping prefab. At 2× it would be
            // retired 1.5 s into a longer channel. Keep that one instance alive while
            // the real action supplies endpoints, then let End() stop it normally.
            bool repeats = loop && (channelLine || definition.loop || placement.IsLoop);
            double stopAge = !repeats && definition.duration > 0 ? definition.duration : double.PositiveInfinity;
            string fullId = actor.Id + "/" + instanceId + "/" + clip;

            if (lineWorldPoints != null && lineWorldPoints.Count >= 2)
            {
                return formationAttackerNativeFx.TrySetLine(key, fullId, age, lineWorldPoints, pose, repeats, stopAge);
            }
            return formationAttackerNativeFx.TryShow(key, fullId, age, pose, repeats, stopAge);
        }

        // Skill_1 is Ignite, Skill_2 is DragonFireExplode. The latter starts BOTH the
        // caster and target emitters at cast start, before the first combat contact.
        // See docs/art/FORMATION_RANGED_SOURCE_BINDINGS.md (enemy_1515_bsnake).
        void ShowTalulahNativeCast(FormationFighter actor, FormationPresentationAction action,
            string instance, double now, float scale)
        {
            if (!actor.Alive || action.ProjectileOnly || action.Cancelled) return;
            double age = (now - action.At) * action.Rate;
            bool reborn = action.NativePhase > 0;
            Vector2 direction = action.To - action.From;
            Vector3 origin = LegacyOwnerPoint(actor, action.From) + battleCamera.transform.up * .12f;
            void Cast(string clip, bool ground = false) =>
                ShowFormationAttackerNativeEffect(actor, actor.ArtId, "enemy_bsnake_" + clip, instance,
                    age, action.From, scale, direction, flat: ground,
                    pointOverride: ground ? ActorWorldPoint(action.From) + Vector3.up * .025f : origin,
                    orderOffset: ground ? -5 : 95);

            if (ActorTalulahCost(actor) <= 3)
            {
                Cast(reborn ? "skill_01_start_reborn" : "skill_01_start");
                Cast("skill_01_start_02");
                Cast(reborn ? "skill_01_start_03_reborn" : "skill_01_start_03");
                if (reborn) Cast("skill_01_start_04_reborn");
                return;
            }

            Cast(reborn ? "skill_02_start_02_reborn" : "skill_02_start_02");
            Cast(reborn ? "skill_02_start_03_reborn" : "skill_02_start_03");
            Cast(reborn ? "skill_02_range_reborn" : "skill_02_range", true);
            if (reborn) Cast("skill_02_start_04_reborn");
            if (action.TargetId < 0) return;
            var target = FormationFeedbackActor(action.TargetId);
            Vector3 point = FormationFeedbackContactPoint(target, action.To, .48f);
            void Target(string clip) =>
                ShowFormationAttackerNativeEffect(actor, actor.ArtId, clip, instance + "/target", age,
                    action.To, scale, direction, pointOverride: point, orderOffset: 105, recipient: target);
            Target(reborn ? "enemy_bsnake_skill_02_hit_reborn" : "enemy_bsnake_skill_02_hit");
            Target(reborn ? "enemy_bsnake_skill_02_hit_02_reborn" : "enemy_bsnake_skill_02_hit_02");
        }

        void PresentFormationAttackerNativeActor(
            FormationFighter actor,
            FormationUnitArt source,
            IReadOnlyList<FormationPresentationAction> actions,
            double now)
        {
            string artId = actor.ArtId;
            if (artId == "STEAM")
            {
                // The source mounts and return sequence use different clocks from generic cast FX.
                PresentFormationSteamEffects(actor);
                return;
            }
            string task = source?.NativeTask;
            float scale = ActorPresentationHeight(actor) / Math.Max(0.001f, source?.Height ?? 1.4f);
            if (artId == "M33")
            {
                double at = ActorReflectAt(actor);
                double age = (now - at) * FormationVisualRate;
                if (at >= 0 && age >= 0 && age <= 4)
                {
                    string pulse = "counter/" + FxTime(at);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_dsurch_01_start", pulse,
                        age, actor.Position, scale, actor.Facing, flat: true, orderOffset: 24);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_dsurch_01_start_02", pulse,
                        age, actor.Position, scale, actor.Facing, flat: true, orderOffset: 25);
                }
            }
            int phase = task == "B08" && actor.NativePhase > 0 ? 3 : actor.NativePhase + 1;
            var curatedBindings = !string.IsNullOrEmpty(task) ? FormationBindings(task) : Array.Empty<BossRosterFxArt.Binding>();
            OriginalNativeFxCatalog.TryGetAttackerBindings(artId, out var nb);
            string attackTrack = source != null ? FormationOrdinaryEffectTrack(source, actor) : null;
            bool friendlySkill = !string.IsNullOrEmpty(task) && FormationFriendlySkill(task);

            // 1. Ambient / Phase / Passive auras
            if (actor.Alive)
            {
                double ambientAge = (ActiveFxPhase == FormationPhase.Preparation ? Time.unscaledTimeAsDouble : now) * FormationVisualRate;
                PresentFormationAttackerNativeAuras(actor, artId, task, nb, scale, ambientAge, now);
            }

            // 2. Phase transitions & Death (curated first, then data-driven fallback)
            bool playedPhase = false;
            bool playedDeath = false;
            foreach (var binding in curatedBindings.Where(b => (b.phase < 0 || b.phase == phase) && FormationBindingDirection(b, actor)))
            {
                if (binding.kind == "PhaseStart" && actor.NativePhaseChangedAt > 0 &&
                    (!binding.loop || now - actor.NativePhaseChangedAt < PhaseArrivalSeconds))
                {
                    playedPhase |= ShowFormationAttackerNativeEffect(
                        actor, artId, binding.key, "phase/" + FxTime(actor.NativePhaseChangedAt),
                        (now - actor.NativePhaseChangedAt) * FormationVisualRate,
                        actor.Position, scale, actor.Facing, loop: binding.loop, flat: binding.attach == "ground", orderOffset: 24);
                }
                else if (binding.kind == "Death" && !actor.Alive)
                {
                    playedDeath |= ShowFormationAttackerNativeEffect(
                        actor, artId, binding.key, "death/" + FxTime(actor.LastDeathAt),
                        (now - actor.LastDeathAt) * FormationVisualRate,
                        actor.Position, scale, actor.Facing, loop: false, flat: binding.attach == "ground", orderOffset: 26);
                }
            }

            if (!playedPhase && actor.Alive && actor.NativePhaseChangedAt > 0 && nb?.phaseStart != null &&
                now - actor.NativePhaseChangedAt < 2.2)
            {
                double pAge = (now - actor.NativePhaseChangedAt) * FormationVisualRate;
                for (int i = 0; i < nb.phaseStart.Length && i < 2; i++)
                    ShowFormationAttackerNativeEffect(actor, artId, nb.phaseStart[i], "nphase/" + FxTime(actor.NativePhaseChangedAt) + "/" + i,
                        pAge, actor.Position, scale, actor.Facing, orderOffset: 26);
            }

            if (!actor.Alive && actor.LastDeathAt > 0)
            {
                double deathAge = (now - actor.LastDeathAt) * FormationVisualRate;
                if (artId == "B08")
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_phase_die_end_2",
                        "death-burst/" + FxTime(actor.LastDeathAt), deathAge, actor.Position, scale, actor.Facing, orderOffset: 28);
                else if (artId == "B25")
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_klhz_die_01",
                        "death-burst/" + FxTime(actor.LastDeathAt), deathAge, actor.Position, scale, actor.Facing, orderOffset: 28);
                else if (!playedDeath && nb?.death != null && nb.death.Length > 0)
                {
                    for (int i = 0; i < nb.death.Length && i < 2; i++)
                        ShowFormationAttackerNativeEffect(actor, artId, nb.death[i], "ndeath/" + FxTime(actor.LastDeathAt) + "/" + i,
                            deathAge, actor.Position, scale, actor.Facing, orderOffset: 28);
                }
            }

            // Preserve B22 ramp rage state & B10 ally attack buff spray in native pipeline
            if (artId == "B22" && actor.Alive && ActorStack(actor, "ramp") >= 5)
            {
                if (!formationRageBorn.TryGetValue(actor.Id, out var born)) formationRageBorn[actor.Id] = born = now;
                foreach (var binding in curatedBindings.Where(b => b.kind == "StateStart" && b.skill == "rage"))
                    ShowFormationAttackerNativeEffect(actor, artId, binding.key, "rage/" + FxTime(born),
                        (now - born) * FormationVisualRate, actor.Position, scale, actor.Facing, loop: binding.loop, flat: binding.attach == "ground", orderOffset: 20);
            }
            if (artId == "B10" && actor.Alive)
            {
                foreach (var target in ActiveFxFighters.Where(u => u.Alive && ActorBuff(u, "can_attack") > 0))
                {
                    if (actor is FormationPvpUnit pSrc && target is FormationPvpUnit pTgt && pSrc.Side != pTgt.Side) continue;
                    double began = ActorBuffUntil(target, "can_attack") - 10;
                    foreach (var binding in curatedBindings.Where(b => b.kind == "SkillStart" && b.attach == "target" && b.nativeSkill == "spray"))
                        ShowFormationAttackerNativeEffect(actor, artId, binding.key, "spray/" + target.Id,
                            (now - began) * FormationVisualRate, target.Position, scale, target.Position - actor.Position, loop: binding.loop, orderOffset: 30, recipient: target);
                }
            }

            // 3. Real combat actions: Casts, Continuous LineRenderer Beams (M31 flamethrower!), Projectiles & Skill Bursts
            foreach (var action in actions)
            {
                if (action.ActorId != actor.Id || action.Cancelled) continue;
                if (artId == "B21" && action.Skill) continue; // Sui preserves dedicated SuiClaw presentation
                if (artId == "WISADEL_APRIL" && !action.Skill) continue; // Wisadel keeps approved April Fool big-head ordinary attack
                double end = action.EndAt;
                if (action.At > now || now > Math.Max(end, action.ContactAt) + 4.5) continue;

                string actInstance = "act/" + action.Sequence;
                if (artId == "TALULAH_TRIAL" && action.Skill)
                {
                    ShowTalulahNativeCast(actor, action, actInstance, now, scale);
                    continue;
                }
                bool matchedCast = false;
                bool matchedProjectile = false;

                // 3a. Curated BossRoster bindings (exact animation/phase/region semantics)
                if (curatedBindings.Length > 0 && source != null)
                {
                    foreach (var binding in curatedBindings.Where(b =>
                        (b.phase < 0 || b.phase == phase) &&
                        FormationBindingMatches(b, source, actor, action.Skill || action.Heal, action.Animation, attackTrack) &&
                        FormationBindingDirection(b, actor)))
                    {
                        if (binding.kind is "AttackStart" or "SkillStart" or "StateStart")
                        {
                            if (action.ProjectileOnly) continue;
                            if (!actor.Alive || (binding.finishOnEnd || binding.loop) && now > end) continue;
                            if ((action.Skill || action.Heal) && friendlySkill && binding.attach != "owner") continue;
                            if (action.Skill && task == "B13") continue;
                            var targetActor = FormationFeedbackActor(action.TargetId);
                            Vector2 cell = binding.attach is "target" or "ground" ? action.To : actor.Position;
                            bool ok = ShowFormationAttackerNativeEffect(
                                actor, artId, binding.key, actInstance + "/start",
                                (now - action.At) * action.Rate, cell, action.Skill ? scale * 1.16f : scale, action.To - action.From,
                                loop: binding.loop, flat: binding.attach == "ground",
                                orderOffset: binding.attach == "ground" ? -6 : (action.Skill ? 95 : 55),
                                recipient: targetActor);
                            if (ok) matchedCast = true;
                        }
                        else if (binding.kind == "ProjectileSpawn" && now >= action.LaunchedAt)
                        {
                            if (action.Heal || action.Skill && friendlySkill) continue;
                            double launchAge = (now - action.LaunchedAt) * action.Rate;
                            if (binding.attach == "owner")
                            {
                                if (actor.Alive && (!(binding.finishOnEnd || binding.loop) || now <= end))
                                    ShowFormationAttackerNativeEffect(
                                        actor, artId, binding.key, actInstance + "/muzzle",
                                        launchAge, action.From, scale, action.To - action.From,
                                        loop: binding.loop, pointOverride: LegacyOwnerPoint(actor, action.From), orderOffset: 40);
                                continue;
                            }
                            if (binding.attach != "projectile" || now >= action.ContactAt) continue;
                            float t = Mathf.Clamp01((float)((now - action.LaunchedAt) / Math.Max(0.001, action.ContactAt - action.LaunchedAt)));
                            Vector2 cell = Vector2.Lerp(action.From, action.To, t);
                            float arc = action.ProjectileRaiseHeight * 4f * t * (1f - t);
                            Vector3 startPt = FormationFeedbackContactPoint(actor, action.From, 0.58f);
                            Vector3 endPt = FormationFeedbackContactPoint(FormationFeedbackActor(action.TargetId), action.To, 0.54f);
                            Vector3 flight = Vector3.Lerp(startPt, endPt, t) + Vector3.up * arc;
                            bool ok = ShowFormationAttackerNativeEffect(
                                actor, artId, binding.key, actInstance + "/proj",
                                launchAge, cell, action.Skill ? scale * 1.22f : scale * 1.08f, action.To - action.From,
                                loop: true, pointOverride: flight, projectile: true, orderOffset: action.Skill ? 115 : 75);
                            if (ok) matchedProjectile = true;
                        }
                        else if (binding.kind == "StateEnd" && !action.ProjectileOnly && now >= end)
                        {
                            ShowFormationAttackerNativeEffect(
                                actor, artId, binding.key, actInstance + "/end",
                                (now - end) * action.Rate, actor.Position, scale, actor.Facing,
                                loop: false, flat: binding.attach == "ground", orderOffset: 24);
                        }
                    }
                }

                // 3b. Data-driven PC client native bindings for ALL non-BossRoster units + missing slots on Bosses!
                if (nb != null)
                {
                    // Continuous LineRenderer beams (e.g., M31 深池焚毁者 roaring flamethrower!)
                    if (nb.lineBeams != null && nb.lineBeams.Length > 0 && actor.Alive && !action.ProjectileOnly && now <= Math.Max(end, action.ContactAt) + 0.35)
                    {
                        var targetActor = FormationFeedbackActor(action.TargetId);
                        float muzzleSign = DisplayBoardDelta(action.To - action.From).x < 0f ? -1f : 1f;
                        Vector3 nozzle = artId == "M31" ? FlameSourcePoint(actor, action, now) :
                            FormationFeedbackContactPoint(actor, actor.Position, 0.52f) + battleCamera.transform.right * (0.34f * muzzleSign);
                        Vector3 tgtPt = FormationFeedbackContactPoint(targetActor, targetActor != null && targetActor.Alive ? targetActor.Position : action.To, 0.48f);
                        var pts = new[] { nozzle, tgtPt };
                        ShowFormationAttackerNativeEffect(
                            actor, artId, nb.lineBeams[0], actInstance + "/line",
                            (now - action.At) * action.Rate, actor.Position, scale * 1.15f, action.To - action.From,
                            loop: true, pointOverride: nozzle, orderOffset: 92, recipient: targetActor, lineWorldPoints: pts);
                        matchedCast = true;
                    }

                    // Cast / Muzzle start FX (when curated bindings didn't already provide one)
                    if (!matchedCast && !action.ProjectileOnly && actor.Alive && now <= end + 1.2)
                    {
                        string[] castPool = action.Skill ? nb.skillStart : nb.attackStart;
                        if (castPool != null && castPool.Length > 0)
                        {
                            int limit = action.Skill ? Math.Min(2, castPool.Length) : 1;
                            for (int i = 0; i < limit; i++)
                            {
                                ShowFormationAttackerNativeEffect(
                                    actor, artId, castPool[i], actInstance + "/ncast/" + i,
                                    (now - action.At) * action.Rate, action.From, action.Skill ? scale * 1.18f : scale, action.To - action.From,
                                    orderOffset: action.Skill ? 95 : 52);
                            }
                        }
                    }

                    // Flying Projectile Trail FX (when action has actual flight window and wasn't already rendered)
                    if (!matchedProjectile && !action.Heal && !(action.Skill && friendlySkill) &&
                        now >= action.LaunchedAt && now < action.ContactAt && action.ContactAt > action.LaunchedAt + 0.015)
                    {
                        string[] trailPool = action.Skill && nb.skillTrail != null && nb.skillTrail.Length > 0 ? nb.skillTrail : nb.attackTrail;
                        if (trailPool != null && trailPool.Length > 0)
                        {
                            double launchAge = (now - action.LaunchedAt) * action.Rate;
                            float t = Mathf.Clamp01((float)((now - action.LaunchedAt) / Math.Max(0.001, action.ContactAt - action.LaunchedAt)));
                            Vector2 cell = Vector2.Lerp(action.From, action.To, t);
                            float arc = action.ProjectileRaiseHeight * 4f * t * (1f - t);
                            Vector3 startPt = FormationFeedbackContactPoint(actor, action.From, 0.58f);
                            Vector3 endPt = FormationFeedbackContactPoint(FormationFeedbackActor(action.TargetId), action.To, 0.54f);
                            Vector3 flight = Vector3.Lerp(startPt, endPt, t) + Vector3.up * arc;
                            ShowFormationAttackerNativeEffect(
                                actor, artId, trailPool[0], actInstance + "/nproj",
                                launchAge, cell, action.Skill ? scale * 1.20f : scale * 1.06f, action.To - action.From,
                                loop: true, pointOverride: flight, projectile: true, orderOffset: action.Skill ? 112 : 72);
                        }
                    }

                    // Ground skill range / magic zone FX on skill contact
                    if (action.Skill && !friendlySkill && nb.skillRange != null && nb.skillRange.Length > 0 &&
                        now >= action.ContactAt && now < action.ContactAt + 2.8)
                    {
                        double rAge = (now - action.ContactAt) * action.Rate;
                        ShowFormationAttackerNativeEffect(
                            actor, artId, nb.skillRange[0], actInstance + "/nrange",
                            rAge, action.To, scale * 1.18f, action.To - action.From,
                            flat: true, orderOffset: -5);
                    }
                }

                // 4. Flagship signature multi-layer ultimates (preserving tuned B08/B25/B26 + adding B11/TAL/B04/M14/M20/B07!)
                if (action.Skill && !action.ProjectileOnly && actor.Alive)
                {
                    double skillAge = (now - action.At) * action.Rate;
                    PresentFormationSignatureUltimateLayers(actor, artId, action, actInstance, skillAge, scale, now, matchedCast);
                }
            }
        }

        void PresentFormationSignatureUltimateLayers(
            FormationFighter actor,
            string artId,
            FormationPresentationAction action,
            string actInstance,
            double skillAge,
            float scale,
            double now,
            bool matchedCast)
        {
            if (artId == "B08")
            {
                string castClip = actor.NativePhase > 0 ? "enemy_fthlgj_phase_2_skill_2_start" : "enemy_fthlgj_phase_1_skill_2_start";
                ShowFormationAttackerNativeEffect(actor, artId, castClip, actInstance + "/sig-cast",
                    skillAge, action.From, scale * 1.28f, action.To - action.From, orderOffset: 105);
                if (now < action.ContactAt + 0.25)
                {
                    var targetActor = FormationFeedbackActor(action.TargetId);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_phase_1_skill_2_lockon",
                        actInstance + "/sig-lockon", skillAge, action.To, scale * 1.25f, action.To - action.From,
                        loop: true, orderOffset: 110, recipient: targetActor);
                }
                if (now >= action.ContactAt && now < action.ContactAt + 2.6)
                {
                    double groundAge = (now - action.ContactAt) * action.Rate;
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_phase_2_skill_3_ground",
                        actInstance + "/sig-ground", groundAge, action.To, scale * 1.48f, action.To - action.From,
                        flat: true, orderOffset: -5);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_phase_2_skill_3_ground_2",
                        actInstance + "/sig-ground-2", groundAge, action.To, scale * 1.38f, action.To - action.From,
                        flat: true, orderOffset: -4);
                }
            }
            else if (artId == "B26")
            {
                if (!matchedCast)
                {
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_dylbhm_skill_2_start_01",
                        actInstance + "/sig-cast", skillAge, action.From, scale * 1.26f, action.To - action.From, orderOffset: 105);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_dylbhm_buff_02",
                        actInstance + "/sig-aura", skillAge, action.From, scale * 1.22f, action.To - action.From, orderOffset: 95);
                }
                if (now >= action.ContactAt && now < action.ContactAt + 1.8)
                {
                    double impactAge = (now - action.ContactAt) * action.Rate;
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_dylbhm_buff_01",
                        actInstance + "/sig-collide", impactAge, action.To, scale * 1.28f, action.To - action.From, orderOffset: 135);
                }
            }
            else if (artId == "M14")
            {
                ShowFormationAttackerNativeEffect(actor, artId, "frstar2_skill_03_start", actInstance + "/sig-cast",
                    skillAge, action.From, scale * 1.18f, action.To - action.From, orderOffset: 102);
                if (now >= action.ContactAt && now < action.ContactAt + 2.4)
                {
                    double gAge = (now - action.ContactAt) * action.Rate;
                    ShowFormationAttackerNativeEffect(actor, artId, "frstar2_skill_03_range", actInstance + "/sig-r1",
                        gAge, action.To, scale * 1.25f, action.To - action.From, flat: true, orderOffset: -5);
                    ShowFormationAttackerNativeEffect(actor, artId, "frstar2_skill_03_range_02", actInstance + "/sig-r2",
                        gAge, action.To, scale * 1.20f, action.To - action.From, orderOffset: 118);
                }
            }
            else if (artId == "M20")
            {
                ShowFormationAttackerNativeEffect(actor, artId, "patrt_skill_01_start", actInstance + "/sig-cast",
                    skillAge, action.From, scale * 1.18f, action.To - action.From, orderOffset: 105);
            }
            else if (artId == "B11")
            {
                string castClip = DisplayBoardDelta(actor.Facing).x < 0f ? "enemy_ltniak_b_skill_3_start_l_01" : "enemy_ltniak_b_skill_3_start_r_01";
                ShowFormationAttackerNativeEffect(actor, artId, castClip, actInstance + "/sig-cast",
                    skillAge, action.From, scale * 1.18f, action.To - action.From, orderOffset: 102);
            }
            else if (artId == "B04")
            {
                ShowFormationAttackerNativeEffect(actor, artId, "enemy_blkswb_skill_03_start_01", actInstance + "/sig-cast",
                    skillAge, action.To, scale * 1.22f, action.To - action.From, orderOffset: 110);
            }
        }

        void PresentFormationAttackerNativeAuras(
            FormationFighter actor,
            string artId,
            string task,
            OriginalNativeFxCatalog.AttackerBinding nb,
            float scale,
            double ambientAge,
            double now)
        {
            if (artId == "B08")
            {
                if (actor.NativePhase > 0)
                {
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_phase_2_idle_1",
                        "aura-p2-idle", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 10);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_buff_2",
                        "aura-p2-buff", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 14);
                }
                else
                {
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_phase_1_idle",
                        "aura-p1-idle", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 10);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_buff_1",
                        "aura-p1-buff", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 14);
                }
                return;
            }
            if (artId == "B25")
            {
                if (actor.NativePhase > 0)
                {
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_presaint_fire_buff_b",
                        "aura-p2-fire", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 12);
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_presaint_fire_ring_02_b",
                        "aura-p2-ring", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
                }
                else if (ActiveFxPhase == FormationPhase.Fighting)
                {
                    ShowFormationAttackerNativeEffect(actor, artId, "enemy_presaint_buff_a_01",
                        "aura-p1-buff", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 12);
                }
                return;
            }
            if (artId == "B26" && ActiveFxPhase == FormationPhase.Fighting && now < 4.0)
            {
                ShowFormationAttackerNativeEffect(actor, artId, "enemy_dylbhm_buff_01",
                    "aura-deploy", now * FormationVisualRate, actor.Position, scale, actor.Facing, loop: false, orderOffset: 16);
                return;
            }

            // These support auras start at clock zero. Prepare the invisible hierarchy during
            // deployment, but leave activation and simulation to the first real combat frame.
            const string herald = "sotidp_buff_01_range", mephi = "mephi_buff_01_start";
            if (ActiveFxPhase != FormationPhase.Fighting)
            {
                if (!PvpModeActive && ActiveFxPhase == FormationPhase.Preparation)
                {
                    if (artId == "M17") formationAttackerNativeFx.PrepareAura("attacker/M17/" + herald);
                    if (artId == "M25") formationAttackerNativeFx.PrepareAura("attacker/M25/" + mephi);
                }
                return;
            }
            if (artId == "B11" && actor.NativePhase > 0)
                ShowFormationAttackerNativeEffect(actor, artId, "enemy_ltnia_revive_2_loop_01",
                    "aura-ltnia", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
            else if (artId == "B04" && actor.NativePhase > 0)
                ShowFormationAttackerNativeEffect(actor, artId, "enemy_blkswb_reborn_loop_01",
                    "aura-blkswb", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
            else if (artId == "TALULAH_TRIAL" && actor.NativePhase > 0)
                ShowFormationAttackerNativeEffect(actor, artId, "enemy_bsnake_reborn_01_buff",
                    "aura-bsnake", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
            else if (artId == "M17")
                ShowFormationAttackerNativeEffect(actor, artId, herald,
                    "aura-herald", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
            else if (artId == "M25")
                ShowFormationAttackerNativeEffect(actor, artId, mephi,
                    "aura-mephi", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
            else if (artId == "M28" && actor.Shield > 0.5f)
                ShowFormationAttackerNativeEffect(actor, artId, "enemy_mdrock_buff_01_start",
                    "aura-mdrock-shd", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 14);
            else if (artId == "M14" && actor.NativePhase > 0)
                ShowFormationAttackerNativeEffect(actor, artId, "firstar_skill_02_range",
                    "aura-frstar", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
            else if (artId == "M20" && actor.NativePhase > 0)
                ShowFormationAttackerNativeEffect(actor, artId, "patrt_buff_04_start",
                    "aura-patrt", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
        }

        bool PresentFormationAttackerNativeHit(FormationHit hit, FormationFighter actor, FormationUnitArt source, double age)
        {
            string artId = actor.ArtId;
            if (artId == "B21" && hit.Skill) return false; // Sui uses dedicated SuiClaw
            if (artId == "WISADEL_APRIL" && UsesApprovedWisadelOrdinaryImpact(hit)) return false; // Wisadel keeps approved April Fool big-head

            string task = source?.NativeTask;
            float scale = ActorPresentationHeight(actor) / Math.Max(0.001f, source?.Height ?? 1.4f);
            var targetActor = FormationFeedbackActor(hit.ToId);
            Vector3 contactPoint = FormationFeedbackContactPoint(targetActor, hit.To, 0.54f);
            string hitId = "hit/" + FxTime(hit.At) + "/" + hit.ToId + "/" + hit.ImpactIndex;
            bool shown = false;

            if (hit.Heal)
            {
                if (artId == "M25")
                    shown |= ShowFormationAttackerNativeEffect(actor, artId, "mephi_attack_01_hit",
                        hitId + "/heal", age, hit.To, scale, hit.To - hit.From, pointOverride: contactPoint, orderOffset: 65, recipient: targetActor);
                return shown;
            }

            if (artId == "STEAM")
                return PresentFormationSteamHit(hit, actor);
            if (artId == "TALULAH_TRIAL")
            {
                if (hit.Secondary) return false;
                // The DragonFireExplode target layers have already been emitted by the cast.
                // ScreenAttack only adds the actual contact on each low, horizontal flame wave.
                if (hit.Skill && ActorTalulahCost(actor) > 3) return false;
                bool reborn = (hit.Action?.NativePhase ?? actor.NativePhase) > 0;
                string clip = hit.Skill
                    ? reborn ? "enemy_bsnake_skill_01_hit_reborn" : "enemy_bsnake_skill_01_hit"
                    : reborn ? "enemy_bsnake_attack_01_hit_reborn" : "enemy_bsnake_attack_01_hit";
                return ShowFormationAttackerNativeEffect(actor, artId, clip, hitId, age, hit.To, scale,
                    hit.To - hit.From, pointOverride: contactPoint, orderOffset: 120, recipient: targetActor);
            }

            // Secondary / Burn / Bonus AoE hits
            if (hit.Secondary)
            {
                if (artId == "B08" && hit.Skill)
                {
                    shown |= ShowFormationAttackerNativeEffect(actor, artId, "enemy_fthlgj_phase_1_skill_1_hit",
                        hitId + "/burn", age, hit.To, scale * 1.12f, hit.To - hit.From,
                        pointOverride: ActorWorldPoint(hit.To) + Vector3.up * 0.14f, orderOffset: 125, recipient: targetActor);
                }
                else if (artId == "B25" && hit.Skill)
                {
                    shown |= ShowFormationAttackerNativeEffect(actor, artId, "enemy_presaint_boom_01",
                        hitId + "/boom", age, hit.To, scale * 1.32f, hit.To - hit.From,
                        pointOverride: contactPoint, orderOffset: 145, recipient: targetActor);
                    shown |= ShowFormationAttackerNativeEffect(actor, artId, "enemy_presaint_fire_hit_01",
                        hitId + "/fire", age, hit.To, scale * 1.25f, hit.To - hit.From,
                        pointOverride: contactPoint, orderOffset: 148, recipient: targetActor);
                }
                else if (hit.Skill && OriginalNativeFxCatalog.TryGetAttackerBindings(artId, out var secNb) &&
                         secNb.skillHit != null && secNb.skillHit.Length > 0)
                {
                    shown |= ShowFormationAttackerNativeEffect(actor, artId, secNb.skillHit[0],
                        hitId + "/sec", age, hit.To, scale * 0.96f, hit.To - hit.From,
                        pointOverride: contactPoint, orderOffset: 118, recipient: targetActor);
                }
                return shown;
            }

            int phase = task == "B08" && actor.NativePhase > 0 ? 3 : actor.NativePhase + 1;
            var action = hit.Action;
            int index = hit.ImpactIndex;
            string attackTrack = hit.Skill || source == null ? null : FormationOrdinaryEffectTrack(source, actor);
            float hitScale = hit.Skill ? (artId == "B08" ? scale * 1.42f : scale * 1.24f) : scale * 1.05f;

            // 1. Curated BossRoster impact bindings
            if (!string.IsNullOrEmpty(task) && source != null)
            {
                foreach (var binding in FormationBindings(task).Where(b =>
                    b.kind == "Impact" &&
                    (b.phase < 0 || b.phase == phase) &&
                    (b.hitIndex < 0 || b.hitIndex == index) &&
                    FormationBindingDirection(b, actor) &&
                    FormationBindingMatches(b, source, actor, hit.Skill, action?.Animation ?? actor.SkillAnimation, attackTrack)))
                {
                    bool ground = binding.attach == "ground";
                    shown |= ShowFormationAttackerNativeEffect(
                        actor, artId, binding.key, hitId + "/" + binding.key,
                        age, hit.To, hitScale, hit.To - hit.From,
                        flat: ground,
                        pointOverride: ground ? (Vector3?)null : contactPoint,
                        orderOffset: ground ? -5 : (hit.Skill ? 140 : 85),
                        recipient: targetActor);
                }
            }

            // 2. Data-driven PC client impact bindings (covers all 25 non-BossRoster units + Bosses without curated Impact)
            if (!shown && OriginalNativeFxCatalog.TryGetAttackerBindings(artId, out var nb))
            {
                string[] hitPool = hit.Skill && nb.skillHit != null && nb.skillHit.Length > 0 ? nb.skillHit : nb.attackHit;
                if (hitPool != null && hitPool.Length > 0)
                {
                    int limit = hit.Skill ? Math.Min(2, hitPool.Length) : 1;
                    for (int i = 0; i < limit; i++)
                    {
                        shown |= ShowFormationAttackerNativeEffect(
                            actor, artId, hitPool[i], hitId + "/nhit/" + i,
                            age, hit.To, hitScale, hit.To - hit.From,
                            pointOverride: contactPoint,
                            orderOffset: hit.Skill ? 138 : 84,
                            recipient: targetActor);
                    }
                }
            }

            // 3. Signature multi-hit / flagship extra impacts
            if (artId == "B25" && hit.Skill && hit.ImpactIndex >= 4)
            {
                shown |= ShowFormationAttackerNativeEffect(actor, artId, "enemy_presaint_skill_02_hit_02",
                    hitId + "/climax", age, hit.To, scale * 1.18f, hit.To - hit.From,
                    pointOverride: contactPoint, orderOffset: 150, recipient: targetActor);
            }
            else if (artId == "M20" && hit.Skill)
            {
                shown |= ShowFormationAttackerNativeEffect(actor, artId, "patrt_skill_01_hit_02",
                    hitId + "/patrt-burst", age, hit.To, scale * 1.28f, hit.To - hit.From,
                    pointOverride: contactPoint, orderOffset: 145, recipient: targetActor);
            }
            else if (artId == "B04" && hit.Skill)
            {
                shown |= ShowFormationAttackerNativeEffect(actor, artId, "enemy_blkswb_attack_b_hit_01",
                    hitId + "/degen-slash", age, hit.To, scale * 1.30f, hit.To - hit.From,
                    pointOverride: contactPoint, orderOffset: 145, recipient: targetActor);
            }
            return shown;
        }
    }
}
