using UnityEngine;
using EmotionsGame.Save;

namespace EmotionsGame.Audio
{
    [DisallowMultipleComponent]
    public sealed class MusicService : MonoBehaviour
    {
        public static MusicService Instance { get; private set; }

        private AudioSource source;
        private float volume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            source = GetComponent<AudioSource>();
            volume = Mathf.Clamp01(SaveService.Data.musicVolume);
            ApplyVolume();
        }

        public void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            ApplyVolume();
        }

        public void SetMasterVolume(float value)
        {
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            if (source != null)
            {
                source.volume = volume * Mathf.Clamp01(SaveService.Data.masterVolume);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
