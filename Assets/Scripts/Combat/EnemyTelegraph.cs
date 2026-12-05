using UnityEngine;

/// <summary>
/// Aviso de ataque: brilho de carga no canhão, linha de mira e anel onde o tiro vai passar.
/// Enquanto carrega, o anel segue a nave; quando pisca branco a mira TRAVOU — saia do anel.
/// </summary>
public class EnemyTelegraph : MonoBehaviour
{
    private System.Func<Vector3> _muzzle;
    private Transform _glow, _ringRoot;
    private LineRenderer _line, _ring, _inner;
    private float _radius, _lastTick;
    private Color _color;

    /// <summary>false quando o anel marca um lugar seguro (abertura da muralha de plasma).</summary>
    public bool isThreat = true;

    public static EnemyTelegraph Create(System.Func<Vector3> muzzleRel, float radius, Color color, bool aimLine = true)
    {
        var t = new GameObject("EnemyTelegraph").AddComponent<EnemyTelegraph>();
        t._muzzle = muzzleRel;
        t._radius = radius;
        t._color = color;
        t._lastTick = Time.time;
        if (aimLine)
        {
            t._glow = CombatFx.Part("Glow", t.transform, CombatFx.SphereMesh, color * 2.2f, Vector3.zero, Vector3.zero).transform;
            t._line = CombatFx.Line("AimLine", t.transform, 2, 0.02f, color, false, true);
            t._line.enabled = false;
        }
        t._ringRoot = new GameObject("DangerRing").transform;
        t._ringRoot.SetParent(t.transform, false);
        t._ring  = CombatFx.Circle("Outer", t._ringRoot, 1f, 0.05f, color);
        t._inner = CombatFx.Circle("Inner", t._ringRoot, 0.28f, 0.03f, color);
        t._ringRoot.gameObject.SetActive(false);
        return t;
    }

    public void Tick(Vector3 targetRel, float progress, bool locked, float timeLeft)
    {
        _lastTick = Time.time;
        progress = Mathf.Clamp01(progress);

        Color c = _color;
        if (locked) c = Color.Lerp(_color, Color.white, 0.45f + 0.45f * Mathf.Sin(Time.time * 32f));
        c.a = locked ? 0.95f : Mathf.Lerp(0.25f, 0.65f, progress);

        Vector3 ringRel = new Vector3(targetRel.x, targetRel.y, targetRel.z + 5f);

        _ringRoot.gameObject.SetActive(true);
        _ringRoot.position = CombatWorld.ToWorld(ringRel);
        _ringRoot.localScale = Vector3.one * _radius * (locked ? 1f : Mathf.Lerp(1.55f, 1.05f, progress));
        _ringRoot.localRotation = Quaternion.Euler(0f, 0f, Time.time * 90f);
        _ring.startColor = _ring.endColor = c;
        _inner.startColor = _inner.endColor = c;
        _ring.startWidth = _ring.endWidth = locked ? 0.09f : 0.045f;

        if (_glow != null)
        {
            Vector3 muzzleWorld = CombatWorld.ToWorld(_muzzle());
            _glow.position = muzzleWorld;
            float pulse = locked ? 1f + 0.3f * Mathf.Sin(Time.time * 45f) : 1f;
            _glow.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.75f, progress) * pulse;

            _line.enabled = true;
            _line.SetPosition(0, muzzleWorld);
            _line.SetPosition(1, CombatWorld.ToWorld(ringRel));
            Color start = c; Color end = c; end.a *= 0.35f;
            _line.startColor = start; _line.endColor = end;
            _line.startWidth = _line.endWidth = locked ? 0.05f : 0.022f;
        }

        if (locked && isThreat) CombatWorld.ReportThreat(new Vector2(targetRel.x, targetRel.y), _radius, timeLeft + 0.45f);
    }

    public void Dispose()
    {
        if (this != null) Destroy(gameObject);
    }

    void LateUpdate()
    {
        // Se o atirador morreu ou fugiu, o aviso some sozinho
        if (Time.time - _lastTick > 0.2f) Destroy(gameObject);
    }
}
