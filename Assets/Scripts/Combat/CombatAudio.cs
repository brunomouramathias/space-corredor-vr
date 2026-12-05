using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sons de combate sintetizados por código. Nada de ruído branco puro: os estrondos usam
/// ruído filtrado (grave) para não gerar chiado.
/// </summary>
public static class CombatAudio
{
    private const int Rate = 44100;
    private static AudioSource _source;
    private static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
    private static readonly Dictionary<string, float> _lastPlay = new Dictionary<string, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { _source = null; _clips.Clear(); _lastPlay.Clear(); }

    private static void Play(string id, System.Func<AudioClip> make, float volume, float minGap)
    {
        if (!Application.isPlaying) return;
        float now = Time.unscaledTime;
        if (_lastPlay.TryGetValue(id, out float last) && now - last < minGap) return;
        _lastPlay[id] = now;
        if (!_clips.TryGetValue(id, out AudioClip clip) || clip == null) { clip = make(); _clips[id] = clip; }
        if (_source == null)
        {
            _source = new GameObject("CombatAudio").AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }
        _source.PlayOneShot(clip, volume);
    }

    public static void PlayerShot()  => Play("shot",   Blaster, 0.2f, 0.08f);
    public static void Damage()      => Play("damage", DamageClip, 0.65f, 0.25f);
    public static void EnemyCharge() => Play("charge", Charge, 0.17f, 0.3f);
    public static void EnemyShot()   => Play("eshot",  () => Sweep(0.22f, 470f, 150f), 0.2f, 0.07f);
    public static void Hit()         => Play("hit",    () => Sweep(0.07f, 330f, 180f), 0.22f, 0.05f);
    public static void Shield()      => Play("shield", () => Sweep(0.12f, 1900f, 1500f), 0.1f, 0.1f);
    public static void NearMiss()    => Play("miss",   () => Boom(0.3f, 140f, 0.12f), 0.22f, 0.4f);
    public static void Alarm()       => Play("alarm",  AlarmClip, 0.22f, 1f);
    public static void Phase()       => Play("phase",  () => Arpeggio(0.7f, 392f, 523f, 659f), 0.2f, 1f);
    public static void Bonus()       => Play("bonus",  () => Arpeggio(0.45f, 660f, 880f, 1320f), 0.2f, 0.3f);
    public static void Victory()     => Play("win",    () => Arpeggio(2.0f, 523f, 659f, 784f, 1046f, 784f, 1046f), 0.3f, 2f);
    public static void Laser()       => Play("laser",  () => Sweep(0.8f, 120f, 95f), 0.3f, 0.5f);

    public static void Explosion(bool big)
    {
        if (big) Play("boomBig", () => Boom(1.4f, 42f, 0.045f), 0.6f, 0.15f);
        else     Play("boom",    () => Boom(0.55f, 68f, 0.07f), 0.4f, 0.06f);
    }

    // ─── Síntese ─────────────────────────────────────────────────────────────
    private static AudioClip Make(string name, float duration, System.Func<float, float> f)
    {
        int n = (int)(Rate * duration);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
        int fade = Mathf.Min(n / 2, 260);
        for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] *= k; data[n - 1 - i] *= k; }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip Sweep(float d, float from, float to) => Make("sweep", d, t =>
    {
        float phase = 2f * Mathf.PI * (from * t + (to - from) * t * t / (2f * d));
        float env = 1f - t / d;
        return (Mathf.Sin(phase) + 0.25f * Mathf.Sin(2f * phase)) * env * env * 0.75f;
    });

    // Tiro: estalo curto que desce rápido de tom, com um corpo grave
    private static AudioClip Blaster()
    {
        double phase = 0;
        return Make("blaster", 0.18f, t =>
        {
            phase += 2.0 * System.Math.PI * (190f + 1100f * Mathf.Exp(-t * 32f)) / Rate;
            float p = (float)phase;
            float zap  = (Mathf.Sin(p) + 0.3f * Mathf.Sin(2f * p) + 0.12f * Mathf.Sin(3f * p)) * Mathf.Exp(-t * 22f);
            float body = Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 30f);
            return zap * 0.55f + body * 0.45f;
        });
    }

    // Dano: pancada grave, metal rangendo e dois bipes de alerta
    private static AudioClip DamageClip()
    {
        float low = 0f;
        return Make("damage", 0.6f, t =>
        {
            low += ((Random.value * 2f - 1f) - low) * 0.08f;
            float thud  = Mathf.Sin(2f * Mathf.PI * (75f * t - 40f * t * t)) * Mathf.Exp(-t * 7f);
            float metal = (Mathf.Sin(2f * Mathf.PI * 233f * t) + Mathf.Sin(2f * Mathf.PI * 347f * t)) * Mathf.Exp(-t * 14f);
            float beep  = (t > 0.22f && t < 0.32f) || (t > 0.38f && t < 0.48f) ? Mathf.Sin(2f * Mathf.PI * 880f * t) : 0f;
            return thud * 0.75f + metal * 0.2f + low * 1.6f * Mathf.Exp(-t * 10f) + beep * 0.28f;
        });
    }

    private static AudioClip Charge() => Make("charge", 0.6f, t =>
    {
        float phase = 2f * Mathf.PI * (260f * t + 480f * t * t);
        float tremolo = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 18f * t);
        return Mathf.Sin(phase) * tremolo * Mathf.Clamp01(t / 0.45f) * 0.7f;
    });

    private static AudioClip AlarmClip() => Make("alarm", 1.6f, t =>
    {
        float f = ((int)(t / 0.25f)) % 2 == 0 ? 540f : 400f;
        float phase = 2f * Mathf.PI * f * t;
        return (Mathf.Sin(phase) + 0.2f * Mathf.Sin(3f * phase)) * 0.7f;
    });

    private static AudioClip Boom(float d, float bass, float cutoff)
    {
        float low = 0f;
        return Make("boom", d, t =>
        {
            low += ((Random.value * 2f - 1f) - low) * cutoff;
            float env = Mathf.Exp(-t * (4.5f / d));
            return (low * 2.6f + Mathf.Sin(2f * Mathf.PI * bass * t) * 0.55f) * env;
        });
    }

    private static AudioClip Arpeggio(float d, params float[] notes)
    {
        float step = d / notes.Length;
        return Make("arp", d, t =>
        {
            int i = Mathf.Min((int)(t / step), notes.Length - 1);
            float local = t - i * step;
            float phase = 2f * Mathf.PI * notes[i] * local;
            return (Mathf.Sin(phase) + 0.3f * Mathf.Sin(2f * phase)) * Mathf.Exp(-local * 5f) * 0.6f;
        });
    }
}
