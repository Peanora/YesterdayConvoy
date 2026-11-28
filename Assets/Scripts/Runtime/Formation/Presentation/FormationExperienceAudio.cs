using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        AudioSource formationExperiencePurchaseAudio;
        AudioSource formationExperienceLevelAudio;

        void PlayFormationExperiencePurchaseAudio() =>
            PlayFormationUiAudio(ref formationExperiencePurchaseAudio, "formation-experience-purchase");

        void PlayFormationExperienceLevelAudio() =>
            PlayFormationUiAudio(ref formationExperienceLevelAudio, "formation-experience-level");

        void PlayFormationUiAudio(ref AudioSource source, string resource)
        {
            if (!soundEnabled) return;
            if (source == null)
            {
                var clip = Resources.Load<AudioClip>(resource);
                if (clip == null) return;
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                source.clip = clip;
            }

            // Restart only this cue so other UI sounds can finish.
            source.Stop();
            source.Play();
        }

        void StopFormationExperienceAudio()
        {
            if (formationExperiencePurchaseAudio != null) formationExperiencePurchaseAudio.Stop();
            if (formationExperienceLevelAudio != null) formationExperienceLevelAudio.Stop();
        }
    }
}
