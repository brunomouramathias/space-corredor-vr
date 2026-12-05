using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controla a tela inicial (menu) que aparece antes da partida começar.
/// A nave fica estática e os obstáculos não são gerados até clicar em "Iniciar Partida".
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Painel Principal")]
    public GameObject      menuPanel;
    public GameObject      menuDecoScene;   // Cubos e elementos 3D decorativos do menu

    [Header("Botões")]
    public Button          startButton;
    public Button          optionsButton;
    public Button          quitButton;
    public Button          modeButton;      // Criado em runtime: alterna Óculos VR (Cardboard) <-> PC

    [Header("Elementos Visuais")]
    public Image           titleImage;
    public TextMeshProUGUI highScoreTopText;
    public TextMeshProUGUI highScoreBottomText;
    public TextMeshProUGUI titleText;

    [Header("HUD Elements to Hide During Menu")]
    [Tooltip("TopBar, ProgressBarBG, SpeedPanel do HUD_Canvas ocultados durante o menu")]
    public GameObject[]    hudElementsToHide;

    [Header("Configurações")]
    public float titlePulseSpeed = 1.4f;
    public float titlePulseAmt   = 0.025f;

    // Estado global: outras systems consultam isso para saber se o jogo já começou
    public static bool GameStarted { get; private set; } = false;
    public static bool RetryDirectly { get; set; } = false;

    private Vector3 _titleBaseScale = Vector3.one;
    private float   _titleBaseFontSize;

    void Awake()
    {
        GameStarted = false;
        // Guarda o enquadramento da decoração como foi montado na cena (a câmera ainda não se moveu)
        if (menuDecoScene != null && menuDecoScene.GetComponent<MenuDecoFollow>() == null)
            menuDecoScene.AddComponent<MenuDecoFollow>().Capture(Camera.main);
        EnsureEventSystem();
        // Garante raycasters para toques Android funcionarem nos botões do menu
        EnsureAllRaycasters();
    }

    void OnEnable()
    {
        EnsureReferences();
        UpdateOptionsButtonText();
    }

    public static void EnsureEventSystem()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null &&
            Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("[MainMenuController] EventSystem criado dinamicamente.");
        }
    }

    void EnsureReferences()
    {
        if (menuPanel == null)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                var mp = canvas.transform.Find("MenuInicialPanel");
                if (mp != null) menuPanel = mp.gameObject;
            }
        }

        if (startButton == null && menuPanel != null)
        {
            var btn = menuPanel.transform.Find("BotaoIniciar")?.GetComponent<Button>();
            if (btn == null)
            {
                var btns = menuPanel.GetComponentsInChildren<Button>(true);
                foreach (var b in btns)
                {
                    if (b.name.Contains("Iniciar") || b.name.Contains("Start"))
                    {
                        btn = b;
                        break;
                    }
                }
            }
            if (btn != null) startButton = btn;
        }

        if (optionsButton == null && menuPanel != null)
            optionsButton = menuPanel.transform.Find("BotaoOpcoes")?.GetComponent<Button>();

        if (quitButton == null && menuPanel != null)
            quitButton = menuPanel.transform.Find("BotaoSair")?.GetComponent<Button>();

        // Re-inscreve listeners de forma limpa sem duplicações
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(IniciarPartida);
            startButton.onClick.AddListener(IniciarPartida);
        }
        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveListener(AbrirOpcoes);
            optionsButton.onClick.AddListener(AbrirOpcoes);
        }
        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(Sair);
            quitButton.onClick.AddListener(Sair);
        }
    }

    void Start()
    {
        if (RetryDirectly)
        {
            RetryDirectly = false;
            IniciarPartida();
            return;
        }

        EnsureReferences();
        UpdateOptionsButtonText();

        // Exibir recorde nos slots do HUD
        int hs = PlayerPrefs.GetInt("HighScore", 0);
        string hsVal = $"{hs:D6}";
        if (highScoreBottomText != null) highScoreBottomText.gameObject.SetActive(false);
        if (highScoreTopText != null)
        {
            highScoreTopText.text = $"RECORDE\n{hsVal}";
            var rt = highScoreTopText.rectTransform;
            rt.anchorMin = new Vector2(0.055f, 0.875f);
            rt.anchorMax = new Vector2(0.14f, 0.94f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            highScoreTopText.alignment = TextAlignmentOptions.Left;
            highScoreTopText.enableAutoSizing = true;
            highScoreTopText.fontSizeMin = 6f;
            highScoreTopText.fontSizeMax = 24f;
        }

        if (titleImage != null) _titleBaseScale = titleImage.transform.localScale;
        if (titleText  != null) _titleBaseFontSize = titleText.fontSize;

        // Auto-encontrar elementos de HUD caso não estejam conectados
        if (hudElementsToHide == null || hudElementsToHide.Length == 0)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                var list = new System.Collections.Generic.List<GameObject>();
                var topBar = canvas.transform.Find("TopBar")?.gameObject;
                var progBG = canvas.transform.Find("ProgressBarBG")?.gameObject;
                var speedP = canvas.transform.Find("SpeedPanel")?.gameObject;
                if (topBar != null) list.Add(topBar);
                if (progBG != null) list.Add(progBG);
                if (speedP != null) list.Add(speedP);
                hudElementsToHide = list.ToArray();
            }
        }

        // Esconder HUD da partida durante o menu
        SetHudVisible(false);

        // Ativar painel do menu; manter elementos decorativos desativados
        if (menuPanel     != null) menuPanel.SetActive(true);
        if (menuDecoScene != null) menuDecoScene.SetActive(true);  // cubos e naves decorativas, como na cena

        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale   = 1f;

        // Configura navegador de menus para controle Bluetooth e VR
        EnsureModeButton();
        LayoutButtons();
        var nav = GetComponent<VRMenuNavigator>() ?? gameObject.AddComponent<VRMenuNavigator>();
        nav.SetButtons(startButton, optionsButton, modeButton, quitButton);
    }

    void Update()
    {
        if (GameStarted) return;

        // A navegação pelo controle Bluetooth é processada pelo próprio VRMenuNavigator (Update dele).
        // Não chamamos aqui para não processar o input duas vezes no mesmo frame (duplo clique).

        // Efeito de pulsação suave e neon no logotipo do jogo
        if (titleImage != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * titlePulseSpeed) * titlePulseAmt;
            titleImage.transform.localScale = _titleBaseScale * pulse;
        }
        else if (titleText != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * titlePulseSpeed) * titlePulseAmt;
            titleText.fontSize = _titleBaseFontSize * pulse;
        }

        // Clique direto ou toque na tela (Android Touch + Mouse Fallback 100% responsivo)
        if (UniversalInput.TryGetTapDown(out Vector2 tapPos))
        {
            // Em estéreo (Cardboard) o canvas é Screen Space - Camera da câmera do olho esquerdo.
            // Remapeia toques da metade direita da tela (olho direito) para a posição equivalente
            // no olho esquerdo, assim ambos os lados dos óculos funcionam no menu.
            Camera uiCam = GetMenuUICamera();
            if (uiCam != null && tapPos.x > Screen.width * 0.5f)
            {
                tapPos.x -= Screen.width * 0.5f;
            }

            if (startButton != null)
            {
                RectTransform rt = startButton.GetComponent<RectTransform>();
                if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, tapPos, uiCam))
                {
                    IniciarPartida();
                    return;
                }
            }

            if (optionsButton != null)
            {
                RectTransform rt = optionsButton.GetComponent<RectTransform>();
                if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, tapPos, uiCam))
                {
                    AbrirOpcoes();
                    return;
                }
            }

            if (modeButton != null)
            {
                RectTransform rt = modeButton.GetComponent<RectTransform>();
                if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, tapPos, uiCam))
                {
                    ToggleLaunchMode();
                    return;
                }
            }

            if (quitButton != null)
            {
                RectTransform rt = quitButton.GetComponent<RectTransform>();
                if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, tapPos, uiCam))
                {
                    Sair();
                    return;
                }
            }
        }

        // Teclado: Teclas de ação iniciam a partida (Enter, Espaço, W, Seta Cima)
        if (UniversalInput.GetKeyDown(KeyCode.Return) ||
            UniversalInput.GetKeyDown(KeyCode.Space)  ||
            UniversalInput.GetKeyDown(KeyCode.W)      ||
            UniversalInput.GetKeyDown(KeyCode.UpArrow))
        {
            IniciarPartida();
            return;
        }

        // Atalho: Escape fecha o jogo
        if (UniversalInput.GetKeyDown(KeyCode.Escape))
        {
            Sair();
            return;
        }
    }

    public void IniciarPartida()
    {
        if (GameStarted) return;
        GameStarted = true;

        if (menuPanel     != null) menuPanel.SetActive(false);
        if (menuDecoScene != null) menuDecoScene.SetActive(false);

        // Reexibir HUD de gameplay ao iniciar o jogo
        SetHudVisible(true);

        Cursor.visible   = false;
        Cursor.lockState = CursorLockMode.Confined;

        // Notifica o GameManager para iniciar a sessão
        if (GameManager.Instance != null)
            GameManager.Instance.StartGameSession();
    }

    /// <summary>
    /// Empilha os botões no centro, com posições proporcionais à tela (valem para o PC e para
    /// cada olho dos óculos) e com o texto sempre ajustado para caber dentro do botão.
    /// </summary>
    void LayoutButtons()
    {
        // Mesmo desenho da cena: o losango e os cubos ficam à mostra acima do botão principal
        Place(startButton,   0.500f, 0.270f, 0.36f, 0.110f);
        Place(optionsButton, 0.415f, 0.158f, 0.25f, 0.080f);
        Place(quitButton,    0.645f, 0.158f, 0.15f, 0.080f);
        Place(modeButton,    0.500f, 0.071f, 0.40f, 0.070f);
    }

    static void Place(Button button, float centerX, float centerY, float width, float height)
    {
        if (button == null) return;
        var rt = (RectTransform)button.transform;
        rt.anchorMin = new Vector2(centerX - width * 0.5f, centerY - height * 0.5f);
        rt.anchorMax = new Vector2(centerX + width * 0.5f, centerY + height * 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null) return;
        var text = label.rectTransform;
        text.anchorMin = new Vector2(0.06f, 0.14f);
        text.anchorMax = new Vector2(0.94f, 0.86f);
        text.offsetMin = text.offsetMax = Vector2.zero;
        text.localScale = Vector3.one;
        label.margin = Vector4.zero;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.characterSpacing = 0f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 6f;
        label.fontSizeMax = 40f;
    }

    /// <summary>
    /// Cria o botão MODO (Óculos VR / PC) em runtime, clonando o estilo do botão de opções.
    /// Fica centralizado abaixo dos botões Opções/Sair.
    /// </summary>
    void EnsureModeButton()
    {
        if (modeButton != null)
        {
            UpdateModeButtonText();
            return;
        }

        if (optionsButton == null)
        {
            Debug.LogWarning("[MainMenuController] Botão MODO não criado: optionsButton ausente.");
            return;
        }

        GameObject go = Instantiate(optionsButton.gameObject, optionsButton.transform.parent);
        go.name = "BotaoModo";

        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot     = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 60f);
            rt.sizeDelta = new Vector2(380f, 52f);
        }

        modeButton = go.GetComponent<Button>();
        if (modeButton != null)
        {
            modeButton.onClick.RemoveAllListeners();
            modeButton.onClick.AddListener(ToggleLaunchMode);
        }

        UpdateModeButtonText();
    }

    /// <summary>
    /// Alterna o modo de plataforma (Óculos VR Cardboard <-> PC) via VRManager.
    /// </summary>
    public void ToggleLaunchMode()
    {
        if (VRManager.Instance != null)
        {
            VRManager.Instance.ToggleLaunchMode();
        }
        else
        {
            // Fallback sem VRManager: alterna a preferência manualmente
            int current = PlayerPrefs.GetInt(VRManager.LaunchModePrefKey, 1);
            PlayerPrefs.SetInt(VRManager.LaunchModePrefKey, 1 - current);
            PlayerPrefs.Save();
        }
        UpdateModeButtonText();
    }

    void UpdateModeButtonText()
    {
        if (modeButton == null) return;
        var lbl = modeButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (lbl != null)
        {
            lbl.text = VRManager.Instance != null
                ? VRManager.GetLaunchModeLabel()
                : $"MODO: {(PlayerPrefs.GetInt(VRManager.LaunchModePrefKey, 1) == 0 ? "ÓCULOS VR (CELULAR)" : "PC (CONTROLE BLUETOOTH)")}";
        }
    }

    /// <summary>
    /// Retorna a câmera de referência da UI do menu quando ela está em Screen Space - Camera
    /// (modo estéreo Cardboard); retorna null em Overlay (comportamento padrão de tela cheia).
    /// </summary>
    Camera GetMenuUICamera()
    {
        Canvas canvas = startButton != null ? startButton.GetComponentInParent<Canvas>()
                      : modeButton  != null ? modeButton.GetComponentInParent<Canvas>()
                      : FindAnyObjectByType<Canvas>();

        if (canvas != null && canvas.rootCanvas.renderMode != UnityEngine.RenderMode.ScreenSpaceOverlay)
            return canvas.rootCanvas.worldCamera;
        return null;
    }

    void SetHudVisible(bool visible)
    {
        if (hudElementsToHide == null) return;
        foreach (var go in hudElementsToHide)
            if (go != null) go.SetActive(visible);
    }

    void AbrirOpcoes()
    {
        // Cicla a dificuldade do jogo entre Fácil, Normal e Difícil
        switch (GameManager.CurrentDifficulty)
        {
            case GameManager.Difficulty.Easy:
                GameManager.CurrentDifficulty = GameManager.Difficulty.Normal;
                break;
            case GameManager.Difficulty.Normal:
                GameManager.CurrentDifficulty = GameManager.Difficulty.Hard;
                break;
            case GameManager.Difficulty.Hard:
                GameManager.CurrentDifficulty = GameManager.Difficulty.Easy;
                break;
        }

        PlayerPrefs.SetInt("Difficulty", (int)GameManager.CurrentDifficulty);
        PlayerPrefs.Save();
        UpdateOptionsButtonText();
        Debug.Log($"[MainMenuController] Dificuldade alterada para: {GameManager.CurrentDifficulty}");
    }

    void UpdateOptionsButtonText()
    {
        if (optionsButton == null) return;
        var lbl = optionsButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (lbl != null)
        {
            string diffName = GameManager.CurrentDifficulty switch
            {
                GameManager.Difficulty.Easy => "FÁCIL",
                GameManager.Difficulty.Normal => "MÉDIO",
                GameManager.Difficulty.Hard => "DIFÍCIL",
                _ => "MÉDIO"
            };
            lbl.text = $"DIFICULDADE: {diffName}";
        }
    }

    void Sair()
    {
        Debug.Log("[MainMenuController] Sair acionado.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
        try
        {
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }
        catch {}
#endif
    }

    /// <summary>
    /// Garante GraphicRaycaster em todos os Canvas para toques Android funcionarem.
    /// </summary>
    public static void EnsureAllRaycasters()
    {
        var allCanvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (var c in allCanvas)
        {
            if (c.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            {
                c.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                Debug.Log($"[MainMenuController] GraphicRaycaster adicionado ao Canvas '{c.name}'");
            }
        }
    }
}
