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
        AudioSource voice;
        string voiceKey;
        float voiceVolume = 1f;

        /// <summary>대사 음성 클립 폴더(Resources 기준).</summary>
        public const string VoiceFolder = "Story/Voice/";

        public void SetLevels(PhoneState state)
        {
            musicVolume = state.MasterVolume * state.MusicVolume;
            effectsVolume = state.MasterVolume * state.EffectsVolume;
            voiceVolume = state.MasterVolume;   // 음성 전용 음량 설정은 아직 없어 마스터 음량만 따른다.
            if (music != null) music.volume = musicVolume;
            if (effects != null) effects.volume = effectsVolume;
            if (voice != null) voice.volume = voiceVolume;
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
            StopVoice();
        }

        /// <summary>
        /// 대사 음성을 재생한다. Resources/Story/Voice/&lt;key&gt; 클립이 없으면 아무 소리 없이 넘어간다.
        /// 같은 대사로 화면을 다시 그릴 때는 처음부터 다시 틀지 않는다. 규칙은 Docs/VOICE_NAMING.md.
        /// </summary>
        public void PlayVoice(string key, bool enabled)
        {
            if (!Application.isPlaying) return;
            if (!enabled || string.IsNullOrEmpty(key)) { StopVoice(); return; }
            if (key == voiceKey) return;
            StopVoice();
            voiceKey = key;
            var clip = Load(VoiceFolder + key);
            if (clip == null) return;
            if (voice == null) voice = CreateSource(voiceVolume);
            voice.clip = clip;
            voice.Play();
        }

        public void StopVoice()
        {
            voiceKey = null;
            if (voice != null) voice.Stop();
        }

        AudioClip Load(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return null;
            if (!clips.TryGetValue(cue, out var clip))
            {
                // 음성은 폴더째 지정해서 넘어오고, 그 밖의 효과음·배경음은 Story/Audio 아래에서 찾는다.
                clip = Resources.Load<AudioClip>(cue.StartsWith(VoiceFolder) ? cue : "Story/Audio/" + cue);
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
