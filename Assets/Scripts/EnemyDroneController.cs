using UnityEngine;
using System.Collections;

/// <summary>
/// =========================================================================================
/// INTERCEPTADOR (EnemyDroneController)
/// =========================================================================================
/// Nave leve e rápida. Entra pela lateral, ziguezagueia à frente do jogador disparando tiros
/// únicos (sempre com aviso) e, se sobreviver, avisa e mergulha contra a nave.
/// Dá para desviar do mergulho ou abatê-la no caminho.
/// =========================================================================================
/// </summary>
public class EnemyDroneController : EnemyShip
{
    [Header("Voo")]
    public float entryTime = 1.6f;
    public float diveAfter = 11f;    // segundos em combate antes do mergulho
    public float diveSpeed = 19f;    // velocidade relativa no mergulho

    private enum State { Entry, Station, DiveWarning, Dive }
    private State _state = State.Entry;
    private Vector3 _start, _control, _station, _velocity, _diveVelocity;
    private float _t, _stationTime, _fireTimer, _moveTimer, _phase;
    private bool _busy;

    protected override void OnSpawn()
    {
        _phase = Random.value * 10f;
        _start = new Vector3(side * 11f, Random.Range(-1.5f, 3f), 5f);
        _station = PickStation(side);
        _control = new Vector3(side * 8f, _station.y + 1.5f, 22f);
        _rel = _start;
        _facePlayer = false;
        _fireTimer = fireInterval * 0.45f;
    }

    private static Vector3 PickStation(float s)
        => new Vector3(s * Random.Range(1.3f, 3.2f), Random.Range(-1.1f, 1.9f), Random.Range(12f, 16f));

    protected override void Think(float dt)
    {
        switch (_state)
        {
            case State.Entry:
                _t += dt / entryTime;
                _rel = CombatWorld.Bezier(_start, _control, _station, CombatWorld.Smooth(_t));
                _facePlayer = _t > 0.55f;
                if (_t >= 1f) _state = State.Station;
                break;

            case State.Station:
                Weave(dt);
                Attack(dt);
                break;

            case State.DiveWarning:
                Weave(dt);
                break;

            case State.Dive:
                _rel += _diveVelocity * dt;
                CombatWorld.ReportThreat(new Vector2(_rel.x, _rel.y), hitRadius + CombatWorld.ShipHitRadius,
                                         Mathf.Max(0f, (_rel.z - 1f) / Mathf.Max(1f, -_diveVelocity.z)));
                if (_rel.z < -7f) Despawn();   // errou o mergulho e ficou para trás
                break;
        }
    }

    private void Weave(float dt)
    {
        _stationTime += dt;
        _moveTimer += dt;
        if (_moveTimer > 3.6f && _state == State.Station)
        {
            _moveTimer = 0f;
            float s = Random.value < 0.45f ? -Mathf.Sign(_station.x) : Mathf.Sign(_station.x);
            _station = PickStation(s);
        }
        float t = _age + _phase;
        Vector3 target = _station + new Vector3(Mathf.Sin(t * 2.1f) * 0.8f, Mathf.Sin(t * 2.9f) * 0.55f, Mathf.Sin(t * 1.1f) * 1.2f);
        target = CombatWorld.ClampToTube(target, 4.3f);
        _rel = Vector3.SmoothDamp(_rel, target, ref _velocity, 0.35f, 30f, dt);
    }

    private void Attack(float dt)
    {
        if (_busy) return;
        _fireTimer += dt;
        if (_stationTime > diveAfter && AcquireCharge()) { StartCoroutine(DiveRoutine()); return; }
        if (_fireTimer >= fireInterval * CombatWorld.FireDelay && AcquireCharge()) StartCoroutine(ShotRoutine());
    }

    private Vector3 Muzzle() => _rel + ToPlayer(_rel) * 1.0f;

    private IEnumerator ShotRoutine()
    {
        _busy = true;
        yield return StartCoroutine(ChargeAttack(0.75f, 0.32f, Muzzle, 0.72f, new Color(1f, 0.3f, 0.1f),
            aim => Shoot(EnemyProjectile.Kind.Bolt, Muzzle(), aim, bulletSpeed)));
        ReleaseCharge();
        _fireTimer = 0f;
        _busy = false;
    }

    private IEnumerator DiveRoutine()
    {
        _busy = true;
        _state = State.DiveWarning;
        SetWarning(new Color(1f, 0.05f, 0.02f));
        yield return StartCoroutine(ChargeAttack(1.0f, 0.42f, Muzzle, 1.25f, new Color(1f, 0.05f, 0.05f), aim =>
        {
            _state = State.Dive;
            _diveVelocity = (aim - _rel).normalized * diveSpeed * CombatWorld.ShotSpeed;
            CombatAudio.EnemyShot();
        }));
        if (_state == State.DiveWarning) { _state = State.Station; _busy = false; _stationTime = 0f; ReleaseCharge(); SetWarning(null); }
    }

    protected override void OnDamaged(int amount)
    {
        // Avariado, às vezes parte logo para o mergulho
        if (_state == State.Station && !_busy && Random.value < 0.35f) _stationTime = diveAfter;
    }

    protected override void NotifySpawner() => spawner?.OnDroneDied();
}
