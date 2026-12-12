using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    // Chessboard feedback at a real release or contact. The rest of the game's
    // battle presenters keep their own art and sound paths.
    public sealed partial class FormationBattleController
    {
        internal enum ImpactStyle { Slash, Bite, Bolt, Fire, Shield, Blast, Magic, Heal, FireRain }
        readonly HashSet<FormationHit> formationImpactOwners = new HashSet<FormationHit>();
        readonly Dictionary<int, FormationHit> formationContactReactions = new Dictionary<int, FormationHit>();
        readonly HashSet<int> formationPulsingBodies = new HashSet<int>();
        readonly Dictionary<int, double> formationChargePulseAt = new Dictionary<int, double>();
        readonly Dictionary<int, int> formationLastTrackedTarget = new Dictionary<int, int>();
        readonly Dictionary<int, bool> formationLastEnteredBattle = new Dictionary<int, bool>();
        FormationBattleModel formationFeedbackModel;
        double formationBreakthroughAt = double.NegativeInfinity;
        FormationPhase formationFeedbackLastPhase = FormationPhase.Preparation;
        MaterialPropertyBlock formationContactProperties;
        static readonly int FormationContactPulse = Shader.PropertyToID("_ContactPulse");

        internal static bool IsMajorImpactHit(FormationHit hit) =>
            hit != null && !hit.Heal && hit.Amount > 0 &&
            (hit.Killed || hit.Amount >= Mathf.Max(100f, hit.ExpectedDamage * 1.5f) ||
             hit.Skill && hit.IsOutgoingDamage && hit.Amount >= Mathf.Max(65f, hit.ExpectedDamage * 1.15f));

        internal static int FormationImpactTier(FormationHit hit)
        {
            if (hit == null || hit.Heal) return 0;
            if (hit.Absorbed && hit.Amount < .001f) return 1;
            if (hit.Amount <= 0) return 0;
            if (hit.Killed) return 3;
            if (IsMajorImpactHit(hit)) return 2;
            if (hit.Skill && !hit.Secondary) return 2;
            if (hit.Secondary || hit.ExpectedDamage > 0 && hit.Amount < hit.ExpectedDamage * .45f) return 0;
            return 1;
        }

        void SyncFormationFeedbackTracking()
        {
            if (Model == null) return;
            if (formationFeedbackModel != Model || Model.Phase == FormationPhase.Preparation)
            {
                formationFeedbackModel = Model;
                formationChargePulseAt.Clear();
                formationLastTrackedTarget.Clear();
                formationLastEnteredBattle.Clear();
                formationBreakthroughAt = double.NegativeInfinity;
                formationFeedbackLastPhase = Model.Phase;
                return;
            }
            if (formationFeedbackLastPhase == FormationPhase.Fighting && Model.Phase == FormationPhase.Exiting)
                formationBreakthroughAt = Model.Clock;
            formationFeedbackLastPhase = Model.Phase;

            double now = Model.Clock;
            foreach (var unit in Model.Units)
            {
                if (!unit.Enabled || !unit.Alive)
                {
                    formationLastTrackedTarget.Remove(unit.Id);
                    formationLastEnteredBattle.Remove(unit.Id);
                    continue;
                }
                bool entered = unit.Position.x >= FormationBattleModel.BattleAreaStart;
                bool hadEntered = formationLastEnteredBattle.TryGetValue(unit.Id, out var prevEntered) && prevEntered;
                formationLastEnteredBattle[unit.Id] = entered;
                int prevTarget = formationLastTrackedTarget.TryGetValue(unit.Id, out var tracked) ? tracked : -1;
                formationLastTrackedTarget[unit.Id] = unit.TargetId;
                bool switchedTarget = entered && unit.TargetId >= 0 && prevTarget >= 0 && prevTarget != unit.TargetId && unit.IsMoving;
                bool freshEntryCharge = entered && !hadEntered && unit.Range <= 1.6f;
                if (switchedTarget || freshEntryCharge)
                    formationChargePulseAt[unit.Id] = now;
            }
        }

        bool ActiveFeedbackInBattle => PvpCombatViewActive && pvpSession?.ActiveBattle != null
            || (Model != null && Model.Phase != FormationPhase.Preparation);
        double ActiveFeedbackClock => PvpCombatViewActive && pvpSession?.ActiveBattle != null
            ? pvpSession.ActiveBattle.Clock : (Model?.Clock ?? 0);
        bool ActiveFeedbackPaused => PvpCombatViewActive && pvpSession?.ActiveBattle != null
            ? pvpSession.ActiveBattle.Paused : (Model?.Paused ?? false);
        IReadOnlyList<FormationHit> ActiveFeedbackHits => PvpCombatViewActive && pvpSession?.ActiveBattle != null
            ? (IReadOnlyList<FormationHit>)pvpSession.ActiveBattle.Hits
            : (Model != null ? Model.Hits : Array.Empty<FormationHit>());
        IReadOnlyList<FormationPresentationAction> ActiveFeedbackActions => PvpCombatViewActive && pvpSession?.ActiveBattle != null
            ? (IReadOnlyList<FormationPresentationAction>)pvpSession.ActiveBattle.PresentationActions
            : (Model != null ? Model.PresentationActions : Array.Empty<FormationPresentationAction>());

        FormationActor FormationFeedbackActor(int id)
        {
            if (PvpCombatViewActive && pvpSession?.ActiveBattle != null)
            {
                var pvpUnits = pvpSession.ActiveBattle.Units;
                for (int i = 0; i < pvpUnits.Count; i++) if (pvpUnits[i].Id == id) return pvpUnits[i];
                return null;
            }
            if (Model == null) return null;
            foreach (var actor in Model.Units) if (actor.Id == id) return actor;
            foreach (var actor in Model.Defenders) if (actor.Id == id) return actor;
            foreach (var actor in Model.Summons) if (actor.Id == id) return actor;
            return null;
        }

        Vector3 FormationFeedbackContactPoint(FormationActor actor, Vector2 position, float bodyFraction)
        {
            float height = actor == null ? 1.2f : Mathf.Clamp(ActorPresentationHeight(actor), .65f, 3.3f);
            Vector3 foot = ActorWorldPoint(position);
            if (actor != null) foot += FormationDisplayPoint(actor) - ActorWorldPoint(actor.Position);
            return foot + battleCamera.transform.up * (height * bodyFraction) + Vector3.up * .025f;
        }

        internal ImpactStyle FormationHitStyle(FormationHit hit)
        {
            if (hit.Heal) return ImpactStyle.Heal;
            if (hit.Absorbed && hit.Amount < .001f) return ImpactStyle.Shield;
            string id = hit.SourceArtId ?? FormationFeedbackActor(hit.FromId)?.ArtId;
            switch (id)
            {
                case "D27":
                    return ImpactStyle.Magic;
                case "SLUG": case "M02": case "M03": case "P14H": case "B14": case "M35":
                    return hit.Skill && id == "B14" ? ImpactStyle.Blast : ImpactStyle.Bite;
                case "M08": case "M11": case "M16": case "D07": case "GOLEM":
                    return ImpactStyle.Bolt;
                case "TALULAH_TRIAL":
                    return IsFormationTalulahRainContact(hit) ? ImpactStyle.FireRain : ImpactStyle.Fire;
                case "M30": case "M31": case "B08": case "B24":
                    return ImpactStyle.Fire;
                case "M10": case "M18": case "M20": case "M27": case "M28": case "M29": case "M33":
                    return ImpactStyle.Shield;
                case "WISADEL_APRIL": case "B01": case "B05": case "B21": case "B23": case "B25": case "M42":
                    return hit.Skill || id == "B21" || id == "M42" ? ImpactStyle.Blast : ImpactStyle.Bolt;
                case "B03": case "B04": case "B22": case "M13": case "M21": case "M24": case "M34":
                    return ImpactStyle.Slash;
            }
            if (hit.Action != null && hit.Action.ContactAt > hit.Action.LaunchedAt + .001)
                return ImpactStyle.Bolt;
            return FormationCampaignRules.Find(id)?.DamageType == "法" ? ImpactStyle.Magic : ImpactStyle.Slash;
        }

        internal bool IsAudibleFormationHit(FormationHit hit) => !hit.Secondary || hit.Killed || hit.Absorbed;

        void CollectFormationContactReactions()
        {
            formationContactReactions.Clear();
            SyncFormationFeedbackTracking();
            if (!ActiveFeedbackInBattle) return;
            double now = ActiveFeedbackClock;
            var hits = ActiveFeedbackHits;
            for (int i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                double age = now - hit.At;
                if (hit.Heal || age < 0 || age >= .18 || !IsAudibleFormationHit(hit) || hit.Amount <= 0 && !hit.Absorbed) continue;
                if (!formationContactReactions.TryGetValue(hit.ToId, out var previous) ||
                    hit.At > previous.At || hit.At == previous.At && hit.Amount >= previous.Amount)
                    formationContactReactions[hit.ToId] = hit;
            }
        }

        void ApplyFormationContactReaction(FormationActor actor, SpriteRenderer body, bool frozen = false)
        {
            formationContactReactions.TryGetValue(actor.Id, out var hit);
            double now = ActiveFeedbackClock;
            bool inBattle = ActiveFeedbackInBattle;
            double skillAge = inBattle && actor.Alive && actor.LastSkillAt >= 0 ? now - actor.LastSkillAt : -1;
            bool castingFlash = !frozen && body.enabled && hit == null && skillAge >= 0 && skillAge < .20;
            bool active = !frozen && body.enabled && (hit != null || castingFlash);
            if (!active && !formationPulsingBodies.Remove(actor.Id)) return;
            Vector4 pulse = Vector4.zero;
            if (active && hit != null)
            {
                formationPulsingBodies.Add(actor.Id);
                bool absorbed = hit.Absorbed && hit.Amount < .001f;
                int tier = FormationImpactTier(hit);
                float duration = hit.Killed ? .18f : absorbed ? .16f : tier >= 2 ? .15f : .11f;
                float remaining = Mathf.Clamp01(1 - (float)(now - hit.At) / duration);
                if (remaining > 0)
                {
                    if (absorbed)
                        pulse = new Vector4(.52f, .86f, 1f, .34f);
                    else if (hit.DamageType == 1)
                        pulse = new Vector4(.92f, .82f, 1f, hit.Killed ? .52f : tier >= 2 ? .38f : .22f);
                    else if (hit.DamageType == 2)
                        pulse = new Vector4(1f, 1f, 1f, hit.Killed ? .58f : tier >= 2 ? .44f : .26f);
                    else
                        pulse = new Vector4(1f, .92f, .78f, hit.Killed ? .56f : tier >= 2 ? .40f : .20f);
                    pulse.w *= remaining * remaining;
                }
            }
            else if (castingFlash)
            {
                formationPulsingBodies.Add(actor.Id);
                float remaining = Mathf.Clamp01(1 - (float)skillAge / .20f);
                bool isDefender = actor is FormationDefender;
                pulse = isDefender ? new Vector4(1f, .46f, .34f, .28f * remaining * remaining)
                    : new Vector4(1f, .88f, .48f, .24f * remaining * remaining);
            }
            formationContactProperties ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(formationContactProperties);
            formationContactProperties.SetVector(FormationContactPulse, pulse);
            body.SetPropertyBlock(formationContactProperties);
        }

        internal Vector3 FormationImpactRecoilOffset(FormationActor actor)
        {
            if (actor == null || !ActiveFeedbackInBattle) return Vector3.zero;
            if (!formationContactReactions.TryGetValue(actor.Id, out var hit) || hit == null) return Vector3.zero;
            if (hit.Absorbed && hit.Amount < .001f) return Vector3.zero;
            int tier = FormationImpactTier(hit);
            float duration = tier >= 3 ? .17f : tier >= 2 ? .14f : .10f;
            float age = (float)(ActiveFeedbackClock - hit.At);
            if (age < 0 || age >= duration) return Vector3.zero;
            Vector2 delta = hit.To - hit.From;
            Vector2 dir = delta.sqrMagnitude > .0001f ? delta.normalized
                : actor.Facing.sqrMagnitude > .0001f ? -actor.Facing.normalized
                : actor is FormationDefender ? Vector2.right : Vector2.left;
            bool heavyBody = actor is FormationDefender d && (Model.IsBossDefender(d) || d.HasBossHealthPhases) ||
                actor is FormationFighter f && (f.Footprint.x > 1 || f.Footprint.y > 1);
            float magnitude = (tier >= 3 ? .14f : tier >= 2 ? .095f : .05f) * (heavyBody ? .45f : 1f);
            float t = age < .028f ? age / .028f : 1f - Mathf.SmoothStep(0, 1, (age - .028f) / (duration - .028f));
            return new Vector3(dir.x * magnitude * t, 0f, dir.y * magnitude * t);
        }

        internal Vector3 FormationImpactScaleMultiplier(FormationActor actor)
        {
            if (actor == null || !ActiveFeedbackInBattle) return Vector3.one;
            double now = ActiveFeedbackClock;
            float sx = 1f, sy = 1f;
            if (formationContactReactions.TryGetValue(actor.Id, out var hit) && hit != null && !(hit.Absorbed && hit.Amount < .001f))
            {
                int tier = FormationImpactTier(hit);
                float duration = tier >= 3 ? .16f : tier >= 2 ? .13f : .09f;
                float age = (float)(now - hit.At);
                if (age >= 0 && age < duration)
                {
                    bool heavyBody = actor is FormationDefender d && (Model.IsBossDefender(d) || d.HasBossHealthPhases);
                    float amp = (tier >= 3 ? .105f : tier >= 2 ? .075f : .038f) * (heavyBody ? .45f : 1f);
                    float env = Mathf.Sin(Mathf.Clamp01(age / duration) * Mathf.PI) * (1f - age / duration);
                    sx *= 1f + amp * env * 1.4f;
                    sy *= 1f - amp * env * 1.15f;
                }
            }
            if (actor.Alive && actor.LastSkillAt >= 0)
            {
                float skillAge = (float)(now - actor.LastSkillAt);
                if (skillAge >= 0 && skillAge < .18f)
                {
                    float pop = Mathf.Sin(skillAge / .18f * Mathf.PI) * (1f - skillAge / .18f) * .09f;
                    sx *= 1f - pop * .55f;
                    sy *= 1f + pop;
                }
            }
            if (actor is FormationFighter && actor.Alive && actor.IsMoving &&
                formationChargePulseAt.TryGetValue(actor.Id, out double chargeAt))
            {
                float chargeAge = (float)(now - chargeAt);
                if (chargeAge >= 0 && chargeAge < .32f)
                {
                    float lunge = (1f - chargeAge / .32f) * .055f;
                    sx *= 1f + lunge;
                    sy *= 1f - lunge * .5f;
                }
            }
            return new Vector3(sx, sy, 1f);
        }

        internal double FormationImpactHitStopTime(FormationActor actor, double motionNow)
        {
            if (actor == null || !ActiveFeedbackInBattle) return motionNow;
            if (!formationContactReactions.TryGetValue(actor.Id, out var hit) || hit == null) return motionNow;
            int tier = FormationImpactTier(hit);
            if (tier < 2) return motionNow;
            double stopDuration = tier >= 3 ? .055 : .038;
            double age = motionNow - hit.At;
            return age >= 0 && age < stopDuration ? hit.At : motionNow;
        }

        internal float ComputeFormationCameraTrauma() => 0f;

        internal Vector3 FormationImpactCameraOffset() => Vector3.zero;

        internal float FormationImpactAudioDuckFactor()
        {
            if (Model == null || Model.Phase != FormationPhase.Fighting || Model.Paused) return 1f;
            double now = Model.Clock;
            float duck = 0f;
            foreach (var hit in Model.Hits)
            {
                if (hit.Heal || hit.Amount <= 0) continue;
                double age = now - hit.At;
                if (age < 0 || age >= .24) continue;
                int tier = FormationImpactTier(hit);
                if (tier < 2) continue;
                float weight = tier >= 3 ? .24f : .14f;
                float remaining = 1f - (float)(age / .24);
                duck = Mathf.Max(duck, weight * remaining);
            }
            return 1f - Mathf.Clamp(duck, 0f, .24f);
        }

        void DrawFormationContactFeedback()
        {
            if (!ActiveFeedbackInBattle || !lineMaterial.SetPass(0)) return;
            double now = ActiveFeedbackClock;
            GL.Begin(GL.TRIANGLES);
            DrawFormationGroundDecals(now);
            DrawFormationSkillTelegraphs(now);
            DrawFormationAttackerSkillStreams(now);
            if (!PvpCombatViewActive) DrawFormationMotionDust(now);
            else DrawPvpProjectileBolts(now);
            foreach (var hit in ActiveFeedbackHits)
            {
                if (hit.At > now || now - hit.At > .36 || !FormationPointVisibleInView(hit.To)) continue;
                float age = (float)(now - hit.At);
                if (hit.Killed && age <= .36f)
                    DrawKillShockwave(hit, age);
                if (age > .27f) continue;
                string artId = hit.SourceArtId ?? FormationFeedbackActor(hit.FromId)?.ArtId;
                // The riftbeast's actual contact gets a brief directional cut in
                // addition to its existing source effects. Other authored impact
                // layers own their attacks without getting a duplicate flash.
                if (formationImpactOwners.Contains(hit) && artId != "B22" &&
                    (artId != "WISADEL_APRIL" || UsesApprovedWisadelOrdinaryImpact(hit))) continue;
                if (hit.Secondary && !hit.Killed && !hit.Absorbed) continue;
                var style = FormationHitStyle(hit);
                var target = FormationFeedbackActor(hit.ToId);
                Vector3 center = FormationFeedbackContactPoint(target, hit.To, hit.Heal ? .68f : .56f);
                DrawContactShape(hit, style, center, age, artId == "B22");
            }
            if (!PvpCombatViewActive && formationBreakthroughAt > double.NegativeInfinity)
            {
                float breakAge = (float)(now - formationBreakthroughAt);
                if (breakAge >= 0 && breakAge < .45f)
                    DrawBreakthroughPulse(breakAge);
            }
            GL.End();
        }

        bool HasNativeOrLegacyProjectileVfx(FormationActor src, bool isSkill)
        {
            string id = src.ArtId;
            if (id is "WISADEL_APRIL" or "TALULAH_TRIAL" or "M11" or "M12" or "M14" or "M16" or "M26" or "M42" or "M36" or "M38")
                return true;
            if (formationMonsterArt.TryGetValue(id, out var source))
            {
                var bindings = FormationBindings(source.NativeTask);
                for (int i = 0; i < bindings.Length; i++)
                    if (bindings[i].kind == "ProjectileSpawn" && bindings[i].attach == "projectile")
                        return true;
            }
            return false;
        }

        void DrawPvpProjectileBolts(double now)
        {
            var actions = ActiveFeedbackActions;
            for (int i = 0; i < actions.Count; i++)
            {
                var act = actions[i];
                if (act.ContactAt <= act.LaunchedAt + 0.015 || now < act.LaunchedAt || now > act.ContactAt || act.ProjectileOnly) continue;
                var src = FormationFeedbackActor(act.ActorId);
                if (src != null && HasNativeOrLegacyProjectileVfx(src, act.Skill)) continue;
                float t = Mathf.Clamp01((float)((now - act.LaunchedAt) / (act.ContactAt - act.LaunchedAt)));
                var dst = FormationFeedbackActor(act.TargetId);
                Vector3 start = FormationFeedbackContactPoint(src, act.From, .58f);
                Vector3 end = FormationFeedbackContactPoint(dst, act.To, .54f);
                Vector3 head = Vector3.Lerp(start, end, t) + Vector3.up * (act.ProjectileRaiseHeight * 4f * t * (1f - t));
                float tTail = Mathf.Max(0f, t - 0.24f);
                Vector3 tail = Vector3.Lerp(start, end, tTail) + Vector3.up * (act.ProjectileRaiseHeight * 4f * tTail * (1f - tTail));
                bool redSide = src is FormationPvpUnit pu && !IsPvpFriendlyUnit(pu);
                Color col = act.Heal ? new Color(.44f, .96f, .62f, .92f)
                    : act.Skill ? (redSide ? new Color(1f, .44f, .32f, .95f) : new Color(.48f, .92f, 1f, .95f))
                    : new Color(1f, .88f, .52f, .88f);
                Vector3 dir = (head - tail).sqrMagnitude > .0001f ? (head - tail).normalized : Vector3.right;
                Vector3 perp = Vector3.Cross(dir, battleCamera.transform.forward).normalized * (act.Skill ? .095f : .058f);
                GL.Color(col);
                GL.Vertex(tail - perp * .45f); GL.Vertex(tail + perp * .45f); GL.Vertex(head + perp);
                GL.Vertex(tail - perp * .45f); GL.Vertex(head + perp); GL.Vertex(head - perp);
            }
        }

        // High-readability player attacker skill beams & elemental burst shockwaves so
        // allied 3-5 cost ultimates always stand out vividly above crowded teamfights.
        void DrawFormationAttackerSkillStreams(double now)
        {
            var hits = ActiveFeedbackHits;
            int streams = 0;
            for (int i = hits.Count - 1; i >= 0 && streams < 28; i--)
            {
                var hit = hits[i];
                if (!hit.Skill || hit.Heal || hit.Amount <= 0) continue;
                double age = now - hit.At;
                if (age < 0) continue;
                if (age > 0.34) break;
                if (!FormationPointVisibleInView(hit.To)) continue;

                var src = FormationFeedbackActor(hit.FromId);
                if (src is not FormationFighter) continue;
                if (src is FormationPvpUnit pu && !IsPvpFriendlyUnit(pu)) continue;

                int tier = FormationActorVisualTier(src);
                if (tier < 1) continue;

                var dst = FormationFeedbackActor(hit.ToId);
                Vector3 toPt = FormationFeedbackContactPoint(dst, hit.To, 0.56f) - battleCamera.transform.forward * 0.35f;
                Color accent = FormationActorAccentColor(src);

                // 1. Expanding elemental impact shockwave ring at hit point (deduplicated per burst)
                if (!hit.Secondary && age < 0.32)
                {
                    float p = (float)(age / 0.32);
                    float ease = 1f - (1f - p) * (1f - p);
                    float alpha = Mathf.Pow(1f - p, 1.35f) * (tier >= 3 ? 0.92f : tier >= 2 ? 0.78f : 0.60f);
                    float maxR = tier >= 4 ? 1.45f : tier >= 3 ? 1.15f : tier >= 2 ? 0.88f : 0.64f;
                    float rad = 0.16f + ease * maxR;
                    FeedbackRing(toPt, battleCamera.transform.right, battleCamera.transform.up,
                        rad, (0.09f + tier * 0.018f) * (1f - p * 0.55f),
                        new Color(accent.r, accent.g, accent.b, alpha * 0.80f), 18);
                    FeedbackRing(toPt, battleCamera.transform.right, battleCamera.transform.up,
                        rad * 0.82f, 0.036f * (1f - p * 0.6f),
                        new Color(1f, 0.97f, 0.90f, alpha * 0.95f), 16);
                }

                // 2. Crisp luminous energy tracer from caster to target on ranged/mid-range skill hits
                if (age < 0.18 && (hit.To - hit.From).sqrMagnitude > 0.85f)
                {
                    Vector3 fromPt = FormationFeedbackContactPoint(src, hit.From, 0.56f) - battleCamera.transform.forward * 0.25f;
                    float p = (float)(age / 0.18);
                    float alpha = (1f - p) * (tier >= 3 ? 0.88f : 0.72f);
                    Vector3 delta = toPt - fromPt;
                    if (delta.sqrMagnitude > 0.01f)
                    {
                        Vector3 dir = delta.normalized;
                        Vector3 perp = Vector3.Cross(dir, battleCamera.transform.forward).normalized;
                        float halfW = (tier >= 3 ? 0.11f : 0.075f) * (1f - p * 0.5f);
                        Vector3 tail = Vector3.Lerp(fromPt, toPt, p * 0.55f);
                        Color outerCol = new Color(accent.r, accent.g, accent.b, alpha * 0.72f);
                        Color coreCol = new Color(1f, 0.98f, 0.92f, alpha);
                        ContactQuad(tail - perp * halfW, tail + perp * halfW, toPt + perp * (halfW * 0.35f), toPt - perp * (halfW * 0.35f), outerCol);
                        ContactQuad(tail - perp * (halfW * 0.42f), tail + perp * (halfW * 0.42f), toPt + perp * (halfW * 0.18f), toPt - perp * (halfW * 0.18f), coreCol);
                    }
                }
                streams++;
            }
        }

        void DrawFormationGroundDecals(double now)
        {
            const double decalLifetime = 2.6;
            int drawn = 0;
            var hits = ActiveFeedbackHits;
            for (int i = hits.Count - 1; i >= 0 && drawn < 22; i--)
            {
                var hit = hits[i];
                if (hit.Heal || hit.Amount <= 0) continue;
                double age = now - hit.At;
                if (age < 0) continue;
                if (age >= decalLifetime) break;
                if (!FormationPointVisibleInView(hit.To)) continue;

                int tier = FormationImpactTier(hit);
                if (!hit.Killed && (tier < 2 || hit.Secondary)) continue;

                // Deduplicate same-tick AoE impacts on overlapping tiles
                if (i < hits.Count - 1 && Math.Abs(hits[i + 1].At - hit.At) < 0.0001 &&
                    hits[i + 1].FromId == hit.FromId && (hits[i + 1].To - hit.To).sqrMagnitude < 0.16f)
                    continue;

                var style = FormationHitStyle(hit);
                float t = (float)(age / decalLifetime);
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)(age / 0.16)));
                float fade = Mathf.Pow(1f - t, 1.5f);
                Vector3 foot = ActorWorldPoint(hit.To) + Vector3.up * 0.022f;

                Color darkCore;
                Color glowRim;
                float radius = (hit.Killed ? 0.68f : 0.56f) * (0.72f + 0.28f * grow);
                if (style is ImpactStyle.Fire or ImpactStyle.FireRain or ImpactStyle.Blast)
                {
                    darkCore = new Color(0.08f, 0.03f, 0.02f, 0.42f * fade);
                    glowRim = new Color(1f, 0.44f, 0.12f, 0.44f * fade * fade);
                }
                else if (hit.SourceArtId is "M14" or "M12" or "D27" or "D26")
                {
                    darkCore = new Color(0.14f, 0.28f, 0.42f, 0.34f * fade);
                    glowRim = new Color(0.54f, 0.90f, 1f, 0.40f * fade * fade);
                }
                else
                {
                    darkCore = new Color(0.06f, 0.05f, 0.06f, 0.32f * fade);
                    var src = FormationFeedbackActor(hit.FromId);
                    var accent = FormationActorAccentColor(src);
                    glowRim = new Color(accent.r, accent.g, accent.b, 0.34f * fade * fade);
                }

                SoftGroundDisc(foot, radius, darkCore, 14);
                SoftGroundRing(foot + Vector3.up * 0.004f, radius * 0.78f, radius * 0.26f, glowRim, 16);
                drawn++;
            }
        }

        void DrawFormationSkillTelegraphs(double now)
        {
            IEnumerable<FormationActor> actors = PvpCombatViewActive && pvpSession?.ActiveBattle != null
                ? pvpSession.ActiveBattle.Units.Cast<FormationActor>()
                : Model.Units.Where(u => u.Enabled).Cast<FormationActor>().Concat(Model.Defenders);
            foreach (var actor in actors)
            {
                if (!actor.Alive || actor.LastSkillAt < 0 || !FormationActorVisibleInView(actor)) continue;
                int tier = FormationActorVisualTier(actor);
                float duration = tier >= 3 ? .62f : tier >= 2 ? .52f : tier >= 1 ? .40f : .26f;
                float age = (float)(now - actor.LastSkillAt);
                if (age < 0 || age >= duration) continue;

                bool isDefender = actor is FormationDefender || (actor is FormationPvpUnit pu && !IsPvpFriendlyUnit(pu));
                float progress = age / duration;
                float easeOut = 1f - (1f - progress) * (1f - progress);
                float alpha = Mathf.Pow(1f - progress, 1.35f);
                Vector3 foot = ActorWorldPoint(actor) + Vector3.up * .038f;
                Color accent = FormationActorAccentColor(actor);

                // Tier 0 (1-2 cost units): ultra-subtle compact pulse so low-cost units never clutter the screen
                if (tier <= 0)
                {
                    float smallRad = .24f + easeOut * .32f;
                    SoftGroundRing(foot, smallRad, .055f, new Color(accent.r, accent.g, accent.b, alpha * .36f), 14);
                    continue;
                }

                float maxRadius = tier >= 4 ? 1.18f : tier >= 3 ? .98f : tier >= 2 ? .80f : .58f;
                float radius = .28f + easeOut * maxRadius;
                float mainAlpha = alpha * (tier >= 3 ? .90f : tier >= 2 ? .76f : .56f);

                // Soft dark contrast underlay + radiant elemental halo
                SoftGroundDisc(foot - Vector3.up * .004f, radius * .92f, new Color(.04f, .03f, .04f, mainAlpha * .24f), 18);
                SoftGroundRing(foot, radius, .14f * (1f - progress * .3f), new Color(accent.r, accent.g, accent.b, mainAlpha * .55f), 22);
                GroundFeedbackRing(foot + Vector3.up * .004f, radius * .96f, .036f * (1f - progress * .4f),
                    new Color(Mathf.Lerp(accent.r, 1f, .55f), Mathf.Lerp(accent.g, 1f, .55f), Mathf.Lerp(accent.b, 1f, .55f), mainAlpha), 24);

                // Tier 2+ (4/5 cost carries & 6-star/boss defenders): rotating arcane sigil ticks & inner rune ring
                if (tier >= 2)
                {
                    float innerRad = .20f + easeOut * (maxRadius * .58f);
                    float spin = age * (isDefender ? -2.4f : 2.6f);
                    Color coreCol = new Color(Mathf.Lerp(accent.r, 1f, .65f), Mathf.Lerp(accent.g, 1f, .65f), Mathf.Lerp(accent.b, 1f, .65f), mainAlpha * .88f);
                    SoftGroundRing(foot + Vector3.up * .005f, innerRad, .075f, new Color(accent.r, accent.g, accent.b, mainAlpha * .68f), 18);
                    int ticks = tier >= 3 ? 6 : 4;
                    for (int k = 0; k < ticks; k++)
                    {
                        float ang = spin + k * (2f * Mathf.PI / ticks);
                        Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                        Vector3 p0 = foot + Vector3.up * .007f + dir * (innerRad * .85f);
                        Vector3 p1 = foot + Vector3.up * .007f + dir * (radius * 1.08f);
                        float halfW = tier >= 3 ? .032f : .022f;
                        ContactQuad(p0 - side * halfW, p0 + side * halfW, p1 + side * (halfW * .35f), p1 - side * (halfW * .35f), coreCol);
                    }
                }

                // Target lock reticle only for Tier 2+ casts so battlefield stays clean & readable
                if (tier >= 2 && actor.TargetId >= 0 && age < .42f)
                {
                    var target = FormationFeedbackActor(actor.TargetId);
                    if (target != null && target.Alive && FormationActorVisibleInView(target))
                    {
                        float tProg = age / .42f;
                        float tAlpha = Mathf.Pow(1f - tProg, 1.25f) * (isDefender ? .82f : .64f);
                        Vector3 targetFoot = ActorWorldPoint(target) + Vector3.up * .042f;
                        float tRad = .64f - tProg * .24f;
                        Color tCol = isDefender ? new Color(1f, .28f, .22f, tAlpha) : new Color(accent.r, accent.g, accent.b, tAlpha);
                        SoftGroundRing(targetFoot, tRad, .085f, new Color(tCol.r, tCol.g, tCol.b, tAlpha * .55f), 18);
                        GroundFeedbackRing(targetFoot + Vector3.up * .003f, tRad, .028f, new Color(1f, .96f, .86f, tAlpha * .9f), 18);
                    }
                }
            }
        }

        void DrawFormationMotionDust(double now)
        {
            foreach (var pair in formationChargePulseAt)
            {
                float age = (float)(now - pair.Value);
                if (age < 0 || age >= .34f) continue;
                var actor = FormationFeedbackActor(pair.Key);
                if (actor == null || !actor.Alive || !FormationActorVisibleInView(actor)) continue;
                float progress = age / .34f;
                float alpha = (1f - progress) * .48f;
                Vector3 foot = ActorWorldPoint(actor) + Vector3.up * .03f;
                Vector2 heading = actor.Facing.sqrMagnitude > .001f ? actor.Facing.normalized : Vector2.right;
                Vector3 back = new Vector3(-heading.x, 0f, -heading.y);
                Vector3 side = new Vector3(-heading.y, 0f, heading.x);
                var dustColor = new Color(.96f, .92f, .82f, alpha);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 puff = foot + back * (.18f + progress * .42f) + side * (i * (.11f + progress * .14f));
                    GroundFeedbackRing(puff, .08f + progress * .12f, .045f * (1f - progress * .5f), dustColor, 8);
                }
            }
        }

        void DrawKillShockwave(FormationHit hit, float age)
        {
            float progress = Mathf.Clamp01(age / .36f);
            float easeOut = 1f - (1f - progress) * (1f - progress);
            float alpha = (1f - progress) * .78f;
            Vector3 foot = ActorWorldPoint(hit.To) + Vector3.up * .04f;
            var victim = FormationFeedbackActor(hit.ToId);
            bool guardKill = victim is FormationDefender || (victim is FormationPvpUnit pu ? !IsPvpFriendlyUnit(pu) : hit.IsOutgoingDamage);
            Color ringColor = guardKill ? new Color(1f, .76f, .32f, alpha) : new Color(1f, .38f, .32f, alpha * .75f);
            GroundFeedbackRing(foot, .22f + easeOut * .95f, .075f * (1f - progress * .55f), ringColor, 20);
            if (guardKill && progress < .65f)
            {
                float innerAlpha = (1f - progress / .65f) * .65f;
                GroundFeedbackRing(foot, .12f + easeOut * .48f, .05f, new Color(1f, .96f, .82f, innerAlpha), 14);
            }
        }

        void DrawBreakthroughPulse(float age)
        {
            float progress = Mathf.Clamp01(age / .45f);
            float easeOut = 1f - (1f - progress) * (1f - progress);
            float alpha = (1f - progress) * .52f;
            Vector3 center = WorldPoint(new Vector2((FormationBattleModel.BattleAreaStart + FormationBattleModel.Width - 1) * .5f,
                (FormationBattleModel.Height - 1) * .5f)) + Vector3.up * .045f;
            GroundFeedbackRing(center, .8f + easeOut * 4.2f, .12f * (1f - progress * .5f),
                new Color(.52f, .96f, 1f, alpha), 28);
        }

        static void SoftGroundDisc(Vector3 center, float radius, Color centerColor, int sides)
        {
            Color edgeColor = new Color(centerColor.r, centerColor.g, centerColor.b, 0f);
            Vector3 previous = Vector3.right;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                Vector3 next = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GL.Color(centerColor); GL.Vertex(center);
                GL.Color(edgeColor); GL.Vertex(center + previous * radius);
                GL.Color(edgeColor); GL.Vertex(center + next * radius);
                previous = next;
            }
        }

        static void SoftGroundRing(Vector3 center, float radius, float halfWidth, Color peakColor, int sides)
        {
            float inner = Mathf.Max(0.005f, radius - halfWidth);
            float outer = radius + halfWidth;
            Color transparent = new Color(peakColor.r, peakColor.g, peakColor.b, 0f);
            Vector3 previous = Vector3.right;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                Vector3 next = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 pIn = center + previous * inner, nIn = center + next * inner;
                Vector3 pMid = center + previous * radius, nMid = center + next * radius;
                Vector3 pOut = center + previous * outer, nOut = center + next * outer;
                // Inner soft ramp
                GL.Color(transparent); GL.Vertex(pIn);
                GL.Color(transparent); GL.Vertex(nIn);
                GL.Color(peakColor); GL.Vertex(nMid);
                GL.Color(transparent); GL.Vertex(pIn);
                GL.Color(peakColor); GL.Vertex(nMid);
                GL.Color(peakColor); GL.Vertex(pMid);
                // Outer soft ramp
                GL.Color(peakColor); GL.Vertex(pMid);
                GL.Color(peakColor); GL.Vertex(nMid);
                GL.Color(transparent); GL.Vertex(nOut);
                GL.Color(peakColor); GL.Vertex(pMid);
                GL.Color(transparent); GL.Vertex(nOut);
                GL.Color(transparent); GL.Vertex(pOut);
                previous = next;
            }
        }

        static void GroundFeedbackRing(Vector3 center, float radius, float width, Color color, int sides)
        {
            float inner = Mathf.Max(0.005f, radius - width);
            Vector3 previous = Vector3.right;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                Vector3 next = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                ContactQuad(center + previous * radius, center + next * radius,
                    center + next * inner, center + previous * inner, color);
                previous = next;
            }
        }

        void DrawContactShape(FormationHit hit,ImpactStyle style,Vector3 center,float age,bool riftbeast)
        {
            Vector3 right = battleCamera.transform.right;
            Vector3 up = battleCamera.transform.up;
            Vector3 toward = ActorWorldPoint(hit.To)-ActorWorldPoint(hit.From);
            Vector2 direction = new Vector2(Vector3.Dot(right,toward),Vector3.Dot(up,toward));
            direction = direction.sqrMagnitude<.001f ? Vector2.right : direction.normalized;
            Vector3 along = right*direction.x+up*direction.y;
            Vector3 across = -right*direction.y+up*direction.x;
            float power = hit.Skill ? 1.18f : 1;
            float alpha = Mathf.Clamp01(1-age/.23f);
            if(alpha<=0)return;
            switch (style)
            {
                case ImpactStyle.Slash:
                    int strokes = riftbeast ? 3 : 1;
                    for(int i=0;i<strokes;i++)
                    {
                        float angle = (i-1)*.24f;
                        Vector3 axis = (along+across*angle).normalized;
                        Vector3 sweep = (across-along*angle).normalized;
                        var color = riftbeast ? new Color(1,.22f,.18f,alpha*.82f) : new Color(.99f,.86f,.70f,alpha*.65f);
                        Crescent(center+sweep*(i-(strokes-1)*.5f)*.15f,axis,sweep,(riftbeast?.55f:.46f)*power,.16f*power,age,color);
                    }
                    break;
                case ImpactStyle.Bite:
                    var fang = new Color(1,.83f,.69f,alpha*.73f);
                    float opening = Mathf.Lerp(.29f,.04f,Mathf.Clamp01(age/.105f));
                    ContactTriangle(center+across*opening-along*.29f,center+across*(opening+.07f)+along*.1f,center+along*.27f,fang);
                    ContactTriangle(center-across*opening-along*.29f,center-across*(opening+.07f)+along*.1f,center+along*.27f,fang);
                    break;
                case ImpactStyle.Bolt:
                    ContactSpark(center,along,across,.49f*power,.09f,new Color(1,.85f,.47f,alpha*.80f),age);
                    break;
                case ImpactStyle.Shield:
                    FeedbackRing(center,right,up,.14f+age*1.9f,.052f,new Color(.70f,.89f,1,alpha*.65f),6);
                    ContactSpark(center,along,across,.36f,.07f,new Color(.88f,.96f,1,alpha*.48f),age);
                    break;
                case ImpactStyle.Fire:
                case ImpactStyle.FireRain:
                    ContactSpark(center,up,along,.58f*power,.16f,new Color(1,.32f,.10f,alpha*.65f),age);
                    ContactSpark(center+right*.14f,up,along,.41f*power,.13f,new Color(1,.76f,.23f,alpha*.60f),age);
                    break;
                case ImpactStyle.Blast:
                    FeedbackRing(center,along,across,(.12f+age*2.4f)*power,.08f,new Color(1,.66f,.32f,alpha*.66f),10);
                    ContactSpark(center,along,across,.4f,.15f,new Color(1,.9f,.58f,alpha*.57f),age);
                    break;
                case ImpactStyle.Heal:
                    for(int i=-1;i<=1;i++)
                        ContactSpark(center+right*(i*.18f)+up*(.30f*age),up,right,.28f,.055f,new Color(.55f,1,.69f,alpha*.65f),age);
                    break;
                default:
                    FeedbackRing(center,right,up,.18f+age*1.6f,.057f,new Color(.75f,.58f,1,alpha*.68f),4);
                    ContactSpark(center,up,right,.41f,.10f,new Color(.92f,.78f,1,alpha*.65f),age);
                    break;
            }
        }

        static void ContactSpark(Vector3 center,Vector3 along,Vector3 across,float length,float width,Color color,float age)
        {
            Vector3 front = center + along * length * (.52f+age*2.3f);
            Vector3 tail = center - along * length * .45f;
            ContactTriangle(front,center+across*width,tail,color);
            ContactTriangle(front,tail,center-across*width,color);
        }

        static void FeedbackRing(Vector3 center,Vector3 right,Vector3 up,float radius,float width,Color color,int sides)
        {
            Vector3 previous = right;
            for (int i=1;i<=sides;i++)
            {
                float angle = i*(2*Mathf.PI/sides);
                Vector3 next = right*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                ContactQuad(center+previous*radius,center+next*radius,center+next*(radius-width),center+previous*(radius-width),color);
                previous=next;
            }
        }

        static void Crescent(Vector3 center,Vector3 along,Vector3 across,float length,float width,float age,Color color)
        {
            Vector3 tail = center - across*length + along*.12f;
            Vector3 outer = tail,inner=tail;
            for(int i=1;i<=8;i++)
            {
                float fraction=i/8f;
                float taper=Mathf.Sin(fraction*Mathf.PI);
                Vector3 path = center+across*Mathf.Lerp(-length,length,fraction)+along*(.12f+taper*(.18f+age*.28f));
                Vector3 edge = path - along * width * taper;
                ContactQuad(outer,path,edge,inner,color);
                outer=path;
                inner=edge;
            }
        }

        static void ContactTriangle(Vector3 a,Vector3 b,Vector3 c,Color color)
        { GL.Color(color);GL.Vertex(a);GL.Vertex(b);GL.Vertex(c); }

        static void ContactQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        { ContactTriangle(a,b,c,color);ContactTriangle(a,c,d,color); }
    }
}
