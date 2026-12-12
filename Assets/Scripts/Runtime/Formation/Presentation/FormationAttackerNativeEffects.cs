using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>
    /// Real-time original Arknights Unity ParticleSystem / Mesh / Animator / Trail / Shader VFX
    /// pipeline for upgraded attacker units (prototype set: B08 万火归一, B25 圣徒瓦列里奥, B26 易).
    /// Shares OriginalNativeFxLayer & ported D3D11 Torappu shaders with the six-star defender system.
    /// </summary>
    public sealed partial class FormationBattleController
    {
        OriginalNativeFxLayer formationAttackerNativeFx;
        object formationAttackerNativeFxModel;

        internal static bool UsesFormationAttackerNativeFx(string artId) =>
            artId is "B08" or "B25" or "B26";

        static string FormationAttackerNativeKey(string task, string clip) =>
            "attacker/" + task + "/" + clip;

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
            string task,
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
            FormationActor recipient = null)
        {
            if (formationAttackerNativeFx == null || actor == null || age < 0 || !FormationPointVisibleInView(cell))
                return false;
            string key = FormationAttackerNativeKey(task, clip);
            if (!OriginalNativeFxCatalog.Supports(key)) return false;
            if (!OriginalNativeFxCatalog.TryPrepared(key, out var definition, out _) ||
                !OriginalNativeFxCatalog.TryGetPlacement(key, out var placement))
                return false;

            Vector2 displayFacing = DisplayBoardDelta(actor.Facing);
            Vector2 displayDir = DisplayBoardDelta(direction.sqrMagnitude > 1e-6f ? direction : actor.Facing);
            bool flip = !projectile && displayFacing.x < 0f;

            bool ground = flat || placement.UseBodyRotation || placement.SpawnLocation is 5 or 7 or 17 or 26;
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
                ? Mathf.Clamp(bodyScale * 1.18f, 1.05f, 1.65f)
                : Mathf.Clamp(bodyScale * 1.16f, 1.04f, 1.68f);
            if (placement.ScaleMultiplier > 0.01f && Mathf.Abs(placement.ScaleMultiplier - 1f) > 0.01f)
                finalScale *= placement.ScaleMultiplier;

            var pose = new OriginalNativeFxPose(anchor, rotation, aim, flip, Vector3.one * finalScale)
            {
                FormationSortingOrder = LegacyOrder(cell, ground ? -6 : orderOffset)
            };

            bool repeats = loop && (definition.loop || placement.IsLoop);
            double stopAge = !repeats && definition.duration > 0 ? definition.duration : double.PositiveInfinity;
            return formationAttackerNativeFx.TryShow(
                key,
                actor.Id + "/" + instanceId + "/" + clip,
                age,
                pose,
                repeats,
                stopAge);
        }

        void PresentFormationAttackerNativeActor(
            FormationFighter actor,
            FormationUnitArt source,
            IReadOnlyList<FormationPresentationAction> actions,
            double now)
        {
            string task = source.NativeTask;
            float scale = ActorPresentationHeight(actor) / Math.Max(0.001f, source.Height);
            int phase = task == "B08" && actor.NativePhase > 0 ? 3 : actor.NativePhase + 1;
            var bindings = FormationBindings(task);
            string attackTrack = FormationOrdinaryEffectTrack(source, actor);

            // 1. Ambient / Phase / Passive auras (restoring previously unbound native idle & buff prefabs!)
            if (actor.Alive)
            {
                double ambientAge = (ActiveFxPhase == FormationPhase.Preparation ? Time.unscaledTimeAsDouble : now) * FormationVisualRate;
                PresentFormationAttackerNativeAuras(actor, task, scale, ambientAge, now);
            }

            // 2. Phase transitions & Death
            foreach (var binding in bindings.Where(b => (b.phase < 0 || b.phase == phase) && FormationBindingDirection(b, actor)))
            {
                if (binding.kind == "PhaseStart" && actor.NativePhaseChangedAt > 0 &&
                    (!binding.loop || now - actor.NativePhaseChangedAt < PhaseArrivalSeconds))
                {
                    ShowFormationAttackerNativeEffect(
                        actor, task, binding.key, "phase/" + FxTime(actor.NativePhaseChangedAt),
                        (now - actor.NativePhaseChangedAt) * FormationVisualRate,
                        actor.Position, scale, actor.Facing, loop: binding.loop, flat: binding.attach == "ground", orderOffset: 24);
                }
                else if (binding.kind == "Death" && !actor.Alive)
                {
                    ShowFormationAttackerNativeEffect(
                        actor, task, binding.key, "death/" + FxTime(actor.LastDeathAt),
                        (now - actor.LastDeathAt) * FormationVisualRate,
                        actor.Position, scale, actor.Facing, loop: false, flat: binding.attach == "ground", orderOffset: 26);
                }
            }

            // Extra death prefabs that were previously unbound in BossRosterFx
            if (!actor.Alive && actor.LastDeathAt > 0)
            {
                double deathAge = (now - actor.LastDeathAt) * FormationVisualRate;
                if (task == "B08")
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_phase_die_end_2",
                        "death-burst/" + FxTime(actor.LastDeathAt), deathAge, actor.Position, scale, actor.Facing, orderOffset: 28);
                else if (task == "B25")
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_klhz_die_01",
                        "death-burst/" + FxTime(actor.LastDeathAt), deathAge, actor.Position, scale, actor.Facing, orderOffset: 28);
            }

            // 3. Real actions: Casts, Channel loops, Projectiles, Target Lock-ons & Skill Finishes
            foreach (var action in actions)
            {
                if (action.ActorId != actor.Id || action.Cancelled) continue;
                double end = action.EndAt;
                if (action.At > now || now > Math.Max(end, action.ContactAt) + 4.5) continue;

                string actInstance = "act/" + action.Sequence;
                bool matchedSkillCast = false;

                foreach (var binding in bindings.Where(b =>
                    (b.phase < 0 || b.phase == phase) &&
                    FormationBindingMatches(b, source, actor, action.Skill || action.Heal, action.Animation, attackTrack) &&
                    FormationBindingDirection(b, actor)))
                {
                    if (binding.kind is "AttackStart" or "SkillStart" or "StateStart")
                    {
                        if (action.ProjectileOnly) continue;
                        if (!actor.Alive || (binding.finishOnEnd || binding.loop) && now > end) continue;
                        if (action.Skill) matchedSkillCast = true;
                        var targetActor = FormationFeedbackActor(action.TargetId);
                        Vector2 cell = binding.attach is "target" or "ground" ? action.To : actor.Position;
                        ShowFormationAttackerNativeEffect(
                            actor, task, binding.key, actInstance + "/start",
                            (now - action.At) * action.Rate, cell, action.Skill ? scale * 1.18f : scale, action.To - action.From,
                            loop: binding.loop, flat: binding.attach == "ground",
                            orderOffset: binding.attach == "ground" ? -6 : (action.Skill ? 95 : 55),
                            recipient: targetActor);
                    }
                    else if (binding.kind == "ProjectileSpawn" && now >= action.LaunchedAt)
                    {
                        if (action.Heal) continue;
                        double launchAge = (now - action.LaunchedAt) * action.Rate;
                        if (binding.attach == "owner")
                        {
                            if (actor.Alive && (!(binding.finishOnEnd || binding.loop) || now <= end))
                                ShowFormationAttackerNativeEffect(
                                    actor, task, binding.key, actInstance + "/muzzle",
                                    launchAge, action.From, scale, action.To - action.From,
                                    loop: binding.loop, pointOverride: LegacyOwnerPoint(actor, action.From), orderOffset: 24);
                            continue;
                        }
                        if (binding.attach != "projectile" || now >= action.ContactAt) continue;
                        float t = Mathf.Clamp01((float)((now - action.LaunchedAt) / Math.Max(0.001, action.ContactAt - action.LaunchedAt)));
                        Vector2 cell = Vector2.Lerp(action.From, action.To, t);
                        float arc = action.ProjectileRaiseHeight * 4f * t * (1f - t);
                        Vector3 startPt = FormationFeedbackContactPoint(actor, action.From, 0.58f);
                        Vector3 endPt = FormationFeedbackContactPoint(FormationFeedbackActor(action.TargetId), action.To, 0.54f);
                        Vector3 flight = Vector3.Lerp(startPt, endPt, t) + Vector3.up * arc;
                        ShowFormationAttackerNativeEffect(
                            actor, task, binding.key, actInstance + "/proj",
                            launchAge, cell, action.Skill ? scale * 1.24f : scale * 1.08f, action.To - action.From,
                            loop: true, pointOverride: flight, projectile: true, orderOffset: action.Skill ? 115 : 75);
                    }
                    else if (binding.kind == "StateEnd" && !action.ProjectileOnly && now >= end)
                    {
                        ShowFormationAttackerNativeEffect(
                            actor, task, binding.key, actInstance + "/end",
                            (now - end) * action.Rate, actor.Position, scale, actor.Facing,
                            loop: false, flat: binding.attach == "ground", orderOffset: 22);
                    }
                }

                // 4. Prototype signature layers that were previously unbound or missing in flipbook mode
                if (action.Skill && !action.ProjectileOnly && actor.Alive)
                {
                    double skillAge = (now - action.At) * action.Rate;
                    if (task == "B08")
                    {
                        // Full fiery cast burst on caster + fiery lockon sigil + twin molten ground fissures
                        string castClip = actor.NativePhase > 0 ? "enemy_fthlgj_phase_2_skill_2_start" : "enemy_fthlgj_phase_1_skill_2_start";
                        ShowFormationAttackerNativeEffect(actor, task, castClip, actInstance + "/sig-cast",
                            skillAge, action.From, scale * 1.28f, action.To - action.From, orderOffset: 105);
                        if (now < action.ContactAt + 0.25)
                        {
                            var targetActor = FormationFeedbackActor(action.TargetId);
                            ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_phase_1_skill_2_lockon",
                                actInstance + "/sig-lockon", skillAge, action.To, scale * 1.25f, action.To - action.From,
                                loop: true, orderOffset: 110, recipient: targetActor);
                        }
                        if (now >= action.ContactAt && now < action.ContactAt + 2.6)
                        {
                            double groundAge = (now - action.ContactAt) * action.Rate;
                            ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_phase_2_skill_3_ground",
                                actInstance + "/sig-ground", groundAge, action.To, scale * 1.48f, action.To - action.From,
                                flat: true, orderOffset: -5);
                            ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_phase_2_skill_3_ground_2",
                                actInstance + "/sig-ground-2", groundAge, action.To, scale * 1.38f, action.To - action.From,
                                flat: true, orderOffset: -4);
                        }
                    }
                    else if (task == "B26")
                    {
                        if (!matchedSkillCast)
                        {
                            ShowFormationAttackerNativeEffect(actor, task, "enemy_dylbhm_skill_2_start_01",
                                actInstance + "/sig-cast", skillAge, action.From, scale * 1.26f, action.To - action.From, orderOffset: 105);
                            ShowFormationAttackerNativeEffect(actor, task, "enemy_dylbhm_buff_02",
                                actInstance + "/sig-aura", skillAge, action.From, scale * 1.22f, action.To - action.From, orderOffset: 95);
                        }
                        if (now >= action.ContactAt && now < action.ContactAt + 1.8)
                        {
                            double impactAge = (now - action.ContactAt) * action.Rate;
                            ShowFormationAttackerNativeEffect(actor, task, "enemy_dylbhm_buff_01",
                                actInstance + "/sig-collide", impactAge, action.To, scale * 1.28f, action.To - action.From, orderOffset: 135);
                        }
                    }
                }
            }
        }

        void PresentFormationAttackerNativeAuras(FormationFighter actor, string task, float scale, double ambientAge, double now)
        {
            if (task == "B08")
            {
                if (actor.NativePhase > 0)
                {
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_phase_2_idle_1",
                        "aura-p2-idle", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 10);
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_buff_2",
                        "aura-p2-buff", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 14);
                }
                else
                {
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_phase_1_idle",
                        "aura-p1-idle", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 10);
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_buff_1",
                        "aura-p1-buff", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 14);
                }
            }
            else if (task == "B25")
            {
                if (actor.NativePhase > 0)
                {
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_presaint_fire_buff_b",
                        "aura-p2-fire", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 12);
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_presaint_fire_ring_02_b",
                        "aura-p2-ring", ambientAge, actor.Position, scale, actor.Facing, loop: true, flat: true, orderOffset: -4);
                }
                else if (ActiveFxPhase == FormationPhase.Fighting)
                {
                    ShowFormationAttackerNativeEffect(actor, task, "enemy_presaint_buff_a_01",
                        "aura-p1-buff", ambientAge, actor.Position, scale, actor.Facing, loop: true, orderOffset: 12);
                }
            }
            else if (task == "B26" && ActiveFxPhase == FormationPhase.Fighting && now < 4.0)
            {
                ShowFormationAttackerNativeEffect(actor, task, "enemy_dylbhm_buff_01",
                    "aura-deploy", now * FormationVisualRate, actor.Position, scale, actor.Facing, loop: false, orderOffset: 16);
            }
        }

        bool PresentFormationAttackerNativeHit(FormationHit hit, FormationFighter actor, FormationUnitArt source, double age)
        {
            string task = source.NativeTask;
            float scale = ActorPresentationHeight(actor) / Math.Max(0.001f, source.Height);
            var targetActor = FormationFeedbackActor(hit.ToId);
            Vector3 contactPoint = FormationFeedbackContactPoint(targetActor, hit.To, 0.54f);
            string hitId = "hit/" + FxTime(hit.At) + "/" + hit.ToId + "/" + hit.ImpactIndex;
            bool shown = false;

            // Secondary / Burn / Bonus AoE hits for prototypes
            if (hit.Secondary)
            {
                if (task == "B08" && hit.Skill && !hit.Heal)
                {
                    shown |= ShowFormationAttackerNativeEffect(actor, task, "enemy_fthlgj_phase_1_skill_1_hit",
                        hitId + "/burn", age, hit.To, scale * 1.12f, hit.To - hit.From,
                        pointOverride: ActorWorldPoint(hit.To) + Vector3.up * 0.14f, orderOffset: 125, recipient: targetActor);
                }
                else if (task == "B25" && hit.Skill && !hit.Heal)
                {
                    // Every 3rd cast bonus magic burst around the target
                    shown |= ShowFormationAttackerNativeEffect(actor, task, "enemy_presaint_boom_01",
                        hitId + "/boom", age, hit.To, scale * 1.32f, hit.To - hit.From,
                        pointOverride: contactPoint, orderOffset: 145, recipient: targetActor);
                    shown |= ShowFormationAttackerNativeEffect(actor, task, "enemy_presaint_fire_hit_01",
                        hitId + "/fire", age, hit.To, scale * 1.25f, hit.To - hit.From,
                        pointOverride: contactPoint, orderOffset: 148, recipient: targetActor);
                }
                return shown;
            }

            if (hit.Heal) return false;

            int phase = task == "B08" && actor.NativePhase > 0 ? 3 : actor.NativePhase + 1;
            var action = hit.Action;
            int index = hit.ImpactIndex;
            string attackTrack = hit.Skill ? null : FormationOrdinaryEffectTrack(source, actor);

            float hitScale = hit.Skill ? (task == "B08" ? scale * 1.42f : scale * 1.24f) : scale * 1.05f;
            foreach (var binding in FormationBindings(task).Where(b =>
                b.kind == "Impact" &&
                (b.phase < 0 || b.phase == phase) &&
                (b.hitIndex < 0 || b.hitIndex == index) &&
                FormationBindingDirection(b, actor) &&
                FormationBindingMatches(b, source, actor, hit.Skill, action?.Animation ?? actor.SkillAnimation, attackTrack)))
            {
                bool ground = binding.attach == "ground";
                shown |= ShowFormationAttackerNativeEffect(
                    actor, task, binding.key, hitId + "/" + binding.key,
                    age, hit.To, hitScale, hit.To - hit.From,
                    flat: ground,
                    pointOverride: ground ? (Vector3?)null : contactPoint,
                    orderOffset: ground ? -5 : (hit.Skill ? 140 : 85),
                    recipient: targetActor);
            }

            // Extra B25 multi-hit climax flare on late hits of the 8-hit barrage
            if (task == "B25" && hit.Skill && hit.ImpactIndex >= 4)
            {
                shown |= ShowFormationAttackerNativeEffect(actor, task, "enemy_presaint_skill_02_hit_02",
                    hitId + "/climax", age, hit.To, scale * 1.18f, hit.To - hit.From,
                    pointOverride: contactPoint, orderOffset: 150, recipient: targetActor);
            }
            return shown;
        }
    }
}
