using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// =========================================================================================
/// CHEFE "COLOSSO" - NAVE-MÃE
/// =========================================================================================
/// Fica parada à frente do jogador e arremessa de tudo. Para vencer:
///   1) destrua as duas torretas laterais;
///   2) com o escudo do núcleo desligado, concentre o fogo no centro.
/// O casco é blindado. Ataques:
///   - asteroides arremessados (dá para destruir com 2 tiros ou desviar);
///   - rajadas das torretas que ainda estiverem vivas;
///   - muralha de plasma com uma abertura (vá para o anel verde);
///   - minas e, com o núcleo exposto, disparos do próprio núcleo.
/// =========================================================================================
/// </summary>
public class MothershipController : BossShip
{
    protected override string BarName => "COLOSSO  -  NAVE-MÃE";
    protected override float IntroDuration => 4.2f;
    protected override float RestBetweenAttacks => CoreExposed ? 0.9f : 1.5f;
    protected override float ExplosionSize => 9f;
    protected override Vector3 TargetCenter => _rel + new Vector3(0f, 0f, -_front * 0.55f);
    public override bool IsAimable => false;   // casco blindado: mire nas torretas e no núcleo

    private const float ParkZ = 34f;
    private static readonly float[] WallGrid = { -3.6f, -1.8f, 0f, 1.8f, 3.6f };
    private static readonly Vector2[] WallGaps =
    {
        new Vector2(-0.9f, -0.9f), new Vector2( 0.9f, -0.9f), new Vector2(-0.9f,  0.9f), new Vector2( 0.9f,  0.9f),
        new Vector2(-2.7f,  0.9f), new Vector2( 2.7f, -0.9f), new Vector2( 0.9f,  2.7f), new Vector2(-0.9f, -2.7f),
    };

    private EnemyPart _left, _right, _core;
    private GameObject _shield;
    private Vector3 _velocity;
    private float _front = 10f, _time, _warnTimer = -10f;
    private int _attack;

    public bool CoreExposed => _left != null && _right != null && _left.Destroyed && _right.Destroyed;
    public bool IsPartVulnerable(EnemyPart part) => !InIntro && (!part.isCore || CoreExposed);

    protected override int BarHP => _core == null ? HP : Mathf.Max(0, _left.hp) + Mathf.Max(0, _right.hp) + Mathf.Max(0, _core.hp);
    protected override int BarMaxHP => _core == null ? ScaledMaxHP : _left.maxHP + _right.maxHP + _core.maxHP;

    // ─── Montagem ────────────────────────────────────────────────────────────
    protected override void SetupBoss()
    {
        Vector3 e = modelBounds.extents;
        if (e.sqrMagnitude < 1f) e = new Vector3(5f, 2f, 10f);
        _front = e.z + 0.4f;
        float tx = Mathf.Clamp(e.x * 0.6f, 2.9f, 3.7f);

        _left  = CreateTurret("TorretaEsquerda", new Vector3( tx, -0.3f, _front), e);
        _right = CreateTurret("TorretaDireita",  new Vector3(-tx, -0.3f, _front), e);
        _core  = CreateCore(new Vector3(0f, 0f, _front + 0.2f));
    }

    private static Material Metal() => CombatFx.Lit(new Color(0.36f, 0.38f, 0.45f), new Color(0.1f, 0.1f, 0.13f));

    private EnemyPart NewPart(string partName, Vector3 local, bool isCore, int hp, float radius)
    {
        var go = new GameObject(partName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = local;
        var part = go.AddComponent<EnemyPart>();
        part.owner = this;
        part.isCore = isCore;
        part.hp = part.maxHP = CombatWorld.ScaledHp(hp);
        part.radius = radius;
        return part;
    }

    private EnemyPart CreateTurret(string partName, Vector3 local, Vector3 extents)
    {
        EnemyPart part = NewPart(partName, local, false, 14, 1.05f);
        Transform t = part.transform;
        Material metal = Metal();

        CombatFx.Part("Base", t, CombatFx.CylinderMesh, metal, new Vector3(0f, -0.25f, 0f), new Vector3(1.55f, 0.28f, 1.55f));
        CombatFx.Part("Domo", t, CombatFx.SphereMesh, metal, Vector3.zero, Vector3.one * 1.2f);
        for (int s = -1; s <= 1; s += 2)
        {
            var barrel = CombatFx.Part("Cano", t, CombatFx.CylinderMesh, metal, new Vector3(s * 0.3f, 0.05f, 0.75f), new Vector3(0.22f, 0.45f, 0.22f));
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        CombatFx.Part("Olho", t, CombatFx.SphereMesh, new Color(3f, 0.3f, 0.08f), new Vector3(0f, 0.05f, 0.5f), Vector3.one * 0.5f);
        part.CacheMaterials();

        var ring = CombatFx.Circle("PontoFraco", t, 1.2f, 0.05f, new Color(1f, 0.85f, 0.1f, 0.9f));
        ring.transform.localPosition = new Vector3(0f, 0f, 0.95f);

        // Braço que prende a torreta ao casco
        Vector3 anchor = new Vector3(local.x * 0.3f, 0f, extents.z * 0.45f);
        Vector3 dir = anchor - local;
        var arm = CombatFx.Part("Braco_" + partName, transform, CombatFx.CylinderMesh, metal, (local + anchor) * 0.5f,
                                new Vector3(0.3f, dir.magnitude * 0.5f, 0.3f));
        arm.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        return part;
    }

    private EnemyPart CreateCore(Vector3 local)
    {
        EnemyPart part = NewPart("Nucleo", local, true, 50, 1.15f);
        Transform t = part.transform;
        CombatFx.Part("Energia", t, CombatFx.SphereMesh, new Color(3f, 1.25f, 0.15f), Vector3.zero, Vector3.one * 1.55f);
        CombatFx.Part("Centro", t, CombatFx.SphereMesh, new Color(3f, 2.7f, 1.6f), new Vector3(0f, 0f, 0.62f), Vector3.one * 0.6f);
        part.CacheMaterials();
        CombatFx.Circle("Aro", t, 1.05f, 0.08f, new Color(1f, 0.5f, 0.1f, 0.95f)).transform.localPosition = new Vector3(0f, 0f, 0.7f);

        _shield = new GameObject("Escudo");
        _shield.transform.SetParent(t, false);
        for (int i = 0; i < 3; i++)
        {
            var c = CombatFx.Circle("Anel" + i, _shield.transform, 1.45f, 0.05f, new Color(0.25f, 0.7f, 1f, 0.85f), 36);
            c.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
        }
        return part;
    }

    // ─── Voo ─────────────────────────────────────────────────────────────────
    protected override Vector3 IntroPosition(float t) => Vector3.Lerp(new Vector3(0f, 2.5f, 100f), new Vector3(0f, 0.6f, ParkZ), t);

    protected override void Move(float dt)
    {
        _time += dt;
        Vector3 target = new Vector3(Mathf.Sin(_time * 0.22f) * 1.1f, 0.6f + Mathf.Sin(_time * 0.37f) * 0.5f, ParkZ);
        _rel = Vector3.SmoothDamp(_rel, target, ref _velocity, 1.2f, 6f, dt);
        if (_shield != null && _shield.activeSelf) _shield.transform.localRotation = Quaternion.Euler(0f, 0f, _time * 70f);
    }

    protected override void ApplyPose(float dt, bool snap)
    {
        transform.position = CombatWorld.ToWorld(_rel);
        transform.rotation = Quaternion.Euler(0f, 180f + Mathf.Sin(_age * 0.35f) * 3f, Mathf.Sin(_age * 0.5f) * 2f);
    }

    // ─── Dano ────────────────────────────────────────────────────────────────
    public override void TakeDamage(int amount)
    {
        if (IsDead) return;
        CombatFx.Spark(CombatWorld.LastImpact, new Color(0.6f, 0.75f, 0.9f), 0.4f);
        CombatAudio.Shield();
        Hint("CASCO BLINDADO - ATIRE NAS TORRETAS");
    }

    public void OnPartHit(EnemyPart part, int amount)
    {
        if (IsDead || part.Destroyed) return;
        if (!IsPartVulnerable(part))
        {
            CombatFx.Spark(CombatWorld.LastImpact, new Color(0.3f, 0.8f, 1f), 0.6f);
            CombatAudio.Shield();
            if (part.isCore) Hint("NÚCLEO COM ESCUDO - DESTRUA AS TORRETAS");
            return;
        }

        part.hp -= amount;
        part.Flash();
        CombatAudio.Hit();
        CombatFx.Spark(CombatWorld.LastImpact, new Color(1f, 0.8f, 0.3f), 0.5f);
        if (part.hp <= 0) DestroyPart(part);
        else RefreshBar();
    }

    private void Hint(string message)
    {
        if (InIntro || Time.time - _warnTimer < 4f) return;
        _warnTimer = Time.time;
        PhaseHud.Instance?.ShowPopup(message, new Color(0.45f, 0.85f, 1f));
    }

    private void DestroyPart(EnemyPart part)
    {
        part.hp = 0;
        RefreshBar();
        CombatFx.Explosion(part.Rel, part.isCore ? 4.5f : 2.8f, new Color(1f, 0.55f, 0.12f));
        CombatAudio.Explosion(true);

        if (part.isCore) { Die(true); return; }

        part.gameObject.SetActive(false);
        GameManager.Instance?.OnEnemyKilled(500, "TORRETA");
        if (CoreExposed)
        {
            if (_shield != null) _shield.SetActive(false);
            PhaseHud.Instance?.ShowPopup("NÚCLEO EXPOSTO!  FOGO NO CENTRO", new Color(1f, 0.8f, 0.2f), 2.5f);
            CombatAudio.Bonus();
        }
    }

    // ─── Ataques ─────────────────────────────────────────────────────────────
    private Vector3 Bay(float s) => _rel + new Vector3(s * 2.2f, -1.9f, -_front * 0.85f);

    protected override IEnumerator NextAttack()
    {
        int step = _attack++;
        if (!CoreExposed)
        {
            switch (step % 4)
            {
                case 0:  return ThrowRocks(4);
                case 1:  return TurretVolley();
                case 2:  return PlasmaWall();
                default: return (step / 4) % 2 == 0 ? Mines() : TurretVolley();
            }
        }
        switch (step % 3)
        {
            case 0:  return PlasmaWall();
            case 1:  return ThrowRocks(5);
            default: return CoreBlast();
        }
    }

    private IEnumerator ThrowRocks(int count)
    {
        PhaseHud.Instance?.ShowPopup("ARREMESSO!  DESVIE OU DESTRUA AS ROCHAS", new Color(1f, 0.65f, 0.2f));
        for (int i = 0; i < count; i++)
        {
            float s = i % 2 == 0 ? -1f : 1f;
            yield return StartCoroutine(ChargeAttack(0.65f, 0.3f, () => Bay(s), 1.35f, new Color(1f, 0.55f, 0.1f),
                aim => Shoot(EnemyProjectile.Kind.Rock, Bay(s), aim, 15f)));
            yield return new WaitForSeconds(0.12f);
        }
    }

    private IEnumerator TurretVolley()
    {
        for (int v = 0; v < 4; v++)
        {
            EnemyPart turret = v % 2 == 0 ? _left : _right;
            if (turret.Destroyed) turret = turret == _left ? _right : _left;
            if (turret.Destroyed) yield break;

            Func<Vector3> muzzle = () => turret.Rel + new Vector3(0f, 0f, -1.1f);
            yield return StartCoroutine(ChargeAttack(0.6f, 0.3f, muzzle, 0.95f, new Color(1f, 0.35f, 0.05f), aim =>
            {
                if (turret.Destroyed) return;
                Shoot(EnemyProjectile.Kind.Bolt, muzzle() + new Vector3(-0.3f, 0f, 0f), aim + new Vector3(-0.28f, 0f, 0f), bulletSpeed);
                Shoot(EnemyProjectile.Kind.Bolt, muzzle() + new Vector3( 0.3f, 0f, 0f), aim + new Vector3( 0.28f, 0f, 0f), bulletSpeed);
            }));
        }
    }

    /// <summary>Parede de esferas de plasma cobrindo o túnel, com uma única abertura sinalizada em verde.</summary>
    private IEnumerator PlasmaWall()
    {
        Vector2 gap = WallGaps[Random.Range(0, WallGaps.Length)];
        Vector3 safeSpot = new Vector3(gap.x, gap.y, 1f);
        PhaseHud.Instance?.ShowPopup("MURALHA DE PLASMA  -  VÁ PARA O ANEL VERDE", new Color(0.35f, 1f, 0.45f), 2.4f);

        var safe = EnemyTelegraph.Create(() => _rel, 1.2f, new Color(0.2f, 1f, 0.35f), false);
        safe.isThreat = false;
        CombatAudio.EnemyCharge();

        const float charge = 1.6f;
        float t = 0f;
        while (t < charge)
        {
            if (IsDead || !CombatWorld.Running) { safe.Dispose(); yield break; }
            t += Time.deltaTime;
            safe.Tick(safeSpot, t / charge, t > charge * 0.55f, charge - t);
            yield return null;
        }

        float z = _rel.z - _front - 1.5f;
        float speed = 12f * CombatWorld.ShotSpeed;
        foreach (float x in WallGrid)
            foreach (float y in WallGrid)
            {
                if (x * x + y * y > 4.7f * 4.7f) continue;
                if (Mathf.Abs(x - gap.x) < 1f && Mathf.Abs(y - gap.y) < 1f) continue;
                EnemyProjectile.Fire(EnemyProjectile.Kind.Plasma, new Vector3(x, y, z), new Vector3(0f, 0f, -speed));
            }
        CombatAudio.EnemyShot();

        // O anel verde continua marcando a abertura até a muralha passar
        float left = z / speed;
        while (left > 0f)
        {
            if (IsDead || !CombatWorld.Running) { safe.Dispose(); yield break; }
            left -= Time.deltaTime;
            safe.Tick(safeSpot, 1f, true, left);
            yield return null;
        }
        safe.Dispose();
    }

    private IEnumerator Mines()
    {
        yield return StartCoroutine(ChargeAttack(0.8f, 0.35f, () => Bay(0f), 1.35f, new Color(1f, 0.1f, 0.05f), aim =>
        {
            Vector3[] offsets = { Vector3.zero, new Vector3(2.6f, 0.9f, 0f), new Vector3(-2.6f, -0.7f, 0f) };
            foreach (var o in offsets) Shoot(EnemyProjectile.Kind.Mine, Bay(0f) + o * 0.3f, aim + o, 10f);
        }));
    }

    private IEnumerator CoreBlast()
    {
        Func<Vector3> muzzle = () => _core.Rel + new Vector3(0f, 0f, -1.4f);
        for (int i = 0; i < 3; i++)
        {
            yield return StartCoroutine(ChargeAttack(0.7f, 0.33f, muzzle, 1.15f, new Color(1f, 0.25f, 0.8f),
                aim => Shoot(EnemyProjectile.Kind.Plasma, muzzle(), aim, 18f)));
        }
    }

    protected override void NotifySpawner() { }
}
