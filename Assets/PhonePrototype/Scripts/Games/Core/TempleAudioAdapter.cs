using System;
using System.Collections.Generic;
using UnityEngine;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// TempleOS PC 스피커 사각파 오디오 + Play() 음악 시퀀서 어댑터.
    /// Kernel/KMisc.HC (Ona2Freq, Snd) 및 Adam/Snd/ASnd.HC (Note2Ona, Play, tempo=2.5, stacatto=0.9) 원본 공식을 그대로 구현한다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class TempleAudioAdapter : MonoBehaviour
    {
        static readonly int[] NoteMap = { 0, 2, 3, 5, 7, 8, 10 }; // A,B,C,D,E,F,G

        struct NoteEvent
        {
            public int Ona;
            public double OnSeconds;
            public double OffSeconds;
        }

        readonly List<NoteEvent> _song = new List<NoteEvent>();
        int _songIndex;
        double _songTimer;
        bool _songInRest;
        bool _songSuspended = true;

        int _overrideOna;
        volatile float _activeFreq;
        volatile float _gain;
        double _phase;
        int _sampleRate = 48000;

        public bool Muted { get; set; }
        public float Volume { get; set; } = 0.25f;

        void Awake()
        {
            _sampleRate = Math.Max(8000, AudioSettings.outputSampleRate);
            var src = GetComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 1f;
            if (Application.isPlaying)
                src.Play();
        }

        /// <summary>Kernel/KMisc.HC Ona2Freq(ona): ona=60 -> 440.0Hz.</summary>
        public static double Ona2Freq(int ona)
        {
            if (ona <= 0) return 0.0;
            return (440.0 / 32.0) * Math.Pow(2.0, ona / 12.0);
        }

        /// <summary>Adam/Snd/ASnd.HC Note2Ona(note, octave): Mid C is ona=51, note=3, octave=4.</summary>
        public static int Note2Ona(int note, int octave)
        {
            return note < 3 ? (octave + 1) * 12 + note : octave * 12 + note;
        }

        /// <summary>
        /// Adam/Snd/ASnd.HC Play(st) MML 문자열을 노트 이벤트 시퀀스로 파싱한다.
        /// 기본 설정: octave=4, note_len=1.0, tempo=2.5, stacatto_factor=0.9.
        /// </summary>
        public void LoadLoopingSong(string mml, double tempo = 2.5, double staccatoFactor = 0.9)
        {
            _song.Clear();
            _songIndex = 0;
            _songTimer = 0.0;
            _songInRest = false;

            int octave = 4;
            double noteLen = 1.0;
            int i = 0;
            while (i < mml.Length)
            {
                bool tie = false;
                while (i < mml.Length)
                {
                    int prev = i;
                    char c = mml[i];
                    if (c == '(')
                    {
                        tie = true;
                        i++;
                    }
                    else if (c == 'M')
                    {
                        i++;
                        while (i < mml.Length && ((mml[i] >= '0' && mml[i] <= '9') || mml[i] == '/')) i++;
                    }
                    else if (c >= '0' && c <= '9')
                    {
                        octave = c - '0';
                        i++;
                    }
                    else if (c == 'w') { noteLen = 4.0; i++; }
                    else if (c == 'h') { noteLen = 2.0; i++; }
                    else if (c == 'q') { noteLen = 1.0; i++; }
                    else if (c == 'e') { noteLen = 0.5; i++; }
                    else if (c == 's') { noteLen = 0.25; i++; }
                    else if (c == 't') { noteLen = 2.0 * noteLen / 3.0; i++; }
                    else if (c == '.') { noteLen = 1.5 * noteLen; i++; }

                    if (i == prev) break;
                }

                if (i >= mml.Length) break;
                int raw = mml[i++] - 'A';
                int ona = 0;
                if (raw >= 0 && raw < 7)
                {
                    int note = NoteMap[raw];
                    int oct = octave;
                    if (i < mml.Length && mml[i] == 'b')
                    {
                        note--;
                        if (note == 2) oct--;
                        i++;
                    }
                    else if (i < mml.Length && mml[i] == '#')
                    {
                        note++;
                        if (note == 3) oct++;
                        i++;
                    }
                    ona = Note2Ona(note, oct);
                }

                double dur = noteLen / tempo;
                double onSec = tie ? dur : dur * staccatoFactor;
                double offSec = tie ? 0.0 : dur * (1.0 - staccatoFactor);
                _song.Add(new NoteEvent { Ona = ona, OnSeconds = onSec, OffSeconds = offSec });
            }
        }

        public void SetSongSuspended(bool suspended)
        {
            _songSuspended = suspended;
            if (!suspended)
            {
                _overrideOna = 0;
                ApplyCurrentTone();
            }
        }

        /// <summary>TempleOS Snd(ona). ona=0이면 무음.</summary>
        public void Snd(int ona = 0)
        {
            _overrideOna = ona;
            ApplyCurrentTone();
        }

        public void ResetSong()
        {
            _songIndex = 0;
            _songTimer = 0.0;
            _songInRest = false;
            _overrideOna = 0;
            ApplyCurrentTone();
        }

        public void StopAll()
        {
            _songSuspended = true;
            _overrideOna = 0;
            _activeFreq = 0f;
            _gain = 0f;
        }

        public void Tick(double dt)
        {
            if (!_songSuspended && _song.Count > 0)
            {
                _songTimer += dt;
                int guard = 0;
                while (guard++ < 16)
                {
                    var ev = _song[_songIndex];
                    double target = _songInRest ? ev.OffSeconds : ev.OnSeconds;
                    if (_songTimer < target) break;
                    _songTimer -= target;
                    if (!_songInRest && ev.OffSeconds > 0.0)
                    {
                        _songInRest = true;
                    }
                    else
                    {
                        _songInRest = false;
                        _songIndex = (_songIndex + 1) % _song.Count;
                    }
                }
            }
            ApplyCurrentTone();
        }

        void ApplyCurrentTone()
        {
            if (Muted || Volume <= 0.0001f)
            {
                _activeFreq = 0f;
                _gain = 0f;
                return;
            }

            int ona = 0;
            if (_overrideOna > 0)
            {
                ona = _overrideOna;
            }
            else if (!_songSuspended && _song.Count > 0 && !_songInRest)
            {
                ona = _song[_songIndex].Ona;
            }

            _activeFreq = ona > 0 ? (float)Ona2Freq(ona) : 0f;
            _gain = ona > 0 ? Mathf.Clamp(Volume, 0f, 0.35f) : 0f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float freq = _activeFreq;
            float gain = _gain;
            if (freq <= 0f || gain <= 0f)
            {
                Array.Clear(data, 0, data.Length);
                return;
            }

            double phaseInc = freq / _sampleRate;
            int frames = data.Length / channels;
            for (int f = 0; f < frames; f++)
            {
                _phase += phaseInc;
                if (_phase >= 1.0) _phase -= 1.0;
                float sample = _phase < 0.5 ? gain : -gain;
                int idx = f * channels;
                for (int c = 0; c < channels; c++)
                    data[idx + c] = sample;
            }
        }
    }
}
