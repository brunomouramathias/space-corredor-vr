using System.Collections;
using UnityEngine;

/// <summary>
/// Base dos chefes: entrada em cena, barra de vida no topo, ciclo de ataques e morte com
/// explosões em cadeia. Chefes não fogem — só saem destruídos.
/// </summary>
public abstract class BossShip : EnemyShip
{
    [HideInInspector] public Bounds modelBounds;   // tamanho do modelo (espaço local da raiz)

    public bool InIntro { get; private set; }

    public override bool IsTargetable => base.IsTargetable && !InIntro;
    protected override bool CanTakeDamage => !InIntro;
    protected override bool CanRam => false;
    protected override bool ShowsHealthBar => false;
    protected override float ExplosionSize => hitRadius * 2.6f;

    protected float IntroProgress { get; private set; }
    protected bool _busy;
    private float _rest;
    private BossHealthBar _bar;

    protected abstract string BarName { get; }
    protected abstract float IntroDuration { get; }
    protected abstract Vector3 IntroPosition(float t);
    protected abstract void Move(float dt);
    protected abstract IEnumerator NextAttack();
    protected abstract float RestBetweenAttacks { get; }

    protected virtual int BarHP => HP;
    protected virtual int BarMaxHP => ScaledMaxHP;
    protected virtual void SetupBoss() { }

    protected override void OnSpawn()
    {
        InIntro = true;
        _rel = IntroPosition(0f);
        _facePlayer = true;
        SetupBoss();
        _bar = BossHealthBar.GetOrCreate();
        _bar.Show(BarName, BarHP, BarMaxHP);
    }

    protected override void Think(float dt)
    {
        if (InIntro)
        {
            IntroProgress += dt / IntroDuration;
            _rel = IntroPosition(CombatWorld.Smooth(IntroProgress));
            if (IntroProgress >= 1f) { InIntro = false; _rest = 0.7f; }
            return;
        }
        Move(dt);
        if (_busy) return;
        _rest -= dt;
        if (_rest <= 0f) StartCoroutine(AttackCycle());
    }

    private IEnumerator AttackCycle()
    {
        _busy = true;
        yield return StartCoroutine(NextAttack());
        _busy = false;
        _rest = RestBetweenAttacks * CombatWorld.FireDelay;
    }

    protected override void OnDamaged(int amount) => RefreshBar();

    protected void RefreshBar() => _bar?.UpdateHP(BarHP, BarMaxHP);

    public override void Leave() { }

    public override void Die(bool reward)
    {
        if (IsDead) return;
        StopAllCoroutines();
        MarkDead();
        RefreshBar();
        EnemyProjectile.ClearAll();
        PhaseDirector.Instance?.OnBossDying();
        StartCoroutine(DeathSequence(reward));
    }

    private IEnumerator DeathSequence(bool reward)
    {
        float t = 0f, next = 0f;
        while (t < 2.4f)
        {
            t += Time.deltaTime;
            if (t >= next)
            {
                next = t + 0.17f;
                CombatFx.Explosion(_rel + Random.insideUnitSphere * hitRadius * 1.3f + Vector3.back, Random.Range(0.9f, 2.1f), new Color(1f, 0.5f, 0.1f));
                CombatAudio.Explosion(false);
            }
            _rel += new Vector3(0f, -0.5f, 0.6f) * Time.deltaTime;
            transform.position = CombatWorld.ToWorld(_rel);
            transform.Rotate(6f * Time.deltaTime, 0f, 35f * Time.deltaTime);
            yield return null;
        }
        CombatFx.Explosion(_rel, ExplosionSize, new Color(1f, 0.6f, 0.15f));
        CombatFx.Explosion(_rel + new Vector3(1.5f, 0.8f, -1f), ExplosionSize * 0.65f, new Color(1f, 0.25f, 0.08f));
        CombatAudio.Explosion(true);
        _bar?.Hide();
        if (reward && scoreValue > 0) GameManager.Instance?.OnEnemyKilled(scoreValue, displayName, true);
        PhaseDirector.Instance?.OnBossDestroyed(this);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (!IsDead && _bar != null) _bar.Hide();
    }
}
