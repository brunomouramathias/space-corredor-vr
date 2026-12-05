using System.Collections;
using UnityEngine;

/// <summary>
/// =========================================================================================
/// CHEFÃO FINAL "DREADNOUGHT" (BossController)
/// =========================================================================================
/// Vem de frente, voa o tempo todo e muda de tática conforme perde vida. Todo ataque avisa antes.
///   Estágio 1 (100% a 66%): salvas dos canhões, leque com abertura e anel de fogo (fique no centro).
///   Estágio 2 ( 66% a 33%): chama 2 interceptadores, solta minas e investe de frente (saia da faixa).
///   Estágio 3 (abaixo de 33%): fúria - canhão laser e investidas duplas, com menos descanso.
/// Derrotá-lo conclui a missão.
/// =========================================================================================
/// </summary>
public class BossController : BossShip
{
    protected override string BarName => "DREADNOUGHT  -  CHEFÃO FINAL";
    protected override float IntroDuration => 4.5f;
    protected override float RestBetweenAttacks => Stage == 3 ? 0.75f : Stage == 2 ? 1.05f : 1.35f;
    protected override float ExplosionSize => 8f;

    public int Stage { get; private set; } = 1;

    private const float StationZ    = 23.5f;
    private const float ChargeSpeed = 26f;

    private static readonly Color Red    = new Color(1f, 0.12f, 0.08f);
    private static readonly Color Orange = new Color(1f, 0.45f, 0.08f);
    private static readonly Color Plasma = new Color(1f, 0.2f, 0.85f);

    private Vector3 _velocity, _hold, _chargeVelocity, _returnFrom, _returnVia, _returnTo;
    private bool _holding, _charging;
    private float _returnT = -1f, _time;
    private int _attack;
    private LineRenderer _beam, _beamCore;

    // ─── Voo ─────────────────────────────────────────────────────────────────
    protected override Vector3 IntroPosition(float t)
        => Vector3.Lerp(new Vector3(0f, 3f, 105f), new Vector3(0f, 0.8f, StationZ), t);

    protected override void Move(float dt)
    {
        if (_charging) { _rel += _chargeVelocity * dt; return; }

        if (_returnT >= 0f)
        {
            _returnT += dt / 1.7f;
            _rel = CombatWorld.Bezier(_returnFrom, _returnVia, _returnTo, CombatWorld.Smooth(_returnT));
            if (_returnT >= 1f) { _returnT = -1f; _velocity = Vector3.zero; }
            return;
        }

        _time += dt * (Stage == 3 ? 1.35f : Stage == 2 ? 1.15f : 1f);
        Vector3 target = _holding ? _hold : new Vector3(
            Mathf.Sin(_time * 0.55f) * 2.8f + Mathf.Sin(_time * 1.3f) * 0.7f,
            0.6f + Mathf.Sin(_time * 0.83f) * 1.2f,
            StationZ + Mathf.Sin(_time * 0.43f) * 2.8f);
        _rel = Vector3.SmoothDamp(_rel, target, ref _velocity, _holding ? 0.35f : 0.55f, 25f, dt);
    }

    protected override void ApplyPose(float dt, bool snap)
    {
        if (!_charging && _returnT < 0f) { base.ApplyPose(dt, snap); return; }
        transform.position = CombatWorld.ToWorld(_rel);
        Vector3 forward = _charging ? _chargeVelocity.normalized : Vector3.back;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-8f * dt));
    }

    // ─── Estágios ────────────────────────────────────────────────────────────
    protected override void OnDamaged(int amount)
    {
        base.OnDamaged(amount);
        float life = HP / (float)ScaledMaxHP;
        if (Stage == 1 && life <= 0.66f)
        {
            Stage = 2;
            _attack = 0;
            Popup("O CHEFÃO CHAMOU REFORÇOS!", Red, 2.5f);
            CombatAudio.Alarm();
            PhaseDirector.Instance?.CallReinforcements(2);
        }
        else if (Stage == 2 && life <= 0.33f)
        {
            Stage = 3;
            _attack = 0;
            Popup("MODO FÚRIA!  CUIDADO COM O LASER", Red, 2.5f);
            CombatAudio.Alarm();
        }
    }

    protected override IEnumerator NextAttack()
    {
        int step = _attack++;
        if (Stage == 1)
        {
            if (step % 3 == 0) return Volleys(3);
            if (step % 3 == 1) return Fan();
            return Ring();
        }
        if (Stage == 2)
        {
            switch (step % 5)
            {
                case 0:  return HeadOnCharge();
                case 1:  return Volleys(3);
                case 2:  return Fan();
                case 3:  return Mines();
                default: return Ring();
            }
        }
        switch (step % 5)
        {
            case 0:  return LaserCannon();
            case 1:  return DoubleCharge();
            case 2:  return Volleys(4);
            case 3:  return Ring();
            default: return Fan();
        }
    }

    // ─── Ataques ─────────────────────────────────────────────────────────────
    private Vector3 Nose() => _rel + ToPlayer(_rel) * 3.8f;
    private Vector3 Wing(float s) => _rel + new Vector3(s * 3f, -0.4f, -2f);
    private Vector3 Bay() => _rel + new Vector3(0f, -1.6f, -2.5f);

    private static void Popup(string text, Color color, float duration = 1.8f) => PhaseHud.Instance?.ShowPopup(text, color, duration);

    private IEnumerator Volleys(int count)
    {
        for (int v = 0; v < count; v++)
        {
            float spread = v % 2 == 0 ? 0.55f : 0.3f;
            yield return StartCoroutine(ChargeAttack(v == 0 ? 0.8f : 0.5f, 0.28f, Nose, 1.15f, Orange, aim =>
            {
                Shoot(EnemyProjectile.Kind.Bolt, Wing(-1f), aim + new Vector3(-spread, 0f, 0f), bulletSpeed);
                Shoot(EnemyProjectile.Kind.Bolt, Wing( 1f), aim + new Vector3( spread, 0f, 0f), bulletSpeed);
                if (Stage == 3) Shoot(EnemyProjectile.Kind.Bolt, Nose(), aim, bulletSpeed * 1.1f);
            }));
        }
    }

    /// <summary>Leque de tiros em linha com um vão ao lado da nave: passe pelo vão.</summary>
    private IEnumerator Fan()
    {
        bool vertical = Stage >= 2 && Random.value < 0.5f;
        int open = Random.value < 0.5f ? -1 : 1;
        Popup(vertical ? "LEQUE VERTICAL  -  PASSE PELA ABERTURA" : "LEQUE  -  PASSE PELA ABERTURA", Orange);
        yield return StartCoroutine(ChargePattern(1.15f, 0.55f, Nose, 0.6f, Red, aim =>
        {
            var targets = new Vector3[5];
            int n = 0;
            for (int i = -3; i <= 3; i++)
            {
                if (i == open || i == open * 2) continue;
                float k = i * 1.3f;
                targets[n++] = aim + (vertical ? new Vector3(0f, k, 0f) : new Vector3(k, 0f, 0f));
            }
            return targets;
        }, targets =>
        {
            foreach (var p in targets) Shoot(EnemyProjectile.Kind.Bolt, Nose(), p, bulletSpeed * 0.9f);
        }));
    }

    /// <summary>Anel de tiros em volta da nave (fique parado) seguido de um plasma no centro (agora saia).</summary>
    private IEnumerator Ring()
    {
        Popup("ANEL DE FOGO  -  FIQUE NO CENTRO, DEPOIS SAIA", new Color(0.4f, 0.9f, 1f));
        yield return StartCoroutine(ChargePattern(1.0f, 0.5f, Nose, 0.5f, Orange, aim =>
        {
            var targets = new Vector3[8];
            for (int i = 0; i < targets.Length; i++)
            {
                float a = i * Mathf.PI * 2f / targets.Length;
                targets[i] = aim + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 2.1f;
            }
            return targets;
        }, targets =>
        {
            foreach (var p in targets) Shoot(EnemyProjectile.Kind.Bolt, Nose(), p, bulletSpeed * 0.85f);
        }));
        yield return new WaitForSeconds(0.5f);
        yield return StartCoroutine(ChargeAttack(0.8f, 0.4f, Nose, 1.15f, Plasma,
            aim => Shoot(EnemyProjectile.Kind.Plasma, Nose(), aim, 19f)));
    }

    private IEnumerator Mines()
    {
        Popup("MINAS!  ATIRE NELAS OU DESVIE", Orange);
        yield return StartCoroutine(ChargeAttack(0.75f, 0.35f, Bay, 1.35f, Red, aim =>
        {
            Vector3[] offsets =
            {
                Vector3.zero, new Vector3(2.5f, 0.8f, 0f), new Vector3(-2.5f, -0.8f, 0f), new Vector3(0.4f, -2.5f, 0f),
            };
            foreach (var o in offsets) Shoot(EnemyProjectile.Kind.Mine, Bay() + o * 0.4f, aim + o, 10.5f);
        }));
    }

    private static Vector3 Lane()
    {
        Vector3 hit = CombatWorld.HitPoint;
        Vector2 xy = Vector2.ClampMagnitude(new Vector2(hit.x, hit.y), 3.8f);
        return new Vector3(xy.x, xy.y, hit.z);
    }

    /// <summary>Investida de frente: o anel grande segue a nave, trava, e o chefão passa por ali.</summary>
    private IEnumerator HeadOnCharge()
    {
        Popup("INVESTIDA!  SAIA DA FRENTE", Red);
        const float charge = 1.5f, lockBefore = 0.65f;
        Vector3 lane = Lane();
        var warning = EnemyTelegraph.Create(() => _rel + new Vector3(0f, 0f, -3.5f), 2.3f, Red);
        CombatAudio.EnemyCharge();
        SetWarning(Red);

        float t = 0f;
        while (t < charge)
        {
            if (!CombatWorld.Running) { warning.Dispose(); SetWarning(null); _holding = false; yield break; }
            t += Time.deltaTime;
            bool locked = t >= charge - lockBefore;
            if (!locked) lane = Lane();
            _holding = true;
            _hold = new Vector3(lane.x, lane.y, StationZ + 2f);
            warning.Tick(lane, t / charge, locked, charge - t);
            yield return null;
        }
        warning.Dispose();

        _chargeVelocity = (lane - _rel).normalized * ChargeSpeed * CombatWorld.ShotSpeed;
        _charging = true;
        CombatAudio.Laser();
        bool hit = false;
        while (_rel.z > -9f && CombatWorld.Running)
        {
            Vector3 me = CombatWorld.HitPoint;
            if (!hit && Mathf.Abs(_rel.z - me.z) < 2f && Vector2.Distance(_rel, me) < 2.2f)
                hit = CombatWorld.Ship != null && CombatWorld.Ship.TryTakeHit(2f, "investida do chefão");
            CombatWorld.ReportThreat(new Vector2(lane.x, lane.y), 2.4f, Mathf.Max(0f, (_rel.z - 2f) / ChargeSpeed));
            yield return null;
        }

        // Volta por cima do túnel até a posição de combate
        _charging = false;
        _holding = false;
        _returnFrom = _rel;
        _returnVia = new Vector3(_rel.x >= 0f ? 11f : -11f, 10f, 14f);
        _returnTo = new Vector3(0f, 0.8f, StationZ);
        _returnT = 0f;
        SetWarning(null);
        while (_returnT >= 0f) yield return null;
    }

    private IEnumerator DoubleCharge()
    {
        yield return StartCoroutine(HeadOnCharge());
        yield return StartCoroutine(HeadOnCharge());
    }

    /// <summary>Canhão principal: um feixe contínuo na faixa travada. Saia da linha antes do disparo.</summary>
    private IEnumerator LaserCannon()
    {
        Popup("CANHÃO PRINCIPAL!  SAIA DA LINHA VERMELHA", Red, 2.2f);
        const float charge = 1.7f, lockBefore = 0.9f, active = 0.75f;
        Vector3 lane = CombatWorld.HitPoint;
        var warning = EnemyTelegraph.Create(Nose, 1.25f, Red);
        CombatAudio.EnemyCharge();

        float t = 0f;
        while (t < charge)
        {
            if (!CombatWorld.Running) { warning.Dispose(); _holding = false; yield break; }
            t += Time.deltaTime;
            bool locked = t >= charge - lockBefore;
            if (!locked) lane = CombatWorld.HitPoint;
            else if (!_holding) { _holding = true; _hold = _rel; }
            warning.Tick(lane, t / charge, locked, charge - t);
            yield return null;
        }
        warning.Dispose();

        if (_beam == null)
        {
            _beam     = CombatFx.Line("Laser", transform, 2, 1.1f, new Color(1f, 0.08f, 0.05f, 0.7f), false, true);
            _beamCore = CombatFx.Line("LaserNucleo", transform, 2, 0.4f, new Color(1f, 0.85f, 0.8f, 1f), false, true);
            _beamCore.sortingOrder = 1;
        }
        _beam.enabled = _beamCore.enabled = true;
        CombatAudio.Laser();

        t = 0f;
        bool burned = false;
        while (t < active && CombatWorld.Running)
        {
            t += Time.deltaTime;
            Vector3 from = Nose();
            Vector3 to = lane + (lane - from).normalized * 9f;
            _beam.SetPosition(0, CombatWorld.ToWorld(from));
            _beam.SetPosition(1, CombatWorld.ToWorld(to));
            _beamCore.SetPosition(0, CombatWorld.ToWorld(from));
            _beamCore.SetPosition(1, CombatWorld.ToWorld(to));
            _beam.startWidth = _beam.endWidth = 1.1f * (1f + 0.15f * Mathf.Sin(t * 60f));
            if (!burned && CombatWorld.SegmentDistance(from, to, CombatWorld.HitPoint) < 1.15f)
                burned = CombatWorld.Ship != null && CombatWorld.Ship.TryTakeHit(1.8f, "canhão laser");
            CombatWorld.ReportThreat(new Vector2(lane.x, lane.y), 1.6f, 0f);
            yield return null;
        }
        HideBeam();
        _holding = false;
    }

    private void HideBeam()
    {
        if (_beam != null) _beam.enabled = _beamCore.enabled = false;
    }

    public override void Die(bool reward)
    {
        if (IsDead) return;
        HideBeam();
        _charging = false;
        base.Die(reward);
    }

    protected override void NotifySpawner() { }
}
