using UnityEngine;

namespace FragmentRPG
{
    /// <summary>
    /// 외부 음원 파일 없이도 코드로 맑은 오르골·피아노 톤의 효과음을 실시간 합성하여 재생하는 사운드 매니저.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioClip clipCluePickup;
        private AudioClip clipSlotRestored;
        private AudioClip clipPuzzleSuccess;
        private AudioClip clipPuzzleFail;
        private AudioClip clipPortal;
        private AudioClip clipTypeTick;
        private AudioClip clipButtonClick;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            BuildProceduralClips();
        }

        private void BuildProceduralClips()
        {
            clipCluePickup = CreateArpeggioClip("SFX_CluePickup", new float[] { 523.25f, 783.99f }, 0.14f, 0.32f);
            clipSlotRestored = CreateArpeggioClip("SFX_SlotRestored", new float[] { 523.25f, 659.25f, 783.99f }, 0.13f, 0.36f);
            clipPuzzleSuccess = CreateArpeggioClip("SFX_PuzzleSuccess", new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.16f, 0.40f);
            clipPuzzleFail = CreateArpeggioClip("SFX_PuzzleFail", new float[] { 246.94f, 196.00f }, 0.18f, 0.30f);
            clipPortal = CreateArpeggioClip("SFX_Portal", new float[] { 440.00f, 659.25f, 880.00f }, 0.12f, 0.28f);
            clipTypeTick = CreateToneClip("SFX_TypeTick", 680f, 0.032f, 0.10f);
            clipButtonClick = CreateToneClip("SFX_ButtonClick", 580f, 0.055f, 0.22f);
        }

        public void PlayCluePickup() => PlayClip(clipCluePickup, 0.85f);
        public void PlaySlotRestored() => PlayClip(clipSlotRestored, 0.9f);
        public void PlayPuzzleSuccess() => PlayClip(clipPuzzleSuccess, 0.95f);
        public void PlayPuzzleFail() => PlayClip(clipPuzzleFail, 0.85f);
        public void PlayPortal() => PlayClip(clipPortal, 0.8f);
        public void PlayTypeTick() => PlayClip(clipTypeTick, 0.35f);
        public void PlayButtonClick() => PlayClip(clipButtonClick, 0.65f);

        private void PlayClip(AudioClip clip, float volume)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private AudioClip CreateToneClip(string name, float frequency, float duration, float amplitude)
        {
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * (6.5f / Mathf.Max(0.02f, duration)));
                float wave = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.75f
                           + Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.25f;
                data[i] = wave * env * amplitude;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateArpeggioClip(string name, float[] frequencies, float noteDuration, float amplitude)
        {
            int samplesPerNote = Mathf.RoundToInt(SampleRate * noteDuration);
            int tailSamples = Mathf.RoundToInt(SampleRate * 0.22f);
            int totalSamples = samplesPerNote * frequencies.Length + tailSamples;
            float[] data = new float[totalSamples];

            for (int n = 0; n < frequencies.Length; n++)
            {
                float freq = frequencies[n];
                int startIdx = n * samplesPerNote;
                int noteLen = samplesPerNote + tailSamples;

                for (int i = 0; i < noteLen && (startIdx + i) < totalSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float attack = Mathf.Clamp01(t / 0.008f);
                    float decay = Mathf.Exp(-t * 6.0f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.72f
                               + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.20f
                               + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.08f;
                    data[startIdx + i] += wave * attack * decay * amplitude;
                }
            }

            for (int i = 0; i < totalSamples; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
