using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// =========================================================================================
/// BASE DAS NAVES INIMIGAS (EnemyShip)
/// =========================================================================================
/// - Voam no referencial do jogador: acompanham a nave pelo túnel em vez de só passar.
/// - Entram pelas laterais, se posicionam à frente e atacam.
/// - Todo ataque avisa antes (carga + linha de mira + anel); a mira trava e dá para desviar.
/// - Só saem de cena se forem destruídas ou se baterem em retirada.
/// =========================================================================================
/// </summary>
public abstract class EnemyShip : MonoBehaviour, ICombatTarget
{
    public static readonly List<EnemyShip> Active = new List<EnemyShip>();

    /// <summary>Quantos inimigos comuns podem estar carregando um ataque ao mesmo tempo (por fase).</summary>
    public static int MaxSimultaneousCharges = 1;
    private static int _chargingCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Active.Clear(); _chargingCount = 0; MaxSimultaneousCharges = 1; }

    [Header("Stats")]
    public int    maxHP       = 3;
    public int    scoreValue  = 150;
    public string displayName = "INIMIGO";
    public float  hitRadius   = 0.9f;

    [Header("Tiro")]
    public float bulletSpeed  = 26f;       // velocidade relativa à nave do jogador
    public float fireInterval = 2.6f;

    [Header("Entrada")]
    public float side = 1f;                     // -1 entra pela esquerda, +1 pela direita

    [HideInInspector] public EnemySpawner spawner;
    [HideInInspector] public bool debugHold;    // usado pelos testes no editor

    public int  HP          { get; protected set; }
    public int  ScaledMaxHP { get; protected set; }
    public bool IsDead      { get; private set; }
    public bool IsLeaving   { get; private set; }

    public virtual bool IsTargetable => _initialized && !IsDead && !IsLeaving;
    public virtual bool IsAimable => IsTargetable;
    public Vector3 Rel { get => _rel; set => _rel = value; }
    Vector3 ICombatTarget.Rel => TargetCenter;
    /// <summary>Centro da área atingível (a nave-mãe usa um ponto mais à frente).</summary>
    protected virtual Vector3 TargetCenter => _rel;
    public Vector3 RelVelocity { get; private set; }
    public float HitRadius => hitRadius;

    protected virtual bool  CanTakeDamage   => true;
    protected virtual bool  CanRam          => _age > 1f && !IsLeaving;
    protected virtual bool  ShowsHealthBar  => true;
    protected virtual float ExplosionSize   => Mathf.Max(1.8f, hitRadius * 2.4f);

    protected Vector3 _rel;
    protected float   _age;
    protected float   _extraRoll;
    protected bool    _facePlayer = true;
    protected Vector3? _lookOverride;           // direção fixa (ex.: fileira reta de frente)

    private bool _initialized, _holdsCharge;
    private Material[] _materials;
    private Color[] _emission;
    private float _flashTimer, _barTimer;
    private Color? _warning;
    private LineRenderer _barBack, _barFill;
    private Vector3 _leaveVelocity;

    protected virtual void OnEnable()
    {
        if (!Active.Contains(this)) Active.Add(this);
        if (!CombatWorld.Targets.Contains(this)) CombatWorld.Targets.Add(this);
    }

    protected virtual void OnDisable()
    {
        Active.Remove(this);
        CombatWorld.Targets.Remove(this);
        ReleaseCharge();
    }

    protected virtual void Start() => Initialize();

    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        ScaledMaxHP = CombatWorld.ScaledHp(maxHP);
        HP = ScaledMaxHP;
        _rel = CombatWorld.ToRel(transform.position);
        CacheMaterials();
        OnSpawn();
        ApplyPose(0f, true);
    }

    protected abstract void OnSpawn();
    protected abstract void Think(float dt);
    protected virtual void OnDamaged(int amount) { }
    protected virtual void NotifySpawner() { }

    protected virtual void Update()
    {
        if (!_initialized || IsDead || CombatWorld.Player == null || !CombatWorld.Running) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 before = _rel;
        if (!debugHold)
        {
            _age += dt;
            if (IsLeaving) DoLeave(dt);
            else Think(dt);
        }
        if (this == null || IsDead) return;

        RelVelocity = (_rel - before) / dt;
        ApplyPose(dt, false);
        UpdateTint(dt);
        UpdateHealthBar(dt);
        if (!debugHold && CanRam) CheckRam();
    }

    protected virtual void ApplyPose(float dt, bool snap)
    {
        Vector3 position = CombatWorld.ToWorld(_rel);
        transform.position = position;

        Vector3 look = _lookOverride ?? (_facePlayer
            ? CombatWorld.ToWorld(CombatWorld.HitPoint) - position
            : new Vector3(RelVelocity.x, RelVelocity.y, Mathf.Max(8f, RelVelocity.z + 20f)));
        if (look.sqrMagnitude < 0.01f) return;

        float roll = Mathf.Clamp(-RelVelocity.x * 6f, -40f, 40f);
        Quaternion target = Quaternion.LookRotation(look.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
        Quaternion pose = snap ? target : Quaternion.Slerp(transform.rotation * Quaternion.Euler(0f, 0f, -_lastExtraRoll), target, 1f - Mathf.Exp(-7f * dt));
        _lastExtraRoll = _extraRoll;
        transform.rotation = pose * Quaternion.Euler(0f, 0f, _extraRoll);
    }
    private float _lastExtraRoll;

    // ─── Colisão direta com a nave ───────────────────────────────────────────
    protected void CheckRam()
    {
        if (Vector3.Distance(_rel, CombatWorld.HitPoint) > hitRadius + CombatWorld.ShipHitRadius - 0.15f) return;
        var ship = CombatWorld.Ship;
        if (ship != null && ship.TryTakeHit(1.8f, "colisão com " + displayName)) OnRammed();
    }

    protected virtual void OnRammed() => Die(false);

    // ─── Dano e morte ────────────────────────────────────────────────────────
    public virtual void TakeDamage(int amount = 1)
    {
        if (IsDead) return;
        Initialize();
        Vector3 front = _rel + ToPlayer(_rel) * hitRadius * 0.8f;
        if (!CanTakeDamage)
        {
            CombatFx.Spark(front, new Color(0.3f, 0.8f, 1f), 0.45f);
            CombatAudio.Shield();
            return;
        }
        HP -= amount;
        _flashTimer = 0.09f;
        _barTimer = 5f;
        CombatAudio.Hit();
        CombatFx.Spark(front, new Color(1f, 0.8f, 0.3f), 0.4f);
        if (HP <= 0) { HP = 0; Die(true); return; }
        OnDamaged(amount);
    }

    public virtual void Die(bool reward)
    {
        if (IsDead) return;
        MarkDead();
        CombatFx.Explosion(_rel, ExplosionSize, new Color(1f, 0.55f, 0.1f));
        CombatAudio.Explosion(ExplosionSize > 3.5f);
        if (reward) GameManager.Instance?.OnEnemyKilled(scoreValue, displayName, true);
        NotifySpawner();
        Destroy(gameObject);
    }

    protected void MarkDead()
    {
        IsDead = true;
        ReleaseCharge();
        Active.Remove(this);
        CombatWorld.Targets.Remove(this);
        if (_barBack != null) _barBack.enabled = _barFill.enabled = false;
    }

    /// <summary>Retirada: sai voando para fora do túnel, sem dar pontos.</summary>
    public virtual void Leave()
    {
        if (IsDead || IsLeaving) return;
        Initialize();
        IsLeaving = true;
        StopAllCoroutines();
        ReleaseCharge();
        _warning = null;
        _facePlayer = false;
        _leaveVelocity = new Vector3(_rel.x >= 0f ? 9f : -9f, 4.5f, 14f);
    }

    private void DoLeave(float dt)
    {
        _rel += _leaveVelocity * dt;
        if (Mathf.Abs(_rel.x) > 15f || _rel.y > 11f || _rel.z > 75f || _rel.z < -10f) Despawn();
    }

    /// <summary>Remove sem explosão (saiu do alcance).</summary>
    protected void Despawn()
    {
        if (IsDead) return;
        MarkDead();
        NotifySpawner();
        Destroy(gameObject);
    }

    // ─── Ataques ─────────────────────────────────────────────────────────────
    protected bool AcquireCharge()
    {
        if (_holdsCharge) return true;
        if (_chargingCount >= MaxSimultaneousCharges) return false;
        _chargingCount++;
        _holdsCharge = true;
        return true;
    }

    protected void ReleaseCharge()
    {
        if (!_holdsCharge) return;
        _holdsCharge = false;
        _chargingCount = Mathf.Max(0, _chargingCount - 1);
    }

    /// <summary>
    /// Carrega um ataque: o anel segue a nave do jogador e trava 'lockBefore' segundos antes do disparo.
    /// </summary>
    protected IEnumerator ChargeAttack(float chargeTime, float lockBefore, Func<Vector3> muzzle,
                                       float dangerRadius, Color color, Action<Vector3> fire)
    {
        var warning = EnemyTelegraph.Create(muzzle, dangerRadius, color);
        CombatAudio.EnemyCharge();
        Vector3 aim = CombatWorld.HitPoint;
        float t = 0f;
        while (t < chargeTime)
        {
            if (IsDead || IsLeaving || !CombatWorld.Running) { warning.Dispose(); yield break; }
            t += Time.deltaTime;
            bool locked = t >= chargeTime - lockBefore;
            if (!locked) aim = CombatWorld.HitPoint;
            warning.Tick(aim, t / chargeTime, locked, chargeTime - t);
            yield return null;
        }
        warning.Dispose();
        if (!IsDead && !IsLeaving && CombatWorld.Running) fire(aim);
    }

    /// <summary>Como ChargeAttack, mas com vários alvos calculados a partir da mira (leque, anel, etc.).</summary>
    protected IEnumerator ChargePattern(float chargeTime, float lockBefore, Func<Vector3> muzzle, float dangerRadius,
                                        Color color, Func<Vector3, Vector3[]> pattern, Action<Vector3[]> fire)
    {
        Vector3[] targets = pattern(CombatWorld.HitPoint);
        var warnings = new EnemyTelegraph[targets.Length];
        for (int i = 0; i < targets.Length; i++)
            warnings[i] = EnemyTelegraph.Create(muzzle, dangerRadius, color, i == targets.Length / 2);
        CombatAudio.EnemyCharge();

        float t = 0f;
        while (t < chargeTime)
        {
            if (IsDead || IsLeaving || !CombatWorld.Running) { foreach (var w in warnings) w.Dispose(); yield break; }
            t += Time.deltaTime;
            bool locked = t >= chargeTime - lockBefore;
            if (!locked) targets = pattern(CombatWorld.HitPoint);
            for (int i = 0; i < warnings.Length; i++) warnings[i].Tick(targets[i], t / chargeTime, locked, chargeTime - t);
            yield return null;
        }
        foreach (var w in warnings) w.Dispose();
        if (!IsDead && !IsLeaving && CombatWorld.Running) fire(targets);
    }

    protected EnemyProjectile Shoot(EnemyProjectile.Kind kind, Vector3 muzzle, Vector3 target, float speed)
    {
        CombatAudio.EnemyShot();
        Vector3 direction = (target - muzzle).normalized;
        return EnemyProjectile.Fire(kind, muzzle, direction * speed * CombatWorld.ShotSpeed);
    }

    protected static Vector3 ToPlayer(Vector3 from) => (CombatWorld.HitPoint - from).normalized;

    // ─── Feedback visual ─────────────────────────────────────────────────────
    /// <summary>Faz a nave piscar numa cor de alerta (null desliga).</summary>
    protected void SetWarning(Color? color) => _warning = color;

    private void CacheMaterials()
    {
        var list = new List<Material>();
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r is LineRenderer) continue;
            list.AddRange(r.materials);
        }
        _materials = list.ToArray();
        _emission = new Color[_materials.Length];
        for (int i = 0; i < _materials.Length; i++)
            if (_materials[i].HasProperty("_EmissionColor")) _emission[i] = _materials[i].GetColor("_EmissionColor");
    }

    private bool _tinted;

    private void UpdateTint(float dt)
    {
        _flashTimer -= dt;
        bool flash = _flashTimer > 0f;
        bool blink = !flash && _warning.HasValue && Mathf.Sin(_age * 28f) > 0f;
        if (!flash && !blink && !_tinted) return;
        _tinted = flash || blink;
        for (int i = 0; i < _materials.Length; i++)
        {
            var m = _materials[i];
            if (m == null || !m.HasProperty("_EmissionColor")) continue;
            if (_tinted) m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", flash ? Color.white * 3f : blink ? _warning.Value * 3f : _emission[i]);
        }
    }

    private void UpdateHealthBar(float dt)
    {
        _barTimer -= dt;
        if (!ShowsHealthBar || _barTimer <= 0f)
        {
            if (_barBack != null) _barBack.enabled = _barFill.enabled = false;
            return;
        }
        if (_barBack == null)
        {
            _barBack = CombatFx.Line("HpBack", transform, 2, 0.15f, new Color(0f, 0f, 0f, 0.75f), false, true);
            _barFill = CombatFx.Line("HpFill", transform, 2, 0.1f, Color.green, false, true);
            _barFill.sortingOrder = 1;
        }
        _barBack.enabled = _barFill.enabled = true;
        float width = hitRadius * 1.7f;
        Vector3 left = transform.position + new Vector3(-width * 0.5f, hitRadius + 0.3f, -0.1f);
        float k = Mathf.Clamp01(HP / (float)ScaledMaxHP);
        _barBack.SetPosition(0, left);
        _barBack.SetPosition(1, left + Vector3.right * width);
        _barFill.SetPosition(0, left + Vector3.back * 0.02f);
        _barFill.SetPosition(1, left + Vector3.right * width * k + Vector3.back * 0.02f);
        _barFill.startColor = _barFill.endColor = Color.Lerp(new Color(1f, 0.2f, 0.15f), new Color(0.3f, 1f, 0.35f), k);
    }
}
