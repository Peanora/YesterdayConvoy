using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal readonly struct FormationAudioCue
        {
            internal readonly double At;
            internal readonly int ActorId;
            internal readonly AudioClip Clip;
            internal readonly float Gain, Pitch;
            internal readonly int Priority;
            internal readonly string SourceEvent, VoiceBank;
            internal readonly int MaxSoundAllowed, ActionSequence;
            internal readonly bool PopOldest;

            internal FormationAudioCue(double at, int actorId, AudioClip clip, float gain, float pitch, int priority,
                string sourceEvent = null, int maxSoundAllowed = 0, bool popOldest = false, int actionSequence = 0,
                string voiceBank = null)
            {
                At = at;
                ActorId = actorId;
                Clip = clip;
                Gain = gain;
                Pitch = pitch;
                Priority = priority;
                SourceEvent = sourceEvent;
                VoiceBank = voiceBank;
                MaxSoundAllowed = maxSoundAllowed;
                PopOldest = popOldest;
                ActionSequence = actionSequence;
            }

            internal bool SharesVoiceLimitWith(FormationAudioCue other) =>
                VoiceBank == null ? Clip == other.Clip : VoiceBank == other.VoiceBank;
        }

        [Serializable]
        class FormationOriginalSample
        {
            public string resource;
            public float delay, minPitch = 1, maxPitch = 1, minVolume = 1, maxVolume = 1, weight = 1;
        }

        [Serializable]
        sealed class FormationOriginalCue : FormationOriginalSample
        {
            public string artId, trigger, animation, sourceEvent;
            public int abilityIndex = -1, hitIndex = -1, nativePhase = -1, talulahCost, maxSoundAllowed;
            public bool oncePerAction, parentOnly, popOldest, damageOnly;
            public FormationOriginalSample[] choices;
        }

        [Serializable]
        sealed class FormationOriginalCueBank
        {
            public int version;
            public FormationOriginalCue[] cues;
        }

        const int FormationVoiceLimit = 16;
        const float FormationAudioVolume = .36f;
        static readonly string[] FallbackImpactClipNames =
        {
            "FormationOriginal/e_imp_blkswd_h",
            "FormationOriginal/e_imp_mediumsword",
            "FormationOriginal/e_imp_grenade_n",
            "FormationOriginal/e_imp_bsnake_n",
            "FormationOriginal/e_imp_magic_longmen",
            "FormationOriginal/e_imp_magic_n",
            "FormationOriginal/e_imp_mace_h",
            "FormationOriginal/e_imp_blunt_n",
            "FormationOriginal/e_imp_dmbullet_n",
            "FormationOriginal/e_imp_arrow_n"
        };
        readonly List<FormationAudioCue> formationAudioFrame = new List<FormationAudioCue>(24);
        readonly Dictionary<string, List<FormationOriginalCue>> formationOriginalCues = new();
        readonly Dictionary<string, AudioClip> formationOriginalClips = new();
        readonly AudioSource[] formationCombatVoices = new AudioSource[FormationVoiceLimit];
        readonly FormationAudioCue[] formationPlayingCues = new FormationAudioCue[FormationVoiceLimit];
        bool formationCueBankLoaded, formationAudioPaused;
        FormationBattleModel formationAudioModel;
        double prioritySoundUntil;
        float combatBed = 1f, combatHeadroom = 1f;
        float formationMaxCueDelay;

        void WarmFormationCombatAudio(string artId)
        {
            if (!formationCueBankLoaded)
            {
                formationCueBankLoaded = true;
                foreach (string fb in FallbackImpactClipNames) WarmFormationOriginalClip(fb);
                var source = Resources.Load<TextAsset>("FormationOriginal/cues");
                var bank = source != null ? JsonUtility.FromJson<FormationOriginalCueBank>(source.text) : null;
                if (bank?.version == 1 && bank.cues != null)
                    foreach (var cue in bank.cues)
                    {
                        if (string.IsNullOrEmpty(cue.artId) || string.IsNullOrEmpty(cue.resource) ||
                            string.IsNullOrEmpty(cue.sourceEvent)) continue;
                        if (!formationOriginalCues.TryGetValue(cue.artId, out var entries))
                            formationOriginalCues.Add(cue.artId, entries = new List<FormationOriginalCue>());
                        entries.Add(cue);
                        formationMaxCueDelay = Mathf.Max(formationMaxCueDelay, cue.delay);
                        if (cue.choices != null)
                            foreach (var sample in cue.choices)
                                formationMaxCueDelay = Mathf.Max(formationMaxCueDelay, sample.delay);
                    }
            }
            if (formationOriginalCues.TryGetValue(artId, out var rows))
                foreach (var cue in rows)
                {
                    if (cue.choices is { Length: > 0 })
                        foreach (var sample in cue.choices) WarmFormationOriginalClip(sample.resource);
                    else WarmFormationOriginalClip(cue.resource);
                }
        }

        void WarmFormationOriginalClip(string resource)
        {
            if (string.IsNullOrEmpty(resource) || formationOriginalClips.ContainsKey(resource)) return;
            var clip = Resources.Load<AudioClip>(resource);
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            formationOriginalClips.Add(resource, clip);
        }

        FormationOriginalCue FindFormationOriginalCue(string artId, string trigger, string animation, int hitIndex,
            int nativePhase = 0, bool heal = false, int talulahCost = 0)
        {
            if (string.IsNullOrEmpty(artId)) return null;
            WarmFormationCombatAudio(artId);
            if (!formationOriginalCues.TryGetValue(artId, out var rows)) return null;
            int resolvedTalulahCost = talulahCost > 0 ? talulahCost : (Campaign?.TalulahCost ?? 3);
            int specificity = -1;
            FormationOriginalCue best = null;
            foreach (var cue in rows)
            {
                if (cue.trigger != trigger || cue.damageOnly && heal ||
                    cue.choices is not { Length: > 0 } && formationOriginalClips[cue.resource] == null) continue;
                bool preciseMotion = !string.IsNullOrEmpty(cue.animation);
                bool preciseHit = cue.hitIndex >= 0, preciseVariant = cue.talulahCost > 0;
                if (preciseMotion && !string.Equals(cue.animation, animation, StringComparison.OrdinalIgnoreCase) ||
                    cue.abilityIndex >= 0 && !preciseMotion || cue.nativePhase >= 0 && cue.nativePhase != nativePhase ||
                    preciseHit && cue.hitIndex != hitIndex || cue.oncePerAction && hitIndex != 0 ||
                    preciseVariant && resolvedTalulahCost != cue.talulahCost) continue;
                int score = (preciseMotion ? 4 : 0) + (preciseHit ? 2 : 0) + (preciseVariant ? 1 : 0) + (cue.nativePhase >= 0 ? 8 : 0);
                if (score <= specificity) continue;
                best = cue;
                specificity = score;
            }
            return best;
        }

        static bool FormationAudioInWindow(double at, double after, double through) => at > after && at <= through;

        static void AddFormationAudio(List<FormationAudioCue> destination, FormationAudioCue cue)
        {
            if (cue.Clip == null) return;
            for (int i = 0; i < destination.Count; i++)
            {
                var previous = destination[i];
                if (previous.ActorId != cue.ActorId || previous.Clip != cue.Clip || previous.ActionSequence != cue.ActionSequence || Math.Abs(previous.At - cue.At) > .0001) continue;
                // One original contact sound per simultaneous area hit, independent of target count.
                if (cue.Priority > previous.Priority) destination[i] = cue;
                return;
            }
            destination.Add(cue);
        }

        void AddFormationOriginalAudio(List<FormationAudioCue> destination, FormationOriginalCue cue,
            double at, double after, double through, int actorId, int sequence, int priority,
            float gainMultiplier = 1f, float pitchMultiplier = 1f)
        {
            if (cue == null) return;
            uint salt = unchecked((uint)(sequence * 1664525 + actorId * 1013904223));
            salt ^= salt >> 16;
            var sample = ChooseFormationOriginalSample(cue, salt);
            if (sample == null || string.IsNullOrEmpty(sample.resource)) return;
            at += Math.Max(0, sample.delay);
            if (!FormationAudioInWindow(at, after, through)) return;
            float pitch = Mathf.Lerp(sample.minPitch, sample.maxPitch, (salt & 65535) / 65535f) * pitchMultiplier;
            float volume = Mathf.Lerp(sample.minVolume, sample.maxVolume, (salt >> 16) / 65535f) * gainMultiplier;
            AddFormationAudio(destination, new FormationAudioCue(at, actorId, formationOriginalClips[sample.resource],
                Mathf.Clamp01(FormationAudioVolume * volume), Mathf.Clamp(pitch, .2f, 3f), priority, cue.sourceEvent,
                cue.maxSoundAllowed, cue.popOldest, sequence, cue.choices is { Length: > 0 } ? cue.sourceEvent : null));
        }

        string ResolveFallbackImpactResource(FormationHit hit, int tier)
        {
            bool heavy = tier >= 2 || hit.Skill || hit.Killed;
            switch (FormationHitStyle(hit))
            {
                case ImpactStyle.Fire:
                case ImpactStyle.FireRain:
                case ImpactStyle.Blast:
                    return heavy ? "FormationOriginal/e_imp_grenade_n" : "FormationOriginal/e_imp_bsnake_n";
                case ImpactStyle.Magic:
                    return heavy ? "FormationOriginal/e_imp_magic_longmen" : "FormationOriginal/e_imp_magic_n";
                case ImpactStyle.Shield:
                    return heavy ? "FormationOriginal/e_imp_mace_h" : "FormationOriginal/e_imp_blunt_n";
                case ImpactStyle.Bolt:
                    return heavy ? "FormationOriginal/e_imp_dmbullet_n" : "FormationOriginal/e_imp_arrow_n";
                default:
                    return heavy ? "FormationOriginal/e_imp_blkswd_h" : "FormationOriginal/e_imp_mediumsword";
            }
        }

        static FormationOriginalSample ChooseFormationOriginalSample(FormationOriginalCue cue, uint salt)
        {
            if (cue.choices is not { Length: > 0 }) return cue;
            float total = 0;
            foreach (var choice in cue.choices) total += Mathf.Max(0, choice.weight);
            // Each board action chooses once, even if live and recorder revisit its time window.
            float pick = (unchecked(salt * 0x9E3779B9u) >> 8) / 16777216f * total;
            foreach (var choice in cue.choices)
            {
                pick -= Mathf.Max(0, choice.weight);
                if (pick < 0) return choice;
            }
            return null;
        }

        // Both the live mixer and the fixed-step video tool consume the same real
        // presentation actions and resolved contacts, including multihit timing.
        internal void CollectFormationAudio(double after, double through, List<FormationAudioCue> destination, bool includeSnowBoss = false)
        {
            if (!ActiveFeedbackInBattle || after >= through) return;
            WarmFormationCombatAudio(string.Empty);
            if (!PvpCombatViewActive && includeSnowBoss) CollectShowcaseSnowBossAudio(after, through, destination);
            double earliestAnchor = after - formationMaxCueDelay;
            foreach (var action in ActiveFeedbackActions)
            {
                if (action.At > through || Math.Max(action.LaunchedAt, action.At) < earliestAnchor) continue;
                var actor = FormationFeedbackActor(action.ActorId);
                if (actor == null || actor is FormationDefender { IsSnowBoss: true }) continue;
                int actorTalCost = actor.ArtId == "TALULAH_TRIAL" ? ActorTalulahCost(actor) : 0;
                if (!action.ProjectileOnly)
                    AddFormationOriginalAudio(destination, FindFormationOriginalCue(actor.ArtId,
                        action.Skill ? "skillStart" : "attackStart", action.Animation, -1, action.NativePhase, talulahCost: actorTalCost),
                        action.At, after, through, actor.Id, action.Sequence, action.Skill ? 3 : 1);
                if (action.Cancelled) continue;
                var release = FindFormationOriginalCue(actor.ArtId, action.Skill ? "skillRelease" : "attackRelease",
                    action.Animation, action.ProjectileOnly ? action.ProjectileIndex : -1, action.NativePhase, talulahCost: actorTalCost);
                if (release != null && (!action.ProjectileOnly || !release.parentOnly))
                    AddFormationOriginalAudio(destination, release, action.LaunchedAt, after, through, actor.Id,
                        action.Sequence, action.Skill ? 3 : 2);
            }

            if (!PvpCombatViewActive && Model != null)
            foreach (var guard in Model.Defenders)
            {
                if (guard.ArtId != "D28") continue;
                var pieces = Model.GuardChessPieces(guard);
                var start = FindFormationOriginalCue(guard.ArtId, "skillRelease", "chess_hit", 0);
                var contact = FindFormationOriginalCue(guard.ArtId, "skillHit", "chess_hit", 0);
                for (int index = 0; index < pieces.Length; index++)
                {
                    var stone = pieces[index];
                    if (stone.Kind != "chess_hit") continue;
                    int cueId = unchecked((int)Math.Round(stone.ImpactAt * 40) * pieces.Length + index);
                    AddFormationOriginalAudio(destination, start, stone.ImpactAt, after, through, guard.Id, cueId, 3);
                    AddFormationOriginalAudio(destination, contact, stone.ImpactAt, after, through, guard.Id, cueId, 3);
                }
            }

            foreach (var hit in ActiveFeedbackHits)
            {
                if (hit.At > through || hit.At < earliestAnchor || !IsAudibleFormationHit(hit)) continue;
                var actor = FormationFeedbackActor(hit.FromId);
                if (actor is FormationDefender { IsSnowBoss: true } &&
                    (includeSnowBoss ? SnowBossContactCue(hit) is string key && snowBossEffectClips.ContainsKey(key) : HasSnowBossImpactAudio(hit))) continue;
                string artId = hit.SourceArtId ?? actor?.ArtId;
                int hitTalCost = artId == "TALULAH_TRIAL" ? ActorTalulahCost(actor) : 0;
                var cue = (hit.Amount > 0 || hit.Absorbed) && !hit.Secondary && hit.Action != null
                    ? FindFormationOriginalCue(artId, hit.Skill ? "skillHit" : "attackHit", hit.Action.Animation,
                        hit.ImpactIndex, hit.Action.NativePhase, hit.Heal, talulahCost: hitTalCost)
                    : null;
                int tier = FormationImpactTier(hit);
                // Dynamic loudness & pitch hierarchy: quiet routine pokes, weighty heavy skills & kills
                float tierGain = tier >= 3 ? 1.45f : tier >= 2 ? 1.32f : tier == 1 ? 0.92f : 0.65f;
                float tierPitch = tier >= 2 && !hit.Killed ? 0.94f : 1.0f;
                int priority = hit.Killed ? 5 : hit.Absorbed || tier >= 2 ? 4 : hit.Skill ? 3 : 2;
                if (cue != null)
                {
                    AddFormationOriginalAudio(destination, cue, hit.At, after, through, hit.FromId,
                        hit.Action.Sequence, priority, tierGain, tierPitch);
                }
                else if (!hit.Heal && hit.Amount > 0 && FormationAudioInWindow(hit.At, after, through))
                {
                    // Fallback real Arknights impact clip so no strike or burst ever lands silently!
                    string fbRes = ResolveFallbackImpactResource(hit, tier);
                    WarmFormationOriginalClip(fbRes);
                    if (formationOriginalClips.TryGetValue(fbRes, out var fbClip) && fbClip != null)
                    {
                        uint salt = unchecked((uint)(hit.FromId * 1013904223 + hit.ToId * 1664525 + (int)(hit.At * 100)));
                        float pitchJitter = Mathf.Lerp(0.93f, 1.08f, (salt & 0xFF) / 255f) * tierPitch;
                        float vol = Mathf.Clamp01(FormationAudioVolume * 0.85f * tierGain);
                        AddFormationAudio(destination, new FormationAudioCue(hit.At, hit.FromId, fbClip,
                            vol, Mathf.Clamp(pitchJitter, 0.5f, 1.6f), priority, fbRes, 3, true,
                            hit.Action?.Sequence ?? (int)(hit.At * 40), fbRes));
                    }
                }
                if (hit.Killed)
                {
                    var victim = FormationFeedbackActor(hit.ToId);
                    var deathCue = FindFormationOriginalCue(victim?.ArtId, "death", null, -1);
                    if (deathCue != null)
                    {
                        AddFormationOriginalAudio(destination, deathCue,
                            hit.At, after, through, hit.ToId, hit.Action?.Sequence ?? (int)(hit.At * 40), 4, 1.25f);
                    }
                    else if (hit.IsOutgoingDamage && FormationAudioInWindow(hit.At, after, through))
                    {
                        // Crisp kill-confirm accent when taking down a defender!
                        const string killRes = "FormationOriginal/e_imp_blkswd_h";
                        WarmFormationOriginalClip(killRes);
                        if (formationOriginalClips.TryGetValue(killRes, out var killClip) && killClip != null)
                            AddFormationAudio(destination, new FormationAudioCue(hit.At, hit.ToId, killClip,
                                Mathf.Clamp01(FormationAudioVolume * 1.42f), 1.18f, 5, "kill-confirm", 2, true,
                                hit.Action?.Sequence ?? (int)(hit.At * 40), "kill-confirm"));
                    }
                }
            }
            destination.Sort((first, second) =>
            {
                int time = first.At.CompareTo(second.At);
                return time != 0 ? time : second.Priority.CompareTo(first.Priority);
            });
        }

        // Preserve individual combat events for simulation and cue inspection. Only collapse
        // identical samples in the final 2D mix, before they compete for a voice. Three copies
        // of the same waveform at the same pitch and sample offset otherwise add almost 10 dB.
        static void CoalesceIdenticalWaveforms(List<FormationAudioCue> frame)
        {
            for (int i = frame.Count - 1; i > 0; i--)
            {
                var cue = frame[i];
                for (int j = i - 1; j >= 0; j--)
                {
                    var prior = frame[j];
                    if (cue.At - prior.At > .0001) break; // Collected in time, then priority order.
                    if (cue.Clip != prior.Clip || cue.Pitch != prior.Pitch ||
                        cue.Gain != prior.Gain || cue.Priority != prior.Priority) continue;
                    frame.RemoveAt(i);
                    break;
                }
            }
        }

        void UpdateFormationSounds()
        {
            bool pvp = PvpCombatViewActive && pvpSession?.ActiveBattle != null;
            bool preparing = !ActiveFeedbackInBattle;
            double now = ActiveFeedbackClock;
            bool paused = ActiveFeedbackPaused;
            if (!pvp && formationAudioModel != Model || preparing || lastSoundAt > now)
            {
                if (formationAudioModel != null || pvp)
                    foreach (var source in formationCombatVoices) if (source != null) source.Stop();
                formationAudioModel = preparing || pvp ? null : Model;
                formationAudioPaused = false;
                lastSoundAt = -10;
                prioritySoundUntil = 0;
                combatBed = combatHeadroom = 1;
                if (preparing) return;
            }
            if (formationAudioPaused != paused)
            {
                formationAudioPaused = paused;
                foreach (var source in formationCombatVoices)
                {
                    if (source == null) continue;
                    if (formationAudioPaused) source.Pause(); else source.UnPause();
                }
            }
            foreach (var source in formationCombatVoices) if (source != null) source.mute = !soundEnabled;
            if (paused) return;
            if (soundEnabled)
            {
                formationAudioFrame.Clear();
                CollectFormationAudio(Math.Max(lastSoundAt, now - .22), now, formationAudioFrame);
                if (!pvp)
                {
                    CoalesceIdenticalWaveforms(formationAudioFrame);
                    foreach (var cue in formationAudioFrame)
                        if (cue.Priority >= 3) prioritySoundUntil = Math.Max(prioritySoundUntil, cue.At + (cue.Priority >= 5 ? .36 : .22));
                    float target = now < prioritySoundUntil ? .48f : 1;
                    float elapsed = (float)Math.Min(.12, Math.Max(0, now - lastSoundAt));
                    combatBed = Mathf.MoveTowards(combatBed, target, elapsed * (target < combatBed ? 15 : 3));
                    // Leave room for a whole volley before starting the new voices. A single
                    // character still plays at the approved mix, with a gentler release after a burst.
                    int concurrent = formationAudioFrame.Count;
                    foreach (var voice in formationCombatVoices)
                        if (voice != null && voice.isPlaying) ++concurrent;
                    float ceiling = Mathf.Lerp(1, .78f, Mathf.InverseLerp(8, 15, concurrent));
                    combatHeadroom = Mathf.MoveTowards(combatHeadroom, ceiling,
                        elapsed * (ceiling < combatHeadroom ? 8 : .75f));
                    for (int j = 0; j < formationCombatVoices.Length; j++)
                    {
                        var voice = formationCombatVoices[j];
                        if (voice != null && voice.isPlaying) voice.volume = CombatVoiceGain(formationPlayingCues[j]);
                    }
                }
                foreach (var cue in formationAudioFrame) PlayFormationAudioCue(cue);
            }
            lastSoundAt = now;
        }

        float CombatVoiceGain(FormationAudioCue cue) =>
            PvpCombatViewActive ? cue.Gain : cue.Gain * combatHeadroom * (cue.Priority >= 3 ? 1 : combatBed);

        void PlayFormationAudioCue(FormationAudioCue cue)
        {
            // Coalesce only identical low-priority transients. Skill starts, releases and
            // deaths retain their source timing and voice-bank limits.
            if (!PvpCombatViewActive && cue.Priority <= 2)
                for (int i = 0; i < formationCombatVoices.Length; i++)
                    if (formationCombatVoices[i] != null && formationCombatVoices[i].isPlaying &&
                        formationPlayingCues[i].Clip == cue.Clip && Math.Abs(cue.At - formationPlayingCues[i].At) < .045) return;
            int chosen = -1;
            if (cue.MaxSoundAllowed > 0)
            {
                int count = 0, oldest = -1;
                for (int i = 0; i < formationCombatVoices.Length; i++)
                {
                    var voice = formationCombatVoices[i];
                    if (voice == null || !voice.isPlaying || !cue.SharesVoiceLimitWith(formationPlayingCues[i])) continue;
                    count++;
                    if (oldest < 0 || formationPlayingCues[i].At < formationPlayingCues[oldest].At) oldest = i;
                }
                if (count >= cue.MaxSoundAllowed)
                {
                    if (!cue.PopOldest) return;
                    chosen = oldest;
                }
            }
            int lowest = -1;
            for (int i = 0; chosen < 0 && i < formationCombatVoices.Length; i++)
            {
                var voice = formationCombatVoices[i];
                if (voice == null || !voice.isPlaying) { chosen = i; break; }
                if (lowest < 0 || formationPlayingCues[i].Priority < formationPlayingCues[lowest].Priority)
                    lowest = i;
            }
            if (chosen < 0)
            {
                if (lowest < 0 || formationPlayingCues[lowest].Priority >= cue.Priority) return;
                chosen = lowest;
            }
            var source = formationCombatVoices[chosen];
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                formationCombatVoices[chosen] = source;
            }
            source.Stop();
            source.clip = cue.Clip;
            source.volume = CombatVoiceGain(cue);
            source.pitch = cue.Pitch;
            source.mute = !soundEnabled;
            formationPlayingCues[chosen] = cue;
            source.Play();
        }
    }
}
