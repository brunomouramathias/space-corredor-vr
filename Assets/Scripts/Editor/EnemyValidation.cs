using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ferramentas de teste do combate (usar em Play):
///   F6  - salta para o próximo chefe;
///   F7  - piloto automático invencível: percorre a missão inteira (mira, atira, desvia);
///   F8  - piloto automático com dano real, para medir a dificuldade;
///   F9  - valida cada nave comum: aparece à frente, leva tiros de verdade e morre dando pontos.
/// </summary>
public static class EnemyValidation
{
    // ─── Validação das naves ────────────────────────────────────────────────
    private static readonly string[] Spawns = { "SpawnDrone", "SpawnFighter", "SpawnBomber" };
    private static int _index, _shots, _score;
    private static EnemyShip _enemy;
    private static double _next, _start;

    private static bool MatchRunning()
    {
        var gm = GameManager.Instance;
        return Application.isPlaying && gm != null && !gm.WaitingToStart && !gm.GameOver && !gm.Victory;
    }

    [MenuItem("Space Corridor/Validar Inimigos (em Play) _F9")]
    private static void Validate()
    {
        if (!MatchRunning()) { Debug.LogWarning("[Validacao] Entre em Play e inicie a partida antes."); return; }
        StopBot();
        _index = 0; _shots = 0; _enemy = null; _next = 0;
        if (PhaseDirector.Instance != null)
        {
            if (PhaseDirector.Instance.BlockadeActive) PhaseDirector.Instance.DebugJumpTo(0, false);
            PhaseDirector.Instance.enabled = false;
        }
        Object.FindAnyObjectByType<EnemySpawner>().ClearAllEnemies();
        var obstacles = Object.FindAnyObjectByType<ObstacleGenerator>();
        if (obstacles != null) { obstacles.ClearAhead(); obstacles.enabled = false; }
        var ship = CombatWorld.Ship;
        ship.debugGodMode = true;
        ship.debugSteer = Vector2.zero;
        EditorApplication.update -= ValidateTick;
        EditorApplication.update += ValidateTick;
    }

    private static void EndValidation()
    {
        EditorApplication.update -= ValidateTick;
        if (!Application.isPlaying) return;
        if (PhaseDirector.Instance != null) PhaseDirector.Instance.enabled = true;
        var obstacles = Object.FindAnyObjectByType<ObstacleGenerator>();
        if (obstacles != null) obstacles.enabled = true;
        var ship = CombatWorld.Ship;
        if (ship != null) { ship.debugGodMode = false; ship.debugSteer = null; }
    }

    private static void ValidateTick()
    {
        if (!MatchRunning()) { EndValidation(); return; }
        var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        var gm = GameManager.Instance;
        Vector3 p = spawner.playerShip.position;
        if (_enemy != null && !_enemy.IsDead) _enemy.Rel = new Vector3(p.x, p.y, 14f);
        if (EditorApplication.timeSinceStartup < _next) return;

        if (_shots > 0 && (_enemy == null || _enemy.IsDead))
        {
            Debug.Log($"[Validacao] {Spawns[_index]}: DESTRUÍDO com {_shots} tiros | pontos {_score} -> {gm.Score}");
            _shots = 0; _enemy = null; _index++;
        }
        if (_index >= Spawns.Length) { Debug.Log("[Validacao] Fim do teste."); EndValidation(); return; }

        if (_enemy == null)
        {
            spawner.ClearAllEnemies();
            typeof(EnemySpawner).GetMethod(Spawns[_index], BindingFlags.NonPublic | BindingFlags.Instance).Invoke(spawner, null);
            _enemy = EnemyShip.Active[EnemyShip.Active.Count - 1];
            _enemy.debugHold = true;
            _enemy.Rel = new Vector3(p.x, p.y, 14f);
            _score = gm.Score;
            _start = EditorApplication.timeSinceStartup;
            _next = _start + 1.2;
            Debug.Log($"[Validacao] {_enemy.name}: modelo 3D = {_enemy.transform.Find("Model_" + Spawns[_index].Substring(5)) != null}, vida {_enemy.HP}");
            return;
        }

        var gun = spawner.playerShip.GetComponent<PlayerGun>();
        typeof(PlayerGun).GetMethod("Fire", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(gun, null);
        _shots++;
        _next = EditorApplication.timeSinceStartup + 0.35;
        if (EditorApplication.timeSinceStartup - _start > 25)
        {
            Debug.LogError($"[Validacao] {Spawns[_index]}: NÃO morreu após {_shots} tiros.");
            EndValidation();
        }
    }

    [MenuItem("Space Corridor/Teste/Olhar para Iniciar (oculos) _F4")]
    private static void LookAtStart()
    {
        var menu = Object.FindAnyObjectByType<MainMenuController>();
        if (!Application.isPlaying || menu == null) return;
        VRGazePointer.debugLook = VRGazePointer.debugLook == null ? menu.startButton : null;
    }

    // ─── Piloto automático ──────────────────────────────────────────────────
    private static bool _botOn, _god;
    private static int _lastFrame;
    private static float _botStart, _nextReport;

    [MenuItem("Space Corridor/Teste/Saltar para o proximo chefe _F6")]
    private static void NextBoss()
    {
        var director = PhaseDirector.Instance;
        if (!MatchRunning() || director == null) return;
        for (int i = director.BossSequence ? director.Index + 1 : director.Index; i < PhaseDirector.Phases.Length; i++)
        {
            if (PhaseDirector.Phases[i].boss == PhaseDirector.BossKind.None) continue;
            director.DebugJumpTo(i, true);
            return;
        }
    }

    [MenuItem("Space Corridor/Teste/Piloto automatico invencivel _F7")]
    private static void BotGod() => ToggleBot(true);

    [MenuItem("Space Corridor/Teste/Piloto automatico com dano _F8")]
    private static void BotReal() => ToggleBot(false);

    private static void ToggleBot(bool god)
    {
        if (!Application.isPlaying) { Debug.LogWarning("[Bot] Entre em Play antes."); return; }
        if (_botOn) { StopBot(); Debug.Log("[Bot] Desligado."); return; }
        _botOn = true; _god = god;
        _botStart = -1f;
        EditorApplication.update += BotTick;
        Debug.Log($"[Bot] Ligado ({(god ? "invencível" : "com dano real")}).");
    }

    private static void StopBot()
    {
        if (!_botOn) return;
        _botOn = false;
        EditorApplication.update -= BotTick;
        if (!Application.isPlaying) return;
        Time.timeScale = 1f;
        var ship = CombatWorld.Ship;
        if (ship == null) return;
        ship.debugSteer = null;
        ship.debugGodMode = false;
        var gun = ship.GetComponent<PlayerGun>();
        if (gun != null) gun.debugFire = false;
    }

    private static void BotTick()
    {
        if (!Application.isPlaying) { _botOn = false; EditorApplication.update -= BotTick; return; }
        if (Time.frameCount == _lastFrame) return;
        _lastFrame = Time.frameCount;

        var gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.WaitingToStart)
        {
            var menu = Object.FindAnyObjectByType<MainMenuController>();
            if (menu != null) menu.IniciarPartida();
            return;
        }
        var ship = CombatWorld.Ship;
        if (ship == null) return;

        if (_botStart < 0f) { _botStart = Time.time; _nextReport = Time.time; ship.debugHits = 0; }
        if (gm.Victory || gm.GameOver)
        {
            Debug.Log($"[Bot] RESULTADO: {(gm.Victory ? "VITÓRIA" : "DERROTA")} em {Time.time - _botStart:F0} s de jogo | pontos {gm.Score} | abates {gm.Kills} | vidas {gm.Lives} | vezes atingido {ship.debugHits}");
            StopBot();
            return;
        }

        Time.timeScale = PauseManager.IsPaused ? 0f : 2f;
        ship.debugGodMode = _god;
        ship.debugSteer = Steer(ship);
        ship.GetComponent<PlayerGun>().debugFire = true;

        if (Time.time >= _nextReport)
        {
            _nextReport = Time.time + 10f;
            var d = PhaseDirector.Instance;
            Debug.Log($"[Bot] {Time.time - _botStart:F0} s | {(d != null ? d.DebugState : "-")} | vidas {gm.Lives} | pontos {gm.Score} | abates {gm.Kills} | atingido {ship.debugHits} | naves {EnemyShip.Active.Count} | tiros inimigos {EnemyProjectile.Active.Count}");
        }
    }

    /// <summary>Procura a posição segura mais próxima da que alinha a nave com o alvo.</summary>
    private static Vector2 Steer(ShipFlightController ship)
    {
        Vector3 pos = ship.transform.position;
        var here = new Vector2(pos.x, pos.y);
        var muzzle = new Vector3(pos.x, pos.y, 1.5f);

        ICombatTarget best = null;
        float bestScore = float.MaxValue;
        foreach (var t in CombatWorld.Targets)
        {
            if (t == null || !t.IsAimable) continue;
            Vector3 d = t.Rel - muzzle;
            if (d.z < 3f || d.z > 60f) continue;
            float score = d.z + new Vector2(d.x, d.y).magnitude * 2f + (t is EnemyProjectile ? 40f : 0f);
            if (score < bestScore) { bestScore = score; best = t; }
        }
        Vector2 goal = best != null ? Vector2.ClampMagnitude(new Vector2(best.Rel.x, best.Rel.y), 4.6f) : Vector2.zero;

        var obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        Vector2 choice = here;
        float cheapest = float.MaxValue;
        for (float x = -4.8f; x <= 4.8f; x += 0.4f)
        for (float y = -4.8f; y <= 4.8f; y += 0.4f)
        {
            var c = new Vector2(x, y);
            if (c.magnitude > 4.9f) continue;
            float cost = Vector2.Distance(c, goal) + 0.3f * Vector2.Distance(c, here) + Danger(c, pos.z, obstacles);
            if (cost < cheapest) { cheapest = cost; choice = c; }
        }
        return Vector2.ClampMagnitude((choice - here) * 0.9f, 1f);
    }

    private static float Danger(Vector2 candidate, float shipZ, GameObject[] obstacles)
    {
        float danger = 0f;
        Vector2 hit = candidate + new Vector2(0f, 0.45f);
        if (CombatWorld.ThreatsFresh)
        {
            foreach (var threat in CombatWorld.Threats)
            {
                float safe = threat.radius + 0.35f;
                float d = Vector2.Distance(hit, threat.xy);
                if (d < safe) danger += 25f * (1f + safe - d) / (0.35f + threat.time);
            }
        }
        foreach (var o in obstacles)
        {
            if (o.name.Contains("Ring")) continue;
            var col = o.GetComponent<Collider>();
            if (col == null || !col.enabled) continue;
            Bounds b = col.bounds;
            float dz = b.center.z - shipZ;
            if (dz < -1.5f || dz > 45f) continue;
            if (Mathf.Abs(candidate.x - b.center.x) < b.extents.x + 0.7f && Mathf.Abs(candidate.y - b.center.y) < b.extents.y + 0.7f)
                danger += 60f / (1f + dz / 12f);
        }
        return danger;
    }
}
