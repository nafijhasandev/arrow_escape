using UnityEngine;

internal sealed class CampaignAudio
{
    private const string SoundKey = "ArrowCampaign.Sound";
    private const int SampleRate = 24000;
    private readonly AudioSource source;
    private readonly AudioClip release;
    private readonly AudioClip impact;
    private readonly AudioClip clear;

    public bool Enabled { get; private set; }

    public CampaignAudio(GameObject owner)
    {
        source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0.68f;
        Enabled = PlayerPrefs.GetInt(SoundKey, 1) != 0;
        release = MakeTone("Arrow release", 0.17f, 540f, 1040f, 0.24f, 0.11f);
        impact = MakeTone("Arrow impact", 0.20f, 164f, 67f, 0.42f, 0.19f);
        clear = MakeTone("Board cleared", 0.49f, 523.25f, 523.25f, 0.26f, 0f, true);
    }

    public void PlayRelease() => Play(release);
    public void PlayImpact() => Play(impact);
    public void PlayWin() => Play(clear);

    public void Toggle()
    {
        Enabled = !Enabled;
        if (!Enabled)
            source.Stop();

        PlayerPrefs.SetInt(SoundKey, Enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void Play(AudioClip clip)
    {
        if (Enabled)
            source.PlayOneShot(clip);
    }

    public void Dispose()
    {
        Object.Destroy(release);
        Object.Destroy(impact);
        Object.Destroy(clear);
    }

    private static AudioClip MakeTone(string name, float duration, float startFrequency, float endFrequency,
        float volume, float noiseAmount, bool chime = false)
    {
        int count = Mathf.RoundToInt(SampleRate * duration);
        var samples = new float[count];
        float phase = 0f;
        uint noise = 321;
        for (int i = 0; i < count; i++)
        {
            float time = (float)i / SampleRate;
            float progress = time / duration;
            float envelope = Mathf.Min(1f, time * 280f) * Mathf.Pow(1f - progress, 2.3f);
            phase += Mathf.Lerp(startFrequency, endFrequency, progress) * (Mathf.PI * 2f / SampleRate);
            noise = unchecked(noise * 1664525u + 1013904223u);
            float hiss = ((noise >> 16) / 32768f - 1f) * noiseAmount * (1f - progress);
            float sample = Mathf.Sin(phase) + 0.15f * Mathf.Sin(phase * 2f) + hiss;
            if (chime && time > 0.09f)
            {
                float secondTime = time - 0.09f;
                sample += 0.78f * Mathf.Min(1f, secondTime * 200f) * Mathf.Sin(2f * Mathf.PI * 783.99f * secondTime);
            }

            samples[i] = sample * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
