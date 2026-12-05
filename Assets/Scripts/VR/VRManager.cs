using UnityEngine;

/// <summary>
/// =========================================================================================
/// GERENCIADOR MESTRE VR & CONTROLE BLUETOOTH (VRManager)
/// =========================================================================================
/// Ponto central de controle de todo o ecossistema de Realidade Virtual do jogo.
/// 
/// INTEGRAÇÕES E CAPACIDADES:
/// 1. Alternância dinâmica entre Visão Cockpit (1ª Pessoa) e Atrás da Nave (3ª Pessoa VR).
/// 2. Alternância entre Modo Estereoscópico (Split-Screen 3D para óculos VR) e Mono (tela cheia).
/// 3. Gerenciamento do Comfort Vignette (vinheta anti-enjoo).
/// 4. Calibração e recentralização da cabeça (Recenter).
/// 5. Auto-configuração dos subsistemas na inicialização (zero atrito para rodar).
/// =========================================================================================
/// </summary>
public class VRManager : MonoBehaviour
{
    public static VRManager Instance { get; private set; }

    /// <summary>
    /// Modo de plataforma escolhido pelo jogador no menu (botão MODO):
    /// VrCardboard = celular dentro dos óculos Google Cardboard (visão estéreo 3D + giroscópio);
    /// Pc          = jogando no PC com teclado/mouse e controle Bluetooth via USB/dongle.
    /// </summary>
    public enum LaunchMode { VrCardboard, Pc }

    public const string LaunchModePrefKey = "LaunchMode";

    /// <summary>Modo de plataforma atualmente ativo.</summary>
    public static LaunchMode CurrentLaunchMode { get; private set; } = LaunchMode.Pc;

    // Escolha feita no botão MODO nesta sessão (sobrevive ao recarregar a cena).
    private static LaunchMode? _sessionChoice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionChoice() => _sessionChoice = null;

    [Header("--- ATIVAÇÃO GLOBAL DE VR ---")]
    [Tooltip("Habilita ou desabilita o sistema de Realidade Virtual")]
    public bool enableVR = true;

    [Header("--- SUBSISTEMAS VR ---")]
    public VRInputProvider   inputProvider;
    public VRCockpitView     cockpitView;
    public VRComfortVignette comfortVignette;
    public VRCrosshair       crosshair;

    [Header("--- CONFIGURAÇÕES INICIAIS ---")]
    [Tooltip("Ponto de vista inicial (Cockpit ou Atrás da Nave)")]
    public VRCockpitView.ViewPoint defaultViewPoint = VRCockpitView.ViewPoint.Cockpit;

    [Tooltip("Iniciar com divisão estereoscópica 3D (para óculos VR)")]
    public bool startInStereoMode = false;

    [Tooltip("Ativar vinheta de conforto anti-enjoo")]
    public bool enableComfortVignette = true;

    [Header("--- ATALHOS DE TECLADO / APRESENTAÇÃO ---")]
    [Tooltip("Tecla de alternar ponto de vista (Cockpit <-> Chase)")]
    public KeyCode toggleViewKey = KeyCode.V;

    [Tooltip("Tecla de recentralizar visão e giroscópio")]
    public KeyCode recenterKey = KeyCode.R;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        AutoFindSubsystems();
    }

    void Start()
    {
        ApplyInitialSettings();
        LogInputDiagnostics();
    }

    private void LogInputDiagnostics()
    {
        string[] names = Input.GetJoystickNames();
        string list = string.Join(", ", System.Array.FindAll(names, n => !string.IsNullOrEmpty(n)));
        Debug.Log($"[VRManager] Joysticks conectados: {(list.Length > 0 ? list : "nenhum")} | " +
                  $"Controle: {(inputProvider != null ? inputProvider.controlMode.ToString() : "?")} | Plataforma: {Application.platform}");
    }

    /// <summary>
    /// Localiza e conecta automaticamente os subsistemas caso não tenham sido vinculados manualmente.
    /// </summary>
    public void AutoFindSubsystems()
    {
        if (inputProvider == null)
            inputProvider = FindAnyObjectByType<VRInputProvider>() ?? gameObject.AddComponent<VRInputProvider>();

        if (cockpitView == null)
            cockpitView = FindAnyObjectByType<VRCockpitView>();

        if (comfortVignette == null)
            comfortVignette = FindAnyObjectByType<VRComfortVignette>() ?? gameObject.AddComponent<VRComfortVignette>();

        if (crosshair == null)
            crosshair = FindAnyObjectByType<VRCrosshair>();

        // Mira de olhar dos menus no modo óculos
        if (GetComponent<VRGazePointer>() == null) gameObject.AddComponent<VRGazePointer>();

        // Garante o gerenciador de UI estéreo (Cardboard) na cena
        if (StereoUIManager.Instance == null && GetComponent<StereoUIManager>() == null)
            gameObject.AddComponent<StereoUIManager>();
    }

    /// <summary>
    /// Aplica as preferências de inicialização.
    /// </summary>
    private void ApplyInitialSettings()
    {
        // Celular: o padrão é SEMPRE óculos VR. Desktop/Editor: o padrão é SEMPRE mono.
        // A chave salva em PlayerPrefs é ignorada na abertura: só uma escolha feita no
        // botão MODO durante a sessão atual muda o padrão.
        CurrentLaunchMode = _sessionChoice
            ?? (Application.isMobilePlatform ? LaunchMode.VrCardboard : LaunchMode.Pc);

        if (comfortVignette != null)
        {
            comfortVignette.enableVignette = enableComfortVignette;
        }

        ApplyLaunchMode();
        RecenterHeadTracking();
        Debug.Log($"[VRManager] Sistema VR Inicializado. Visão: {defaultViewPoint} | Modo: {CurrentLaunchMode} | Estéreo: {(cockpitView != null ? cockpitView.renderStereo : false)}");
    }

    /// <summary>
    /// Aplica o modo de plataforma atual: ligar estéreo 3D (Cardboard) ou desligar (PC).
    /// </summary>
    public void ApplyLaunchMode()
    {
        bool stereo = enableVR && CurrentLaunchMode == LaunchMode.VrCardboard;

        if (cockpitView != null)
        {
            cockpitView.currentView = defaultViewPoint;
            cockpitView.SetStereo(stereo);
        }
    }

    /// <summary>
    /// Troca o modo de plataforma (chamado pelo botão MODO do menu) e salva a escolha.
    /// </summary>
    public void ToggleLaunchMode()
    {
        CurrentLaunchMode = (CurrentLaunchMode == LaunchMode.VrCardboard) ? LaunchMode.Pc : LaunchMode.VrCardboard;
        _sessionChoice = CurrentLaunchMode;
        PlayerPrefs.SetInt(LaunchModePrefKey, (int)CurrentLaunchMode);
        PlayerPrefs.Save();
        ApplyLaunchMode();
        Debug.Log($"[VRManager] Modo de plataforma alterado para: {CurrentLaunchMode}");
    }

    /// <summary>
    /// Nome legível do modo atual, exibido no botão do menu.
    /// </summary>
    public static string GetLaunchModeLabel()
    {
        return CurrentLaunchMode == LaunchMode.VrCardboard
            ? "MODO: ÓCULOS VR (CELULAR)"
            : "MODO: PC (CONTROLE BLUETOOTH)";
    }

    void Update()
    {
        if (!enableVR) return;

        // Atalhos de depuração e demonstração rápida para apresentação
        if (Input.GetKeyDown(toggleViewKey))
        {
            ToggleViewPoint();
        }

        // F2 fixo: a tecla S antiga conflitava com "descer" (WASD) e dividia a tela no PC.
        if (Input.GetKeyDown(KeyCode.F2))
        {
            ToggleStereo();
        }

        if (Input.GetKeyDown(recenterKey))
        {
            RecenterHeadTracking();
        }
    }

    /// <summary>
    /// Alterna entre 1ª Pessoa (Cockpit) e 3ª Pessoa (Atrás da nave).
    /// </summary>
    public void ToggleViewPoint()
    {
        if (cockpitView != null)
        {
            cockpitView.ToggleView();
        }
    }

    /// <summary>
    /// Alterna entre renderização mono (tela única) e estéreo 3D (Side-by-Side para óculos VR).
    /// </summary>
    public void ToggleStereo()
    {
        if (cockpitView != null)
        {
            cockpitView.SetStereo(!cockpitView.renderStereo);
            Debug.Log($"[VRManager] Modo Estereoscópico 3D: {cockpitView.renderStereo}");
        }
    }

    /// <summary>
    /// Recentraliza o giroscópio e a orientação do pescoço do piloto para frente.
    /// </summary>
    public void RecenterHeadTracking()
    {
        if (inputProvider != null)
        {
            inputProvider.Recenter();
        }
    }
}
