using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>
    /// Starts the ending music at the moment Nelar arrives back at the barangay, not when the hub scene loads.
    ///
    /// StoryDirector adds this component to itself and calls <see cref="Fire"/> as the homecoming cutscene places Nelar
    /// at the Halo-Halo shop, and <see cref="Finish"/> when the cutscene and credits are over. It can also be put on any
    /// trigger collider in the hub with <see cref="fireOnPlayerEnter"/> on, to fire when the player walks in.
    ///
    /// Fire: whatever is still audible fades out, then "Halo Halo Song" restarts from the beginning (fade-in
    /// <see cref="fadeIn"/> s, full music volume, looping). Until Finish the phone can't play music and the K/N/B keys
    /// do nothing. Finish: the song fades out over <see cref="fadeOut"/> s and the normal theme returns afterwards.
    /// </summary>
    public class EndingMusicTrigger : MonoBehaviour
    {
        [Tooltip("Seconds for Halo Halo Song to fade in when the ending starts.")]
        public float fadeIn = 0.5f;
        [Tooltip("Seconds to fade out when the ending and credits are over.")]
        public float fadeOut = 2f;
        [Tooltip("Also fire when the hub player enters this object's trigger collider.")]
        public bool fireOnPlayerEnter;

        bool fired;

        /// <summary>True between Fire and Finish.</summary>
        public bool Fired => fired;

        public void Fire()
        {
            if (fired) return;
            fired = true;
            MusicManager.BeginEnding(fadeIn);
        }

        public void Finish()
        {
            if (!fired) return;
            fired = false;
            MusicManager.EndEnding(fadeOut);
        }

        void OnTriggerEnter(Collider other)
        {
            if (fireOnPlayerEnter && other.GetComponentInParent<HubPlayer>()) Fire();
        }
    }
}
