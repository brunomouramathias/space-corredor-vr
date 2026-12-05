using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Projétil inimigo no referencial do jogador. Não persegue: vai em linha reta para onde a mira
/// travou, então dá para desviar saindo do caminho. Minas e asteroides podem ser abatidos.
/// </summary>
public class EnemyProjectile : MonoBehaviour, ICombatTarget
{
    public enum Kind { Bolt, Plasma, Mine, Rock }

    public static readonly List<EnemyProjectile> Active = new List<EnemyProjectile>();
    private static float _lastNearMiss = -10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Active.Clear(); _lastNearMiss = -10f; }

    public Kind kind { get; private set; }

    private Vector3 _rel, _vel, _spin;
    private float _radius, _age, _closest = 99f;
    private int _hp;
    private bool _done, _nearChecked;
    private Transform _visual;
    private Renderer _blink;

    public Vector3 Rel => _rel;
    public Vector3 RelVelocity => _vel;
    public float HitRadius => _radius;
    public bool IsTargetable => !_done && _hp > 0;
    public bool IsAimable => IsTargetable && _rel.z > 2f;

    public static EnemyProjectile Fire(Kind kind, Vector3 originRel, Vector3 velocity)
    {
        var p = new GameObject("Enemy" + kind).AddComponent<EnemyProjectile>();
        p.kind = kind;
        p._rel = originRel;
        p._vel = velocity;
        p.transform.position = CombatWorld.ToWorld(originRel);
        p.Build();
        Active.Add(p);
        return p;
    }

    private void Build()
    {
        switch (kind)
        {
            case Kind.Bolt:
                _radius = 0.32f;
                transform.rotation = Quaternion.LookRotation(_vel.sqrMagnitude > 0.01f ? _vel.normalized : Vector3.back);
                CombatFx.Part("Head", transform, CombatFx.SphereMesh, new Color(3f, 2.0f, 0.7f), new Vector3(0f, 0f, 0.12f), new Vector3(0.32f, 0.32f, 0.45f));
                CombatFx.Part("Tail", transform, CombatFx.SphereMesh, new Color(2.2f, 0.22f, 0.04f), new Vector3(0f, 0f, -0.35f), new Vector3(0.24f, 0.24f, 0.8f));
                break;

            case Kind.Plasma:
                _radius = 0.55f;
                _visual = CombatFx.Part("Orb", transform, CombatFx.SphereMesh, new Color(2.3f, 0.18f, 1.7f), Vector3.zero, Vector3.one * 0.85f).transform;
                CombatFx.Part("Core", _visual, CombatFx.SphereMesh, new Color(3f, 2.4f, 3f), new Vector3(0f, 0f, -0.36f), Vector3.one * 0.45f);
                CombatFx.Circle("Halo", transform, 0.62f, 0.05f, new Color(1f, 0.55f, 1f, 0.85f));
                break;

            case Kind.Mine:
                _radius = 0.6f; _hp = 1;
                _visual = CombatFx.Part("Body", transform, CombatFx.OctaMesh, new Color(1.7f, 0.12f, 0.06f), Vector3.zero, Vector3.one * 0.48f).transform;
                _blink = _visual.GetComponent<Renderer>();
                CombatFx.Part("Heart", transform, CombatFx.SphereMesh, new Color(0.35f, 0.02f, 0.02f), Vector3.zero, Vector3.one * 0.45f);
                CombatFx.Circle("Warning", transform, 0.78f, 0.04f, new Color(1f, 0.2f, 0.1f, 0.9f));
                _spin = new Vector3(40f, 90f, 25f);
                CombatWorld.Targets.Add(this);
                break;

            case Kind.Rock:
                _radius = 0.8f; _hp = 2;
                _visual = CombatFx.Part("Rock", transform, CombatFx.RockMesh(0.85f),
                    CombatFx.Lit(new Color(0.45f, 0.36f, 0.3f), new Color(0.22f, 0.09f, 0.03f)), Vector3.zero, Vector3.one).transform;
                CombatFx.Circle("Warning", transform, 1.05f, 0.035f, new Color(1f, 0.55f, 0.1f, 0.8f));
                _spin = Random.onUnitSphere * 140f;
                CombatWorld.Targets.Add(this);
                break;
        }
    }

    void OnDestroy()
    {
        Active.Remove(this);
        CombatWorld.Targets.Remove(this);
    }

    void Update()
    {
        if (_done) return;
        if (!CombatWorld.Running)
        {
            var gm = GameManager.Instance;
            if (gm != null && (gm.GameOver || gm.Victory)) Destroy(gameObject);
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        _age += dt;

        Vector3 previous = _rel;
        _rel += _vel * dt;
        transform.position = CombatWorld.ToWorld(_rel);
        Animate(dt);

        Vector3 hit = CombatWorld.HitPoint;
        float limit = kind == Kind.Mine ? 1.3f : _radius + CombatWorld.ShipHitRadius;
        float distance = CombatWorld.SegmentDistance(previous, _rel, hit);
        if (distance < limit) { HitPlayer(); return; }
        _closest = Mathf.Min(_closest, distance);

        // Passou raspando: recompensa a esquiva
        if (!_nearChecked && _rel.z < hit.z - 0.8f)
        {
            _nearChecked = true;
            var ship = CombatWorld.Ship;
            if (_closest < limit + 0.8f && Time.time - _lastNearMiss > 1.5f && ship != null && !ship.IsInvulnerable)
            {
                _lastNearMiss = Time.time;
                GameManager.Instance?.OnNearMiss();
            }
        }

        if (_vel.z < -0.5f && _rel.z > hit.z)
        {
            float t = (_rel.z - hit.z) / -_vel.z;
            if (t < 1.7f) CombatWorld.ReportThreat(new Vector2(_rel.x + _vel.x * t, _rel.y + _vel.y * t), limit, t);
        }

        if (_rel.z < -6f || _age > 10f || new Vector2(_rel.x, _rel.y).magnitude > 40f)
        {
            _done = true;
            Destroy(gameObject);
        }
    }

    private void Animate(float dt)
    {
        switch (kind)
        {
            case Kind.Plasma:
                _visual.localScale = Vector3.one * 0.85f * (1f + 0.12f * Mathf.Sin(_age * 22f));
                break;
            case Kind.Mine:
                _visual.Rotate(_spin * dt, Space.Self);
                float rate = Mathf.Lerp(28f, 9f, Mathf.Clamp01(_rel.z / 18f));
                _blink.enabled = Mathf.Sin(_age * rate) > -0.35f;
                break;
            case Kind.Rock:
                _visual.Rotate(_spin * dt, Space.Self);
                break;
        }
    }

    private void HitPlayer()
    {
        _done = true;
        var ship = CombatWorld.Ship;
        bool damaged = ship != null && ship.TryTakeHit(1.3f, Label);
        Vector3 impact = CombatWorld.HitPoint + new Vector3(0f, 0f, 2.6f);
        if (kind == Kind.Mine || kind == Kind.Rock)
        {
            CombatFx.Explosion(impact + Vector3.forward, 1.3f, new Color(1f, 0.5f, 0.1f));
            CombatAudio.Explosion(false);
        }
        else
        {
            CombatFx.Spark(impact, damaged ? new Color(1f, 0.25f, 0.1f) : new Color(0.3f, 0.8f, 1f), 0.6f);
        }
        Destroy(gameObject);
    }

    private string Label => kind == Kind.Bolt ? "tiro" : kind == Kind.Plasma ? "plasma" : kind == Kind.Mine ? "mina" : "asteroide";

    public void TakeDamage(int amount)
    {
        if (!IsTargetable) return;
        _hp -= amount;
        if (_hp > 0)
        {
            CombatAudio.Hit();
            CombatFx.Spark(_rel + Vector3.back * _radius, new Color(1f, 0.7f, 0.2f), 0.4f);
            return;
        }
        Detonate();
    }

    private void Detonate()
    {
        _done = true;
        CombatWorld.Targets.Remove(this);
        CombatFx.Explosion(_rel, kind == Kind.Mine ? 2.2f : 1.7f, new Color(1f, 0.55f, 0.12f));
        CombatAudio.Explosion(false);
        GameManager.Instance?.OnEnemyKilled(kind == Kind.Mine ? 40 : 60, kind == Kind.Mine ? "MINA" : "ASTEROIDE");

        // Reação em cadeia: mina detonada perto de uma nave inimiga causa dano nela
        if (kind == Kind.Mine)
        {
            foreach (var s in EnemyShip.Active.ToArray())
                if (s != null && !s.IsDead && Vector3.Distance(s.Rel, _rel) < 3.2f + s.HitRadius) s.TakeDamage(3);
        }
        Destroy(gameObject);
    }

    public static void ClearAll()
    {
        foreach (var p in Active.ToArray())
        {
            if (p == null) continue;
            p._done = true;
            CombatFx.Spark(p._rel, new Color(0.5f, 0.8f, 1f), 0.5f);
            Destroy(p.gameObject);
        }
        Active.Clear();
    }
}
