using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// =========================================================================================
/// GERENCIADOR DE CHEGADA DE INIMIGOS (EnemySpawner)
/// =========================================================================================
/// Quem aparece, quantos e em que ritmo é decidido pelo setor atual (PhaseDirector).
/// As naves entram pelas laterais, alternando os lados:
///  - INTERCEPTADOR: rápido, tiros únicos e mergulho avisado;
///  - CAÇA: voa ao lado, rajadas de 3 tiros e esquiva quando atingido;
///  - BOMBARDEIRO: resistente, leque de minas e canhão de plasma.
/// =========================================================================================
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    public Transform playerShip;

    [Header("Tuning")]
    public int   maxSimultaneous  = 4;      // teto global de naves comuns
    public float minSpawnInterval = 3.5f;   // segundos mínimos entre chegadas
    public float spawnAheadZ      = 55f;    // (as entradas agora são pelas laterais)
    public float spawnLateralMin  = 1.5f;
    public float spawnLateralMax  = 3.8f;
    public float corridorLength   = 3300f;

    // Listas de instâncias ativas por tipo
    private readonly List<EnemyDroneController>  _drones   = new();
    private readonly List<EnemyController>       _fighters = new();
    private readonly List<EnemyBomberController> _bombers  = new();

    private float _countdown = 2.5f;
    private float _side = 1f;
    private PhaseDirector.EnemyKind? _featured;

    void Start()
    {
        if (playerShip == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) playerShip = p.transform;
        }
    }

    /// <summary>Novo setor: a primeira nave a chegar é a novidade dele.</summary>
    public void OnPhaseStart(PhaseDirector.EnemyKind featured, float delay)
    {
        _featured = featured;
        _countdown = delay;
    }

    void Update()
    {
        var director = PhaseDirector.Instance;
        if (playerShip == null || director == null || !director.EnemiesAllowed || !CombatWorld.Running) return;

        _drones.RemoveAll(d => d == null || d.IsDead);
        _fighters.RemoveAll(f => f == null || f.IsDead);
        _bombers.RemoveAll(b => b == null || b.IsDead);

        int alive = Count(_drones) + Count(_fighters) + Count(_bombers);
        _countdown -= Time.deltaTime;
        if (alive == 0 && !_featured.HasValue) _countdown = Mathf.Min(_countdown, 1.3f);   // sem céu vazio por muito tempo
        if (_countdown > 0f || alive >= Mathf.Min(maxSimultaneous, director.MaxEnemies)) return;

        _countdown = Mathf.Max(director.Current.interval, minSpawnInterval) * CombatWorld.FireDelay;
        SpawnNext(director.Current);
    }

    private static int Count<T>(List<T> list) where T : EnemyShip
    {
        int n = 0;
        foreach (var s in list)
            if (s != null && !s.IsDead && !s.IsLeaving) n++;
        return n;
    }

    void SpawnNext(PhaseDirector.Phase phase)
    {
        if (_featured.HasValue)
        {
            Spawn(_featured.Value);
            _featured = null;
            return;
        }

        var options = new List<PhaseDirector.EnemyKind>();
        if (phase.drones && Count(_drones) < 2)     { options.Add(PhaseDirector.EnemyKind.Drone);   options.Add(PhaseDirector.EnemyKind.Drone); }
        if (phase.fighters && Count(_fighters) < 2) { options.Add(PhaseDirector.EnemyKind.Fighter); options.Add(PhaseDirector.EnemyKind.Fighter); }
        if (phase.bombers && Count(_bombers) < 1)     options.Add(PhaseDirector.EnemyKind.Bomber);
        if (options.Count > 0) Spawn(options[Random.Range(0, options.Count)]);
    }

    void Spawn(PhaseDirector.EnemyKind kind)
    {
        if (kind == PhaseDirector.EnemyKind.Fighter) SpawnFighter();
        else if (kind == PhaseDirector.EnemyKind.Bomber) SpawnBomber();
        else SpawnDrone();
    }

    private static GameObject NewShip(string objectName)
    {
        var go = new GameObject(objectName);
        go.tag = "Enemy";
        return go;
    }

    private void Launch(EnemyShip ship)
    {
        _side = -_side;
        ship.side = _side;
        ship.spawner = this;
        ship.Initialize();
    }

    // ─── 1. Interceptador ────────────────────────────────────────────────────
    void SpawnDrone()
    {
        var go = NewShip("EnemyDrone");
        if (!EnemyModel.TryAttach(go, "Drone", 1.9f))
            go.AddComponent<ProceduralDroneMesh>().Build();

        var ctrl = go.AddComponent<EnemyDroneController>();
        ctrl.maxHP = 2;
        ctrl.scoreValue = 150;
        ctrl.displayName = "INTERCEPTADOR";
        ctrl.hitRadius = 0.95f;
        ctrl.fireInterval = 2.3f;
        ctrl.bulletSpeed = 25f;
        Launch(ctrl);
        _drones.Add(ctrl);
    }

    // ─── 2. Caça ─────────────────────────────────────────────────────────────
    void SpawnFighter()
    {
        var go = NewShip("EnemyFighter");
        if (!EnemyModel.TryAttach(go, "Fighter", 2.8f))
            go.AddComponent<ProceduralEnemyMesh>().Build();

        var director = PhaseDirector.Instance;
        bool veteran = director != null && director.Index >= 2;
        var ctrl = go.AddComponent<EnemyController>();
        ctrl.maxHP = veteran ? 6 : 5;
        ctrl.scoreValue = 250;
        ctrl.displayName = "CAÇA";
        ctrl.hitRadius = 1.25f;
        ctrl.fireInterval = veteran ? 2.5f : 3f;
        ctrl.bulletSpeed = 27f;
        Launch(ctrl);
        _fighters.Add(ctrl);
    }

    // ─── 3. Bombardeiro ──────────────────────────────────────────────────────
    void SpawnBomber()
    {
        var go = NewShip("EnemyBomber");
        if (!EnemyModel.TryAttach(go, "Bomber", 4.4f))
            go.AddComponent<ProceduralBomberMesh>().Build();

        var ctrl = go.AddComponent<EnemyBomberController>();
        ctrl.maxHP = 11;
        ctrl.scoreValue = 400;
        ctrl.displayName = "BOMBARDEIRO";
        ctrl.hitRadius = 1.8f;
        ctrl.fireInterval = 3.2f;
        Launch(ctrl);
        _bombers.Add(ctrl);
    }

    // ─── Callbacks de saída de cena ──────────────────────────────────────────
    public void OnEnemyDied(EnemyController e) => _fighters.Remove(e);
    public void OnDroneDied()                  => _drones.RemoveAll(d => d == null || d.IsDead);
    public void OnBomberDied()                 => _bombers.RemoveAll(b => b == null || b.IsDead);

    /// <summary>Todas as naves comuns batem em retirada (antes dos chefes).</summary>
    public void RetreatAll()
    {
        foreach (var d in _drones.ToArray())   if (d != null) d.Leave();
        foreach (var f in _fighters.ToArray()) if (f != null) f.Leave();
        foreach (var b in _bombers.ToArray())  if (b != null) b.Leave();
    }

    /// <summary>Remove todas as naves comuns imediatamente.</summary>
    public void ClearAllEnemies()
    {
        foreach (var d in _drones)   if (d != null) Destroy(d.gameObject);
        foreach (var f in _fighters) if (f != null) Destroy(f.gameObject);
        foreach (var b in _bombers)  if (b != null) Destroy(b.gameObject);
        _drones.Clear();
        _fighters.Clear();
        _bombers.Clear();
    }

    /// <summary>Reforços chamados pelo chefão final.</summary>
    public void SpawnReinforcements(int count)
    {
        for (int i = 0; i < count; i++) SpawnDrone();
    }

    // ─── Projétil procedural ────────────────────────────────────────────────
    public static GameObject CreateBulletPrefab(bool isPlayer)
    {
        var go = new GameObject(isPlayer ? "PlayerBullet" : "EnemyBullet");

        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mf.sharedMesh = CreateCapsuleMesh(0.07f, 1.1f);

        Color c = isPlayer ? new Color(0.0f, 0.95f, 1.0f) : new Color(1.0f, 0.35f, 0.0f);
        var mat = CombatFx.Unlit(c * 2.2f);
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.04f;
        trail.startWidth = 0.1f;
        trail.endWidth = 0f;
        trail.sharedMaterial = mat;

        var b = go.AddComponent<BulletBehavior>();
        b.isPlayerBullet = isPlayer;
        b.speed = isPlayer ? 85f : 55f;

        go.SetActive(false);
        return go;
    }

    static Mesh CreateCapsuleMesh(float radius, float height)
    {
        var mesh = new Mesh { name = "BulletCapsule" };
        int seg = 8;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int i = 0; i <= seg; i++)
        {
            float a = i * 2f * Mathf.PI / seg;
            verts.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, -height * 0.5f));
            verts.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius,  height * 0.5f));
        }
        for (int i = 0; i < seg; i++)
        {
            int b0 = i * 2, b1 = i * 2 + 1, b2 = (i + 1) * 2, b3 = (i + 1) * 2 + 1;
            tris.AddRange(new[] { b0, b1, b2, b1, b3, b2 });
        }

        mesh.vertices = verts.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        return mesh;
    }
}
