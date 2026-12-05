using UnityEngine;

/// <summary>
/// Sistema de tiro do jogador.
/// Mouse0, tecla F, toque ou gatilho do controle disparam projéteis neon ciano.
/// A cadência aumenta com o Boost. Uma mira assistida leve corrige o tiro quando o alvo
/// já está quase na frente da nave (o retículo fica vermelho).
/// </summary>
public class PlayerGun : MonoBehaviour
{
    [Header("Fire Rate")]
    public float normalFireRate  = 0.28f;   // segundos entre tiros normal
    public float boostFireRate   = 0.12f;   // segundos entre tiros com Boost

    [Header("Bullet")]
    public float bulletSpeed = 85f;         // velocidade relativa à nave
    public float bulletLifetime = 2.5f;

    [Header("Muzzle")]
    public Transform muzzlePoint;           // ponto de saída do tiro (opcional)

    [Header("Mira assistida")]
    [Tooltip("Folga lateral (m) em volta do alvo em que o tiro é corrigido")]
    public float assistMargin = 1.1f;
    public float assistRange  = 60f;

    /// <summary>Alvo travado pela mira assistida (null se não houver).</summary>
    public ICombatTarget LockTarget { get; private set; }

#if UNITY_EDITOR
    [System.NonSerialized] public bool debugFire;   // piloto automático dos testes
#endif

    // Estado
    private float _cooldown;
    private ShipFlightController _ship;
    private GameObject _bulletTemplate;

    void Start()
    {
        _ship = GetComponent<ShipFlightController>();

        // Cria template de projétil do jogador em runtime
        _bulletTemplate = EnemySpawner.CreateBulletPrefab(isPlayer: true);
    }

    void Update()
    {
        if (GameManager.Instance != null &&
            (GameManager.Instance.GameOver || GameManager.Instance.WaitingToStart || GameManager.Instance.Victory))
        {
            LockTarget = null;
            return;
        }

        LockTarget = FindTarget(MuzzleRel());
        _cooldown -= Time.deltaTime;

        // Disparo com Mouse, Tecla F, Gatilho/Botão do Controle Bluetooth ou Provedor VR
        bool fireInput = UniversalInput.GetMouseButton(0)
                      || UniversalInput.GetKey(KeyCode.F)
                      || UniversalInput.GetGamepadFireButton()
                      || (VRInputProvider.Instance != null && VRInputProvider.Instance.IsFiring);
#if UNITY_EDITOR
        fireInput |= debugFire;
#endif
        float rate     = (_ship != null && _ship.IsBoosting) ? boostFireRate : normalFireRate;

        if (fireInput && _cooldown <= 0f && Time.timeScale > 0f)
        {
            _cooldown = rate;
            Fire();
        }
    }

    private Vector3 MuzzleRel()
    {
        Vector3 world = muzzlePoint != null ? muzzlePoint.position : transform.position + Vector3.forward * 1.5f;
        return CombatWorld.ToRel(world);
    }

    private ICombatTarget FindTarget(Vector3 muzzle)
    {
        ICombatTarget best = null;
        float bestScore = float.MaxValue;
        var targets = CombatWorld.Targets;
        for (int i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            if (target == null || !target.IsAimable) continue;
            Vector3 d = target.Rel - muzzle;
            if (d.z < 3f || d.z > assistRange) continue;
            float lateral = new Vector2(d.x, d.y).magnitude;
            float limit = target.HitRadius + assistMargin;
            if (lateral > limit) continue;
            float score = lateral / limit + d.z * 0.012f;
            if (score < bestScore) { bestScore = score; best = target; }
        }
        return best;
    }

    void Fire()
    {
        if (_bulletTemplate == null) return;

        Vector3 muzzle = MuzzleRel();
        Vector3 direction = Vector3.forward;
        ICombatTarget target = FindTarget(muzzle);
        if (target != null)
        {
            float time = Vector3.Distance(target.Rel, muzzle) / bulletSpeed;
            direction = (target.Rel + target.RelVelocity * time - muzzle).normalized;
        }

        var go = Instantiate(_bulletTemplate, CombatWorld.ToWorld(muzzle), Quaternion.LookRotation(direction));
        go.SetActive(true);

        var b = go.GetComponent<BulletBehavior>();
        if (b != null)
        {
            b.isPlayerBullet = true;
            b.speed          = bulletSpeed;
            b.lifetime       = Mathf.Min(bulletLifetime, 1.3f);
            b.Launch(muzzle);
        }
        CombatAudio.PlayerShot();

        // Garante destruição mesmo se o BulletBehavior não funcionar
        Destroy(go, bulletLifetime + 0.1f);
    }
}
