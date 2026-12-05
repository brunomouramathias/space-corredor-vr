using UnityEngine;
using System.Collections;

/// <summary>
/// =========================================================================================
/// CAÇA (EnemyController - Fighter)
/// =========================================================================================
/// Entra voando ao lado do jogador, assume um flanco à frente e dispara rajadas de 3 tiros.
/// De tempos em tempos cruza para o outro flanco (ótima chance de acertá-lo) e, quando
/// atingido, faz um tonneau de esquiva.
/// =========================================================================================
/// </summary>
public class EnemyController : EnemyShip
{
    [Header("Voo")]
    public float entryTime      = 2.3f;
    public float switchInterval = 6.5f;
    public float retreatAfter   = 28f;

    private bool _entering = true;
    private Vector3 _start, _control, _station, _velocity, _jink;
    private float _t, _fireTimer, _switchTimer, _crossing, _jinkCooldown, _rollTime = -1f, _phase;
    private bool _busy;

    protected override void OnSpawn()
    {
        _phase = Random.value * 10f;
        _start = new Vector3(side * 9.5f, Random.Range(0f, 1.6f), -3f);
        _station = new Vector3(side * Random.Range(2.9f, 3.5f), Random.Range(-0.5f, 1.2f), Random.Range(13.5f, 16.5f));
        _control = new Vector3(side * 7f, _station.y + 1f, 9f);
        _rel = _start;
        _facePlayer = false;
        _fireTimer = fireInterval * 0.4f;
    }

    protected override void Think(float dt)
    {
        if (_entering)
        {
            _t += dt / entryTime;
            _rel = CombatWorld.Bezier(_start, _control, _station, CombatWorld.Smooth(_t));
            _facePlayer = _t > 0.68f;
            if (_t >= 1f) _entering = false;
            return;
        }

        _switchTimer += dt;
        _crossing -= dt;
        _jinkCooldown -= dt;
        if (_switchTimer > switchInterval && !_busy)
        {
            _switchTimer = 0f;
            _crossing = 1.5f;
            _station = new Vector3(-_station.x, Random.Range(-0.7f, 1.4f), Random.Range(11.5f, 15.5f));
        }

        float t = _age + _phase;
        Vector3 target = _station + new Vector3(Mathf.Sin(t * 0.9f) * 0.45f, Mathf.Sin(t * 1.4f) * 0.55f, Mathf.Sin(t * 0.6f) * 1.2f) + _jink;
        target = CombatWorld.ClampToTube(target, 4.4f);
        _rel = Vector3.SmoothDamp(_rel, target, ref _velocity, _crossing > 0f ? 0.55f : 0.32f, 30f, dt);
        _jink = Vector3.Lerp(_jink, Vector3.zero, dt * 1.2f);

        if (_rollTime >= 0f)
        {
            _rollTime += dt / 0.45f;
            _extraRoll = _rollTime < 1f ? 360f * CombatWorld.Smooth(_rollTime) : 0f;
            if (_rollTime >= 1f) _rollTime = -1f;
        }

        if (_busy) return;
        if (_age > retreatAfter) { Leave(); return; }
        _fireTimer += dt;
        if (_crossing <= 0f && _fireTimer >= fireInterval * CombatWorld.FireDelay && AcquireCharge())
            StartCoroutine(BurstRoutine());
    }

    private Vector3 Muzzle() => _rel + ToPlayer(_rel) * 1.4f;

    private IEnumerator BurstRoutine()
    {
        _busy = true;
        bool fired = false;
        Vector3 locked = default;
        yield return StartCoroutine(ChargeAttack(0.8f, 0.34f, Muzzle, 0.85f, new Color(1f, 0.45f, 0.05f),
            aim => { fired = true; locked = aim; }));
        if (fired)
        {
            // Rajada: os 3 tiros vão para o mesmo ponto travado — um desvio bem feito escapa de todos
            for (int i = 0; i < 3 && !IsDead && !IsLeaving; i++)
            {
                Vector3 wing = new Vector3((i - 1) * 0.8f, 0f, 0f);
                Shoot(EnemyProjectile.Kind.Bolt, Muzzle() + wing, locked, bulletSpeed);
                yield return new WaitForSeconds(0.17f);
            }
        }
        ReleaseCharge();
        _fireTimer = 0f;
        _busy = false;
    }

    protected override void OnDamaged(int amount)
    {
        if (_entering || _jinkCooldown > 0f || _busy) return;
        _jinkCooldown = 3f;
        float dir = Mathf.Abs(_station.x) > 2f ? -Mathf.Sign(_station.x) : (Random.value > 0.5f ? 1f : -1f);
        _jink = new Vector3(dir * 1.9f, Random.Range(-0.9f, 0.9f), 0f);
        _rollTime = 0f;
    }

    protected override void OnRammed()
    {
        TakeDamage(3);
        _jink = new Vector3(_rel.x >= CombatWorld.HitPoint.x ? 3f : -3f, 0f, 5f);
    }

    protected override void NotifySpawner() => spawner?.OnEnemyDied(this);
}
