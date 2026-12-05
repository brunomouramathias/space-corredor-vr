#pragma warning disable CS0618
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

/// <summary>
/// Script de Editor para gerar e configurar automaticamente:
/// 1. MenuInicialPanel — Visual idêntico à imagem de referência sci-fi:
///    - Moldura de Cockpit HUD (hud_cockpit_frame.png) com cantos chanfrados 45º, linhas ciano neon, badge START GAME e indicadores.
///    - Logotipo SPACECORREDOR estilizado (logo_spacecorredor.png) com gradiente neon, projeção isométrica 3D e asas neon.
///    - Botão "INICIAR PARTIDA" chanfrado com borda dupla dourada/amarela neon e entalhe estilizado.
///    - Botões secundários "OPÇÕES" e "SAIR" chanfrados com borda ciano neon.
///    - Cenário 3D espacial decorativo com nave enquadrada, cubos wireframe amarelos flutuando no túnel e speedlines.
/// 2. GameOverPanel em português adaptado ao layout 1920x1080.
/// 3. Resolução e CanvasScaler 1920x1080 (Full HD 16:9) eliminando qualquer distorção.
/// </summary>
[InitializeOnLoad]
public static class SetupGameUI
{
    private const string TEXTURES_DIR = "Assets/Textures/UI/";
    private const string HUD_FRAME_PATH = TEXTURES_DIR + "hud_cockpit_frame.png";
    private const string LOGO_PATH      = TEXTURES_DIR + "logo_spacecorredor.png";
    private const string BTN_START_PATH = TEXTURES_DIR + "btn_iniciar_partida.png";
    private const string BTN_HOVER_PATH = TEXTURES_DIR + "btn_iniciar_hover.png";
    private const string BTN_SEC_PATH   = TEXTURES_DIR + "btn_secondary.png";
    private const string BTN_SEC_H_PATH = TEXTURES_DIR + "btn_secondary_hover.png";

    static readonly Color CyanNeon   = new Color(0.00f, 0.95f, 1.00f, 1.00f);
    static readonly Color GoldNeon   = new Color(1.00f, 0.90f, 0.00f, 1.00f);
    static readonly Color RedDark    = new Color(0.35f, 0.02f, 0.05f, 0.96f);
    static readonly Color RedBorder  = new Color(1.00f, 0.18f, 0.18f, 0.90f);
    static readonly Color DarkBtn    = new Color(0.02f, 0.07f, 0.15f, 0.85f);
    static readonly Color DarkHover  = new Color(0.06f, 0.16f, 0.32f, 1.00f);

    static SetupGameUI()
    {
        // Setup manual via Menu Space Corridor -> Setup UI Completo ou atalho Ctrl+Shift+U.
        // Removido delayCall automático para não disparar durante recompilações ou transições de Play Mode.
    }

    [MenuItem("Space Corridor/🎮 Setup UI Completo (Menu + Game Over) %#u", priority = 1)]
    [MenuItem("Space Corridor/Setup UI Completo", priority = 2)]
    public static void CmdSetupAll()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
        {
            Debug.LogWarning("[SetupGameUI] CmdSetupAll ignorado pois o jogo está em execução (Play Mode).");
            return;
        }

        EnsureSpritesConfigured();
        EnsureEventSystem();
        ResetGameViewScale();

        GameObject canvas = GetCanvas();
        if (canvas == null) return;

        EnsureCanvasScaler(canvas);
        HideGameplayHud(canvas);
        SetupCameraAndShip();
        SetupMenuDecoScene();

        BuildMenu(canvas);
        BuildGameOver(canvas);
        LinkRefs(canvas);

        if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && !Application.isPlaying)
        {
            try
            {
                EditorUtility.SetDirty(canvas);
                var activeScene = SceneManager.GetActiveScene();
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    EditorSceneManager.MarkSceneDirty(activeScene);
                    EditorSceneManager.SaveOpenScenes();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[SetupGameUI] Aviso ao salvar cena: " + ex.Message);
            }
        }

        Debug.Log("<color=#00FF88><b>[SetupGameUI] SUCESSO: Menu Inicial Sci-Fi de Alta Fidelidade e Cenário 3D configurados e salvos!</b></color>");
    }

    [MenuItem("Space Corridor/Resetar Zoom da Game View (1.0x)", priority = 30)]
    public static void ResetGameViewScale()
    {
        try
        {
            var gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            if (gameViewType != null)
            {
                var gameView = EditorWindow.GetWindow(gameViewType, false, null, false);
                if (gameView != null)
                {
                    var snapZoomMethod = gameViewType.GetMethod("SnapZoom", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (snapZoomMethod != null)
                    {
                        snapZoomMethod.Invoke(gameView, new object[] { 1f });
                        Debug.Log("[SetupGameUI] Zoom da Game View resetado para 1.0x.");
                    }
                }
            }
        }
        catch {}
    }

    // ── Garantir que todas as texturas de UI estejam importadas como Sprites ─────
    static void EnsureSpritesConfigured()
    {
        string[] paths = { HUD_FRAME_PATH, LOGO_PATH, BTN_START_PATH, BTN_HOVER_PATH, BTN_SEC_PATH, BTN_SEC_H_PATH };
        bool modified = false;
        foreach (var p in paths)
        {
            if (!File.Exists(p)) continue;
            var importer = AssetImporter.GetAtPath(p) as TextureImporter;
            if (importer != null)
            {
                bool needReimport = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    needReimport = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    needReimport = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    needReimport = true;
                }
                if (needReimport)
                {
                    importer.SaveAndReimport();
                    modified = true;
                }
            }
        }
        if (modified) AssetDatabase.Refresh();
    }

    static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ── Configurar CanvasScaler para 1920 x 1080 (Zero Distorção) ───────────────
    static void EnsureCanvasScaler(GameObject canvas)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.AddComponent<CanvasScaler>();

        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var cr = canvas.GetComponent<Canvas>();
        if (cr != null)
        {
            cr.renderMode = RenderMode.ScreenSpaceOverlay;
            cr.sortingOrder = 10;
        }
    }

    // ── Ocultar elementos de HUD de gameplay durante o menu ─────────────────────
    static void HideGameplayHud(GameObject canvas)
    {
        var topBar     = canvas.transform.Find("TopBar");
        var progBG     = canvas.transform.Find("ProgressBarBG");
        var speedPanel = canvas.transform.Find("SpeedPanel");

        if (topBar     != null) topBar.gameObject.SetActive(false);
        if (progBG     != null) progBG.gameObject.SetActive(false);
        if (speedPanel != null) speedPanel.gameObject.SetActive(false);
    }

    // ── Configurar enquadramento da Câmera e Nave ───────────────────────────────
    static void SetupCameraAndShip()
    {
        // Nave
        var ship = GameObject.Find("PlayerShip");
        if (ship != null)
        {
            ship.transform.position = Vector3.zero;
            ship.transform.rotation = Quaternion.identity;

            // Garantir que o sistema de customização da nave esteja ativo
            var sc = ship.GetComponent<ShipCustomizer>();
            if (sc == null) sc = ship.AddComponent<ShipCustomizer>();
            sc.ApplyCurrentConfiguration();
        }

        // Câmera
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 1.8f, -7.5f);
            cam.transform.rotation = Quaternion.Euler(4f, 0f, 0f);
            cam.fieldOfView = 62f;

            var shipCam = cam.GetComponent<ShipCamera>();
            if (shipCam != null)
            {
                shipCam.offset = new Vector3(0f, 1.8f, -7.5f);
                shipCam.baseFOV = 62f;
            }
        }
    }

    // ── Cenário 3D Decorativo de Menu (Cubos Wireframe Amarelos) ────────────────
    static void SetupMenuDecoScene()
    {
        var existing = GameObject.Find("MenuDecoScene");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        GameObject decoRoot = new GameObject("MenuDecoScene");
        Undo.RegisterCreatedObjectUndo(decoRoot, "Create MenuDecoScene");

        // Obter material do cubo wireframe amarelo
        Material gridMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GridCubeMat.mat");
        if (gridMat == null)
        {
            var shader = Shader.Find("SpaceCorridor/GridCube");
            if (shader != null) gridMat = new Material(shader);
        }
        if (gridMat != null)
        {
            gridMat.SetColor("_GridColor", new Color(1.0f, 0.88f, 0.05f, 1f));
            gridMat.SetFloat("_EmissionStrength", 2.5f);
        }

        // 1. Cubo grande aramado à direita (em destaque na imagem de referência)
        CreateDecoCube(decoRoot.transform, "DecoCube_RightBig",
            new Vector3(3.8f, 0.2f, 13f),
            Quaternion.Euler(15f, -25f, 10f),
            new Vector3(4.5f, 4.5f, 4.5f),
            gridMat, new Vector3(10f, 15f, 5f));

        // 2. Cubo médio-alto atrás do grande
        CreateDecoCube(decoRoot.transform, "DecoCube_RightHigh",
            new Vector3(3.5f, 2.8f, 21f),
            Quaternion.Euler(-10f, 30f, -15f),
            new Vector3(3.2f, 3.2f, 3.2f),
            gridMat, new Vector3(-8f, 12f, 10f));

        // 3. Cubo médio à frente no centro-esquerda
        CreateDecoCube(decoRoot.transform, "DecoCube_LeftMid",
            new Vector3(-2.6f, 1.4f, 11f),
            Quaternion.Euler(20f, 35f, 0f),
            new Vector3(3.0f, 3.0f, 3.0f),
            gridMat, new Vector3(12f, -10f, 8f));

        // 4. Cubos menores no horizonte espacial
        CreateDecoCube(decoRoot.transform, "DecoCube_HorizLeft",
            new Vector3(-1.5f, -0.6f, 24f),
            Quaternion.Euler(10f, 40f, 15f),
            new Vector3(1.5f, 1.5f, 1.5f),
            gridMat, new Vector3(15f, 15f, 0f));

        CreateDecoCube(decoRoot.transform, "DecoCube_HorizRight",
            new Vector3(1.2f, -0.8f, 28f),
            Quaternion.Euler(-20f, -20f, 25f),
            new Vector3(1.3f, 1.3f, 1.3f),
            gridMat, new Vector3(-10f, 20f, -5f));

        // 5. Fragmentos espaciais poligonais nas laterais
        Material darkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ShipBodyMat.mat");
        CreateDecoCube(decoRoot.transform, "Debris_Left",
            new Vector3(-6.8f, -0.8f, 10f),
            Quaternion.Euler(35f, 15f, 45f),
            new Vector3(1.2f, 2.8f, 0.9f),
            darkMat, new Vector3(8f, 6f, 12f));

        CreateDecoCube(decoRoot.transform, "Debris_Right",
            new Vector3(7.2f, -0.4f, 12f),
            Quaternion.Euler(-25f, 40f, -30f),
            new Vector3(1.4f, 2.4f, 1.0f),
            darkMat, new Vector3(-6f, 10f, 8f));
    }

    static void CreateDecoCube(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, Vector3 rotSpeed)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = scale;

        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

        // Remover colisor para não obstruir voo
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        var rotator = go.AddComponent<ObstacleRotator>();
        rotator.rotationSpeed = rotSpeed;
    }

    // ── Build Menu Inicial Fiel à Imagem 2 ─────────────────────────────────────
    static void BuildMenu(GameObject canvas)
    {
        Transform old = canvas.transform.Find("MenuInicialPanel");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        // Painel Raiz Totalmente Transparente (exibe a cena 3D ao fundo)
        GameObject root = MakePanel(canvas.transform, "MenuInicialPanel", new Color(0, 0, 0, 0));
        FullStretch(root);

        // 1. Moldura Sci-Fi de Cockpit (1920x1080 com Alpha Transparente)
        GameObject frameObj = MakePanel(root.transform, "HUD_CockpitFrame", Color.white);
        FullStretch(frameObj);
        var frameImg = frameObj.GetComponent<Image>();
        frameImg.sprite = LoadSprite(HUD_FRAME_PATH);
        frameImg.raycastTarget = false;

        // 2. High Score Texto Dinâmico nos slots correspondentes
        // Top Left
        // 2. High Score Texto Dinâmico nos slots correspondentes
        // Top Left
        TextMeshProUGUI hsTop = MakeTMP(root.transform, "HighScoreTopText", "000000", 28, CyanNeon);
        AnchorTopLeft(hsTop.rectTransform);
        Rect(hsTop.rectTransform, 100, -96, 200, 48);
        hsTop.fontStyle = FontStyles.Bold;

        // Bottom Left
        TextMeshProUGUI hsBot = MakeTMP(root.transform, "HighScoreBottomText", "HIGH SCORE: 000000", 20, CyanNeon);
        AnchorBotLeft(hsBot.rectTransform);
        Rect(hsBot.rectTransform, 100, 52, 340, 36);
        hsBot.fontStyle = FontStyles.Bold;

        // 3. Logotipo SPACECORREDOR com Projeção 3D Wireframe e Asas Neon (Grande e Imponente)
        GameObject logoObj = MakePanel(root.transform, "LogoSpaceCorredor", Color.white);
        RectTransform logoRT = logoObj.GetComponent<RectTransform>();
        AnchorTopCenter(logoRT);
        Rect(logoRT, 0, -250, 1220, 412);
        var logoImg = logoObj.GetComponent<Image>();
        logoImg.sprite = LoadSprite(LOGO_PATH);
        logoImg.raycastTarget = false;

        // 4. Botão Principal "INICIAR PARTIDA" (Chanfrado, Borda Dupla Amarelo Neon, Grande e Central)
        Button btnIni = MakeSpriteButton(root.transform, "BotaoIniciar",
            BTN_START_PATH, BTN_HOVER_PATH, 540, 114);
        AnchorBotCenter(btnIni.GetComponent<RectTransform>());
        Rect(btnIni.GetComponent<RectTransform>(), 0, 195, 540, 114);

        // 5. Botões Secundários: "OPÇÕES" e "SAIR"
        Button btnOpc = MakeSecondaryButton(root.transform, "BotaoOpcoes", "OPÇÕES", -115, 118);
        Button btnSai = MakeSecondaryButton(root.transform, "BotaoSair", "SAIR", 115, 118);
    }

    static Button MakeSpriteButton(Transform parent, string name, string normPath, string hovPath, float w, float h)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);

        Image img = go.AddComponent<Image>();
        Sprite normSp = LoadSprite(normPath);
        Sprite hovSp  = LoadSprite(hovPath);
        img.sprite = normSp;
        img.raycastTarget = true;

        Button btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.SpriteSwap;
        var ss = btn.spriteState;
        ss.highlightedSprite = hovSp != null ? hovSp : normSp;
        ss.pressedSprite     = hovSp != null ? hovSp : normSp;
        ss.selectedSprite    = hovSp != null ? hovSp : normSp;
        btn.spriteState      = ss;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(w, h);
        return btn;
    }

    static Button MakeSecondaryButton(Transform parent, string name, string label, float x, float y)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);

        Image img = go.AddComponent<Image>();
        Sprite normSp = LoadSprite(BTN_SEC_PATH);
        Sprite hovSp  = LoadSprite(BTN_SEC_H_PATH);
        img.sprite = normSp;
        img.raycastTarget = true;

        Button btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.SpriteSwap;
        var ss = btn.spriteState;
        ss.highlightedSprite = hovSp != null ? hovSp : normSp;
        ss.pressedSprite     = hovSp != null ? hovSp : normSp;
        ss.selectedSprite    = hovSp != null ? hovSp : normSp;
        btn.spriteState      = ss;

        RectTransform rt = go.GetComponent<RectTransform>();
        AnchorBotCenter(rt);
        Rect(rt, x, y, 185, 52);

        // Texto interno
        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(go.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 20;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color     = CyanNeon;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        FullStretch(txtObj);

        return btn;
    }

    // ── Build Game Over Adaptado para 1920x1080 ───────────────────────────────
    static void BuildGameOver(GameObject canvas)
    {
        Transform old = canvas.transform.Find("GameOverPanel");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject overlay = MakePanel(canvas.transform, "GameOverPanel", new Color(0f, 0f, 0f, 0.84f));
        FullStretch(overlay);
        overlay.SetActive(false);

        // Container Central
        GameObject cont = MakePanel(overlay.transform, "Container", RedDark);
        AnchorCenter(cont.GetComponent<RectTransform>());
        Rect(cont.GetComponent<RectTransform>(), 0, 0, 680, 440);
        AddOutline(cont, RedBorder);

        // Título FIM DE JOGO
        TextMeshProUGUI titulo = MakeTMP(cont.transform, "TituloText", "<b>FIM DE JOGO</b>", 56, Color.white);
        AnchorTopCenter(titulo.rectTransform);
        Rect(titulo.rectTransform, 0, -45, 600, 80);
        titulo.alignment = TextAlignmentOptions.Center;

        // Divisória
        GameObject sep = MakePanel(cont.transform, "Separator", new Color(1f, 0.3f, 0.3f, 0.7f));
        AnchorTopCenter(sep.GetComponent<RectTransform>());
        Rect(sep.GetComponent<RectTransform>(), 0, -125, 580, 3);

        // Pontuação Atual
        TextMeshProUGUI scoreT = MakeTMP(cont.transform, "ScoreText", "PONTUAÇÃO\n<size=44>000000</size>", 22, Color.white);
        AnchorTopCenter(scoreT.rectTransform);
        Rect(scoreT.rectTransform, -130, -180, 260, 110);
        scoreT.alignment = TextAlignmentOptions.Center;

        // Recorde
        TextMeshProUGUI hsT = MakeTMP(cont.transform, "HighScoreText", "RECORDE\n<size=44>000000</size>", 20, GoldNeon);
        AnchorTopCenter(hsT.rectTransform);
        Rect(hsT.rectTransform, 130, -180, 260, 110);
        hsT.alignment = TextAlignmentOptions.Center;

        // Botão TENTAR NOVAMENTE
        Button btnTent = MakeButtonWithText(cont.transform, "BotaoTentar", "<b>TENTAR NOVAMENTE</b>",
            GoldNeon, new Color(1f, 0.95f, 0.4f, 1f), Color.black, 19);
        AnchorBotCenter(btnTent.GetComponent<RectTransform>());
        Rect(btnTent.GetComponent<RectTransform>(), -140, 60, 260, 62);
        AddOutline(btnTent.gameObject, new Color(1f, 0.95f, 0.4f, 0.9f));

        // Botão PÁGINA INICIAL
        Button btnMenu = MakeButtonWithText(cont.transform, "BotaoMenu", "<b>PÁGINA INICIAL</b>",
            DarkBtn, DarkHover, CyanNeon, 18);
        AnchorBotCenter(btnMenu.GetComponent<RectTransform>());
        Rect(btnMenu.GetComponent<RectTransform>(), 140, 60, 230, 62);
        AddOutline(btnMenu.gameObject, CyanNeon);
    }

    // ── Ligar referências ─────────────────────────────────────────────────────
    static void LinkRefs(GameObject canvas)
    {
        GameObject gmGO = GameObject.Find("GameManager");
        if (gmGO != null)
        {
            MainMenuController mc = gmGO.GetComponent<MainMenuController>();
            if (mc != null)
            {
                mc.menuPanel           = canvas.transform.Find("MenuInicialPanel")?.gameObject;
                mc.menuDecoScene       = GameObject.Find("MenuDecoScene");
                mc.startButton         = FindBtn(canvas.transform, "MenuInicialPanel/BotaoIniciar");
                mc.optionsButton       = FindBtn(canvas.transform, "MenuInicialPanel/BotaoOpcoes");
                mc.quitButton          = FindBtn(canvas.transform, "MenuInicialPanel/BotaoSair");
                mc.highScoreTopText    = FindTMP(canvas.transform, "MenuInicialPanel/HighScoreTopText");
                mc.highScoreBottomText = FindTMP(canvas.transform, "MenuInicialPanel/HighScoreBottomText");

                var logoTransform = canvas.transform.Find("MenuInicialPanel/LogoSpaceCorredor");
                if (logoTransform != null) mc.titleImage = logoTransform.GetComponent<Image>();

                var hudElements = new System.Collections.Generic.List<GameObject>();
                var topBar      = canvas.transform.Find("TopBar")?.gameObject;
                var progBG      = canvas.transform.Find("ProgressBarBG")?.gameObject;
                var speedPanel  = canvas.transform.Find("SpeedPanel")?.gameObject;
                if (topBar     != null) hudElements.Add(topBar);
                if (progBG     != null) hudElements.Add(progBG);
                if (speedPanel != null) hudElements.Add(speedPanel);
                mc.hudElementsToHide = hudElements.ToArray();

                EditorUtility.SetDirty(mc);
                Debug.Log("[SetupGameUI] MainMenuController vinculado com sucesso.");
            }
        }

        SpaceHUD hud = canvas.GetComponent<SpaceHUD>();
        if (hud == null) hud = Object.FindAnyObjectByType<SpaceHUD>();
        if (hud != null)
        {
            hud.gameOverPanel = canvas.transform.Find("GameOverPanel")?.gameObject;
            hud.gameOverTitle = FindTMP(canvas.transform, "GameOverPanel/Container/TituloText");
            hud.gameOverScore = FindTMP(canvas.transform, "GameOverPanel/Container/ScoreText");
            hud.gameOverHigh  = FindTMP(canvas.transform, "GameOverPanel/Container/HighScoreText");
            hud.retryButton   = FindBtn(canvas.transform, "GameOverPanel/Container/BotaoTentar");
            hud.menuButton    = FindBtn(canvas.transform, "GameOverPanel/Container/BotaoMenu");
            EditorUtility.SetDirty(hud);
            Debug.Log("[SetupGameUI] SpaceHUD vinculado com sucesso.");
        }
    }

    // ── Utilitários de Interface ──────────────────────────────────────────────
    static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            EditorUtility.SetDirty(go);
        }
    }

    static GameObject MakePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    static TextMeshProUGUI MakeTMP(Transform parent, string name, string text, float size, Color color)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = size;
        tmp.color     = color;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Button MakeButtonWithText(Transform parent, string name, string label,
                                     Color normal, Color hover, Color textColor, float size)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = normal;
        img.raycastTarget = true;
        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor      = normal;
        cb.highlightedColor = hover;
        cb.pressedColor     = Color.Lerp(normal, Color.black, 0.3f);
        cb.selectedColor    = normal;
        btn.colors = cb;

        GameObject txt = new GameObject("Text");
        txt.transform.SetParent(go.transform, false);
        TextMeshProUGUI tmp = txt.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = size;
        tmp.color     = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        FullStretch(txt);
        return btn;
    }

    static void AddOutline(GameObject go, Color color)
    {
        Outline ol = go.AddComponent<Outline>();
        ol.effectColor    = color;
        ol.effectDistance = new Vector2(2f, -2f);
    }

    static void FullStretch(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void Rect(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta        = new Vector2(w, h);
    }

    static void AnchorCenter(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
    }

    static void AnchorTopCenter(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot     = new Vector2(0.5f, 1f);
    }

    static void AnchorTopLeft(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot     = new Vector2(0f, 1f);
    }

    static void AnchorBotLeft(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot     = Vector2.zero;
    }

    static void AnchorBotCenter(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot     = new Vector2(0.5f, 0f);
    }

    static GameObject GetCanvas()
    {
        GameObject go = GameObject.Find("HUD_Canvas");
        if (go == null)
        {
            Canvas c = Object.FindAnyObjectByType<Canvas>();
            if (c != null) go = c.gameObject;
        }
        if (go == null) Debug.LogError("[SetupGameUI] HUD_Canvas não encontrado na cena!");
        return go;
    }

    static Button FindBtn(Transform root, string path)
    {
        Transform t = root.Find(path);
        return t != null ? t.GetComponent<Button>() : null;
    }

    static TextMeshProUGUI FindTMP(Transform root, string path)
    {
        Transform t = root.Find(path);
        return t != null ? t.GetComponent<TextMeshProUGUI>() : null;
    }
}

[CustomEditor(typeof(MainMenuController))]
public class MainMenuControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(14);
        GUI.backgroundColor = new Color(0.1f, 0.9f, 1.0f);
        if (GUILayout.Button("🎮 RECONSTRUIR E CONECTAR UI COMPLETA (Menu + Game Over)", GUILayout.Height(42)))
        {
            SetupGameUI.CmdSetupAll();
        }
        GUI.backgroundColor = Color.white;
    }
}

[CustomEditor(typeof(SpaceHUD))]
public class SpaceHUDEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(14);
        GUI.backgroundColor = new Color(0.1f, 0.9f, 1.0f);
        if (GUILayout.Button("🎮 RECONSTRUIR E CONECTAR UI COMPLETA (Menu + Game Over)", GUILayout.Height(42)))
        {
            SetupGameUI.CmdSetupAll();
        }
        GUI.backgroundColor = Color.white;
    }
}
