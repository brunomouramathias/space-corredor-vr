using System;
using System.Collections;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

/// <summary>
/// =========================================================================================
/// DIRETOR DE FASES (PhaseDirector)
/// =========================================================================================
/// Antes de tudo, um bloqueio de 5 naves fecha a entrada (EntryBlockade).
/// Depois o túnel é dividido em 4 setores, com dificuldade crescente e 3 confrontos com chefes:
///   1. ENTRADA DO TÚNEL        0 -  750 m  interceptadores e poucos obstáculos (aprender a mirar)
///   2. ESQUADRÃO DE CAÇA     750 - 1650 m  caças voando ao lado          -> SENTINELA (mini-chefe)
///   3. CAMPO DE BOMBARDEIO  1650 - 2550 m  bombardeiros e minas          -> COLOSSO (nave-mãe)
///   4. LINHA FINAL          2550 - 3300 m  tudo junto                    -> DREADNOUGHT (chefão)
/// A distância só conta voando livre: durante um chefe o percurso espera.
/// Depois de cada chefe o casco recupera 1 vida.
/// =========================================================================================
/// </summary>
public class PhaseDirector : MonoBehaviour
{
    public static PhaseDirector Instance { get; private set; }

    public enum BossKind { None, Sentinela, Colosso, Dreadnought }
    public enum EnemyKind { Drone, Fighter, Bomber }

    public class Phase
    {
        public string title, tip;
        public float end;                    // fim do setor (metros)
        public BossKind boss;
        public bool drones, fighters, bombers;
        public int maxEnemies, charges;      // naves simultâneas e quantas podem mirar ao mesmo tempo
        public float interval;               // segundos entre chegadas
        public float obstacleFrom, obstacleTo;
        public EnemyKind featured;           // primeira nave do setor
        public Color color;                  // cor dos anéis do túnel
    }

    public static readonly Phase[] Phases =
    {
        new Phase
        {
            title = "ENTRADA DO TÚNEL",
            tip = "Interceptadores ainda patrulham a entrada: continue atirando e desviando.\nO anel vermelho mostra onde o tiro vai passar: saia dele.",
            end = 750f, boss = BossKind.None, drones = true,
            maxEnemies = 2, charges = 1, interval = 3.8f, obstacleFrom = 0f, obstacleTo = 0.18f,
            featured = EnemyKind.Drone, color = new Color(0f, 0.8f, 1f),
        },
        new Phase
        {
            title = "ESQUADRÃO DE CAÇA",
            tip = "Caças voam ao seu lado e atiram em rajadas.\nQuando a mira piscar em branco, mude de posição.",
            end = 1650f, boss = BossKind.Sentinela, drones = true, fighters = true,
            maxEnemies = 2, charges = 1, interval = 4f, obstacleFrom = 0.14f, obstacleTo = 0.3f,
            featured = EnemyKind.Fighter, color = new Color(0.62f, 0.35f, 1f),
        },
        new Phase
        {
            title = "CAMPO DE BOMBARDEIO",
            tip = "Bombardeiros soltam minas. Atire nelas:\na explosão fere as naves próximas.",
            end = 2550f, boss = BossKind.Colosso, drones = true, fighters = true, bombers = true,
            maxEnemies = 2, charges = 2, interval = 4f, obstacleFrom = 0.2f, obstacleTo = 0.38f,
            featured = EnemyKind.Bomber, color = new Color(1f, 0.62f, 0.12f),
        },
        new Phase
        {
            title = "LINHA FINAL",
            tip = "Segure o boost para atirar mais rápido.\nO chefão espera no fim do túnel.",
            end = 3300f, boss = BossKind.Dreadnought, drones = true, fighters = true, bombers = true,
            maxEnemies = 3, charges = 2, interval = 3.5f, obstacleFrom = 0.28f, obstacleTo = 0.5f,
            featured = EnemyKind.Fighter, color = new Color(1f, 0.32f, 0.3f),
        },
    };

    private enum State { Idle, Blockade, Flying, Warning, Boss, Cleared, Done }
    private State _state = State.Idle;

    private Transform _ship;
    private ShipFlightController _shipCtrl;
    private EnemySpawner _spawner;
    private ObstacleGenerator _obstacles;
    private CorridorVisualGuide _guide;
    private EntryBlockade _blockade;
    private bool _calm;
    private float _lastZ;

    public float Distance { get; private set; }
    public int   Index    { get; private set; }
    public Phase Current  => Phases[Index];
    public float PhaseStart  => Index == 0 ? 0f : Phases[Index - 1].end;
    public float TotalLength => Phases[Phases.Length - 1].end;
    public float Progress    => Mathf.Clamp01(Distance / TotalLength);
    public BossShip Boss     { get; private set; }
    public bool  BlockadeActive => _state == State.Blockade;
    public int   BlockadeLeft   => _blockade != null ? _blockade.Remaining : 0;
    public int   BlockadeTotal  => _blockade != null ? _blockade.Total : 0;
    public bool  BossSequence   => _state == State.Warning || _state == State.Boss;
    public bool  EnemiesAllowed => _state == State.Flying;
    public bool  ObstaclesAllowed => _state == State.Flying && (Current.boss == BossKind.None || Current.end - Distance > 90f);

    public float ObstacleProgress
        => Mathf.Lerp(Current.obstacleFrom, Current.obstacleTo, Mathf.InverseLerp(PhaseStart, Current.end, Distance));

    public int MaxEnemies
    {
        get
        {
            int max = Current.maxEnemies;
            if (Index == 0 && Distance < Current.end * 0.4f) max = 1;
            if (GameManager.CurrentDifficulty == GameManager.Difficulty.Hard && Index >= 2) max++;
            if (GameManager.CurrentDifficulty == GameManager.Difficulty.Easy) max = Mathf.Min(max, 2);
            return max;
        }
    }

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Begin(Transform ship, EnemySpawner spawner)
    {
        if (_state != State.Idle) return;
        _ship = ship;
        _shipCtrl = ship != null ? ship.GetComponent<ShipFlightController>() : null;
        _spawner = spawner;
        _lastZ = ship != null ? ship.position.z : 0f;
        _obstacles = Object.FindAnyObjectByType<ObstacleGenerator>();
        _guide = Object.FindAnyObjectByType<CorridorVisualGuide>();
        Distance = 0f;
        PhaseHud.GetOrCreate();
        StartBlockade();
    }

    // ─── Bloqueio da entrada ─────────────────────────────────────────────────
    private static readonly Color BlockadeColor = new Color(1f, 0.45f, 0.08f);

    /// <summary>Antes da fase 1: um esquadrão fecha o túnel. O percurso só começa sem ele.</summary>
    private void StartBlockade()
    {
        Index = 0;
        _state = State.Blockade;
        EnemyShip.MaxSimultaneousCharges = 1;
        if (_guide != null) _guide.SetColor(BlockadeColor, false);
        GameManager.Instance?.SetBossActive(false);
        PhaseHud.Instance?.ShowBanner("BLOQUEIO NA ENTRADA!", "Cinco naves inimigas fecharam o túnel e vão atacar você",
            "Destrua todas para passar. Atire com F, clique, gatilho do controle ou toque.\n" +
            "Anel vermelho = tiro chegando: saia dele. Nave carregando o tiro fica firme: acerte!",
            BlockadeColor, 6f);
        CombatAudio.Alarm();
        _blockade = EntryBlockade.Create();
        Debug.Log("[Fases] Bloqueio da entrada: 5 naves em fileira");
    }

    /// <summary>Chamado quando a última nave do bloqueio cai.</summary>
    public void OnBlockadeCleared()
    {
        if (_state != State.Blockade) return;
        if (_blockade != null) Destroy(_blockade.gameObject);
        _blockade = null;
        StartCoroutine(BlockadeClearedRoutine());
    }

    private IEnumerator BlockadeClearedRoutine()
    {
        _state = State.Cleared;
        Debug.Log("[Fases] Bloqueio destruído");
        EnemyProjectile.ClearAll();
        var gm = GameManager.Instance;
        bool damaged = gm != null && gm.Lives < gm.maxLives;
        gm?.OnEnemyKilled(1000, "BLOQUEIO DESTRUÍDO");
        if (damaged) gm.RepairLife();
        Color green = new Color(0.3f, 1f, 0.45f);
        if (_guide != null) _guide.SetColor(green, false);
        PhaseHud.Instance?.ShowBanner("CAMINHO LIVRE!", "Bloqueio destruído",
            (damaged ? "Casco reparado: +1 vida. " : "") + "Avance até o fim do túnel: três chefes guardam a saída.",
            green, 3.4f);
        CombatAudio.Bonus();
        yield return new WaitForSeconds(3.6f);
        if (!CombatWorld.Running) yield break;
        StartPhase(0);
    }

    private void StartPhase(int index)
    {
        Index = Mathf.Clamp(index, 0, Phases.Length - 1);
        _state = State.Flying;
        Phase p = Current;
        bool hard = GameManager.CurrentDifficulty == GameManager.Difficulty.Hard;
        EnemyShip.MaxSimultaneousCharges = p.charges + (hard && Index >= 1 ? 1 : 0);
        if (_spawner != null) _spawner.OnPhaseStart(p.featured, Index == 0 ? 3.5f : 2.4f);
        if (_guide != null) _guide.SetColor(p.color, false);
        GameManager.Instance?.SetBossActive(false);
        PhaseHud.Instance?.ShowBanner($"FASE {Index + 1}", p.title, p.tip, p.color, 4.2f);
        CombatAudio.Phase();
        Debug.Log($"[Fases] FASE {Index + 1}: {p.title} (até {p.end:F0} m)");
    }

    /// <summary>Avisa a virada do ciclo: onda de ataque ou respiro.</summary>
    private void AnnounceCycle()
    {
        if (_state != State.Flying || CombatWorld.Calm == _calm) return;
        _calm = CombatWorld.Calm;
        PhaseHud.Instance?.ShowPopup(_calm ? "RESPIRO: aproveite" : "ONDA DE ATAQUE!",
            _calm ? new Color(0.4f, 1f, 0.6f) : new Color(1f, 0.55f, 0.15f), 1.5f);
    }

    void Update()
    {
        AnnounceCycle();
        if (_ship == null || _state == State.Idle || !CombatWorld.Running) return;

        float z = _ship.position.z;
        float delta = Mathf.Max(0f, z - _lastZ);
        _lastZ = z;
        if (_state != State.Flying) return;

        // O boost adianta um pouco o percurso, mas não pula os setores
        float cruise = _shipCtrl != null ? _shipCtrl.cruiseSpeed : 30f;
        Distance = Mathf.Min(Distance + Mathf.Min(delta, cruise * 1.35f * Time.deltaTime), Current.end);

        if (Distance >= Current.end - 0.01f)
        {
            if (Current.boss == BossKind.None) StartPhase(Index + 1);
            else StartCoroutine(BossRoutine());
        }
    }

    // ─── Chefes ──────────────────────────────────────────────────────────────
    private static string BossTitle(BossKind kind)
        => kind == BossKind.Sentinela ? "SENTINELA SE APROXIMA" : kind == BossKind.Colosso ? "COLOSSO À FRENTE" : "O DREADNOUGHT CHEGOU";

    private static string BossTip(BossKind kind)
    {
        if (kind == BossKind.Sentinela) return "Mini-chefe: desvie dos leques e acerte durante os rasantes.";
        if (kind == BossKind.Colosso)   return "Nave-mãe: destrua as 2 torretas para abrir o escudo do núcleo.";
        return "Chefão final: leia cada aviso, desvie e atire sem parar. Boa sorte, piloto!";
    }

    private IEnumerator BossRoutine()
    {
        _state = State.Warning;
        BossKind kind = Current.boss;
        Debug.Log($"[Fases] Alerta de chefe: {kind}");
        GameManager.Instance?.SetBossActive(true);
        if (_spawner != null) _spawner.RetreatAll();
        EnemyProjectile.ClearAll();
        if (_obstacles != null) _obstacles.ClearAhead();
        Color red = new Color(1f, 0.1f, 0.08f);
        if (_guide != null) _guide.SetColor(red, true);
        PhaseHud.Instance?.ShowBanner("ALERTA", BossTitle(kind), BossTip(kind), red, 3.4f);
        CombatAudio.Alarm();
        yield return new WaitForSeconds(1.5f);
        CombatAudio.Alarm();
        yield return new WaitForSeconds(1.5f);
        if (!CombatWorld.Running) yield break;

        _state = State.Boss;
        Boss = SpawnBoss(kind);
        Debug.Log($"[Fases] Chefe em cena: {Boss.displayName} (vida {Boss.ScaledMaxHP})");
    }

    private BossShip SpawnBoss(BossKind kind)
    {
        float side = Random.value > 0.5f ? 1f : -1f;
        switch (kind)
        {
            case BossKind.Sentinela:
                return CreateBoss<MiniBossController>("BossSentinela", "Boss", 4.4f, b =>
                {
                    b.displayName = "SENTINELA"; b.maxHP = 28; b.scoreValue = 1500;
                    b.hitRadius = 1.6f; b.bulletSpeed = 25f; b.side = side;
                });
            case BossKind.Colosso:
                return CreateBoss<MothershipController>("BossColosso", "Mothership", 20f, b =>
                {
                    b.displayName = "COLOSSO"; b.maxHP = 80; b.scoreValue = 3000;
                    b.hitRadius = 3f; b.bulletSpeed = 24f;
                });
            default:
                return CreateBoss<BossController>("BossDreadnought", "Boss", 8.5f, b =>
                {
                    b.displayName = "DREADNOUGHT"; b.maxHP = 90; b.scoreValue = 0;
                    b.hitRadius = 2.5f; b.bulletSpeed = 27f;
                });
        }
    }

    private static T CreateBoss<T>(string objectName, string model, float size, Action<T> setup) where T : BossShip
    {
        var go = new GameObject(objectName);
        go.tag = "Enemy";
        if (!EnemyModel.TryAttach(go, model, size, out Bounds bounds))
        {
            var fallback = new GameObject("MalhaProcedural");
            fallback.transform.SetParent(go.transform, false);
            fallback.AddComponent<ProceduralDreadnoughtMesh>();
            fallback.transform.localScale = Vector3.one * (size / 11f);
            bounds = new Bounds(Vector3.zero, new Vector3(size, size * 0.25f, size * 0.75f));
        }
        var boss = go.AddComponent<T>();
        boss.modelBounds = bounds;
        setup(boss);
        boss.Initialize();
        return boss;
    }

    /// <summary>Chamado no instante em que um chefe é abatido (antes das explosões).</summary>
    public void OnBossDying()
    {
        if (_spawner != null) _spawner.RetreatAll();
        EnemyProjectile.ClearAll();
    }

    public void OnBossDestroyed(BossShip boss)
    {
        if (_state != State.Boss || boss != Boss) return;
        Boss = null;
        Debug.Log($"[Fases] Chefe destruído: {boss.displayName}");
        if (Current.boss == BossKind.Dreadnought)
        {
            _state = State.Done;
            CombatAudio.Victory();
            GameManager.Instance?.OnBossDefeated();
            return;
        }
        StartCoroutine(ClearedRoutine());
    }

    private IEnumerator ClearedRoutine()
    {
        _state = State.Cleared;
        GameManager.Instance?.SetBossActive(false);
        GameManager.Instance?.RepairLife();
        Color green = new Color(0.3f, 1f, 0.45f);
        if (_guide != null) _guide.SetColor(green, false);
        PhaseHud.Instance?.ShowBanner("SETOR LIMPO", "CHEFE DESTRUÍDO", "Casco reparado: +1 vida", green, 3.2f);
        CombatAudio.Bonus();
        yield return new WaitForSeconds(3.4f);
        if (!CombatWorld.Running) yield break;
        StartPhase(Index + 1);
    }

    public void CallReinforcements(int count)
    {
        if (_spawner != null) _spawner.SpawnReinforcements(count);
    }

#if UNITY_EDITOR
    /// <summary>Somente nos testes do editor: salta para um setor ou direto para o chefe dele.</summary>
    public void DebugJumpTo(int index, bool toBoss)
    {
        if (_state == State.Idle) return;
        StopAllCoroutines();
        if (_blockade != null) _blockade.Abort();
        _blockade = null;
        if (Boss != null) Destroy(Boss.gameObject);
        Boss = null;
        if (_spawner != null) _spawner.ClearAllEnemies();
        EnemyProjectile.ClearAll();
        if (_obstacles != null) _obstacles.ClearAhead();
        GameManager.Instance?.SetBossActive(false);
        Index = Mathf.Clamp(index, 0, Phases.Length - 1);
        _lastZ = _ship.position.z;
        if (toBoss && Current.boss != BossKind.None) { Distance = Current.end; StartCoroutine(BossRoutine()); }
        else { Distance = PhaseStart; StartPhase(Index); }
    }

    public string DebugState => $"fase {Index + 1} {_state} {Distance:F0} m"
        + (BlockadeActive ? $" | bloqueio {BlockadeLeft}/{BlockadeTotal}" : "")
        + (Boss != null ? $" | {Boss.displayName} {Boss.HP}" : "");
#endif
}
