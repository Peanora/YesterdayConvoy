using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdayConvoy
{
    /// <summary>
    /// Lightweight Built-in RP HDR selective bloom, highlight shoulder and ultimate-moment
    /// atmosphere dimming for the formation battle camera. Because all HUD/UI renders in OnGUI()
    /// after OnRenderImage(), text and warm-paper panels remain 100% sharp and untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormationCombatPostProcess : MonoBehaviour
    {
        static readonly int ShaderBloomTex = Shader.PropertyToID("_BloomTex");
        static readonly int ShaderBloomParams = Shader.PropertyToID("_BloomParams");
        static readonly int ShaderAtmosphere = Shader.PropertyToID("_Atmosphere");
        static readonly int ShaderAccentColor = Shader.PropertyToID("_AccentColor");

        Material material;
        Camera targetCamera;

        internal bool EnabledInCombat { get; set; } = true;
        internal float ActiveWeight { get; set; }
        internal float BloomThreshold { get; set; } = 0.76f;
        internal float BloomSoftKnee { get; set; } = 0.38f;
        internal float BloomIntensity { get; set; } = 1.12f;
        internal float BloomChromaWeight { get; set; } = 0.28f;
        internal float BloomScatter { get; set; } = 1.32f;
        internal float DimAmount { get; set; }
        internal float VignetteAmount { get; set; } = 0.11f;
        internal Color AccentTint { get; set; } = new Color(1f, 0.95f, 0.88f, 0f);

        internal bool IsPipelineReady =>
            EnabledInCombat &&
            SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            EnsureMaterial() != null;

        void Awake()
        {
            targetCamera = GetComponent<Camera>();
        }

        void OnDestroy()
        {
            if (material != null)
            {
                Destroy(material);
                material = null;
            }
        }

        Material EnsureMaterial()
        {
            if (material != null) return material;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var shader = Resources.Load<Shader>("FormationCombatPostProcess");
            if (shader == null || !shader.isSupported) return null;
            material = new Material(shader)
            {
                name = "Formation / HDR Combat PostProcess",
                hideFlags = HideFlags.HideAndDontSave
            };
            return material;
        }

        internal void ApplyCameraHdrState()
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (targetCamera == null) return;
            // Keep camera target in LDR Gamma space so all 19 ported mobile GLES3 Torappu
            // particle shaders retain exact [0, 1] clamping without signed-half-float artifacts;
            // bloom pyramid itself still runs in DefaultHDR for smooth, banding-free glow halos.
            if (targetCamera.allowHDR)
                targetCamera.allowHDR = false;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (source == null)
            {
                Graphics.Blit(source, destination);
                return;
            }
            if (!EnabledInCombat || ActiveWeight <= 0.001f)
            {
                Graphics.Blit(source, destination);
                return;
            }
            var mat = EnsureMaterial();
            if (mat == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            RenderTextureFormat fmt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR)
                ? RenderTextureFormat.DefaultHDR
                : source.format;

            int w1 = Mathf.Max(2, source.width / 2);
            int h1 = Mathf.Max(2, source.height / 2);
            int w2 = Mathf.Max(2, w1 / 2);
            int h2 = Mathf.Max(2, h1 / 2);
            int w3 = Mathf.Max(2, w2 / 2);
            int h3 = Mathf.Max(2, h2 / 2);

            RenderTexture rt1 = RenderTexture.GetTemporary(w1, h1, 0, fmt);
            RenderTexture rt2 = RenderTexture.GetTemporary(w2, h2, 0, fmt);
            RenderTexture rt3 = RenderTexture.GetTemporary(w3, h3, 0, fmt);
            RenderTexture up2 = RenderTexture.GetTemporary(w2, h2, 0, fmt);
            RenderTexture up1 = RenderTexture.GetTemporary(w1, h1, 0, fmt);

            rt1.filterMode = FilterMode.Bilinear;
            rt2.filterMode = FilterMode.Bilinear;
            rt3.filterMode = FilterMode.Bilinear;
            up2.filterMode = FilterMode.Bilinear;
            up1.filterMode = FilterMode.Bilinear;

            mat.SetVector(ShaderBloomParams, new Vector4(BloomThreshold, BloomSoftKnee, BloomIntensity, BloomChromaWeight));
            mat.SetVector(ShaderAtmosphere, new Vector4(
                Mathf.Clamp(DimAmount, 0f, 0.34f),
                Mathf.Clamp(VignetteAmount, 0f, 0.36f),
                Mathf.Clamp(BloomScatter, 0.6f, 2.0f),
                Mathf.Clamp01(ActiveWeight)));
            mat.SetColor(ShaderAccentColor, AccentTint);

            // Pass 0: Prefilter HDR highlights
            Graphics.Blit(source, rt1, mat, 0);
            // Pass 1: Dual-Kawase downsample pyramid
            Graphics.Blit(rt1, rt2, mat, 1);
            Graphics.Blit(rt2, rt3, mat, 1);
            // Pass 2: Dual-Kawase upsample with soft scatter
            Graphics.Blit(rt3, up2, mat, 2);
            Graphics.Blit(up2, up1, mat, 2);
            // Pass 3: Final composite (dim + vignette + HDR bloom + soft highlight shoulder)
            mat.SetTexture(ShaderBloomTex, up1);
            Graphics.Blit(source, destination, mat, 3);

            RenderTexture.ReleaseTemporary(rt1);
            RenderTexture.ReleaseTemporary(rt2);
            RenderTexture.ReleaseTemporary(rt3);
            RenderTexture.ReleaseTemporary(up2);
            RenderTexture.ReleaseTemporary(up1);
        }
    }

    public sealed partial class FormationBattleController
    {
        internal struct CombatAtmosphereState
        {
            public float ActiveWeight;
            public float DimAmount;
            public float BloomIntensity;
            public float VignetteAmount;
            public Color AccentTint;
        }

        bool bloomEnabled = true;
        FormationCombatPostProcess combatPostProcess;

        internal bool FormationBloomEnabled => bloomEnabled;

        internal void SetFormationBloomEnabled(bool enabled)
        {
            bloomEnabled = enabled;
            if (combatPostProcess != null)
            {
                combatPostProcess.EnabledInCombat = enabled;
                combatPostProcess.ApplyCameraHdrState();
            }
        }

        internal CombatAtmosphereState ComputeFormationCombatAtmosphere()
        {
            var state = new CombatAtmosphereState
            {
                ActiveWeight = 0f,
                DimAmount = 0f,
                BloomIntensity = 1.12f,
                VignetteAmount = 0.11f,
                AccentTint = new Color(1f, 0.96f, 0.90f, 0f)
            };

            if (!Ready || FormationStartOverlayVisible || FormationBoardUnfoldActive || FormationBattleOpeningActive)
                return state;
            if (!ActiveFeedbackInBattle || !UseFormationBattleCamera)
                return state;

            state.ActiveWeight = 1f;
            double now = ActiveFeedbackClock;
            float bestDim = 0f;
            float bestBloomBoost = 0f;
            float bestVignetteBoost = 0f;
            Color bestAccent = state.AccentTint;

            void ConsiderSpotlight(float dim, float bloomBoost, float vigBoost, Color accent)
            {
                if (dim > bestDim)
                {
                    bestDim = dim;
                    bestBloomBoost = Mathf.Max(bestBloomBoost, bloomBoost);
                    bestVignetteBoost = Mathf.Max(bestVignetteBoost, vigBoost);
                    bestAccent = accent;
                }
                else
                {
                    bestBloomBoost = Mathf.Max(bestBloomBoost, bloomBoost);
                    bestVignetteBoost = Mathf.Max(bestVignetteBoost, vigBoost);
                }
            }

            if (!PvpCombatViewActive && TryCampaignFocus(out float focus))
            {
                float energy = focus * (focusTier >= 4 ? 1f : focusTier >= 3 ? .82f : .52f);
                Color accent = FormationActorAccentColor(focusCaster);
                accent.a = .165f * energy;
                ConsiderSpotlight(.24f * energy, .54f * energy, .16f * energy, accent);
            }
            var actions = ActiveFeedbackActions;
            for (int i = PvpCombatViewActive ? actions.Count - 1 : -1; i >= 0; i--)
            {
                var action = actions[i];
                if (action.Cancelled || !action.Skill) continue;
                double age = now - action.At;
                if (age < 0) continue;
                if (age > 1.35) break;

                var actor = FormationFeedbackActor(action.ActorId);
                if (actor == null || !FormationActorVisibleInView(actor)) continue;

                int tier = FormationActorVisualTier(actor);
                if (tier < 2) continue;

                float duration = tier >= 4 ? 1.10f : tier >= 3 ? 0.82f : 0.52f;
                if (age >= duration) continue;

                float t = (float)(age / duration);
                float env = t < 0.14f ? t / 0.14f : Mathf.Pow(1f - (t - 0.14f) / 0.86f, 1.45f);
                Color accent = FormationActorAccentColor(actor);

                if (tier >= 4) // 3-star 5-cost ultimate
                {
                    accent.a = 0.20f * env;
                    ConsiderSpotlight(0.28f * env, 0.56f * env, 0.18f * env, accent);
                }
                else if (tier >= 3) // 5-cost carry or Boss defender skill
                {
                    accent.a = 0.14f * env;
                    ConsiderSpotlight(0.21f * env, 0.38f * env, 0.13f * env, accent);
                }
                else // 4-cost core skill
                {
                    accent.a = 0.09f * env;
                    ConsiderSpotlight(0.11f * env, 0.22f * env, 0.07f * env, accent);
                }
            }

            // A transition needs an actual event. An untouched timestamp at the start of a battle
            // must never trigger a phase change. Keep the accent distinct from the final clear.
            if (!PvpCombatViewActive && Model != null)
            {
                var review = Model.Review;
                double transitionAge = now - review.TransitionAt;
                if (review.TransitionGuard is { Alive: true } guard && transitionAge >= 0 && transitionAge < 1.1)
                {
                    float strength = 1 - (float)(transitionAge / 1.1);
                    Color tint = guard.IsSnowBoss ? new Color(.62f, .88f, 1f) : FormationActorAccentColor(guard);
                    tint.a = .14f * strength;
                    ConsiderSpotlight(.18f * strength, .26f * strength, .12f * strength, tint);
                }
                double clearAge = now - review.ClearedAt;
                if (review.ClearedAt >= 0 && clearAge >= 0 && clearAge < .48 &&
                    Model.Campaign?.CurrentNode.Kind != "奖励")
                {
                    float strength = 1 - Mathf.SmoothStep(0, 1, (float)clearAge / .48f);
                    ConsiderSpotlight(.14f * strength, .44f * strength, .10f * strength,
                        new Color(1f, .79f, .36f, .12f * strength));
                }
            }

            // Sustained subtle aura boost when 5-cost Talulah Fire Rain or B08 Phase 2 burn is active
            foreach (var zone in ActiveFxZones())
            {
                if (zone.Kind == "burn" && now >= zone.At && now < zone.Until)
                {
                    var src = ActiveFxFighterById(zone.SourceId);
                    if (src != null && (src.ArtId == "TALULAH_TRIAL" && ActorTalulahCost(src) >= 5 || src.ArtId == "B08"))
                        ConsiderSpotlight(0.09f, 0.16f, 0.06f, new Color(1f, 0.54f, 0.22f, 0.07f));
                }
            }

            state.DimAmount = bestDim;
            state.BloomIntensity = 1.12f + bestBloomBoost;
            state.VignetteAmount = 0.11f + bestVignetteBoost;
            state.AccentTint = bestAccent;
            return state;
        }

        internal int FormationActorVisualTier(FormationActor actor)
        {
            if (actor == null) return 0;
            if (actor is FormationDefender def)
            {
                if (def.IsSnowBoss || def.IsSupernovaBoss || def.IsMakotoBoss || def.HasBossHealthPhases) return 3;
                return UsesFormationSixStarNativeFx(def.ArtId) ? 2 : 1;
            }
            if (actor is FormationFighter fighter)
            {
                int cost = fighter.ArtId == "TALULAH_TRIAL"
                    ? ActorTalulahCost(fighter)
                    : (FormationCampaignRules.Find(fighter.ArtId)?.Cost ?? 1);
                if (cost >= 5 && fighter.Star >= 3) return 4;
                if (cost >= 5) return 3;
                if (cost >= 4) return 2;
                if (cost >= 3) return 1;
                return 0;
            }
            return 0;
        }

        internal static Color FormationActorAccentColor(FormationActor actor)
        {
            if (actor == null) return new Color(1f, 0.88f, 0.52f, 1f);
            string id = actor.ArtId ?? "";
            switch (id)
            {
                case "TALULAH_TRIAL": case "B08": case "B24": case "M30": case "M31": case "D22":
                    return new Color(1f, 0.44f, 0.16f, 1f); // Fiery amber-crimson
                case "M14": case "M12": case "M11": case "M13": case "D27": case "D26":
                    return new Color(0.42f, 0.86f, 1f, 1f); // Glacial frost cyan
                case "B25": case "B13": case "B23": case "D24": case "D30":
                    return new Color(1f, 0.84f, 0.36f, 1f); // Radiant holy gold
                case "B26": case "B21": case "D28": case "B15":
                    return new Color(0.36f, 0.94f, 0.80f, 1f); // Sui ink jade-gold
                case "B12": case "B04": case "B07": case "B11": case "B09": case "D32":
                    return new Color(0.92f, 0.32f, 0.42f, 1f); // Originium crimson-violet
                case "M33": case "M34": case "M35": case "M36":
                    return new Color(0.38f, 0.72f, 1f, 1f); // Abyssal sea blue
                case "WISADEL_APRIL": case "B01": case "STEAM": case "D31":
                    return new Color(1f, 0.60f, 0.24f, 1f); // Blast orange-gold
            }
            var rule = FormationCampaignRules.Find(id);
            if (rule != null)
            {
                if (rule.DamageType == "真") return new Color(0.95f, 0.96f, 1f, 1f);
                if (rule.DamageType == "法") return new Color(0.68f, 0.52f, 1f, 1f);
                if (rule.DamageType == "治疗") return new Color(0.40f, 0.95f, 0.64f, 1f);
            }
            return actor is FormationDefender
                ? new Color(1f, 0.38f, 0.28f, 1f)
                : new Color(1f, 0.84f, 0.40f, 1f);
        }

        internal void SyncFormationCombatPostProcess()
        {
            if (battleCamera == null) return;
            if (combatPostProcess == null)
            {
                combatPostProcess = battleCamera.GetComponent<FormationCombatPostProcess>();
                if (combatPostProcess == null)
                    combatPostProcess = battleCamera.gameObject.AddComponent<FormationCombatPostProcess>();
            }
            combatPostProcess.EnabledInCombat = bloomEnabled;
            var state = ComputeFormationCombatAtmosphere();
            combatPostProcess.ActiveWeight = state.ActiveWeight;
            combatPostProcess.DimAmount = state.DimAmount;
            combatPostProcess.BloomIntensity = state.BloomIntensity;
            combatPostProcess.VignetteAmount = state.VignetteAmount;
            combatPostProcess.AccentTint = state.AccentTint;
            combatPostProcess.ApplyCameraHdrState();
        }
    }
}
