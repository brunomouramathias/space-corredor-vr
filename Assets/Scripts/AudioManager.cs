using UnityEngine;

/// <summary>
/// Gera clipes de áudio sintetizado por código (sem arquivos externos).
/// Propulsão, boost, colisão e passagem por anel.
/// </summary>
public static class SynthAudioGenerator
{
    const int SAMPLE_RATE = 44100;

    public static AudioClip GenerateThrusterLoop()
    {
        int samples = SAMPLE_RATE * 2; // 2 segundos de loop
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SAMPLE_RATE;
            // Ronco grave só com senoides de ciclos inteiros no loop: sem chiado e sem estalo na emenda
            float pulse = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 1f * t);
            data[i] = (Mathf.Sin(2f * Mathf.PI * 55f  * t) * 0.10f +
                       Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.05f +
                       Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.025f) * pulse;
        }
        return CreateClip("Thruster", data, true);
    }

    public static AudioClip GenerateBoostSFX()
    {
        int samples = (int)(SAMPLE_RATE * 0.5f);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t       = (float)i / SAMPLE_RATE;
            float freq    = Mathf.Lerp(120f, 600f, t * 2f); // sweep up
            float wave    = Mathf.Sin(2f * Mathf.PI * freq * t);
            float env     = Mathf.Clamp01(1f - t * 2f);
            data[i] = wave * 0.6f * env;
        }
        return CreateClip("Boost", data, false);
    }

    public static AudioClip GenerateCollisionSFX()
    {
        int samples = (int)(SAMPLE_RATE * 0.8f);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t     = (float)i / SAMPLE_RATE;
            float noise = (Random.value * 2f - 1f);
            float boom  = Mathf.Sin(2f * Mathf.PI * 40f * t) * Mathf.Exp(-t * 8f);
            float crack = noise * Mathf.Exp(-t * 15f);
            data[i] = (boom * 0.7f + crack * 0.5f);
        }
        return CreateClip("Collision", data, false);
    }

    public static AudioClip GenerateRingPassSFX()
    {
        int samples = (int)(SAMPLE_RATE * 0.6f);
        float[] data = new float[samples];
        float[] freqs = { 440f, 550f, 660f, 880f };
        for (int i = 0; i < samples; i++)
        {
            float t   = (float)i / SAMPLE_RATE;
            float env = Mathf.Clamp01(1f - t * 1.8f);
            float sig = 0f;
            foreach (float f in freqs)
                sig += Mathf.Sin(2f * Mathf.PI * f * t) * 0.25f;
            data[i] = sig * env;
        }
        return CreateClip("RingPass", data, false);
    }

    static AudioClip CreateClip(string name, float[] data, bool loop)
    {
        var clip = AudioClip.Create(name, data.Length, 1, SAMPLE_RATE, false);
        clip.SetData(data, 0);
        return clip;
    }
}

/// <summary>
/// Inicializa e distribui os clipes de áudio sintetizado em runtime.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public AudioSource thrusterSource;
    public AudioSource boostSource;
    public AudioSource collisionSource;
    public AudioSource ringPassSource;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Gerar e atribuir todos os clipes
        if (thrusterSource  != null) { thrusterSource.clip  = SynthAudioGenerator.GenerateThrusterLoop(); thrusterSource.loop = true; thrusterSource.Play(); }
        if (boostSource     != null)   boostSource.clip     = SynthAudioGenerator.GenerateBoostSFX();
        if (collisionSource != null)   collisionSource.clip = SynthAudioGenerator.GenerateCollisionSFX();
        if (ringPassSource  != null)   ringPassSource.clip  = SynthAudioGenerator.GenerateRingPassSFX();
    }

    public void PlayBoost()      => boostSource?.PlayOneShot(boostSource.clip);
    public void PlayCollision()  => collisionSource?.PlayOneShot(collisionSource.clip);
    public void PlayRingPass()   => ringPassSource?.PlayOneShot(ringPassSource.clip);
}
