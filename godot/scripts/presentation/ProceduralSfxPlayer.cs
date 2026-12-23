using System;
using Ginga.Core;
using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Gera em memória os 5 SFX provisórios do Vertical Slice (PCM 16-bit mono):
    /// toque ruim, toque bom, toque perfeito, apito de ponto/saque e impacto de Shark Attack Meteoro.
    /// Zero dependência de assets binários externos durante o protótipo greybox.
    /// </summary>
    public partial class ProceduralSfxPlayer : Node
    {
        private const int SampleRate = 22050;

        private AudioStreamPlayer _player;
        private AudioStreamWav _sfxPoor;
        private AudioStreamWav _sfxGood;
        private AudioStreamWav _sfxPerfect;
        private AudioStreamWav _sfxWhistle;
        private AudioStreamWav _sfxMeteor;

        public override void _Ready()
        {
            _player = new AudioStreamPlayer { Name = "SfxPlayer", VolumeDb = -4.0f };
            AddChild(_player);

            _sfxPoor = GenerateTone(freqStart: 190f, freqEnd: 130f, durationS: 0.11f, noiseMix: 0.25f);
            _sfxGood = GenerateTone(freqStart: 420f, freqEnd: 520f, durationS: 0.12f, noiseMix: 0.08f);
            _sfxPerfect = GenerateChord(587.33f, 880.0f, durationS: 0.19f); // D5 + A5 brilhante
            _sfxWhistle = GenerateTone(freqStart: 2450f, freqEnd: 2620f, durationS: 0.24f, noiseMix: 0.04f);
            _sfxMeteor = GenerateTone(freqStart: 145f, freqEnd: 48f, durationS: 0.34f, noiseMix: 0.45f);
        }

        public void PlayTouch(TimingGrade grade)
        {
            switch (grade)
            {
                case TimingGrade.Perfect: Play(_sfxPerfect); break;
                case TimingGrade.Good: Play(_sfxGood); break;
                case TimingGrade.Poor: Play(_sfxPoor); break;
            }
        }

        public void PlayWhistle() => Play(_sfxWhistle);
        public void PlayMeteorImpact() => Play(_sfxMeteor);

        private void Play(AudioStreamWav clip)
        {
            if (_player == null || clip == null)
                return;
            _player.Stream = clip;
            _player.Play();
        }

        private static AudioStreamWav GenerateTone(float freqStart, float freqEnd, float durationS, float noiseMix)
        {
            int count = Math.Max(1, (int)(SampleRate * durationS));
            byte[] data = new byte[count * 2];
            double phase = 0.0;
            uint rng = 0x12345678;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = (1f - t) * MathF.Min(1f, i / 120f);
                float freq = freqStart + (freqEnd - freqStart) * t;
                phase += (2.0 * Math.PI * freq) / SampleRate;

                rng = rng * 1664525u + 1013904223u;
                float noise = ((rng >> 16) / 32768f) - 1f;
                float sample = (MathF.Sin((float)phase) * (1f - noiseMix) + noise * noiseMix) * env * 0.75f;

                short pcm = (short)Math.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
                data[i * 2] = (byte)(pcm & 0xFF);
                data[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
            }

            return new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = SampleRate,
                Stereo = false,
                Data = data
            };
        }

        private static AudioStreamWav GenerateChord(float f1, float f2, float durationS)
        {
            int count = Math.Max(1, (int)(SampleRate * durationS));
            byte[] data = new byte[count * 2];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = (1f - t) * (1f - t * 0.35f) * MathF.Min(1f, i / 80f);
                float s1 = MathF.Sin((float)(2.0 * Math.PI * f1 * i / SampleRate));
                float s2 = MathF.Sin((float)(2.0 * Math.PI * f2 * i / SampleRate));
                float sample = (s1 * 0.55f + s2 * 0.45f) * env * 0.75f;

                short pcm = (short)Math.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
                data[i * 2] = (byte)(pcm & 0xFF);
                data[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
            }

            return new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = SampleRate,
                Stereo = false,
                Data = data
            };
        }
    }
}
