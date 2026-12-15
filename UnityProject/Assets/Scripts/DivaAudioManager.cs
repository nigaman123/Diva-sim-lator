using UnityEngine;

/// <summary>
/// Original procedural audio for Keko Simulator. No copyrighted recordings are bundled.
/// Music, player bike engine and short UI/reward sounds have separate controls/levels.
/// </summary>
public sealed class DivaAudioManager : MonoBehaviour
{
    public static DivaAudioManager Instance { get; private set; }

    const string MusicPreference = "diva_music_enabled";
    AudioSource musicSource;
    AudioSource engineSource;
    AudioSource effectsSource;
    AudioClip musicClip;
    AudioClip engineClip;
    AudioClip coinClip;
    AudioClip shopClip;
    float engineVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject root = new GameObject("Keko Audio Manager");
        root.AddComponent<DivaAudioManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        engineSource = gameObject.AddComponent<AudioSource>();
        effectsSource = gameObject.AddComponent<AudioSource>();

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.075f;
        musicSource.priority = 48;

        engineSource.playOnAwake = false;
        engineSource.loop = true;
        engineSource.spatialBlend = 0f;
        engineSource.volume = 0f;
        engineSource.priority = 32;

        effectsSource.playOnAwake = false;
        effectsSource.loop = false;
        effectsSource.spatialBlend = 0f;
        effectsSource.volume = 0.48f;
        effectsSource.priority = 16;

        musicClip = CreateOriginalAmbientMusic();
        engineClip = CreateCgEngineLoop();
        coinClip = CreateCoinReward();
        shopClip = CreateShopBell();

        musicSource.clip = musicClip;
        engineSource.clip = engineClip;
        SetMusicEnabled(PlayerPrefs.GetInt(MusicPreference, 1) == 1);
    }

    void Update()
    {
        if (engineSource == null) return;
        engineSource.volume = Mathf.MoveTowards(engineSource.volume, engineVolume, Time.deltaTime * 1.2f);
        if (engineVolume > 0.006f && !engineSource.isPlaying) engineSource.Play();
        if (engineVolume <= 0.006f && engineSource.volume <= 0.006f && engineSource.isPlaying)
            engineSource.Stop();
    }

    public void SetMusicEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(MusicPreference, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (musicSource == null) return;
        if (enabled)
        {
            if (!musicSource.isPlaying) musicSource.Play();
        }
        else musicSource.Stop();
    }

    public bool IsMusicEnabled
    {
        get { return musicSource != null && musicSource.isPlaying; }
    }

    public void SetBikeEngine(bool riding, bool throttle, float speedNormalized)
    {
        bool active = riding;
        engineVolume = active ? (throttle ? 0.29f : 0.13f) : 0f;
        if (engineSource != null)
            engineSource.pitch = Mathf.Lerp(0.82f, 1.52f, Mathf.Clamp01(speedNormalized));
    }

    public void PlayCoinReward()
    {
        if (effectsSource != null && coinClip != null)
            effectsSource.PlayOneShot(coinClip, 0.62f);
    }

    public void PlayShopBell()
    {
        if (effectsSource != null && shopClip != null)
            effectsSource.PlayOneShot(shopClip, 0.44f);
    }

    public void PlaySmallUiClick()
    {
        if (effectsSource != null && shopClip != null)
            effectsSource.PlayOneShot(shopClip, 0.12f);
    }

    AudioClip CreateOriginalAmbientMusic()
    {
        const int rate = 22050;
        const int seconds = 24;
        int count = rate * seconds;
        float[] data = new float[count];
        float[] bass = { 55f, 49f, 65.41f, 58.27f };
        float[][] pads =
        {
            new float[] { 110f, 164.81f, 220f },
            new float[] { 98f, 146.83f, 196f },
            new float[] { 130.81f, 196f, 261.63f },
            new float[] { 116.54f, 174.61f, 233.08f }
        };

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            int section = Mathf.FloorToInt(t / 6f) % 4;
            float sectionTime = Mathf.Repeat(t, 6f);
            float fadeIn = Mathf.Clamp01(sectionTime / 1.1f);
            float fadeOut = Mathf.Clamp01((6f - sectionTime) / 1.1f);
            float padEnvelope = Mathf.Min(fadeIn, fadeOut);
            float low = Mathf.Sin(2f * Mathf.PI * bass[section] * t) * 0.15f;
            float pad = 0f;
            for (int n = 0; n < 3; n++)
            {
                float slowBreath = 0.86f + 0.14f * Mathf.Sin(2f * Mathf.PI * (0.035f + n * 0.009f) * t);
                pad += Mathf.Sin(2f * Mathf.PI * pads[section][n] * t) * (0.027f / (n + 1)) * slowBreath;
            }

            // A quiet, original three-note motif; it does not quote an existing TV theme.
            float beat = Mathf.Repeat(t, 3f);
            float pluckEnvelope = Mathf.Exp(-beat * 2.8f);
            float note = section == 0 ? 392f : section == 1 ? 349.23f : section == 2 ? 440f : 392f;
            float motif = Mathf.Sin(2f * Mathf.PI * note * beat) * pluckEnvelope * 0.018f;
            float edge = Mathf.Min(Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((seconds - t) / 0.2f));
            data[i] = Mathf.Clamp((low + pad * padEnvelope + motif) * edge, -0.8f, 0.8f);
        }

        AudioClip clip = AudioClip.Create("Original low-volume neighbourhood night ambience", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip CreateCgEngineLoop()
    {
        const int rate = 22050;
        const int seconds = 3;
        int count = rate * seconds;
        float[] data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            float phase = 2f * Mathf.PI * (82f * t + (18f / (2f * Mathf.PI)) * (1f - Mathf.Cos(2f * Mathf.PI * t / seconds)));
            float pulse = Mathf.Sin(phase);
            float harmonics = Mathf.Sin(phase * 2f) * 0.35f + Mathf.Sin(phase * 3f) * 0.14f;
            float exhaust = Mathf.Sin(2f * Mathf.PI * 11f * t) * 0.045f;
            data[i] = (pulse * 0.17f + harmonics * 0.075f + exhaust) * 0.72f;
        }
        AudioClip clip = AudioClip.Create("Soft CG commuter motor idle and rev", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip CreateCoinReward()
    {
        const int rate = 22050;
        const int count = 11025;
        float[] data = new float[count];
        float[] notes = { 987.77f, 1318.51f, 1567.98f };
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            float value = 0f;
            for (int n = 0; n < notes.Length; n++)
            {
                float local = t - n * 0.12f;
                if (local >= 0f)
                    value += Mathf.Sin(2f * Mathf.PI * notes[n] * local) * Mathf.Exp(-local * 7f) * 0.2f;
            }
            data[i] = value;
        }
        AudioClip clip = AudioClip.Create("Soft coins reward chime", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip CreateShopBell()
    {
        const int rate = 22050;
        const int count = 11025;
        float[] data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            float envelope = Mathf.Exp(-t * 5.2f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.12f +
                Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * 0.065f) * envelope;
        }
        AudioClip clip = AudioClip.Create("Quiet shop door bell", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
