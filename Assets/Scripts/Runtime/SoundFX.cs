using UnityEngine;

namespace ConnectFour.Runtime
{
    /// <summary>
    /// Procedural minimalist sound synthesizer using AudioClip.Create.
    /// Produces crisp tactile clicks, disc drop thuds, and gentle outcome chimes without external audio files.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundFX : MonoBehaviour
    {
        private const int SampleRate = 44100;

        private AudioSource _source;
        private AudioClip _hoverClip;
        private AudioClip _uiClickClip;
        private AudioClip _dropWhooshClip;
        private AudioClip _humanImpactClip;
        private AudioClip _aiImpactClip;
        private AudioClip _bounceTapClip;
        private AudioClip _winClip;
        private AudioClip _loseClip;
        private AudioClip _drawClip;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            _hoverClip = BuildToneClip("sfx_hover", 0.018f, t =>
            {
                float env = Mathf.Exp(-t * 210f);
                return Mathf.Sin(2f * Mathf.PI * 980f * t) * env * 0.22f;
            });

            _uiClickClip = BuildToneClip("sfx_click", 0.025f, t =>
            {
                float env = Mathf.Exp(-t * 160f);
                return (Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.3f) * env * 0.28f;
            });

            _dropWhooshClip = BuildToneClip("sfx_whoosh", 0.07f, t =>
            {
                float norm = t / 0.07f;
                float freq = Mathf.Lerp(520f, 240f, norm);
                float env = Mathf.Sin(Mathf.PI * norm) * Mathf.Exp(-t * 20f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.16f;
            });

            _humanImpactClip = BuildToneClip("sfx_human_impact", 0.095f, t =>
            {
                float env = Mathf.Exp(-t * 48f);
                float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 115f, Mathf.Min(1f, t * 25f)) * t);
                float wood = Mathf.Sin(2f * Mathf.PI * 440f * t) * Mathf.Exp(-t * 110f);
                return (body * 0.75f + wood * 0.35f) * env * 0.55f;
            });

            _aiImpactClip = BuildToneClip("sfx_ai_impact", 0.105f, t =>
            {
                float env = Mathf.Exp(-t * 44f);
                float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(255f, 145f, Mathf.Min(1f, t * 25f)) * t);
                float chime = Mathf.Sin(2f * Mathf.PI * 587.33f * t) * Mathf.Exp(-t * 70f);
                return (body * 0.65f + chime * 0.40f) * env * 0.50f;
            });

            _bounceTapClip = BuildToneClip("sfx_bounce", 0.045f, t =>
            {
                float env = Mathf.Exp(-t * 95f);
                return Mathf.Sin(2f * Mathf.PI * 310f * t) * env * 0.25f;
            });

            _winClip = BuildArpeggioClip("sfx_win", new[] { 523.25f, 659.25f, 783.99f, 1174.66f }, 0.085f, 0.55f, 0.38f);
            _loseClip = BuildArpeggioClip("sfx_lose", new[] { 440.00f, 369.99f, 293.66f }, 0.11f, 0.45f, 0.30f);
            _drawClip = BuildArpeggioClip("sfx_draw", new[] { 440.00f, 523.25f }, 0.12f, 0.38f, 0.28f);
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (_source != null)
            {
                _source.mute = muted;
            }
        }

        public void PlayHover()
        {
            Play(_hoverClip, 0.35f, Random.Range(0.97f, 1.03f));
        }

        public void PlayUIClick()
        {
            Play(_uiClickClip, 0.55f, 1f);
        }

        public void PlayDropWhoosh()
        {
            Play(_dropWhooshClip, 0.45f, Random.Range(0.96f, 1.04f));
        }

        public void PlayDiscLand(int row, bool isAI)
        {
            float pitch = 0.94f + row * 0.025f;
            Play(isAI ? _aiImpactClip : _humanImpactClip, 0.72f, pitch);
        }

        public void PlayBounceTap(int row)
        {
            float pitch = 0.96f + row * 0.025f;
            Play(_bounceTapClip, 0.36f, pitch);
        }

        public void PlayWin()
        {
            Play(_winClip, 0.65f, 1f);
        }

        public void PlayLose()
        {
            Play(_loseClip, 0.58f, 1f);
        }

        public void PlayDraw()
        {
            Play(_drawClip, 0.55f, 1f);
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (IsMuted || _source == null || clip == null)
            {
                return;
            }

            _source.pitch = pitch;
            _source.PlayOneShot(clip, volume);
        }

        private static AudioClip BuildToneClip(string name, float duration, System.Func<float, float> sampleFunc)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = Mathf.Clamp(sampleFunc(t), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildArpeggioClip(string name, float[] freqs, float stepSec, float tailSec, float volume)
        {
            float totalDuration = (freqs.Length - 1) * stepSec + tailSec;
            int count = Mathf.Max(1, Mathf.RoundToInt(totalDuration * SampleRate));
            float[] data = new float[count];

            for (int n = 0; n < freqs.Length; n++)
            {
                float start = n * stepSec;
                float freq = freqs[n];
                int startSample = Mathf.RoundToInt(start * SampleRate);

                for (int i = startSample; i < count; i++)
                {
                    float localT = (float)(i - startSample) / SampleRate;
                    float attack = Mathf.Min(1f, localT / 0.012f);
                    float decay = Mathf.Exp(-localT * 7.5f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * localT) * 0.8f
                                 + Mathf.Sin(2f * Mathf.PI * freq * 2f * localT) * 0.2f;
                    data[i] += wave * attack * decay * volume;
                }
            }

            for (int i = 0; i < count; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
