using System.Collections;
using UnityEngine;

namespace FragmentRPG
{
    /// <summary>
    /// 외부 음원 파일 없이도 코드로 따뜻한 오르골·피아노 톤의 BGM과 효과음을 실시간 합성해 재생하는 사운드 매니저.
    /// Assets/Resources/BGM/ 폴더에 BGM_Shop, BGM_Ep1, BGM_Ep2, BGM_Ep3(.mp3/.wav)를 넣으면 해당 음원을 우선 재생합니다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource bgmSource;
        private Coroutine bgmFadeCoroutine;
        private string currentBgmKey = "";
        private bool isBgmMuted = false;

        private AudioClip clipCluePickup;
        private AudioClip clipSlotRestored;
        private AudioClip clipPuzzleSuccess;
        private AudioClip clipPuzzleFail;
        private AudioClip clipPortal;
        private AudioClip clipTypeTick;
        private AudioClip clipButtonClick;

        private AudioClip bgmShop;
        private AudioClip bgmEp1;
        private AudioClip bgmEp1Restored;
        private AudioClip bgmEp2;
        private AudioClip bgmEp3;

        private const int SampleRate = 44100;
        private const float DefaultBgmVolume = 0.28f;

        public bool IsBgmMuted => isBgmMuted;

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

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
            bgmSource.volume = DefaultBgmVolume;

            BuildProceduralClips();
            BuildProceduralBgmClips();
        }

        private void Update()
        {
            // 발표/시현 중 M 키로 언제든 배경음악 음소거 토글 가능
            bool mPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.mKey.wasPressedThisFrame)
            {
                mPressed = true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.M))
            {
                mPressed = true;
            }
#endif
            if (mPressed)
            {
                ToggleBgmMute();
            }
        }

        public void ToggleBgmMute()
        {
            isBgmMuted = !isBgmMuted;
            if (bgmSource != null)
            {
                bgmSource.mute = isBgmMuted;
            }
        }

        public void PlayBGMForSpace(string spaceId)
        {
            string key = "BGM_Shop";
            AudioClip targetClip = bgmShop;

            if (spaceId == FragmentUIManager.SpaceStage1)
            {
                bool ep1Done = PuzzleManager.Instance != null && PuzzleManager.Instance.IsStageFullyRepaired(1);
                key = ep1Done ? "BGM_Ep1_Restored" : "BGM_Ep1";
                targetClip = ep1Done ? bgmEp1Restored : bgmEp1;
            }
            else if (spaceId == FragmentUIManager.SpaceStage2)
            {
                key = "BGM_Ep2";
                targetClip = bgmEp2;
            }
            else if (spaceId == FragmentUIManager.SpaceStage3)
            {
                key = "BGM_Ep3";
                targetClip = bgmEp3;
            }

            PlayBgmClip(key, targetClip);
        }

        public void PlayEp1RestoredMelodyBgm()
        {
            PlayBgmClip("BGM_Ep1_Restored", bgmEp1Restored);
        }

        private void PlayBgmClip(string key, AudioClip targetClip)
        {
            if (currentBgmKey == key && bgmSource != null && bgmSource.isPlaying)
            {
                return;
            }

            currentBgmKey = key;
            if (bgmSource == null || targetClip == null) return;

            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = StartCoroutine(CrossfadeBgmRoutine(targetClip));
        }

        private IEnumerator CrossfadeBgmRoutine(AudioClip nextClip)
        {
            float fadeDuration = 0.45f;

            if (bgmSource.isPlaying && bgmSource.clip != null)
            {
                float startVol = bgmSource.volume;
                float t = 0f;
                while (t < fadeDuration)
                {
                    t += Time.unscaledDeltaTime;
                    bgmSource.volume = Mathf.Lerp(startVol, 0f, t / fadeDuration);
                    yield return null;
                }
            }

            bgmSource.clip = nextClip;
            bgmSource.volume = 0f;
            bgmSource.mute = isBgmMuted;
            bgmSource.Play();

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(0f, DefaultBgmVolume, elapsed / fadeDuration);
                yield return null;
            }

            bgmSource.volume = DefaultBgmVolume;
            bgmFadeCoroutine = null;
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

        private void BuildProceduralBgmClips()
        {
            // 외부 커스텀 음원(Resources/BGM/BGM_Shop 등)이 있으면 우선 사용, 없으면 따뜻한 오르골/피아노 루프 자동 합성
            bgmShop = Resources.Load<AudioClip>("BGM/BGM_Shop") ?? CreateShopWaltzBgm();
            bgmEp1 = Resources.Load<AudioClip>("BGM/BGM_Ep1") ?? CreateEp1MelodyBgm();
            bgmEp1Restored = Resources.Load<AudioClip>("BGM/BGM_Ep1_Restored") ?? CreateEp1RestoredMelodyBgm();
            bgmEp2 = Resources.Load<AudioClip>("BGM/BGM_Ep2") ?? CreateEp2SubwayBgm();
            bgmEp3 = Resources.Load<AudioClip>("BGM/BGM_Ep3") ?? CreateEp3MemoryRoomBgm();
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

        // =====================================================================
        // 공간별 오르골·피아노 루프 BGM 합성기 (심리스 루프 랩핑)
        // =====================================================================

        /// <summary>
        /// 거점 기억 수리점 & 타이틀: 포근하고 잔잔한 F장조 오르골 왈츠 (Fmaj7 - Dm7 - Bbmaj7 - C7)
        /// </summary>
        private AudioClip CreateShopWaltzBgm()
        {
            float step = 0.48f; // 부드러운 왈츠 템포
            int totalSteps = 24; // 8마디 x 3박
            int totalSamples = Mathf.RoundToInt(SampleRate * step * totalSteps);
            float[] buf = new float[totalSamples];

            // 코드 베이스 + 아르페지오 (4코드 x 6박)
            float[][] chords = new float[][]
            {
                new float[] { 174.61f, 261.63f, 329.63f, 440.00f }, // Fmaj7
                new float[] { 146.83f, 220.00f, 261.63f, 349.23f }, // Dm7
                new float[] { 116.54f, 233.08f, 293.66f, 440.00f }, // Bbmaj7
                new float[] { 130.81f, 261.63f, 329.63f, 392.00f }  // C
            };

            float[] melody = new float[]
            {
                523.25f, 0f, 659.25f, 587.33f, 523.25f, 440.00f,
                523.25f, 0f, 440.00f, 392.00f, 349.23f, 0f,
                587.33f, 0f, 523.25f, 466.16f, 440.00f, 349.23f,
                392.00f, 440.00f, 523.25f, 440.00f, 392.00f, 0f
            };

            for (int c = 0; c < 4; c++)
            {
                int baseStep = c * 6;
                AddWarmPad(buf, baseStep * step, 6 * step, chords[c][0], 0.085f);
                AddWarmPad(buf, baseStep * step, 6 * step, chords[c][1], 0.055f);

                for (int b = 0; b < 6; b++)
                {
                    int s = baseStep + b;
                    float noteFreq = chords[c][1 + (b % 3)];
                    AddFeltPianoNote(buf, s * step, 1.35f, noteFreq, (b % 3 == 0) ? 0.13f : 0.085f);
                }
            }

            for (int i = 0; i < totalSteps; i++)
            {
                if (melody[i] > 0f)
                {
                    AddMusicBoxNote(buf, i * step, 1.65f, melody[i], 0.17f);
                }
            }

            return FinalizeLoopClip("BGM_Shop_Waltz", buf);
        }

        /// <summary>
        /// Ep.1 노신부의 집 거실: 서정적이고 그리운 '빛바래지 않는 멜로디' (Am7 - Fmaj7 - Cmaj7 - G6)
        /// </summary>
        private AudioClip CreateEp1MelodyBgm()
        {
            float step = 0.42f;
            int totalSteps = 32; // 8마디 x 4박
            int totalSamples = Mathf.RoundToInt(SampleRate * step * totalSteps);
            float[] buf = new float[totalSamples];

            float[][] chords = new float[][]
            {
                new float[] { 110.00f, 220.00f, 261.63f, 329.63f }, // Am
                new float[] { 174.61f, 220.00f, 261.63f, 329.63f }, // Fmaj7
                new float[] { 130.81f, 261.63f, 329.63f, 392.00f }, // C
                new float[] { 196.00f, 246.94f, 293.66f, 392.00f }  // G
            };

            float[] melody = new float[]
            {
                659.25f, 0f, 587.33f, 523.25f, 493.88f, 0f, 440.00f, 0f,
                523.25f, 0f, 587.33f, 659.25f, 523.25f, 0f, 440.00f, 0f,
                783.99f, 0f, 659.25f, 587.33f, 523.25f, 0f, 587.33f, 659.25f,
                587.33f, 0f, 493.88f, 392.00f, 440.00f, 0f, 0f, 0f
            };

            for (int c = 0; c < 4; c++)
            {
                int baseStep = c * 8;
                AddWarmPad(buf, baseStep * step, 8 * step, chords[c][0], 0.09f);
                AddWarmPad(buf, baseStep * step, 8 * step, chords[c][2], 0.05f);

                for (int b = 0; b < 8; b++)
                {
                    int s = baseStep + b;
                    float f = chords[c][1 + (b % 3)];
                    AddFeltPianoNote(buf, s * step, 1.4f, f, (b % 4 == 0) ? 0.14f : 0.085f);
                }
            }

            for (int i = 0; i < totalSteps; i++)
            {
                if (melody[i] > 0f)
                {
                    AddMusicBoxNote(buf, i * step, 1.85f, melody[i], 0.18f);
                }
            }

            return FinalizeLoopClip("BGM_Ep1_Melody", buf);
        }

        /// <summary>
        /// Ep.1 기억 수리 완료 후: 노신부가 과거에 작곡했던 밝고 따뜻한 C장조 완성 멜로디 (Cmaj7 - G/B - Am7 - Fmaj7 - G)
        /// </summary>
        private AudioClip CreateEp1RestoredMelodyBgm()
        {
            float step = 0.36f;
            int totalSteps = 32; // 8마디 x 4박
            int totalSamples = Mathf.RoundToInt(SampleRate * step * totalSteps);
            float[] buf = new float[totalSamples];

            float[][] chords = new float[][]
            {
                new float[] { 130.81f, 261.63f, 329.63f, 392.00f }, // Cmaj7
                new float[] { 123.47f, 246.94f, 293.66f, 392.00f }, // G/B
                new float[] { 110.00f, 220.00f, 261.63f, 329.63f }, // Am7
                new float[] { 174.61f, 220.00f, 261.63f, 392.00f }  // Fadd9 -> G
            };

            // 밝고 희망차게 피어오르는 완성된 주선율 + 상성부 화음
            float[] leadMelody = new float[]
            {
                523.25f, 659.25f, 783.99f, 0f,    1046.50f, 987.77f, 783.99f, 659.25f,
                783.99f, 0f,      880.00f, 783.99f, 659.25f, 587.33f, 523.25f, 0f,
                523.25f, 659.25f, 783.99f, 880.00f, 1046.50f, 0f,     880.00f, 783.99f,
                659.25f, 783.99f, 880.00f, 987.77f, 1046.50f, 0f,     783.99f, 0f
            };

            float[] harmonyMelody = new float[]
            {
                329.63f, 0f, 523.25f, 0f, 659.25f, 0f, 523.25f, 0f,
                493.88f, 0f, 587.33f, 0f, 493.88f, 0f, 392.00f, 0f,
                329.63f, 0f, 523.25f, 0f, 659.25f, 0f, 523.25f, 0f,
                349.23f, 0f, 523.25f, 0f, 587.33f, 0f, 493.88f, 0f
            };

            for (int c = 0; c < 4; c++)
            {
                int baseStep = c * 8;
                AddWarmPad(buf, baseStep * step, 8 * step, chords[c][0], 0.10f);
                AddWarmPad(buf, baseStep * step, 8 * step, chords[c][1], 0.065f);
                AddWarmPad(buf, baseStep * step, 8 * step, chords[c][2], 0.05f);

                for (int b = 0; b < 8; b++)
                {
                    int s = baseStep + b;
                    float f = chords[c][1 + (b % 3)];
                    AddFeltPianoNote(buf, s * step, 1.5f, f, (b % 4 == 0) ? 0.14f : 0.09f);
                }
            }

            for (int i = 0; i < totalSteps; i++)
            {
                if (leadMelody[i] > 0f)
                {
                    AddMusicBoxNote(buf, i * step, 1.8f, leadMelody[i], 0.19f);
                }
                if (harmonyMelody[i] > 0f)
                {
                    AddFeltPianoNote(buf, i * step, 1.6f, harmonyMelody[i], 0.10f);
                }
            }

            return FinalizeLoopClip("BGM_Ep1_RestoredMelody", buf);
        }

        /// <summary>
        /// Ep.2 지하철역: 차분하고 빗소리 감성의 로파이 피아노 (Dm9 - Bbmaj7 - Gm7 - A7)
        /// </summary>
        private AudioClip CreateEp2SubwayBgm()
        {
            float step = 0.50f;
            int totalSteps = 16;
            int totalSamples = Mathf.RoundToInt(SampleRate * step * totalSteps);
            float[] buf = new float[totalSamples];

            float[][] chords = new float[][]
            {
                new float[] { 146.83f, 220.00f, 261.63f, 329.63f }, // Dm9
                new float[] { 116.54f, 233.08f, 293.66f, 349.23f }, // Bbmaj7
                new float[] { 196.00f, 233.08f, 293.66f, 349.23f }, // Gm7
                new float[] { 110.00f, 220.00f, 261.63f, 329.63f }  // Am7
            };

            float[] melody = new float[]
            {
                440.00f, 0f, 523.25f, 440.00f,
                349.23f, 0f, 440.00f, 392.00f,
                349.23f, 0f, 293.66f, 349.23f,
                329.63f, 0f, 293.66f, 0f
            };

            for (int c = 0; c < 4; c++)
            {
                int baseStep = c * 4;
                AddWarmPad(buf, baseStep * step, 4 * step, chords[c][0], 0.09f);
                AddFeltPianoNote(buf, baseStep * step, 2.2f, chords[c][1], 0.12f);
                AddFeltPianoNote(buf, (baseStep + 0.04f) * step, 2.2f, chords[c][2], 0.10f);
                AddFeltPianoNote(buf, (baseStep + 0.08f) * step, 2.2f, chords[c][3], 0.09f);
            }

            for (int i = 0; i < totalSteps; i++)
            {
                if (melody[i] > 0f)
                {
                    AddFeltPianoNote(buf, i * step, 1.6f, melody[i], 0.15f);
                }
            }

            return FinalizeLoopClip("BGM_Ep2_Subway", buf);
        }

        /// <summary>
        /// Ep.3 기억 수리공의 방: 몽환적인 첼레스타 아르페지오 (Em9 - Cmaj7 - Gmaj7 - D6)
        /// </summary>
        private AudioClip CreateEp3MemoryRoomBgm()
        {
            float step = 0.40f;
            int totalSteps = 24;
            int totalSamples = Mathf.RoundToInt(SampleRate * step * totalSteps);
            float[] buf = new float[totalSamples];

            float[][] chords = new float[][]
            {
                new float[] { 164.81f, 246.94f, 293.66f, 369.99f }, // Em9
                new float[] { 130.81f, 246.94f, 329.63f, 392.00f }, // Cmaj7
                new float[] { 196.00f, 246.94f, 293.66f, 369.99f }, // Gmaj7
                new float[] { 146.83f, 220.00f, 293.66f, 369.99f }  // D
            };

            for (int c = 0; c < 4; c++)
            {
                int baseStep = c * 6;
                AddWarmPad(buf, baseStep * step, 6 * step, chords[c][0], 0.09f);
                AddWarmPad(buf, baseStep * step, 6 * step, chords[c][3], 0.055f);

                for (int b = 0; b < 6; b++)
                {
                    float f = chords[c][b % 4] * (b >= 3 ? 2f : 1f);
                    AddMusicBoxNote(buf, (baseStep + b) * step, 1.5f, f, 0.13f);
                }
            }

            return FinalizeLoopClip("BGM_Ep3_MemoryRoom", buf);
        }

        private void AddMusicBoxNote(float[] buf, float startSec, float durationSec, float freq, float amp)
        {
            int startSample = Mathf.RoundToInt(startSec * SampleRate);
            int lenSamples = Mathf.RoundToInt(durationSec * SampleRate);
            int total = buf.Length;

            for (int i = 0; i < lenSamples; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.012f);
                float decay = Mathf.Exp(-t * 2.6f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.72f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.20f
                           + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.06f;
                int idx = (startSample + i) % total;
                buf[idx] += wave * attack * decay * amp;
            }
        }

        private void AddFeltPianoNote(float[] buf, float startSec, float durationSec, float freq, float amp)
        {
            int startSample = Mathf.RoundToInt(startSec * SampleRate);
            int lenSamples = Mathf.RoundToInt(durationSec * SampleRate);
            int total = buf.Length;

            for (int i = 0; i < lenSamples; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.025f);
                float decay = Mathf.Exp(-t * 1.9f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.84f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.14f;
                int idx = (startSample + i) % total;
                buf[idx] += wave * attack * decay * amp;
            }
        }

        private void AddWarmPad(float[] buf, float startSec, float durationSec, float freq, float amp)
        {
            int startSample = Mathf.RoundToInt(startSec * SampleRate);
            int lenSamples = Mathf.RoundToInt(durationSec * SampleRate);
            int total = buf.Length;
            float fade = Mathf.Min(0.45f, durationSec * 0.25f);

            for (int i = 0; i < lenSamples; i++)
            {
                float t = i / (float)SampleRate;
                float envIn = Mathf.Clamp01(t / fade);
                float envOut = Mathf.Clamp01((durationSec - t) / fade);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.85f
                           + Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.15f;
                int idx = (startSample + i) % total;
                buf[idx] += wave * envIn * envOut * amp;
            }
        }

        private AudioClip FinalizeLoopClip(string name, float[] buf)
        {
            float peak = 0.001f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Mathf.Abs(buf[i]);
                if (a > peak) peak = a;
            }
            float norm = peak > 0.85f ? (0.85f / peak) : 1f;
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] = Mathf.Clamp(buf[i] * norm, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create(name, buf.Length, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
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
