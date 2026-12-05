using System.Collections;
using UnityEngine;

/// <summary>
/// =========================================================================================
/// MINI-CHEFE "SENTINELA" (versão menor do chefão)
/// =========================================================================================
/// Chega pela lateral, cruza de um lado para o outro e ataca com:
///   - canhões duplos (saia do anel);
///   - leque de 5 tiros em linha (mude de altura; quando avariado, também na vertical);
///   - rasante lateral soltando mina — ótima janela para acertá-lo.
/// Abaixo de 50% de vida fica mais agressivo.
/// =========================================================================================
/// </summary>
public class MiniBossController : BossShip
{
    protected override string BarName => "SENTINELA  -  MINI-CHEFE";
    protected override float IntroDuration => 3.4f;
    protected override float RestBetweenAttacks => Enraged ? 1.1f : 1.6f;

    private bool Enraged => HP * 2 <= ScaledMaxHP;

    private Vector3 _velocity;
    private Vector3? _waypoint;
    private float _time;
    private int _attack;

    protected override Vector3 IntroPosition(float t)
        => CombatWorld.Bezier(new Vector3(side * 17f, 2.5f, 2f), new Vector3(side * 8f, 2.5f, 27f),
                              new Vector3(side * 3f, 0.8f, 17f), t);

    protected override void Think(float dt)
    {
        // Durante a entrada voa de lado, como quem alcança o jogador; depois encara a nave
        _facePlayer = !InIntro || IntroProgress > 0.65f;
        base.Think(dt);
    }

    protected override void Move(float dt)
    {
        _time += dt * (Enraged ? 1.35f : 1f);
        Vector3 target = _waypoint ?? new Vector3(
            side * Mathf.Cos(_time * 0.65f) * 3.1f,
            0.7f + Mathf.Sin(_time * 1.05f) * 1.0f,
            17f + Mathf.Sin(_time * 0.4f) * 2.4f);
        _rel = Vector3.SmoothDamp(_rel, target, ref _velocity, _waypoint.HasValue ? 0.42f : 0.6f, 22f, dt);
    }

    private Vector3 Nose() => _rel + ToPlayer(_rel) * 2.1f;
    private Vector3 Wing(float s) => _rel + new Vector3(s * 1.6f, -0.1f, -1.1f);
    private Vector3 Bay() => _rel + new Vector3(0f, -0.8f, -1f);

    protected override IEnumerator NextAttack()
    {
        int step = _attack++ % 4;
        if (step == 1) return Fan();
        if (step == 3) return SidePass();
        return Twin();
    }

    private IEnumerator Twin()
    {
        int volleys = Enraged ? 3 : 2;
        for (int v = 0; v < volleys; v++)
        {
            yield return StartCoroutine(ChargeAttack(v == 0 ? 0.85f : 0.55f, 0.3f, Nose, 1.25f, new Color(1f, 0.35f, 0.05f), aim =>
            {
                Shoot(EnemyProjectile.Kind.Bolt, Wing(-1f), aim + new Vector3(-0.5f, 0f, 0f), bulletSpeed);
                Shoot(EnemyProjectile.Kind.Bolt, Wing(1f), aim + new Vector3(0.5f, 0f, 0f), bulletSpeed);
            }));
            yield return new WaitForSeconds(0.15f);
        }
    }

    private IEnumerator Fan()
    {
        bool vertical = Enraged && Random.value < 0.5f;
        PhaseHud.Instance?.ShowPopup(vertical ? "LEQUE VERTICAL - DESVIE PARA O LADO" : "LEQUE - SUBA OU DESÇA",
                                     new Color(1f, 0.75f, 0.2f));
        yield return StartCoroutine(ChargePattern(1.05f, 0.48f, Nose, 0.62f, new Color(1f, 0.15f, 0.1f), aim =>
        {
            var targets = new Vector3[5];
            for (int i = 0; i < targets.Length; i++)
            {
                float k = (i - 2) * 1.3f;
                targets[i] = aim + (vertical ? new Vector3(0f, k, 0f) : new Vector3(k, 0f, 0f));
            }
            return targets;
        }, targets =>
        {
            foreach (var p in targets) Shoot(EnemyProjectile.Kind.Bolt, Nose(), p, bulletSpeed * 0.92f);
        }));
    }

    private IEnumerator SidePass()
    {
        float from = _rel.x >= 0f ? 1f : -1f;
        _waypoint = new Vector3(from * 4.2f, 1.1f, 11.5f);
        yield return new WaitForSeconds(0.9f);
        _waypoint = new Vector3(-from * 4.2f, -0.3f, 11f);
        yield return new WaitForSeconds(0.35f);
        yield return StartCoroutine(ChargeAttack(0.65f, 0.3f, Bay, 1.3f, new Color(1f, 0.1f, 0.05f),
            aim => Shoot(EnemyProjectile.Kind.Mine, Bay(), aim, 9.5f)));
        yield return new WaitForSeconds(0.7f);
        _waypoint = null;
        side = -side;
    }

    protected override void NotifySpawner() { }
}
