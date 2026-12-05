using UnityEngine;
using System.Collections;

/// <summary>
/// =========================================================================================
/// BOMBARDEIRO (EnemyBomberController)
/// =========================================================================================
/// Pesado e resistente. Fica mais ao longe e alterna dois ataques:
///   - arremessa um leque de minas (podem ser abatidas; a explosão fere naves próximas);
///   - carrega um canhão de plasma grande e lento.
/// Se demorar demais para ser destruído, bate em retirada (sem pontos).
/// =========================================================================================
/// </summary>
public class EnemyBomberController : EnemyShip
{
    [Header("Voo")]
    public float entryTime    = 3f;
    public float retreatAfter = 30f;

    [Header("Ataques")]
    public float mineSpeed   = 10.5f;
    public float plasmaSpeed = 19f;

    private bool _entering = true, _busy, _useMines = true;
    private Vector3 _start, _control, _station, _velocity;
    private float _t, _attackTimer, _phase;

    protected override void OnSpawn()
    {
        _phase = Random.value * 6f;
        _start = new Vector3(side * 9f, 4.5f, 42f);
        _station = new Vector3(side * 2f, 1.1f, 21f);
        _control = new Vector3(side * 6f, 3.5f, 27f);
        _rel = _start;
        _attackTimer = fireInterval * 0.5f;
    }

    protected override void Think(float dt)
    {
        if (_entering)
        {
            _t += dt / entryTime;
            _rel = CombatWorld.Bezier(_start, _control, _station, CombatWorld.Smooth(_t));
            if (_t >= 1f) _entering = false;
            return;
        }

        float t = _age + _phase;
        Vector3 target = new Vector3(Mathf.Sin(t * 0.45f) * 3f, 0.9f + Mathf.Sin(t * 0.7f) * 0.8f, 21f + Mathf.Sin(t * 0.3f) * 2f);
        _rel = Vector3.SmoothDamp(_rel, target, ref _velocity, 0.8f, 12f, dt);

        if (_busy) return;
        if (_age > retreatAfter) { Leave(); return; }
        _attackTimer += dt;
        if (_attackTimer >= fireInterval * CombatWorld.FireDelay && AcquireCharge())
            StartCoroutine(_useMines ? MineRoutine() : PlasmaRoutine());
    }

    private Vector3 Bay()  => _rel + new Vector3(0f, -0.9f, -1.4f);
    private Vector3 Nose() => _rel + ToPlayer(_rel) * 2.2f;

    private IEnumerator MineRoutine()
    {
        _busy = true;
        yield return StartCoroutine(ChargeAttack(0.7f, 0.3f, Bay, 1.3f, new Color(1f, 0.1f, 0.05f), aim =>
        {
            Vector3[] offsets = { Vector3.zero, new Vector3(2.4f, 0.7f, 0f), new Vector3(-2.4f, -0.5f, 0f) };
            foreach (var o in offsets)
                Shoot(EnemyProjectile.Kind.Mine, Bay() + o * 0.25f, aim + o, mineSpeed);
        }));
        EndAttack();
    }

    private IEnumerator PlasmaRoutine()
    {
        _busy = true;
        yield return StartCoroutine(ChargeAttack(1.05f, 0.42f, Nose, 1.0f, new Color(1f, 0.15f, 0.85f),
            aim => Shoot(EnemyProjectile.Kind.Plasma, Nose(), aim, plasmaSpeed)));
        EndAttack();
    }

    private void EndAttack()
    {
        ReleaseCharge();
        _useMines = !_useMines;
        _attackTimer = 0f;
        _busy = false;
    }

    protected override void OnRammed() => TakeDamage(3);

    protected override void NotifySpawner() => spawner?.OnBomberDied();
}
