using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gerador procedural de obstáculos com dificuldade progressiva e
/// padrões anti-hack que forçam o jogador a se mover do centro.
/// </summary>
public class ObstacleGenerator : MonoBehaviour
{
    [Header("Corridor Settings")]
    public float corridorLength = 300f;
    [Tooltip("Raio do corredor cilíndrico estreito")]
    public float corridorRadius = 5.0f;

    [Header("Obstacle Prefabs")]
    public GameObject gridCubePrefab;
    public GameObject ringGatePrefab;
    public GameObject sphereObstaclePrefab;

    [Header("Reference")]
    public Transform playerShip;

    // Campos de compatibilidade (agora gerenciados dinamicamente pelo DifficultyManager)
    [System.NonSerialized] public float spawnInterval = 2.2f;
    [System.NonSerialized] public int obstaclesPerWave = 5;
    [System.NonSerialized] public float obstacleSpeed = 10f;

    // Estado interno
    private float _nextSpawnZ = 90f;
    private readonly List<GameObject> _active = new();
    private bool _initialWavesSpawned = false;

    private bool _paused;

    // ─── Dificuldade dinâmica ────────────────────────────────────────────────
    private float Progress
    {
        get
        {
            if (PhaseDirector.Instance != null) return PhaseDirector.Instance.ObstacleProgress;
            return playerShip != null ? Mathf.Clamp01(playerShip.position.z / corridorLength) : 0f;
        }
    }

    // ─── Padrões de obstáculo ────────────────────────────────────────────────
    private enum WavePattern
    {
        Random,          // distribuição aleatória padrão
        CenterBlock,     // cubo(s) diretamente no centro (z=0, y=0)
        CrossSweep,      // cruz: bloqueia X e Y simultaneamente
        SpiralRing,      // anel de esferas em volta do eixo
        Gauntlet,        // corredor de cubos nas laterais + centro
        WallWithHole,    // "parede" de cubos com buraco em posição aleatória
        CenterTunnel,    // obstáculos em cima e baixo, forçando desvio lateral
    }

    void Start()
    {
        // Sincroniza com o corridorLength do GameManager
        if (GameManager.Instance != null)
            corridorLength = GameManager.Instance.totalCorridorLength;

        if (playerShip == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) playerShip = p.transform;
            else
            {
                var ctrl = Object.FindAnyObjectByType<ShipFlightController>();
                if (ctrl != null) playerShip = ctrl.transform;
            }
        }
    }


    void Update()
    {
        if (playerShip == null) return;

        bool waiting = GameManager.Instance != null && GameManager.Instance.WaitingToStart;
        if (waiting) return;

        float p = Progress;
        float interval = DifficultyManager.SpawnInterval(p);

        // Spawn conforme o jogador avança (pausa no bloqueio da entrada, perto dos chefes e nas batalhas)
        var director = PhaseDirector.Instance;
        bool allowed = director != null ? director.ObstaclesAllowed : p < 0.95f;
        if (!allowed)
        {
            _paused = true;
        }
        else
        {
            if (_paused || !_initialWavesSpawned)
            {
                // Ao (re)começar, longe: nada de ondas surgindo em cima da nave
                _paused = false;
                _nextSpawnZ = Mathf.Max(_nextSpawnZ, playerShip.position.z + 90f);
            }
            if (!_initialWavesSpawned)
            {
                // Pré-popula o corredor com duas ondas suaves (sem cubos no centro)
                _initialWavesSpawned = true;
                for (int i = 0; i < 2; i++) SpawnWave(warmup: true);
            }
            if (playerShip.position.z + 60f > _nextSpawnZ)
                SpawnWave(warmup: false);
        }

        // Mover obstáculos em direção ao jogador
        float speed = DifficultyManager.ObstacleSpeed(p);
        if (speed > 0f)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] == null) { _active.RemoveAt(i); continue; }
                _active[i].transform.Translate(Vector3.back * speed * Time.deltaTime, Space.World);
                if (_active[i].transform.position.z < playerShip.position.z - 20f)
                {
                    Destroy(_active[i]);
                    _active.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>Limpa o trecho à frente (usado antes dos chefes).</summary>
    public void ClearAhead()
    {
        float behind = playerShip != null ? playerShip.position.z - 5f : float.MinValue;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            GameObject obstacle = _active[i];
            if (obstacle == null) { _active.RemoveAt(i); continue; }
            if (obstacle.transform.position.z < behind) continue;
            CombatFx.Spark(CombatWorld.ToRel(obstacle.transform.position), new Color(0.4f, 0.9f, 1f), 1.4f);
            Destroy(obstacle);
            _active.RemoveAt(i);
        }
    }

    void SpawnWave(bool warmup)
    {
        float p       = Progress;
        float waveZ   = _nextSpawnZ;
        _nextSpawnZ  += DifficultyManager.SpawnInterval(p) * 10f;

        int   qty     = DifficultyManager.ObstaclesPerWave(p);
        float ringCh  = DifficultyManager.RingChance(p);
        float sphCh   = DifficultyManager.SphereChance(p);
        float sweepCh = DifficultyManager.CenterSweepChance(p);

        // Warmup: ondas iniciais mais suaves, mas JÁ colocam 1 obstáculo perto do eixo
        if (warmup)
        {
            for (int i = 0; i < qty; i++)
            {
                float z = waveZ + Random.Range(0f, 30f);
                // 1 em cada 3 cubos vai para perto do eixo central
                bool nearCenter = (i % 3 == 0);
                SpawnRandomCube(z, avoidCenter: !nearCenter);
            }
            return;
        }

        // ─── Escolha de padrão ────────────────────────────────────────────────
        WavePattern pattern = ChoosePattern(p, sweepCh, ringCh);

        switch (pattern)
        {
            case WavePattern.CenterBlock:
                SpawnCenterBlock(waveZ, qty);
                break;

            case WavePattern.CrossSweep:
                SpawnCrossSweep(waveZ, qty);
                break;

            case WavePattern.SpiralRing:
                SpawnSpiralRing(waveZ, qty, sphCh);
                break;

            case WavePattern.Gauntlet:
                SpawnGauntlet(waveZ, qty);
                break;

            case WavePattern.WallWithHole:
                SpawnWallWithHole(waveZ);
                break;

            case WavePattern.CenterTunnel:
                SpawnCenterTunnel(waveZ, qty);
                break;

            default: // Random
                bool hasRing = Random.value < ringCh;
                if (hasRing)
                {
                    SpawnObstacle(ringGatePrefab, new Vector3(0, 0, waveZ));
                    for (int i = 0; i < qty - 1; i++)
                        SpawnRandomCube(waveZ + Random.Range(-5f, 5f), avoidCenter: true);
                }
                else
                {
                    for (int i = 0; i < qty; i++)
                    {
                        float z = waveZ + Random.Range(0f, 20f);
                        if (i == 0 && Random.value < 0.35f)
                        {
                            // 35% das ondas aleatórias garantem um obstáculo próximo ao eixo central
                            SpawnObstacle(gridCubePrefab, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f), z));
                        }
                        else if (Random.value < sphCh)
                            SpawnObstacle(sphereObstaclePrefab, RandomPosition(z, p));
                        else
                            SpawnRandomCube(z, avoidCenter: false);
                    }
                }
                break;
        }
    }

    // ─── Seletor de padrão ────────────────────────────────────────────────────
    WavePattern ChoosePattern(float p, float sweepCh, float ringCh)
    {
        float roll = Random.value;

        // Chance cumulativa de padrão anti-hack (45% no início, até 90% no final)
        if (roll < sweepCh)
        {
            // Distribui entre os padrões agressivos que atacam o centro
            float inner = Random.value;
            if (inner < 0.25f) return WavePattern.CenterBlock;   // Cubos diretamente no centro (0,0)
            if (inner < 0.45f) return WavePattern.CrossSweep;    // Cruz bloqueando eixos X e Y
            if (inner < 0.65f) return WavePattern.CenterTunnel;  // Túnel bloqueando acima/abaixo/centro
            if (inner < 0.78f) return WavePattern.WallWithHole;  // Parede densa
            if (inner < 0.90f) return WavePattern.Gauntlet;      // Anéis concêntricos fechando
            return WavePattern.SpiralRing;                       // Anel espiral com cubo central
        }

        return WavePattern.Random;
    }

    // ─── PADRÃO: Bloqueio de centro ─────────────────────────────────────────
    // Coloca 2-4 obstáculos diretamente na posição central (0,0,z) ±pequeno offset
    void SpawnCenterBlock(float z, int qty)
    {
        // Cubo EXATAMENTE no centro
        SpawnObstacle(gridCubePrefab, new Vector3(0f, 0f, z));
        SpawnObstacle(gridCubePrefab, new Vector3(0f, 0f, z + 6f));

        int extras = Mathf.Min(qty - 2, 4);
        for (int i = 0; i < extras; i++)
        {
            // Extras ao redor do centro (raio pequeno = 2-4u) forçando desvio rápido
            float a  = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float r  = Random.Range(1.5f, 4f);
            float dz = Random.Range(0f, 12f);
            SpawnObstacle(gridCubePrefab, new Vector3(Mathf.Cos(a)*r, Mathf.Sin(a)*r, z + dz));
        }
    }

    // ─── PADRÃO: Varredura em cruz ───────────────────────────────────────────
    // Bloqueia eixo X=0 E eixo Y=0, forçando o jogador a ir para diagonal
    void SpawnCrossSweep(float z, int qty)
    {
        int n = Mathf.Max(qty / 2, 3);
        // Braço horizontal (y=0) — com gaps maiores entre os cubos
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Lerp(-corridorRadius * 0.7f, corridorRadius * 0.7f,
                                  (float)i / (n - 1));
            // Pula uma posição para criar buraco no braço
            if (i == n / 2) continue;
            SpawnObstacle(gridCubePrefab, new Vector3(x, 0f, z + i * 2.5f));
        }
        // Braço vertical (x=0) — com gap no meio
        for (int i = 0; i < n; i++)
        {
            float y = Mathf.Lerp(-corridorRadius * 0.5f, corridorRadius * 0.5f,
                                  (float)i / (n - 1));
            if (i == n / 2) continue;
            SpawnObstacle(gridCubePrefab, new Vector3(0f, y, z + 5f + i * 2.5f));
        }
    }

    // ─── PADRÃO: Anel espiral ────────────────────────────────────────────────
    // Anel de esferas rotacionado em torno do eixo Z
    void SpawnSpiralRing(float z, int qty, float sphCh)
    {
        int ringCount = Mathf.Max(qty, 5);
        for (int i = 0; i < ringCount; i++)
        {
            float a = (360f / ringCount) * i * Mathf.Deg2Rad;
            float r = corridorRadius * 0.55f;
            Vector3 pos = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z + i * 1.5f);
            var prefab = (sphereObstaclePrefab != null && Random.value < 0.5f)
                         ? sphereObstaclePrefab : gridCubePrefab;
            SpawnObstacle(prefab, pos);
        }
        // Núcleo: cubo no centro do anel
        SpawnObstacle(gridCubePrefab, new Vector3(0f, 0f, z + ringCount * 0.75f));
    }

    // ─── PADRÃO: Gauntlet (corredor apertado) ────────────────────────────────
    // Obstáculos nas laterais formando um túnel apertado que vai se fechando
    void SpawnGauntlet(float z, int qty)
    {
        int lanes = Mathf.Max(qty, 4);
        for (int i = 0; i < lanes; i++)
        {
            float t      = (float)i / lanes;
            float radius = Mathf.Lerp(corridorRadius * 0.9f, corridorRadius * 0.45f, t);
            float dz     = i * 4f;

            // 3-5 cubos em anel, deixando buracos irregulares para testar o jogador
            int   pts  = Random.Range(3, 6);
            float skip = Random.Range(0f, 360f); // ponto "livre" no anel
            for (int j = 0; j < pts; j++)
            {
                float a = (360f / pts) * j + Random.Range(-15f, 15f);
                // Pula o buraco aleatório
                if (Mathf.Abs(Mathf.DeltaAngle(a, skip)) < 40f) continue;
                float ar = a * Mathf.Deg2Rad;
                SpawnObstacle(gridCubePrefab,
                    new Vector3(Mathf.Cos(ar) * radius, Mathf.Sin(ar) * radius, z + dz));
            }
        }
    }

    // ─── PADRÃO: Parede com buraco ───────────────────────────────────────────
    // "Parede" densa de cubos em grade, com uma abertura em posição variável.
    // O buraco pode ser em QUALQUER posição — inclusive lateral, nunca garantido no centro.
    void SpawnWallWithHole(float z)
    {
        Vector3[] grid = new Vector3[]
        {
            new(-5f,  5f, z), new(0f,  5f, z), new(5f,  5f, z),
            new(-5f,  0f, z), new(0f,  0f, z), new(5f,  0f, z),
            new(-5f, -5f, z), new(0f, -5f, z), new(5f, -5f, z),
        };

        // Buraco em posição aleatória — pode ou não ser no centro
        // Para dificultar mais, buraco tende a ser nas bordas (peso maior nos índices 0,2,6,8)
        int[] outerIdx = { 0, 2, 6, 8 };
        int[] innerIdx = { 1, 3, 4, 5, 7 };
        // 60% chance de buraco nas bordas, 40% no interior (incluindo centro)
        int holeIdx = (Random.value < 0.60f)
            ? outerIdx[Random.Range(0, outerIdx.Length)]
            : innerIdx[Random.Range(0, innerIdx.Length)];

        for (int i = 0; i < grid.Length; i++)
        {
            if (i == holeIdx) continue;
            SpawnObstacle(gridCubePrefab, grid[i]);
        }
    }

    // ─── PADRÃO: Túnel central ───────────────────────────────────────────────
    // Obstáculos em cima e embaixo + nas diagonais, forçando desvio lateral.
    // Jogador parado no centro (0,0) é atingido pelos cubos superiores e inferiores.
    void SpawnCenterTunnel(float z, int qty)
    {
        int lanes = Mathf.Max(qty / 2, 2);
        for (int i = 0; i < lanes; i++)
        {
            float dz = i * 6f;
            float yTop = Random.Range(3.0f, 6.0f);
            float yBot = Random.Range(-6.0f, -3.0f);
            // Bloco superior e inferior — com mais espaço lateral para desviar
            SpawnObstacle(gridCubePrefab, new Vector3(Random.Range(-2f, 2f), yTop, z + dz));
            SpawnObstacle(gridCubePrefab, new Vector3(Random.Range(-2f, 2f), yBot, z + dz));
            // Blocos laterais apenas a cada 2 ondas
            if (i % 3 == 0)
            {
                SpawnObstacle(gridCubePrefab, new Vector3(-corridorRadius * 0.55f, 0f, z + dz + 3f));
                SpawnObstacle(gridCubePrefab, new Vector3( corridorRadius * 0.55f, 0f, z + dz + 3f));
            }
        }
        // Cubo no centro apenas na metade do corredor em diante
        if (Progress >= 0.5f)
            SpawnObstacle(gridCubePrefab, new Vector3(0f, 0f, z + lanes * 3f));
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────
    void SpawnRandomCube(float z, bool avoidCenter)
    {
        float p   = Progress;
        Vector3 pos = avoidCenter ? RandomOffCenter(z) : RandomPosition(z, p);
        SpawnObstacle(gridCubePrefab, pos);
    }

    void SpawnObstacle(GameObject prefab, Vector3 pos)
    {
        if (prefab == null) return;
        GameObject go = Instantiate(prefab, pos, RandomYaw());
        go.SetActive(true);
        go.tag = "Obstacle";

        // Garante que o obstáculo tem collider sólido (não-trigger) para que a colisão física funcione
        bool hasCollider = go.GetComponent<Collider>() != null;
        if (!hasCollider)
        {
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = false;
        }
        else
        {
            // Garante que não é trigger — deve causar OnCollisionEnter na nave
            foreach (var col in go.GetComponents<Collider>())
                col.isTrigger = false;
        }

        // Garante Rigidbody kinematic para detecção de colisão com a nave (que também tem Rigidbody)
        if (go.GetComponent<Rigidbody>() == null)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity  = false;
        }

        _active.Add(go);
    }

    Vector3 RandomPosition(float z, float progress)
    {
        float minR = DifficultyManager.MinRadiusFraction(progress) * corridorRadius;
        float r    = Random.Range(minR, corridorRadius);
        float a    = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
    }

    Vector3 RandomOffCenter(float z)
    {
        float r = Random.Range(corridorRadius * 0.45f, corridorRadius);
        float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
    }

    Quaternion RandomYaw() => Quaternion.Euler(
        Random.Range(-15f, 15f),
        Random.Range(0f, 360f),
        Random.Range(-15f, 15f));
}
