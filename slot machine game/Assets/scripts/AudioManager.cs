using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Plays every sound in the game. Other scripts just call PlayWin(), PlayReelStop(), etc.
    /// and never touch AudioSources or clips directly.
    /// The two AudioSources are created automatically, so you only need to assign the clips.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Clips")]
        [SerializeField] private AudioClip leverClip;
        [SerializeField] private AudioClip spinLoopClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip bigWinClip;
        [SerializeField] private AudioClip loseClip;
        [SerializeField] private AudioClip clickClip;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float spinLoopVolume = 0.35f;

        private AudioSource sfxSource;   // short one-shot sounds
        private AudioSource loopSource;  // the looping "reels are spinning" sound

        private void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.playOnAwake = false;
            loopSource.loop = true;
            loopSource.volume = spinLoopVolume;
        }

        public void PlayLever() => PlayOneShot(leverClip);
        public void PlayReelStop() => PlayOneShot(reelStopClip);
        public void PlayWin() => PlayOneShot(winClip);
        public void PlayBigWin() => PlayOneShot(bigWinClip);
        public void PlayLose() => PlayOneShot(loseClip);
        public void PlayClick() => PlayOneShot(clickClip);

        public void StartSpinLoop()
        {
            if (spinLoopClip == null) return;

            loopSource.clip = spinLoopClip;
            loopSource.Play();
        }

        public void StopSpinLoop()
        {
            loopSource.Stop();
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (clip != null)
            {
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }
    }
}
