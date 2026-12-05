using UnityEngine;

/// <summary>
/// Projétil do jogador. Voa no referencial da nave (junto com ela pelo túnel) e testa o acerto
/// matematicamente contra todos os alvos registrados, então um tiro rápido não atravessa inimigo.
/// (Os tiros inimigos são tratados por EnemyProjectile.)
/// </summary>
public class BulletBehavior : MonoBehaviour
{
    [HideInInspector] public bool  isPlayerBullet = true;
    [HideInInspector] public float speed          = 85f;
    [HideInInspector] public float lifetime       = 1.3f;

    private Vector3 _rel;
    private float   _timer;
    private bool    _launched, _consumed;

    public void Launch(Vector3 rel)
    {
        _rel = rel;
        _launched = true;
        transform.position = CombatWorld.ToWorld(rel);
    }

    void Update()
    {
        if (_consumed) return;
        if (!_launched) Launch(CombatWorld.ToRel(transform.position));

        Vector3 from = _rel;
        _rel += transform.forward * speed * Time.deltaTime;
        transform.position = CombatWorld.ToWorld(_rel);

        if (isPlayerBullet && TryHit(from, _rel)) return;

        _timer += Time.deltaTime;
        if (_timer >= lifetime || new Vector2(_rel.x, _rel.y).magnitude > 14f) Destroy(gameObject);
    }

    /// <summary>Varre o trecho percorrido no quadro e acerta o primeiro alvo no caminho.</summary>
    private bool TryHit(Vector3 a, Vector3 b)
    {
        Vector3 path = b - a;
        float length = path.magnitude;
        if (length < 0.0001f) return false;
        Vector3 dir = path / length;

        ICombatTarget best = null;
        float bestAt = float.MaxValue;
        var targets = CombatWorld.Targets;
        for (int i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            if (target == null || !target.IsTargetable) continue;
            float r = target.HitRadius + 0.2f;
            Vector3 m = target.Rel - a;
            float along = Vector3.Dot(m, dir);
            float side = m.sqrMagnitude - along * along;
            if (side > r * r) continue;
            float half = Mathf.Sqrt(r * r - side);
            if (along + half < 0f || along - half > length) continue;
            float at = Mathf.Max(0f, along - half);
            if (at < bestAt) { bestAt = at; best = target; }
        }
        if (best == null) return false;

        _consumed = true;
        CombatWorld.LastImpact = a + dir * bestAt;
        best.TakeDamage(1);
        Destroy(gameObject);
        return true;
    }
}
