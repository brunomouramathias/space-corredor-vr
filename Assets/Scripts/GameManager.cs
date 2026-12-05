using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton de estado do jogo: pontuação, vidas, dificuldade, fluxo de Game Over.
/// Usa Input.GetKey para garantir compatibilidade com qualquer Input Handler.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum Difficulty { Easy, Normal, Hard }
    public static Difficulty CurrentDifficulty = Difficulty.Normal;

    [Header("Game Settings")]
    public float totalCorridorLength = 300f;
    public int   maxLives = 3;
    public float respawnDelay = 1.5f;
    public float scorePerSecond = 10f;

    [Header("References")]
    public Transform playerShip;
    public SpaceHUD  hud;

    public int   Score    { get; private set; }
    public int   Lives    { get; private set; }
    public float Progress { get; private set; }
    public bool  GameOver { get; private set; }
    public bool  Victory  { get; private set; }
    public bool  BossActive { get; private set; }
    public bool  BossDefeated { get; private set; }
    public int   Kills { get; private set; }
    public bool  WaitingToStart { get; private set; } = true;
    public static int HighScore { get; private set; }

    private Rigidbody            _shipRb;
    private ShipFlightController _shipCtrl;
    private Vector3              _spawnPos;
    private Quaternion           _spawnRot;
    private float                _scoreAccum;
    private bool                 _respawning;
    private EnemySpawner         _enemySpawner;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance  = this;
        HighScore = PlayerPrefs.GetInt("HighScore", 0);
        CurrentDifficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt("Difficulty", (int)Difficulty.Normal), 0, 2);

        if (GetComponent<RuntimeMaterialFixer>() == null)
            gameObject.AddComponent<RuntimeMaterialFixer>();

        EnsureEventSystem();
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("[GameManager] EventSystem garantido na cena.");
        }
    }

    void Start()
    {
        ApplyDifficulty();
        Lives        = maxLives;
        Score        = 0;
        GameOver     = false;
        Victory      = false;
        WaitingToStart = true;

        // Auto-descobrir a nave se não foi arrastada no Inspector
        if (playerShip == null)
        {
            var shipGO = GameObject.FindWithTag("Player");
            if (shipGO == null)
            {
                var ctrl = Object.FindAnyObjectByType<ShipFlightController>();
                if (ctrl != null) shipGO = ctrl.gameObject;
            }
            if (shipGO != null) playerShip = shipGO.transform;
        }

        if (playerShip != null)
        {
            _shipRb   = playerShip.GetComponent<Rigidbody>();
            _shipCtrl = playerShip.GetComponent<ShipFlightController>();
            _spawnPos = playerShip.position;
            _spawnRot = playerShip.rotation;

            // Garante o sistema de customização da nave
            if (playerShip.GetComponent<ShipCustomizer>() == null)
                playerShip.gameObject.AddComponent<ShipCustomizer>();

            // Garante PlayerGun na nave
            if (playerShip.GetComponent<PlayerGun>() == null)
                playerShip.gameObject.AddComponent<PlayerGun>();

            // Congelar nave até o jogador iniciar
            if (_shipCtrl != null) _shipCtrl.enabled = false;
            if (_shipRb   != null) _shipRb.isKinematic = true;
        }
        else
        {
            Debug.LogWarning("[GameManager] Nave nao encontrada! Verifique se PlayerShip tem tag 'Player'.");
        }

        // Auto-descobrir HUD se nao foi arrastado no Inspector
        if (hud == null) hud = Object.FindAnyObjectByType<SpaceHUD>();

        hud?.RefreshAll(Score, Lives, 0f, 0f, maxLives);

        // Cursor fica visível no menu — MainMenuController cuida disso
    }

    /// <summary>
    /// Chamado pelo MainMenuController quando o jogador clica em "Iniciar Partida".
    /// </summary>
    public void StartGameSession()
    {
        if (!WaitingToStart) return;
        WaitingToStart = false;

        // A dificuldade pode ter sido trocada no menu: aplica antes de começar
        ApplyDifficulty();
        Lives = maxLives;
        hud?.RefreshAll(Score, Lives, 0f, 0f, maxLives);

        // Descongelar nave
        if (_shipCtrl != null) _shipCtrl.enabled = true;
        if (_shipRb   != null) _shipRb.isKinematic = false;

        // PC: onde o mouse está agora vira o centro (como o giroscópio recentralizando no celular)
        if (VRInputProvider.Instance != null) VRInputProvider.Instance.CalibrateMouse();

        // Inicializa EnemySpawner na cena (cria se não existir)
        _enemySpawner = Object.FindAnyObjectByType<EnemySpawner>();
        if (_enemySpawner == null)
        {
            var spawnerGO = new GameObject("EnemySpawner");
            _enemySpawner = spawnerGO.AddComponent<EnemySpawner>();
        }
        // CRÍTICO: sempre atribui playerShip (mesmo se o spawner já existia)
        _enemySpawner.playerShip = playerShip;

        // Diretor de fases: o túnel tem 4 setores e 3 chefes
        var director = PhaseDirector.Instance != null
            ? PhaseDirector.Instance
            : new GameObject("PhaseDirector").AddComponent<PhaseDirector>();
        totalCorridorLength = director.TotalLength;
        _enemySpawner.corridorLength = totalCorridorLength;
        director.Begin(playerShip, _enemySpawner);

        // No Android, NÃO travar cursor — isso bloqueia o GraphicRaycaster de detectar toques
        // Cursor.lockState = None garante que eventos de toque do Android funcionem nos botões
        Cursor.visible   = false;
        Cursor.lockState = CursorLockMode.None;
    }

    void ApplyDifficulty()
    {
        switch (CurrentDifficulty)
        {
            case Difficulty.Easy:   maxLives = 6; scorePerSecond = 8f;  break;
            case Difficulty.Normal: maxLives = 5; scorePerSecond = 12f; break;
            case Difficulty.Hard:   maxLives = 4; scorePerSecond = 20f; break;
        }
    }

    void Update()
    {
        // Fallback: se o menu já sinalizou que o jogo começou mas WaitingToStart ainda está true
        if (WaitingToStart && MainMenuController.GameStarted)
        {
            Debug.Log("[GameManager] Fallback: detectando GameStarted=true, chamando StartGameSession.");
            StartGameSession();
        }

        if (WaitingToStart) return;
        if (GameOver || Victory)
        {
            if (UniversalInput.GetKeyDown(KeyCode.R)) RestartScene();
            return;
        }

        // Tenta reencontrar a nave se perder a referência
        if (playerShip == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go != null)
            {
                playerShip = go.transform;
                _shipCtrl  = go.GetComponent<ShipFlightController>();
            }
            else return;
        }

        // Progresso do túnel: vem do diretor de fases (para durante os chefes)
        var director = PhaseDirector.Instance;
        Progress = director != null
            ? director.Progress
            : Mathf.Clamp01((playerShip.position.z - _spawnPos.z) / totalCorridorLength);
        hud?.UpdateProgress(Progress);
        hud?.UpdateSpeed(_shipCtrl != null ? _shipCtrl.CurrentSpeed : 0f);

        // Score por tempo
        _scoreAccum += scorePerSecond * Time.deltaTime;
        if (_scoreAccum >= 1f)
        {
            int add = (int)_scoreAccum;
            Score       += add;
            _scoreAccum -= add;
            hud?.UpdateScore(Score);
        }

        // R reinicia só na pausa ou no fim de jogo (em voo, R recentraliza a visão VR)
        if (PauseManager.IsPaused && UniversalInput.GetKeyDown(KeyCode.R)) RestartScene();
    }

    public void SetBossActive(bool active) => BossActive = active;

    public void OnBossDefeated()
    {
        if (GameOver || Victory) return;
        BossActive = false;
        BossDefeated = true;
        Kills++;
        Score += 10000;
        Progress = 1f;
        hud?.UpdateProgress(Progress);
        TriggerVictory();
    }

    public void OnShipCollision()
    {
        if (GameOver || Victory) return;
        Lives--;
        Score = Mathf.Max(0, Score - 100);
        hud?.RefreshAll(Score, Lives, Progress, _shipCtrl?.CurrentSpeed ?? 0f, maxLives);
        hud?.FlashDamage();
        CombatAudio.Damage();
        if (Lives > 0)
            PhaseHud.Instance?.ShowPopup(Lives == 1 ? "DANO!  ÚLTIMA VIDA!" : $"DANO!  restam {Lives} vidas", new Color(1f, 0.25f, 0.2f), 1.4f);
#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate();
#endif

        if (Lives <= 0)
        {
            TriggerGameOver();
        }
    }

    public void OnRingPassed(int bonus)
    {
        if (GameOver || Victory) return;
        int multiplier = CurrentDifficulty == Difficulty.Hard ? 2 : 1;
        Score += bonus * multiplier;
        hud?.RefreshAll(Score, Lives, Progress, _shipCtrl?.CurrentSpeed ?? 0f, maxLives);
        hud?.FlashRingPass(bonus * multiplier);
        AudioManager.Instance?.PlayRingPass();
    }

    /// <summary>Compatibilidade: abate genérico.</summary>
    public void OnEnemyKilled() => OnEnemyKilled(150, "INIMIGO", true);

    /// <summary>Pontos por destruir uma nave, torreta, mina ou asteroide.</summary>
    public void OnEnemyKilled(int points, string label, bool isShip = false)
    {
        if (GameOver || Victory) return;
        if (isShip) Kills++;
        Score += points;
        RefreshHud();
        PhaseHud.Instance?.ShowPopup($"+{points}  {label}", new Color(1f, 0.8f, 0.2f), 1.2f);
    }

    /// <summary>Bônus por um tiro que passou raspando.</summary>
    public void OnNearMiss()
    {
        if (GameOver || Victory) return;
        Score += 20;
        RefreshHud();
        PhaseHud.Instance?.ShowPopup("ESQUIVA!  +20", new Color(0.4f, 0.95f, 1f), 0.9f);
        CombatAudio.NearMiss();
    }

    /// <summary>Recompensa por vencer um chefe: repara 1 vida (ou dá pontos se estiver inteiro).</summary>
    public void RepairLife()
    {
        if (GameOver || Victory) return;
        if (Lives < maxLives) Lives++;
        else Score += 500;
        RefreshHud();
    }

    private void RefreshHud()
        => hud?.RefreshAll(Score, Lives, Progress, _shipCtrl != null ? _shipCtrl.CurrentSpeed : 0f, maxLives);

    void TriggerGameOver()
    {
        GameOver = true;
        SaveHighScore();

        // CRÍTICO: liberar cursor/touch para botões funcionarem no Android
        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale   = 1f;

        // Garante que o Canvas tem GraphicRaycaster para detectar toques Android
        EnsureCanvasRaycasters();

        hud?.ShowGameOver(Score, HighScore);

        // Se houver GameOverUI dedicado, usá-lo também
        var goUI = Object.FindAnyObjectByType<GameOverUI>();
        goUI?.MostrarGameOver(Score, HighScore);
    }

    void TriggerVictory()
    {
        Victory  = true;
        Score   += 5000;
        SaveHighScore();

        // CRÍTICO: liberar cursor/touch para botões funcionarem no Android
        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale   = 1f;

        // Garante que o Canvas tem GraphicRaycaster para detectar toques Android
        EnsureCanvasRaycasters();

        hud?.ShowVictory(Score, HighScore);
    }

    /// <summary>
    /// Garante que todos os Canvas da cena têm GraphicRaycaster —
    /// sem isso, toques de tela no Android não ativam botões UI.
    /// </summary>
    static void EnsureCanvasRaycasters()
    {
        var allCanvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (var c in allCanvas)
        {
            if (c.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            {
                c.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                Debug.Log($"[GameManager] GraphicRaycaster adicionado ao Canvas '{c.name}'");
            }
        }
    }

    void SaveHighScore()
    {
        if (Score > HighScore)
        {
            HighScore = Score;
            PlayerPrefs.SetInt("HighScore", HighScore);
            PlayerPrefs.Save();
        }
    }

    public void RestartScene()
    {
        Time.timeScale   = 1f;
        // Não esconder cursor aqui — o menu vai aparecer primeiro
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }
}
