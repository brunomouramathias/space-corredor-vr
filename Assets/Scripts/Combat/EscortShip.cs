using System.Collections;
using UnityEngine;

/// <summary>
/// =========================================================================================
/// NAVE DO BLOQUEIO (EscortShip)
/// =========================================================================================
/// As cinco naves que fecham a entrada do túnel:
///   1. surgem no fundo e formam uma fileira reta, de frente para o jogador, com escudo;
///   2. saem da fileira uma de cada vez, com um tonneau;
///   3. voam "de ré" à frente do jogador, sem parar, e tentam escapar quando ficam na mira ou
///      levam tiro. Enquanto carregam o canhão elas firmam o voo: é a hora de acertar.
/// Quem decide a vez de cada uma atirar é o EntryBlockade, para nunca virem tiros demais.
/// =========================================================================================
/// </summary>
public class EscortShip : EnemyShip
{
    public enum Mode { Arriving, Formation, Duel }
    public Mode State { get; private set; } = Mode.Arriving;

    [HideInInspector] public Vector3 origin;          // de onde surge, no fundo do túnel
    [HideInInspector] public Vector3 formationSlot;   // lugar na fileira
    [HideInInspector] public float   arrivalDelay;
    public float arrivalTime = 2.2f;

    public bool  IsAttacking { get; private set; }
    public float DuelTime    { get; private set; }
    public bool  CanAttack   => State == Mode.Duel && DuelTime > 1.3f && !IsAttacking && !IsDead && !IsLeaving;

    protected override bool CanTakeDamage => State == Mode.Duel;
    protected override bool CanRam => State == Mode.Duel && base.CanRam;
    public override bool IsAimable => base.IsAimable && State == Mode.Duel;

    private float _t, _moveTimer, _moveEvery = 3.2f, _dodgeCooldown = 1.5f, _aimedTime, _rollTime = -1f, _phase;
    private Vector3 _anchor, _velocity, _dodge;
    private PlayerGun _gun;
    private LineRenderer _shield;

    protected override void OnSpawn()
    {
        _phase = Random.value * 10f;
        _rel = origin;
        _anchor = formationSlot;
        _facePlayer = false;
        _lookOverride = Vector3.back;       // reta, de frente para o jogador

        _shield = CombatFx.Circle("Escudo", transform, hitRadius * 1.05f, 0.04f, new Color(0.35f, 0.75f, 1f, 0.65f), 24);
        _shield.transform.localPosition = new Vector3(0f, 0f, hitRadius * 0.7f);
    }

    protected override void Think(float dt)
    {
        switch (State)
        {
            case Mode.Arriving:
                if (arrivalDelay > 0f) { arrivalDelay -= dt; return; }
                _t += dt / arrivalTime;
                _rel = Vector3.Lerp(origin, formationSlot, CombatWorld.Smooth(_t));
                if (_t >= 1f) State = Mode.Formation;
                break;

            case Mode.Formation:
                // Todas no mesmo compasso: a fileira continua reta
                Vector3 bob = formationSlot + new Vector3(0f, Mathf.Sin(Time.time * 2.4f) * 0.12f, 0f);
                _rel = Vector3.Lerp(_rel, bob, 1f - Mathf.Exp(-8f * dt));
                break;

            case Mode.Duel:
                DuelTime += dt;
                Patrol(dt);
                Watch(dt);
                break;
        }
        Roll(dt);
        _shield.enabled = State != Mode.Duel && Mathf.Sin(Time.time * 7f) > -0.7f;
    }

    /// <summary>Sai da fileira e entra em combate.</summary>
    public void BreakFormation()
    {
        if (State == Mode.Duel || IsDead || IsLeaving) return;
        State = Mode.Duel;
        _lookOverride = null;
        _facePlayer = true;
        _anchor = PickAnchor();
        _moveTimer = 0f;
        _dodge = new Vector3(0f, 1.3f, -2.5f);          // salta para fora da linha
        _rollTime = 0f;
        _velocity = Vector3.zero;
        _shield.enabled = false;
        CombatFx.Spark(_rel + Vector3.back * hitRadius, new Color(0.35f, 0.75f, 1f), 0.9f);   // escudo caindo
    }

    // ─── Voo em combate ──────────────────────────────────────────────────────
    private void Patrol(float dt)
    {
        if (!IsAttacking)
        {
            _moveTimer += dt;
            if (_moveTimer > _moveEvery)
            {
                _moveTimer = 0f;
                _moveEvery = Random.Range(2.8f, 4.2f);
                _anchor = PickAnchor();
            }
        }
        float t = _age + _phase;
        Vector3 sway = new Vector3(Mathf.Sin(t * 1.7f) * 0.7f, Mathf.Sin(t * 2.3f) * 0.45f, Mathf.Sin(t * 0.8f) * 1.1f);
        if (IsAttacking) sway *= 0.3f;                  // firma o voo para atirar: boa hora de acertar
        Vector3 target = CombatWorld.ClampToTube(_anchor + sway + _dodge, 4.3f);
        _rel = Vector3.SmoothDamp(_rel, target, ref _velocity, IsAttacking ? 0.55f : 0.4f, 16f, dt);
        _dodge = Vector3.Lerp(_dodge, Vector3.zero, dt * 1.2f);
    }

    /// <summary>Escolhe um ponto de patrulha à frente, longe das companheiras.</summary>
    private Vector3 PickAnchor()
    {
        Vector3 best = _anchor;
        float bestScore = float.MinValue;
        for (int i = 0; i < 14; i++)
        {
            var candidate = new Vector3(Random.Range(-3.3f, 3.3f), Random.Range(-1.8f, 2.3f), Random.Range(11f, 17f));
            float nearest = 3.5f;
            foreach (var s in Active)
                if (s != this && s is EscortShip other && other.State == Mode.Duel)
                    nearest = Mathf.Min(nearest, Vector2.Distance(candidate, other._anchor));
            float travel = Mathf.Min(Vector2.Distance(candidate, _anchor), 3.5f);
            float score = nearest + travel * 0.4f;
            if (score > bestScore) { bestScore = score; best = candidate; }
        }
        return best;
    }

    /// <summary>Se fica tempo demais na mira, tenta escapar (com intervalo, para continuar justo).</summary>
    private void Watch(float dt)
    {
        _dodgeCooldown -= dt;
        if (_gun == null && CombatWorld.Player != null) _gun = CombatWorld.Player.GetComponent<PlayerGun>();
        bool aimed = _gun != null && ReferenceEquals(_gun.LockTarget, this);
        _aimedTime = aimed ? _aimedTime + dt : 0f;
        if (_aimedTime > 1f && _dodgeCooldown <= 0f && !IsAttacking) Dodge(false);
    }

    private void Dodge(bool roll)
    {
        _dodgeCooldown = Random.Range(2.4f, 3.2f);
        _aimedTime = 0f;
        Vector3 hit = CombatWorld.HitPoint;
        var away = new Vector2(_rel.x - hit.x, _rel.y - hit.y);
        if (away.sqrMagnitude < 0.04f) away = Random.insideUnitCircle;
        Vector2 aside = new Vector2(-away.y, away.x).normalized * (Random.value < 0.5f ? 1f : -1f);
        Vector2 step = (aside + away.normalized * 0.5f).normalized * 1.6f;
        if (new Vector2(_anchor.x + step.x, _anchor.y + step.y).magnitude > 4f) step = -step;
        _dodge = new Vector3(step.x, step.y, 0f);
        if (roll) _rollTime = 0f;
    }

    private void Roll(float dt)
    {
        if (_rollTime < 0f) return;
        _rollTime += dt / 0.55f;
        _extraRoll = _rollTime < 1f ? 360f * CombatWorld.Smooth(_rollTime) : 0f;
        if (_rollTime >= 1f) _rollTime = -1f;
    }

    protected override void OnDamaged(int amount)
    {
        if (_dodgeCooldown <= 0f && !IsAttacking) Dodge(Random.value < 0.5f);
    }

    protected override void OnRammed()
    {
        TakeDamage(2);
        _dodge = new Vector3(_rel.x >= CombatWorld.HitPoint.x ? 2.5f : -2.5f, 1f, 6f);
    }

    public override void Leave()
    {
        _lookOverride = null;
        if (_shield != null) _shield.enabled = false;
        base.Leave();
    }

    // ─── Ataque ──────────────────────────────────────────────────────────────
    /// <summary>Pede um ataque: carga avisada e um tiro (dois no mesmo ponto quando 'twin').</summary>
    public bool TryAttack(bool twin)
    {
        if (!CanAttack || !AcquireCharge()) return false;
        StartCoroutine(ShotRoutine(twin));
        return true;
    }

    private Vector3 Muzzle() => _rel + ToPlayer(_rel) * (hitRadius + 0.2f);

    private IEnumerator ShotRoutine(bool twin)
    {
        IsAttacking = true;
        SetWarning(new Color(1f, 0.25f, 0.05f));
        bool fired = false;
        Vector3 locked = default;
        yield return StartCoroutine(ChargeAttack(1.15f, 0.55f, Muzzle, 0.8f, new Color(1f, 0.32f, 0.08f), aim =>
        {
            fired = true;
            locked = aim;
            Shoot(EnemyProjectile.Kind.Bolt, Muzzle(), aim, bulletSpeed);
        }));
        if (fired && twin)
        {
            yield return new WaitForSeconds(0.25f);
            if (!IsDead && !IsLeaving && CombatWorld.Running) Shoot(EnemyProjectile.Kind.Bolt, Muzzle(), locked, bulletSpeed);
        }
        SetWarning(null);
        ReleaseCharge();
        IsAttacking = false;
    }
}
