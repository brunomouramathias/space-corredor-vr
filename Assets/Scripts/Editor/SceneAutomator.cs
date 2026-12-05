#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;
using System.IO;

/// <summary>
/// Script de Editor. Executado via:
/// Unity.exe -batchmode -quit -projectPath . -executeMethod SceneAutomator.BuildSpaceCorridorScene
/// Ou pelo menu: Space Corridor > Build Scene Automatically
/// Monta TODA a cena do jogo + cena de menu proceduralmente.
/// </summary>
public static class SceneAutomator
{
    const string GAME_SCENE_PATH = "Assets/Scenes/SpaceCorridorScene.unity";
    const string MENU_SCENE_PATH = "Assets/Scenes/MainMenuScene.unity";

    [MenuItem("Space Corridor/Build Scene Automatically")]
    public static void BuildSpaceCorridorScene()
    {
        Debug.Log("[SceneAutomator] === Iniciando montagem automatizada ===");

        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Prefabs");

        // 1. Montar cena de Menu
        BuildMainMenuScene();

        // 2. Montar cena de Jogo
        BuildGameScene();

        // Build Settings com as duas cenas
        var buildScenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(MENU_SCENE_PATH, true),
            new EditorBuildSettingsScene(GAME_SCENE_PATH, true)
        };
        EditorBuildSettings.scenes = buildScenes;

        AssetDatabase.Refresh();
        Debug.Log("[SceneAutomator] === Concluído! Menu(0) + Jogo(1) ===");
    }

    // ══════════════════════════════════════════════════════════════
    // CENA DE MENU INICIAL
    // ══════════════════════════════════════════════════════════════
    static void BuildMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupSkybox();
        SetupAmbientLight();

        // Luz ambiente fraca para o menu
        var lightGO = new GameObject("DirectionalLight");
        var light   = lightGO.AddComponent<Light>();
        light.type      = LightType.Directional;
        light.intensity = 0.3f;
        light.color     = new Color(0.4f, 0.6f, 1f);
        lightGO.transform.rotation = Quaternion.Euler(30f, -30f, 0f);

        // Câmera do menu
        var camGO       = new GameObject("MainCamera");
        camGO.tag       = "MainCamera";
        var cam         = camGO.AddComponent<Camera>();
        cam.clearFlags  = CameraClearFlags.Skybox;
        cam.fieldOfView = 65f;
        camGO.AddComponent<AudioListener>();

        // Campo de estrelas
        CreateStarField();

        // Canvas do Menu
        CreateMainMenuCanvas();

        EditorSceneManager.SaveScene(scene, MENU_SCENE_PATH);
        Debug.Log("[SceneAutomator] Cena de Menu salva em: " + MENU_SCENE_PATH);
    }

    static void CreateMainMenuCanvas()
    {
        var canvasGO = new GameObject("MainMenuCanvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // Fundo escuro com gradiente via overlay
        var bg = CreatePanel(canvasGO.transform, "Background",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0.01f, 0.02f, 0.08f, 0.85f));

        // Painel central
        var centerPanel = CreatePanel(canvasGO.transform, "CenterPanel",
            new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.9f),
            Vector2.zero, Vector2.zero,
            new Color(0f, 0.06f, 0.18f, 0.8f));

        // Título
        var titleTMP = CreateTMPText(centerPanel.transform, "TitleText",
            "SPACE CORRIDOR\n<size=38><color=#00EEFF>OVERDRIVE</color></size>",
            new Vector2(0.05f, 0.65f), new Vector2(0.95f, 0.95f), 56f,
            new Color(0.9f, 0.95f, 1f));
        titleTMP.fontStyle = FontStyles.Bold;

        // Subtítulo
        CreateTMPText(centerPanel.transform, "SubtitleText",
            "<size=18><color=#88CCFF>Pilote. Desvie. Sobreviva.</color></size>",
            new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.68f), 20f,
            new Color(0.5f, 0.8f, 1f));

        // Botão JOGAR
        var playBtn  = CreateMenuButton(centerPanel.transform, "PlayButton", "▶  JOGAR",
            new Vector2(0.25f, 0.42f), new Vector2(0.75f, 0.55f),
            new Color(0f, 0.55f, 1f, 0.9f));

        // Painel de dificuldade (oculto)
        var diffPanel = CreatePanel(canvasGO.transform, "DifficultyPanel",
            new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.9f),
            Vector2.zero, Vector2.zero,
            new Color(0f, 0.04f, 0.12f, 0.9f));
        diffPanel.SetActive(false);

        CreateTMPText(diffPanel.transform, "DiffTitle",
            "SELECIONE A DIFICULDADE",
            new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.9f), 32f,
            new Color(0.5f, 0.9f, 1f));

        var easyBtn   = CreateMenuButton(diffPanel.transform, "EasyButton",   "FÁCIL — 5 vidas",
            new Vector2(0.2f, 0.55f), new Vector2(0.8f, 0.67f), new Color(0f, 0.7f, 0.3f, 0.9f));
        var normalBtn = CreateMenuButton(diffPanel.transform, "NormalButton", "NORMAL — 3 vidas",
            new Vector2(0.2f, 0.40f), new Vector2(0.8f, 0.52f), new Color(0f, 0.45f, 0.9f, 0.9f));
        var hardBtn   = CreateMenuButton(diffPanel.transform, "HardButton",   "DIFÍCIL — 2 vidas",
            new Vector2(0.2f, 0.25f), new Vector2(0.8f, 0.37f), new Color(0.8f, 0.15f, 0.1f, 0.9f));
        var backBtn   = CreateMenuButton(diffPanel.transform, "BackButton",   "← VOLTAR",
            new Vector2(0.3f, 0.08f), new Vector2(0.7f, 0.18f), new Color(0.15f, 0.15f, 0.3f, 0.9f));

        // High score e créditos no painel central
        var hsText = CreateTMPText(centerPanel.transform, "HighScoreText",
            "RECORDE: 000000",
            new Vector2(0.1f, 0.28f), new Vector2(0.9f, 0.38f), 18f,
            new Color(1f, 0.85f, 0f));

        CreateTMPText(centerPanel.transform, "CreditsText",
            "UTFPR · BCC · Realidade Virtual",
            new Vector2(0.1f, 0.03f), new Vector2(0.9f, 0.13f), 14f,
            new Color(0.4f, 0.5f, 0.7f));

        // Quit button
        var quitBtn = CreateMenuButton(centerPanel.transform, "QuitButton", "SAIR",
            new Vector2(0.35f, 0.14f), new Vector2(0.65f, 0.24f),
            new Color(0.25f, 0.05f, 0.05f, 0.9f));

        // Wiring MainMenu component
        var mm              = canvasGO.AddComponent<MainMenu>();
        mm.mainPanel        = centerPanel;
        mm.difficultyPanel  = diffPanel;
        mm.titleText        = titleTMP;
        mm.playButton       = playBtn.GetComponent<Button>();
        mm.quitButton       = quitBtn.GetComponent<Button>();
        mm.easyButton       = easyBtn.GetComponent<Button>();
        mm.normalButton     = normalBtn.GetComponent<Button>();
        mm.hardButton       = hardBtn.GetComponent<Button>();
        mm.backButton       = backBtn.GetComponent<Button>();
        mm.highScoreText    = hsText;
        mm.gameSceneName    = "SpaceCorridorScene";
    }

    // ══════════════════════════════════════════════════════════════
    // CENA DE JOGO
    // ══════════════════════════════════════════════════════════════
    static void BuildGameScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupSkybox();
        SetupAmbientLight();
        SetupDirectionalLight();
        SetupFog();
        CreateStarField();

        GameObject ship    = CreatePlayerShip();
        GameObject cam     = CreateCamera(ship.transform);
        GameObject obstGen = CreateObstacleGenerator(ship.transform);
        GameObject hud     = CreateHUD();
        CreateGameManager(ship.transform, hud);
        CreateAudioManager();
        CreatePauseManager(hud);
        CreatePostProcessing();
        CreateWarpLines(cam.transform);
        CreateEnemySpawner();

        EditorSceneManager.SaveScene(scene, GAME_SCENE_PATH);
        Debug.Log("[SceneAutomator] Cena de Jogo salva em: " + GAME_SCENE_PATH);
    }

    // ──────────────────────────────────────────────────────────────
    // ENVIRONMENT
    // ──────────────────────────────────────────────────────────────
    static void SetupSkybox()
    {
        // Skybox/Procedural é built-in e sempre funciona
        var skyMat = new Material(Shader.Find("Skybox/Procedural"));
        skyMat.SetFloat("_SunSize",             0.01f);
        skyMat.SetFloat("_AtmosphereThickness", 0f);
        skyMat.SetColor("_SkyTint",    new Color(0.01f, 0.03f, 0.10f));
        skyMat.SetColor("_GroundColor", new Color(0f, 0f, 0.01f));
        skyMat.SetFloat("_Exposure",   0.25f);
        RenderSettings.skybox = skyMat;

        string path = "Assets/Materials/SkyboxMat.mat";
        if (!File.Exists(path)) AssetDatabase.CreateAsset(skyMat, path);
    }

    static void SetupAmbientLight()
    {
        RenderSettings.ambientMode  = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.01f, 0.03f, 0.12f);
    }

    static void SetupDirectionalLight()
    {
        var go    = new GameObject("DirectionalLight");
        var light = go.AddComponent<Light>();
        light.type      = LightType.Directional;
        light.intensity = 0.5f;
        light.color     = new Color(0.5f, 0.7f, 1f);
        go.transform.rotation = Quaternion.Euler(30f, -30f, 0f);
    }

    static void SetupFog()
    {
        RenderSettings.fog        = true;
        RenderSettings.fogMode    = FogMode.ExponentialSquared;
        RenderSettings.fogColor   = new Color(0.01f, 0.04f, 0.12f);
        RenderSettings.fogDensity = 0.0025f;
    }

    // ──────────────────────────────────────────────────────────────
    // STAR FIELD
    // ──────────────────────────────────────────────────────────────
    static void CreateStarField()
    {
        var go  = new GameObject("StarField");
        var ps  = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop            = true;
        main.startLifetime   = new ParticleSystem.MinMaxCurve(80f);
        main.startSpeed      = new ParticleSystem.MinMaxCurve(0f);
        main.startSize       = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startColor      = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.9f, 1f, 0.9f), Color.white);
        main.maxParticles    = 4000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var shape = ps.shape;
        shape.enabled         = true;
        shape.shapeType       = ParticleSystemShapeType.Sphere;
        shape.radius          = 600f;
        shape.radiusThickness = 0f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 4000) });

        var r     = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.material   = GetOrCreateUnlitMat(Color.white, "StarMat");
    }

    // ──────────────────────────────────────────────────────────────
    // PLAYER SHIP
    // ──────────────────────────────────────────────────────────────
    static GameObject CreatePlayerShip()
    {
        var ship = new GameObject("PlayerShip");
        ship.tag = "Player";
        ship.transform.position = Vector3.zero;

        var rb            = ship.AddComponent<Rigidbody>();
        rb.useGravity     = false;
        rb.linearDamping  = 0.5f;
        rb.angularDamping = 5f;
        // FreezeRotation: rotação é controlada exclusivamente por MoveRotation
        rb.constraints    = RigidbodyConstraints.FreezeRotation;

        var col       = ship.AddComponent<CapsuleCollider>();
        col.radius    = 0.6f;
        col.height    = 4f;
        col.direction = 2; // Z
        col.isTrigger = false;

        // Visual (mesh procedural)
        var visual = new GameObject("ShipVisual");
        visual.transform.SetParent(ship.transform, false);
        visual.AddComponent<ProceduralShipMesh>();

        // Material da nave: azul-ciano emissivo
        var mr = visual.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.material = GetOrCreateNeonMat("ShipBodyMat", new Color(0f, 0.7f, 1f, 1f));

        // Luz do propulsor
        var thrLightGO = new GameObject("ThrusterLight");
        thrLightGO.transform.SetParent(ship.transform, false);
        thrLightGO.transform.localPosition = new Vector3(0f, 0f, -1.8f);
        var tl = thrLightGO.AddComponent<Light>();
        tl.type      = LightType.Point;
        tl.color     = new Color(0.2f, 0.6f, 1f);
        tl.intensity = 4f;
        tl.range     = 8f;

        // Partículas do propulsor
        var thrGO = new GameObject("ThrusterFX");
        thrGO.transform.SetParent(ship.transform, false);
        thrGO.transform.localPosition = new Vector3(0f, 0f, -1.8f);
        var tps = thrGO.AddComponent<ParticleSystem>();
        ConfigureThrusterPS(tps);

        var fc        = ship.AddComponent<ShipFlightController>();
        fc.shipVisual = visual.transform;
        fc.thrusterFX = tps;

        // Sistema de tiro
        ship.AddComponent<PlayerGun>();

        var audioGO = new GameObject("ThrusterAudio");
        audioGO.transform.SetParent(ship.transform, false);
        var src          = audioGO.AddComponent<AudioSource>();
        src.loop         = true;
        src.playOnAwake  = true;
        src.spatialBlend = 0f;
        src.volume       = 0.3f;
        fc.thrusterAudio = src;

        return ship;
    }

    static void ConfigureThrusterPS(ParticleSystem ps)
    {
        var main = ps.main;
        main.startLifetime   = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startSpeed      = new ParticleSystem.MinMaxCurve(12f, 22f);
        main.startSize       = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
        main.startColor      = new ParticleSystem.MinMaxGradient(
            new Color(0.2f, 0.8f, 1f, 1f),
            new Color(0.5f, 0.2f, 1f, 0.5f));
        main.loop            = true;
        main.maxParticles    = 200;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle     = 7f;
        shape.radius    = 0.07f;

        var emission = ps.emission;
        emission.rateOverTime = 80f;

        var vel    = ps.inheritVelocity;
        vel.enabled = true;
        vel.mode    = ParticleSystemInheritVelocityMode.Current;
        vel.curve   = new ParticleSystem.MinMaxCurve(-0.4f);

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode  = ParticleSystemRenderMode.Stretch;
        r.lengthScale  = 4f;
        r.material    = GetOrCreateUnlitMat(new Color(0.3f, 0.8f, 1f), "ThrusterMat");
    }

    // ──────────────────────────────────────────────────────────────
    // CÂMERA
    // ──────────────────────────────────────────────────────────────
    static GameObject CreateCamera(Transform ship)
    {
        var camGO         = new GameObject("MainCamera");
        camGO.tag         = "MainCamera";
        var cam           = camGO.AddComponent<Camera>();
        cam.fieldOfView   = 65f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane  = 2000f;
        cam.clearFlags    = CameraClearFlags.Skybox;
        camGO.AddComponent<AudioListener>();

        var ctrl       = camGO.AddComponent<ShipCamera>();
        ctrl.target    = ship;
        ctrl.offset    = new Vector3(0f, 2.5f, -10f);
        ctrl.baseFOV   = 65f;

        camGO.transform.position = ship.position + new Vector3(0f, 2.5f, -10f);
        camGO.transform.rotation = Quaternion.LookRotation(ship.forward);
        return camGO;
    }

    // ──────────────────────────────────────────────────────────────
    // OBSTACLE GENERATOR
    // ──────────────────────────────────────────────────────────────
    static GameObject CreateObstacleGenerator(Transform player)
    {
        var go  = new GameObject("ObstacleGenerator");
        go.AddComponent<ObjectPool>();
        var gen              = go.AddComponent<ObstacleGenerator>();
        gen.playerShip       = player;
        gen.corridorRadius   = 12f;

        gen.gridCubePrefab       = CreateGridCubePrefab();
        gen.ringGatePrefab       = CreateRingGatePrefab();
        gen.sphereObstaclePrefab = CreateSpherePrefab();
        return go;
    }

    static void CreateEnemySpawner()
    {
        var go      = new GameObject("EnemySpawner");
        var spawner = go.AddComponent<EnemySpawner>();
        spawner.corridorLength   = 3000f;
        spawner.maxSimultaneous  = 3;
        spawner.spawnAheadZ      = 60f;
        spawner.spawnLateralMin  = 5f;
        spawner.spawnLateralMax  = 10f;
        // playerShip será auto-descoberto em runtime via FindWithTag("Player")
    }

    static GameObject CreateGridCubePrefab()
    {
        var go  = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "GridCubePrefab";
        go.tag  = "Obstacle";
        float s = Random.Range(2.5f, 4.5f);
        go.transform.localScale = new Vector3(s, s, s);
        // Usa shader customizado SpaceCorridor/GridCube
        go.GetComponent<Renderer>().material = GetOrCreateGridCubeMat();
        go.AddComponent<ObstacleRotator>();
        go.SetActive(false);
        return go;
    }

    static GameObject CreateRingGatePrefab()
    {
        var ring = new GameObject("RingGatePrefab");
        ring.tag = "Obstacle";

        int   segments = 24;
        float radius   = 5.5f;
        for (int i = 0; i < segments; i++)
        {
            float angle = (360f / segments) * i * Mathf.Deg2Rad;
            var seg     = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seg.transform.SetParent(ring.transform, false);
            seg.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up,
                new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f));
            seg.transform.localScale = new Vector3(0.35f, 0.55f, 0.35f);
            seg.GetComponent<Renderer>().material = GetOrCreateNeonMat(
                "RingSegMat", new Color(1f, 0.5f, 0f, 1f));
            UnityEngine.Object.DestroyImmediate(seg.GetComponent<CapsuleCollider>(), true);
        }

        var trigger = new GameObject("RingTrigger");
        trigger.transform.SetParent(ring.transform, false);
        var sph = trigger.AddComponent<SphereCollider>();
        sph.radius    = 4.8f;
        sph.isTrigger = true;

        var lightGO    = new GameObject("RingLight");
        lightGO.transform.SetParent(ring.transform, false);
        var ringLight  = lightGO.AddComponent<Light>();
        ringLight.type = LightType.Point;
        ringLight.color     = new Color(1f, 0.55f, 0f);
        ringLight.intensity = 3f;
        ringLight.range     = 14f;

        var rgt         = ring.AddComponent<RingGateTrigger>();
        rgt.ringLight   = ringLight;
        rgt.bonusScore  = 100;
        rgt.rotateRing  = true;
        rgt.rotateSpeed = 35f;

        ring.SetActive(false);
        return ring;
    }

    static GameObject CreateSpherePrefab()
    {
        var go  = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "SpherePrefab";
        go.tag  = "Obstacle";
        float s = Random.Range(1.5f, 3f);
        go.transform.localScale = new Vector3(s, s, s);
        go.GetComponent<Renderer>().material = GetOrCreateNeonMat(
            "SphereMat", new Color(0f, 0.65f, 1f, 1f));
        go.AddComponent<ObstacleRotator>();
        go.SetActive(false);
        return go;
    }

    // ──────────────────────────────────────────────────────────────
    // HUD CANVAS — completo com Game Over e Vitória
    // ──────────────────────────────────────────────────────────────
    static GameObject CreateHUD()
    {
        var canvasGO  = new GameObject("HUD_Canvas");
        var canvas    = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Barra superior ──
        var topBar = CreatePanel(canvasGO.transform, "TopBar",
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -50f), new Vector2(0f, 0f),
            new Color(0f, 0.04f, 0.14f, 0.78f));

        var scoreText    = CreateTMPText(topBar.transform, "ScoreText", "SCORE  000000",
            new Vector2(0f, 0.1f), new Vector2(0.32f, 0.9f), 20f, Color.cyan);
        var progressText = CreateTMPText(topBar.transform, "ProgressText", "0%",
            new Vector2(0.38f, 0.1f), new Vector2(0.62f, 0.9f), 20f, Color.white);
        var livesText    = CreateTMPText(topBar.transform, "LivesText", "♥ ♥ ♥",
            new Vector2(0.68f, 0.1f), new Vector2(1f, 0.9f), 20f, new Color(1f, 0.2f, 0.3f));

        // ── Barra de progresso na base ──
        var pbBG = CreatePanel(canvasGO.transform, "ProgressBarBG",
            new Vector2(0.05f, 0f), new Vector2(0.95f, 0f),
            new Vector2(0f, 10f), new Vector2(0f, 38f),
            new Color(0f, 0.04f, 0.18f, 0.7f));
        var pbFill = CreatePanel(pbBG.transform, "ProgressFill",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0f, 0.65f, 1f, 0.95f));
        var fillImg       = pbFill.GetComponent<Image>();
        fillImg.type      = Image.Type.Filled;
        fillImg.fillMethod  = Image.FillMethod.Horizontal;
        fillImg.fillOrigin  = 0;
        fillImg.fillAmount  = 0f;

        // ── Velocidade ──
        var speedPanel = CreatePanel(canvasGO.transform, "SpeedPanel",
            new Vector2(0.78f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 44f), new Vector2(0f, 90f),
            new Color(0f, 0.04f, 0.14f, 0.78f));
        var speedText = CreateTMPText(speedPanel.transform, "SpeedText", "0 km/s",
            new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), 16f, Color.cyan);

        // ── Ring pass flash ──
        var ringLabel = CreateTMPText(canvasGO.transform, "RingPassLabel", "RING PASS +100",
            new Vector2(0.3f, 0.45f), new Vector2(0.7f, 0.58f), 30f, new Color(1f, 0.6f, 0f));
        ringLabel.gameObject.SetActive(false);

        // ── Painel de dano (flash vermelho) ──
        var damageFlashPanel = CreatePanel(canvasGO.transform, "DamageFlash",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(1f, 0f, 0f, 0f));
        damageFlashPanel.SetActive(false);

        // ── GAME OVER PANEL ──
        var goPanel = CreatePanel(canvasGO.transform, "GameOverPanel",
            new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.82f),
            Vector2.zero, Vector2.zero,
            new Color(0.04f, 0f, 0.08f, 0.93f));
        goPanel.SetActive(false);

        var goTitle = CreateTMPText(goPanel.transform, "GameOverTitle", "NAVE DESTRUÍDA",
            new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.95f), 46f, new Color(1f, 0.15f, 0.2f));
        goTitle.fontStyle = FontStyles.Bold;

        var goScore = CreateTMPText(goPanel.transform, "GameOverScore", "PONTUAÇÃO\n000000",
            new Vector2(0.05f, 0.45f), new Vector2(0.5f, 0.72f), 22f, Color.white);
        var goHigh  = CreateTMPText(goPanel.transform, "GameOverHigh",  "RECORDE\n000000",
            new Vector2(0.5f, 0.45f), new Vector2(0.95f, 0.72f), 22f, new Color(1f, 0.85f, 0f));

        var retryBtn = CreateMenuButton(goPanel.transform, "RetryButton", "↺  TENTAR NOVAMENTE",
            new Vector2(0.08f, 0.1f), new Vector2(0.48f, 0.38f), new Color(0f, 0.45f, 0.9f, 0.9f));
        var menuBtn  = CreateMenuButton(goPanel.transform, "MenuButton",  "⌂  MENU PRINCIPAL",
            new Vector2(0.52f, 0.1f), new Vector2(0.92f, 0.38f), new Color(0.2f, 0.05f, 0.05f, 0.9f));

        // ── VICTORY PANEL ──
        var vicPanel = CreatePanel(canvasGO.transform, "VictoryPanel",
            new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.82f),
            Vector2.zero, Vector2.zero,
            new Color(0f, 0.06f, 0.04f, 0.93f));
        vicPanel.SetActive(false);

        var vicTitle = CreateTMPText(vicPanel.transform, "VictoryTitle", "CORREDOR VENCIDO!",
            new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.95f), 46f, new Color(0f, 1f, 0.6f));
        vicTitle.fontStyle = FontStyles.Bold;

        var vicScore = CreateTMPText(vicPanel.transform, "VictoryScore", "PONTUAÇÃO FINAL\n000000",
            new Vector2(0.05f, 0.45f), new Vector2(0.5f, 0.72f), 22f, Color.white);
        var vicHigh  = CreateTMPText(vicPanel.transform, "VictoryHigh",  "RECORDE\n000000",
            new Vector2(0.5f, 0.45f), new Vector2(0.95f, 0.72f), 22f, new Color(1f, 0.85f, 0f));

        var vicRetry = CreateMenuButton(vicPanel.transform, "VictoryRetryBtn", "↺  JOGAR NOVAMENTE",
            new Vector2(0.08f, 0.1f), new Vector2(0.48f, 0.38f), new Color(0f, 0.55f, 1f, 0.9f));
        var vicMenu  = CreateMenuButton(vicPanel.transform, "VictoryMenuBtn",  "⌂  MENU PRINCIPAL",
            new Vector2(0.52f, 0.1f), new Vector2(0.92f, 0.38f), new Color(0.2f, 0.05f, 0.05f, 0.9f));

        // ── SpaceHUD component wiring ──
        var hud                  = canvasGO.AddComponent<SpaceHUD>();
        hud.scoreText            = scoreText;
        hud.progressText         = progressText;
        hud.livesText            = livesText;
        hud.speedText            = speedText;
        hud.progressBar          = fillImg;
        hud.ringPassLabel        = ringLabel;
        hud.damageFlash          = damageFlashPanel.GetComponent<Image>();
        hud.gameOverPanel        = goPanel;
        hud.gameOverTitle        = goTitle;
        hud.gameOverScore        = goScore;
        hud.gameOverHigh         = goHigh;
        hud.retryButton          = retryBtn.GetComponent<Button>();
        hud.menuButton           = menuBtn.GetComponent<Button>();
        hud.victoryPanel         = vicPanel;
        hud.victoryScore         = vicScore;
        hud.victoryHigh          = vicHigh;
        hud.victoryRetryButton   = vicRetry.GetComponent<Button>();
        hud.victoryMenuButton    = vicMenu.GetComponent<Button>();

        return canvasGO;
    }

    // ──────────────────────────────────────────────────────────────
    // GAME MANAGER
    // ──────────────────────────────────────────────────────────────
    static void CreateGameManager(Transform ship, GameObject hudGO)
    {
        var go = new GameObject("GameManager");
        var gm = go.AddComponent<GameManager>();
        gm.playerShip          = ship;
        gm.hud                 = hudGO.GetComponent<SpaceHUD>();
        gm.totalCorridorLength = 3000f;
        gm.maxLives            = 3;

        // RuntimeMaterialFixer: corrige materiais rosas em runtime como segurança
        go.AddComponent<RuntimeMaterialFixer>();
    }

    // ──────────────────────────────────────────────────────────────
    // POST PROCESSING
    // ──────────────────────────────────────────────────────────────
    static void CreatePostProcessing()
    {
        var go   = new GameObject("GlobalPostProcessing");
        var vol  = go.AddComponent<Volume>();
        vol.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();

        var bloom = profile.Add<Bloom>(overrides: true);
        bloom.intensity.value = 2.0f;
        bloom.threshold.value = 0.75f;
        bloom.scatter.value   = 0.65f;
        bloom.tint.value      = new Color(0.3f, 0.75f, 1f);
        bloom.active          = true;

        var ca = profile.Add<ChromaticAberration>(overrides: true);
        ca.intensity.value = 0.12f;
        ca.active          = true;

        var vig = profile.Add<Vignette>(overrides: true);
        vig.intensity.value  = 0.32f;
        vig.smoothness.value = 0.6f;
        vig.color.value      = new Color(0f, 0.03f, 0.15f);
        vig.active           = true;

        vol.profile = profile;

        string ppPath = "Assets/Materials/PostProcessingProfile.asset";
        if (!File.Exists(ppPath)) AssetDatabase.CreateAsset(profile, ppPath);
    }

    // ──────────────────────────────────────────────────────────────
    // WARP LINES
    // ──────────────────────────────────────────────────────────────
    static void CreateWarpLines(Transform camTransform)
    {
        var go = new GameObject("WarpSpeedLines");
        go.transform.SetParent(camTransform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 5f);

        var ps   = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop            = true;
        main.startLifetime   = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
        main.startSpeed      = new ParticleSystem.MinMaxCurve(60f, 120f);
        main.startSize       = new ParticleSystem.MinMaxCurve(0.01f, 0.03f);
        main.startColor      = new ParticleSystem.MinMaxGradient(
            new Color(0.4f, 0.8f, 1f, 0.7f), new Color(1f, 1f, 1f, 0.25f));
        main.maxParticles    = 500;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius    = 14f;
        shape.rotation  = new Vector3(0f, 180f, 0f);

        var emission = ps.emission;
        emission.rateOverTime = 40f;

        var r           = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode    = ParticleSystemRenderMode.Stretch;
        r.lengthScale   = 14f;
        r.velocityScale = 0.1f;
        r.material      = GetOrCreateUnlitMat(new Color(0.5f, 0.9f, 1f, 0.5f), "WarpLineMat");

        var warp           = go.AddComponent<WarpSpeedLines>();
        warp.warpParticles = ps;
    }

    // ──────────────────────────────────────────────────────────────
    // AUDIO MANAGER
    // ──────────────────────────────────────────────────────────────
    static void CreateAudioManager()
    {
        var go = new GameObject("AudioManager");
        var am = go.AddComponent<AudioManager>();

        var thrSrc         = go.AddComponent<AudioSource>();
        thrSrc.loop        = true;
        thrSrc.playOnAwake = false;
        thrSrc.volume      = 0.3f;
        thrSrc.spatialBlend = 0f;
        am.thrusterSource  = thrSrc;

        var bstSrc         = go.AddComponent<AudioSource>();
        bstSrc.playOnAwake = false;
        bstSrc.volume      = 0.5f;
        am.boostSource     = bstSrc;

        var colSrc         = go.AddComponent<AudioSource>();
        colSrc.playOnAwake = false;
        colSrc.volume      = 0.8f;
        am.collisionSource = colSrc;

        var rngSrc         = go.AddComponent<AudioSource>();
        rngSrc.playOnAwake = false;
        rngSrc.volume      = 0.6f;
        am.ringPassSource  = rngSrc;

        var musicGO = new GameObject("SpaceMusic");
        musicGO.AddComponent<ProceduralSpaceMusic>();
    }

    // ──────────────────────────────────────────────────────────────
    // PAUSE MANAGER
    // ──────────────────────────────────────────────────────────────
    static void CreatePauseManager(GameObject hudGO)
    {
        var pauseGO = new GameObject("PauseManager");
        var pm      = pauseGO.AddComponent<PauseManager>();

        var panel = CreatePanel(hudGO.transform, "PausePanel",
            new Vector2(0.25f, 0.28f), new Vector2(0.75f, 0.72f),
            Vector2.zero, Vector2.zero,
            new Color(0f, 0.03f, 0.1f, 0.94f));
        panel.SetActive(false);

        CreateTMPText(panel.transform, "PauseTitleText", "PAUSADO",
            new Vector2(0.1f, 0.68f), new Vector2(0.9f, 0.92f), 40f, Color.cyan);
        CreateTMPText(panel.transform, "ResumeHint", "[ ESC → CONTINUAR ]",
            new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.62f), 20f, Color.white);
        CreateTMPText(panel.transform, "QuitHint", "[ R = REINICIAR ]",
            new Vector2(0.1f, 0.18f), new Vector2(0.9f, 0.38f), 16f, new Color(0.6f, 0.6f, 0.7f));

        pm.pausePanel = panel;
    }

    // ══════════════════════════════════════════════════════════════
    // UI HELPERS
    // ══════════════════════════════════════════════════════════════
    static GameObject CreatePanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img   = go.AddComponent<Image>();
        img.color = color;
        var rt    = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return go;
    }

    static TextMeshProUGUI CreateTMPText(Transform parent, string name, string text,
        Vector2 anchorMin, Vector2 anchorMax, float size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp       = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = size;
        tmp.color     = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        var rt        = go.GetComponent<RectTransform>();
        rt.anchorMin  = anchorMin;
        rt.anchorMax  = anchorMax;
        rt.offsetMin  = Vector2.zero;
        rt.offsetMax  = Vector2.zero;
        return tmp;
    }

    /// <summary>Cria um botão estilizado com cor de fundo sólida e texto centralizado.</summary>
    static GameObject CreateMenuButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Color bgColor)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img   = go.AddComponent<Image>();
        img.color = bgColor;
        var rt    = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var btn = go.AddComponent<Button>();
        var cb  = btn.colors;
        cb.normalColor      = bgColor;
        cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.25f);
        cb.pressedColor     = Color.Lerp(bgColor, Color.black, 0.2f);
        btn.colors          = cb;

        var labelTxt = CreateTMPText(go.transform, name + "_Label", label,
            new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.9f), 20f, Color.white);
        labelTxt.fontStyle = FontStyles.Bold;

        return go;
    }

    // ══════════════════════════════════════════════════════════════
    // MATERIAL HELPERS — usa Unlit como fallback garantido
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Material emissivo: tenta URP/Lit; se falhar usa Unlit/Color com a emissionColor.
    /// Evita o pink/magenta dos materiais sem pipeline asset.
    /// </summary>
    static Material GetOrCreateEmissiveMat(Color baseColor, Color emissionColor, string assetName)
    {
        string path = $"Assets/Materials/{assetName}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Material mat = null;

        // Tentativa 1: URP Lit
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null && urpLit.name != "Hidden/InternalErrorShader")
        {
            mat = new Material(urpLit);
            mat.color = baseColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
            mat.SetFloat("_Metallic",   0.5f);
            mat.SetFloat("_Smoothness", 0.75f);
        }

        // Fallback: URP Unlit
        if (mat == null || mat.shader.name.Contains("Error"))
        {
            var urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlit != null && !urpUnlit.name.Contains("Error"))
            {
                mat = new Material(urpUnlit);
                mat.color = Color.Lerp(baseColor, emissionColor, 0.6f);
            }
        }

        // Fallback final: Unlit/Color built-in (nunca fica rosa)
        if (mat == null || mat.shader.name.Contains("Error"))
        {
            mat = new Material(Shader.Find("Unlit/Color"));
            mat.color = Color.Lerp(baseColor, emissionColor, 0.5f);
        }

        mat.name = assetName;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material GetOrCreateUnlitMat(Color color, string assetName)
    {
        string path = $"Assets/Materials/{assetName}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        // Tenta URP Unlit, cai para built-in Unlit/Color
        var urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
        Material mat;
        if (urpUnlit != null && !urpUnlit.name.Contains("Error"))
            mat = new Material(urpUnlit);
        else
            mat = new Material(Shader.Find("Unlit/Color"));

        mat.name  = assetName;
        mat.color = color;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ── Wrappers semânticos usados nos prefabs ──────────────────────

    /// <summary>
    /// Material neon emissivo para anéis, esferas e nave.
    /// Tenta SpaceCorridor/NeonRing; fallback para Emissive/Unlit.
    /// </summary>
    static Material GetOrCreateNeonMat(string assetName, Color neonColor)
    {
        string path = $"Assets/Materials/{assetName}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var shader = Shader.Find("SpaceCorridor/NeonRing");
        Material mat;
        if (shader != null && !shader.name.Contains("Error"))
        {
            mat = new Material(shader) { name = assetName };
            if (mat.HasProperty("_Color"))        mat.SetColor("_Color",        neonColor);
            if (mat.HasProperty("_BaseColor"))    mat.SetColor("_BaseColor",    neonColor);
            if (mat.HasProperty("_EmissionMult")) mat.SetFloat("_EmissionMult", 3f);
        }
        else
        {
            // Fallback direto: Unlit/Color com a cor neon
            var fallback = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            mat = new Material(fallback) { name = assetName };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", neonColor);
            mat.color = neonColor;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }


    /// <summary>
    /// Material de grade animada para obstáculos cúbicos.
    /// Tenta SpaceCorridor/GridCube; fallback para Unlit laranja.
    /// </summary>
    static Material GetOrCreateGridCubeMat()
    {
        const string assetName = "GridCubeMat";
        string path = $"Assets/Materials/{assetName}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var shader = Shader.Find("SpaceCorridor/GridCube");
        Material mat;
        if (shader != null && !shader.name.Contains("Error"))
        {
            mat = new Material(shader) { name = assetName };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.08f, 1f));
            if (mat.HasProperty("_GridColor")) mat.SetColor("_GridColor", new Color(1f, 0.45f, 0f, 1f));
            if (mat.HasProperty("_Color"))     mat.SetColor("_Color",     new Color(1f, 0.45f, 0f, 1f));
        }
        else
        {
            mat = new Material(Shader.Find("Unlit/Color"))
            {
                name  = assetName,
                color = new Color(1f, 0.45f, 0f, 1f)
            };
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
#endif
