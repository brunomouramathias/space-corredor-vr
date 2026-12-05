using System.Collections.Generic;
using UnityEngine;

/// <summary>Qualquer coisa que o tiro do jogador pode acertar (nave, peça de chefe, mina, asteroide).</summary>
public interface ICombatTarget
{
    bool    IsTargetable { get; }   // o tiro bate nele
    bool    IsAimable    { get; }   // a mira assistida considera (ex.: casco blindado não conta)
    Vector3 Rel          { get; }   // posição no referencial do jogador
    Vector3 RelVelocity  { get; }
    float   HitRadius    { get; }
    void    TakeDamage(int amount);
}

/// <summary>
/// =========================================================================================
/// REFERENCIAL DE COMBATE (CombatWorld)
/// =========================================================================================
/// A nave avança sem parar pelo túnel (eixo Z). Para os inimigos voarem ao lado do jogador e os
/// tiros poderem ser desviados de verdade, tudo é calculado no referencial da nave:
/// X/Y são as coordenadas do corredor e Z é a distância à frente do jogador.
/// =========================================================================================
/// </summary>
public static class CombatWorld
{
    public const float CorridorRadius = 5f;
    public const float ShipHitRadius  = 0.4f;
    private static readonly Vector3 ShipHitOffset = new Vector3(0f, 0.45f, 1.0f);

    private static Transform            _player;
    private static ShipFlightController _ship;
    private static Rigidbody            _shipRb;

    public static readonly List<ICombatTarget> Targets = new List<ICombatTarget>();

    /// <summary>Ponto onde o último tiro do jogador bateu (usado pelos efeitos).</summary>
    public static Vector3 LastImpact;

    /// <summary>Zonas de perigo do momento (usadas pelo piloto automático de teste).</summary>
    public struct Threat { public Vector2 xy; public float radius; public float time; }
    public static readonly List<Threat> Threats = new List<Threat>();
    private static int _threatFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _player = null; _ship = null; _shipRb = null;
        Targets.Clear(); Threats.Clear(); _threatFrame = -1;
    }

    public static Transform Player { get { if (_player == null) Find(); return _player; } }
    public static ShipFlightController Ship { get { if (_player == null) Find(); return _ship; } }

    private static void Find()
    {
        GameObject go = GameObject.FindWithTag("Player");
        if (go == null)
        {
            var c = Object.FindAnyObjectByType<ShipFlightController>();
            if (c != null) go = c.gameObject;
        }
        if (go == null) return;
        _player = go.transform;
        _ship   = go.GetComponent<ShipFlightController>();
        _shipRb = go.GetComponent<Rigidbody>();
    }

    public static float PlayerZ => Player != null ? _player.position.z : 0f;

    public static float ShipForwardSpeed
    {
        get
        {
            if (Player == null || _shipRb == null || _shipRb.isKinematic) return 0f;
            return _shipRb.linearVelocity.z;
        }
    }

    public static Vector3 ToRel(Vector3 world) => new Vector3(world.x, world.y, world.z - PlayerZ);
    public static Vector3 ToWorld(Vector3 rel) => new Vector3(rel.x, rel.y, rel.z + PlayerZ);

    /// <summary>Ponto da nave que pode ser atingido (entre o casco e o olhar do piloto).</summary>
    public static Vector3 HitPoint
    {
        get
        {
            Vector3 p = Player != null ? _player.position : Vector3.zero;
            return new Vector3(p.x + ShipHitOffset.x, p.y + ShipHitOffset.y, ShipHitOffset.z);
        }
    }

    public static bool Running
    {
        get
        {
            var gm = GameManager.Instance;
            return gm == null || (!gm.WaitingToStart && !gm.GameOver && !gm.Victory);
        }
    }

    // ─── Balanceamento por dificuldade ───────────────────────────────────────
    private static GameManager.Difficulty Diff => GameManager.CurrentDifficulty;
    public static float HpScale   => Diff == GameManager.Difficulty.Easy ? 0.7f  : Diff == GameManager.Difficulty.Hard ? 1.35f : 1f;
    public static float FireDelay => (Diff == GameManager.Difficulty.Easy ? 1.45f : Diff == GameManager.Difficulty.Hard ? 0.75f : 1f) * Pace;
    public static float ShotSpeed => Diff == GameManager.Difficulty.Easy ? 0.8f  : Diff == GameManager.Difficulty.Hard ? 1.18f : 1f;
    /// <summary>Folga entre ondas de obstáculos (maior = menos blocos).</summary>
    public static float SpawnGap      => (Diff == GameManager.Difficulty.Easy ? 2.1f  : Diff == GameManager.Difficulty.Hard ? 0.9f : 1.25f) * Pace;
    public static float ObstacleScale => Diff == GameManager.Difficulty.Easy ? 0.72f : Diff == GameManager.Difficulty.Hard ? 1.1f : 0.92f;
    public static int MaxPerWave      => Diff == GameManager.Difficulty.Easy ? 1 : Diff == GameManager.Difficulty.Hard ? 3 : 2;

    // ─── Ciclos de dificuldade ───────────────────────────────────────────────
    public const float CycleLength = 36f;
    private const float PeakTime   = 22f;        // 22 s de pressão, 14 s de respiro
    public static bool Calm => Time.timeSinceLevelLoad % CycleLength > PeakTime;
    /// <summary>Multiplica os intervalos: no respiro tudo vem mais espaçado.</summary>
    public static float Pace => Calm ? 1.3f : 0.92f;
    public static int ScaledHp(int hp) => Mathf.Max(1, Mathf.RoundToInt(hp * HpScale));

    // ─── Matemática ──────────────────────────────────────────────────────────
    public static float SegmentDistance(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector3 ab = b - a;
        float len = ab.sqrMagnitude;
        float t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len) : 0f;
        return Vector3.Distance(a + ab * t, p);
    }

    public static Vector3 ClampToTube(Vector3 rel, float radius)
    {
        Vector2 xy = new Vector2(rel.x, rel.y);
        if (xy.magnitude > radius) xy = xy.normalized * radius;
        return new Vector3(xy.x, xy.y, rel.z);
    }

    public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

    public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    public static void ReportThreat(Vector2 xy, float radius, float time)
    {
        if (_threatFrame != Time.frameCount) { _threatFrame = Time.frameCount; Threats.Clear(); }
        Threats.Add(new Threat { xy = xy, radius = radius, time = time });
    }

    public static bool ThreatsFresh => _threatFrame >= Time.frameCount - 1;
}
