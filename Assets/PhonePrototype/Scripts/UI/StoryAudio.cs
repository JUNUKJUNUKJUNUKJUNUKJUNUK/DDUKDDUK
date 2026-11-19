using System.Collections.Generic;
using UnityEngine;

namespace TteokBangatgan.Phone
{
    public sealed class StoryAudio : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource music;
        AudioSource effects;
        float musicVolume = .36f;
        float effectsVolume = .58f;

        public void SetLevels(PhoneState state)
        {
            musicVolume = state.MasterVolume * state.MusicVolume;
            effectsVolume = state.MasterVolume * state.EffectsVolume;
            if (music != null) music.volume = musicVolume;
            if (effects != null) effects.volume = effectsVolume;
        }

        public void SetMusic(string cue, bool enabled)
        {
            if (!Application.isPlaying) return;
            var clip = enabled ? Load(cue) : null;
            if (music == null && clip == null) return;
            if (music == null)
            {
                music = CreateSource(musicVolume);
                music.loop = true;
            }
            if (music.clip == clip) return;
            music.Stop();
            music.clip = clip;
            if (clip != null) music.Play();
        }

        public void PlayEffect(string cue, bool enabled)
        {
            if (!Application.isPlaying || !enabled) return;
            var clip = Load(cue);
            if (clip == null) return;
            if (effects == null) effects = CreateSource(effectsVolume);
            effects.PlayOneShot(clip);
        }

        public void StopEffects()
        {
            if (effects != null) effects.Stop();
        }

        AudioClip Load(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return null;
            if (!clips.TryGetValue(cue, out var clip))
            {
                clip = Resources.Load<AudioClip>("Story/Audio/" + cue);
                clips.Add(cue, clip);
            }
            return clip;
        }

        AudioSource CreateSource(float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }
    }
}
