using UnityEngine;
using System.Collections;

/// <summary>
/// Gera música eletrônica/ambient espacial proceduralmente em runtime.
/// Synthwave com arpejo, baixo e pad. Nenhum arquivo externo necessário.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ProceduralSpaceMusic : MonoBehaviour
{
    const int SAMPLE_RATE  = 44100;

    [Header("Music Settings")]
    public float volume    = 0.4f;
    public bool  playOnStart = true;

    private AudioSource _src;

    void Start()
    {
        _src        = GetComponent<AudioSource>();
        _src.loop   = true;
        _src.volume = volume;
        _src.clip   = ComposeLoop();
        if (playOnStart) _src.Play();
    }

    // Acordes Am - F - C - G (a fundamental vem primeiro)
    private static readonly float[][] Chords =
    {
        new[] { 220.00f, 261.63f, 329.63f },
        new[] { 174.61f, 220.00f, 261.63f },
        new[] { 196.00f, 261.63f, 329.63f },
        new[] { 196.00f, 246.94f, 293.66f },
    };
    private static readonly float[] Roots  = { 55.00f, 43.65f, 65.41f, 49.00f };
    private static readonly int[]   Melody = { 0, 1, 2, 1, 0, 2, 1, 2 };

    /// <summary>
    /// Laço calmo, calculado uma vez: pad suave, baixo, sininhos com eco e um bumbo leve.
    /// Só senoides com entradas e saídas suaves: sem chiado nem estalos.
    /// </summary>
    private AudioClip ComposeLoop()
    {
        const float bar = 2.5f;                       // 96 bpm
        int barLen = (int)(SAMPLE_RATE * bar);
        int total  = barLen * Chords.Length * 2;
        var mix    = new float[total];

        for (int b = 0; b < Chords.Length * 2; b++)
        {
            float[] chord = Chords[b % Chords.Length];
            int start = b * barLen;
            foreach (float f in chord)
                Add(mix, start, bar + 0.4f, t => (Sine(f, t) + 0.5f * Sine(f * 1.004f, t)) * 0.045f
                    * Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((bar + 0.4f - t) / 0.6f));

            float root = Roots[b % Roots.Length] * 2f;
            for (int beat = 0; beat < 4; beat++)
            {
                int at = start + beat * barLen / 4;
                Add(mix, at, 0.5f, t => Sine(root, t) * 0.11f * Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 5f));
                Add(mix, at, 0.25f, t => Mathf.Sin(2f * Mathf.PI * (48f * t + 2.2f * (1f - Mathf.Exp(-t * 30f)))) * 0.13f
                    * Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 16f));
            }

            for (int step = 0; step < 8; step++)
            {
                if (b < Chords.Length && step % 2 == 1) continue;       // 1ª volta mais vazia
                float note = chord[Melody[(step + b) % Melody.Length]] * 2f;
                for (int echo = 0; echo < 3; echo++)
                {
                    float gain = 0.07f * Mathf.Pow(0.4f, echo);
                    Add(mix, start + step * barLen / 8 + echo * (int)(SAMPLE_RATE * 0.47f), 0.6f,
                        t => (Sine(note, t) + 0.15f * Sine(note * 2f, t)) * gain * Mathf.Clamp01(t / 0.012f) * Mathf.Exp(-t * 7f));
                }
            }
        }

        var clip = AudioClip.Create("SpaceMusic", total, 1, SAMPLE_RATE, false);
        clip.SetData(mix, 0);
        return clip;
    }

    private static float Sine(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);

    // O que passa do fim volta para o começo, então a emenda do laço não aparece
    private static void Add(float[] mix, int start, float duration, System.Func<float, float> wave)
    {
        int n = (int)(duration * SAMPLE_RATE);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SAMPLE_RATE;
            float fadeOut = Mathf.Clamp01((duration - t) / 0.02f);
            mix[(start + i) % mix.Length] += wave(t) * fadeOut;
        }
    }
}
