using UnityEngine;

namespace FantasyGame.Settings
{
    /// <summary>
    /// Makes an AudioSource follow the Music or Sound Effects volume setting. Add it next to the AudioSource.
    /// (Not needed if you route your sources through the Audio Mixer set on the SettingsManager.)
    /// The source's own volume is kept as its maximum.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioVolume : MonoBehaviour
    {
        public enum Channel { Music, SoundEffects }

        public Channel channel = Channel.SoundEffects;

        AudioSource source;
        float baseVolume;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
        }

        void OnEnable()
        {
            SettingsManager.Changed += Apply;
            Apply();
        }

        void OnDisable() => SettingsManager.Changed -= Apply;

        void Apply()
        {
            var s = SettingsManager.Current;
            source.volume = baseVolume * (channel == Channel.Music ? s.musicVolume : s.sfxVolume);
        }
    }
}
