using UnityEngine;

/// <summary>
/// =========================================================================================
/// PROVEDOR DE ENTRADA VR & CONTROLE BLUETOOTH (VRInputProvider)
/// =========================================================================================
/// Responsável por capturar, processar e suavizar todos os comandos vindos de:
/// 1. Óculos VR (Giroscópio do celular: balanço/inclinação da cabeça)
/// 2. Controle Bluetooth conectado ao celular (Analógico para deslizar + Botões de ação)
/// 3. Simulador de Teste no Unity Editor (Mouse/Teclado no PC para desenvolvimento)
/// 
/// PADRÕES ANTI-ENJOO IMPLEMENTADOS:
/// - Deadzone configurável: filtra micro-tremores naturais da cabeça e deriva do analógico.
/// - Curva de resposta exponencial: movimentos suaves no centro, rápidos nos limites.
/// - Amortecimento temporal (SmoothDamp): elimina trancos e solavancos bruscos na nave.
/// - Separação da cabeça: o jogador olha livremente em 360° sem forçar rotação indesejada.
/// =========================================================================================
/// </summary>
public class VRInputProvider : MonoBehaviour
{
    public static VRInputProvider Instance { get; private set; }

    /// <summary>
    /// Modos de controle selecionáveis para guiar a nave.
    /// </summary>
    public enum ControlMode
    {
        [Tooltip("Combina o balanço da cabeça (giroscópio) com o analógico do controle Bluetooth")]
        Hybrid,

        [Tooltip("Apenas o analógico do controle Bluetooth guia a nave")]
        GamepadOnly,

        [Tooltip("Apenas o balanço e inclinação da cabeça guiam a nave")]
        HeadTiltOnly
    }

    [Header("--- MODO DE CONTROLE ---")]
    [Tooltip("Define como a nave responde aos inputs do jogador")]
    public ControlMode controlMode = ControlMode.Hybrid;

    [Tooltip("Ativa ou desativa o processamento de input VR")]
    public bool isEnabled = true;

    [Header("--- CONTROLE BLUETOOTH (GAMEPAD) ---")]
    [Tooltip("Zona morta do analógico para evitar drift/deriva de analógicos")]
    [Range(0.05f, 0.35f)]
    public float gamepadDeadzone = 0.12f;

    [Tooltip("Multiplicador de sensibilidade do analógico do controle Bluetooth")]
    public float gamepadSensitivity = 1.0f;

    [Tooltip("Inverte o eixo vertical do analógico (cima/baixo)")]
    public bool invertGamepadY = false;

    [Header("--- GIROSCÓPIO / BALANÇO DA CABEÇA (HEAD TILT) ---")]
    [Tooltip("Ativa o giroscópio do celular para guiar a nave ao inclinar a cabeça")]
    public bool enableHeadSteering = true;

    [Tooltip("Sensibilidade da resposta ao inclinar a cabeça")]
    public float headSensitivity = 2.2f;

    [Tooltip("Zona morta angular (em graus): pequenos movimentos naturais da cabeça não movem a nave")]
    public float headDeadzoneDegrees = 2.5f;

    [Tooltip("Ângulo máximo de inclinação confortável da cabeça para 100% de comando (em graus)")]
    public float maxTiltAngleDegrees = 22.0f;

    [Tooltip("Inverte o comando vertical da cabeça")]
    public bool invertHeadY = false;

    [Header("--- ANTI-ENJOO E SUAVIZAÇÃO ---")]
    [Tooltip("Tempo de amortecimento da resposta (em segundos) - elimina trancos")]
    [Range(0.01f, 0.25f)]
    public float inputSmoothTime = 0.08f;

    [Tooltip("Aplica curva de aceleração exponencial: movimentos finos no centro, ágeis nos extremos")]
    public bool useExponentialCurve = true;

    [Header("--- LIMITE DE CAMPO DE VISÃO (ÓCULOS VR / OLHAR SOMENTE PARA FRENTE) ---")]
    [Tooltip("Limita a rotação da cabeça para frente: no óculos (Cardboard) olhar para os lados desalinha as lentes e causa visão dupla. Com isso ativo, o jogador só olha para frente/cima/baixo dentro do cone configurado.")]
    public bool restrictLookForward = true;

    [Tooltip("Ângulo máximo de giro lateral (yaw) da cabeça, em graus, a partir do centro. Pequeno de propósito: o jogador não vira para os lados, apenas mantém a visão frontal")]
    [Range(0f, 90f)]
    public float maxYawDegrees = 10f;

    [Tooltip("Ângulo máximo de inclinação vertical (pitch) da cabeça, em graus, a partir do centro. Pequeno de propósito: sem olhar muito para cima/baixo")]
    [Range(0f, 90f)]
    public float maxPitchDegrees = 10f;

    [Header("--- MOUSE COMO GIROSCÓPIO (PC) ---")]
    [Tooltip("No PC/Editor, a posição do mouse simula o giroscópio do celular e guia a nave")]
    public bool mouseAsHead = true;

    // =========================================================================
    // PROPRIEDADES PÚBLICAS (Lidas pelo ShipFlightController e PlayerGun)
    // =========================================================================

    /// <summary>
    /// Vetor de movimento normalizado (-1 a +1) nos eixos X (horizontal) e Y (vertical).
    /// </summary>
    public Vector2 MoveInput { get; private set; }

    /// <summary>
    /// Verdadeiro quando o jogador aperta o botão de disparo do controle Bluetooth ou mouse.
    /// </summary>
    public bool IsFiring { get; private set; }

    /// <summary>
    /// Verdadeiro quando o jogador segura o botão de Boost/Aceleração máxima.
    /// </summary>
    public bool IsBoosting { get; private set; }

    /// <summary>
    /// Verdadeiro quando o jogador segura o botão de Freio/Desaceleração.
    /// </summary>
    public bool IsBraking { get; private set; }

    /// <summary>
    /// Verdadeiro no frame em que o jogador aperta para alternar entre visão Cockpit e Chase Cam.
    /// </summary>
    public bool IsSwitchView { get; private set; }

    /// <summary>
    /// Verdadeiro no frame em que o jogador solicita recentralizar o horizonte e a cabeça.
    /// </summary>
    public bool IsRecenter { get; private set; }

    /// <summary>
    /// Rotação pura da cabeça do jogador em relação à frente calibrated (usada pela câmera VR).
    /// </summary>
    public Quaternion HeadRotation { get; private set; } = Quaternion.identity;

    // =========================================================================
    // ESTADO INTERNO
    // =========================================================================
    private Vector2 _smoothedMoveInput;
    private Vector2 _smoothDampVelocity;
    private bool _gyroAvailable = false;
    private bool _isCalibrated = false;
    private bool _padUsed;
    private float _baseYaw, _basePitch;           // direção da cabeça considerada "frente"
    private Vector2 _mouseNeutral;               // PC: posição do mouse considerada "centro"

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeGyroscope();
    }

    void Start()
    {
        InitializeGyroscope();
        // Tenta calibração inicial segura (se os sensores já estiverem prontos)
        Recenter();
    }

    void OnApplicationPause(bool pause)
    {
        if (!pause)
        {
            InitializeGyroscope();
            Recenter();
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            InitializeGyroscope();
            Recenter();
        }
    }

    /// <summary>
    /// Inicializa o giroscópio do dispositivo móvel caso suportado pelo hardware.
    /// </summary>
    private void InitializeGyroscope()
    {
        if (SystemInfo.supportsGyroscope)
        {
            Input.gyro.enabled = true;
            Input.gyro.updateInterval = 0.0167f; // ~60 Hz de taxa de atualização
            _gyroAvailable = true;
            Debug.Log("[VRInputProvider] Giroscópio móvel ativado com sucesso.");
        }
        else
        {
            Debug.Log("[VRInputProvider] Giroscópio não detectado no dispositivo (modo acelerômetro/simulador/gamepad ativo).");
        }
    }

    void Update()
    {
        if (!isEnabled)
        {
            MoveInput = Vector2.zero;
            IsFiring = false;
            IsBoosting = false;
            IsBraking = false;
            return;
        }

        // Auto-calibra no primeiro frame em que o giroscópio começar a fornecer dados reais
        if (!_isCalibrated && _gyroAvailable && Input.gyro.enabled)
        {
            Quaternion rawAttitude = Input.gyro.attitude;
            float magSq = rawAttitude.x * rawAttitude.x + rawAttitude.y * rawAttitude.y + rawAttitude.z * rawAttitude.z + rawAttitude.w * rawAttitude.w;
            if (magSq > 0.4f)
            {
                Recenter();
            }
        }

        // 1. Processa rotação da cabeça (Giroscópio real, Acelerômetro ou Simulação do Editor)
        ProcessHeadOrientation();

        // 2. Coleta os comandos direcionais brutos (Gamepad e/ou Cabeça)
        Vector2 rawDirection = GatherDirectionalInput();

        // 3. Aplica tratamento anti-enjoo: curva exponencial e amortecimento temporal
        ProcessAntiMotionSickness(rawDirection);

        // 4. Coleta os botões de ação do controle Bluetooth
        GatherActionButtons();

        // 5. Verifica comando de recentralização da visão
        if (IsRecenter)
        {
            Recenter();
            CalibrateMouse();
        }
    }

    /// <summary>
    /// Lê a orientação da cabeça através do giroscópio do celular ou do mouse no Editor.
    /// Inclui proteção contra valores nulos/NaN e fallback imediato por acelerômetro.
    /// </summary>
    private void ProcessHeadOrientation()
    {
        // PC/Editor: a posição do mouse faz o papel do giroscópio do celular
        if (MouseActsAsHead)
        {
            Vector2 m = ReadMouseOffset();
            HeadRotation = Quaternion.Euler(-m.y * maxPitchDegrees, m.x * maxYawDegrees, 0f);
            return;
        }

        if (_gyroAvailable && Input.gyro.enabled)
        {
            Quaternion rawAttitude = Input.gyro.attitude;
            float magSq = rawAttitude.x * rawAttitude.x + rawAttitude.y * rawAttitude.y + rawAttitude.z * rawAttitude.z + rawAttitude.w * rawAttitude.w;

            // Se o sensor fornecer dados válidos (magnitude unitária do quaternion ~ 1.0)
            if (magSq > 0.4f && _isCalibrated)
            {
                GyroAngles(rawAttitude, out float yaw, out float pitch);
                float dy = Mathf.DeltaAngle(_baseYaw, yaw);
                float dp = pitch - _basePitch;
                // A "frente" acompanha quem passa do limite: a visão nunca fica presa num canto
                if (Mathf.Abs(dy) > maxYawDegrees)   { _baseYaw   += dy - Mathf.Sign(dy) * maxYawDegrees;   dy = Mathf.Sign(dy) * maxYawDegrees; }
                if (Mathf.Abs(dp) > maxPitchDegrees) { _basePitch += dp - Mathf.Sign(dp) * maxPitchDegrees; dp = Mathf.Sign(dp) * maxPitchDegrees; }
                HeadRotation = ApplyLookLimits(Quaternion.Euler(dp, dy, 0f));
                return;
            }
        }

        // Fallback imediato: se o giroscópio de atitude ainda estiver aquecendo nos primeiros frames,
        // usa a aceleração de gravidade do dispositivo para responder imediatamente sem congelar
        Vector3 accel = Input.acceleration;
        float pitchAngle = -accel.y * 45f;
        float yawAngle   = accel.x * 45f;
        HeadRotation = ApplyLookLimits(Quaternion.Euler(pitchAngle, yawAngle, 0f));
    }

    /// <summary>Para onde o celular aponta: giro (yaw) e inclinação (pitch, positivo = para baixo).</summary>
    private static void GyroAngles(Quaternion attitude, out float yaw, out float pitch)
    {
        Quaternion rot = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(attitude.x, attitude.y, -attitude.z, -attitude.w);
        Vector3 f = rot * Vector3.forward;
        yaw   = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        pitch = -Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
    }

    private bool MouseActsAsHead => mouseAsHead && !Application.isMobilePlatform;

    /// <summary>
    /// PC: a posição atual do mouse passa a ser o centro, como a recentralização do giroscópio.
    /// Chamado ao iniciar a partida (o clique no botão não faz a nave descer) e no botão de recentrar.
    /// </summary>
    public void CalibrateMouse()
    {
        if (!MouseActsAsHead) return;
        _mouseNeutral = Vector2.ClampMagnitude(RawMouseOffset(), 0.55f);
        _smoothedMoveInput = Vector2.zero;
        _smoothDampVelocity = Vector2.zero;
        MoveInput = Vector2.zero;
    }

    /// <summary>Posição do mouse em relação ao centro calibrado, de -1 a +1.</summary>
    private Vector2 ReadMouseOffset()
    {
        if (!Application.isFocused) return Vector2.zero;
        bool inMenu = GameManager.Instance != null && GameManager.Instance.WaitingToStart;
        Vector2 offset = RawMouseOffset() - (inMenu ? Vector2.zero : _mouseNeutral);
        return new Vector2(Mathf.Clamp(offset.x, -1f, 1f), Mathf.Clamp(offset.y, -1f, 1f));
    }

    private static Vector2 RawMouseOffset()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return Vector2.zero;
        Vector3 p = Input.mousePosition;
        return new Vector2(Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f),
                           Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f));
    }

    /// <summary>
    /// Normaliza um ângulo Euler para o intervalo [-180, +180].
    /// </summary>
    private static float NormalizeAngle180(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }

    /// <summary>
    /// Limita o campo de visão da cabeça: com restrictLookForward ativo, o jogador só olha
    /// para frente dentro do cone (maxYawDegrees lateral, maxPitchDegrees vertical).
    /// Essencial para óculos Cardboard: olhar para os lados desalinha as lentes e quebra a visão estéreo.
    /// Aplicado TANTO no jogo quanto na tela inicial (a mesma rotação alimenta o menu e a cabine).
    /// </summary>
    private Quaternion ApplyLookLimits(Quaternion head)
    {
        if (!restrictLookForward) return head;

        Vector3 euler = head.eulerAngles;
        float pitch = NormalizeAngle180(euler.x);
        float yaw   = NormalizeAngle180(euler.y);

        yaw   = Mathf.Clamp(yaw,   -maxYawDegrees,   maxYawDegrees);
        pitch = Mathf.Clamp(pitch, -maxPitchDegrees, maxPitchDegrees);

        // Zera o roll (inclinar a cabeça de lado) para manter o horizonte sempre nivelado
        return Quaternion.Euler(pitch, yaw, 0f);
    }

    /// <summary>
    /// Coleta a intenção de movimento com base no modo configurado (Head Tilt, Gamepad ou Híbrido).
    /// </summary>
    private Vector2 GatherDirectionalInput()
    {
        Vector2 gamepadVector = ReadGamepadStick();
        Vector2 headTiltVector = enableHeadSteering ? ReadHeadTilt() : Vector2.zero;

        if (MouseActsAsHead)
        {
            // Teclado/analógico têm prioridade; em repouso, o mouse guia a nave
            if (gamepadVector.sqrMagnitude > 0.0001f) return gamepadVector;
            if (controlMode == ControlMode.GamepadOnly) return Vector2.zero;
            Vector2 m = ReadMouseOffset();
            if (m.magnitude < 0.08f) return Vector2.zero; // zona morta no centro
            return Vector2.ClampMagnitude(m * 1.6f, 1f);
        }

        // AUTO-DETECÇÃO DE PLATAFORMA: se não existe giroscópio (PC/desktop) nem simulador de
        // cabeça no Editor, o controle Bluetooth no PC assume o comando integralmente.
        bool headSourceAvailable = _gyroAvailable
            || (Application.isMobilePlatform && Input.acceleration.sqrMagnitude > 0.0001f);
        if (!headSourceAvailable)
        {
            return gamepadVector; // Modo PC: teclado + controle Bluetooth
        }

        // Com controle Bluetooth, ele guia a nave e a cabeça só olha. Sem controle, a cabeça guia.
        if (controlMode == ControlMode.Hybrid)
        {
            if (gamepadVector.sqrMagnitude > 0.0001f || UniversalInput.GetAnyJoystickButtonDown()) _padUsed = true;
            if (_padUsed || UniversalInput.IsGamepadConnected()) return gamepadVector;
        }

        switch (controlMode)
        {
            case ControlMode.GamepadOnly:
                return gamepadVector;

            case ControlMode.HeadTiltOnly:
                return headTiltVector;

            case ControlMode.Hybrid:
            default:
                // No modo híbrido: se um controle Bluetooth estiver CONECTADO e o jogador estiver
                // empurrando o analógico além da deadzone, o analógico assume prioridade.
                // Caso contrário (sem gamepad conectado ou analógico em repouso), a inclinação
                // da cabeça (giroscópio) guia a nave de imediato sem atraso!
                // Teclado também entra aqui, mesmo sem controle conectado.
                // ReadGamepadStick já aplicou a zona morta.
                if (gamepadVector.sqrMagnitude > 0.0001f)
                {
                    return gamepadVector;
                }
                return headTiltVector;
        }
    }

    /// <summary>
    /// Lê o analógico do controle Bluetooth aplicando zona morta e sensibilidade.
    /// </summary>
    private Vector2 ReadGamepadStick()
    {
        float h = UniversalInput.GetAxisRaw("Horizontal");
        float v = UniversalInput.GetAxisRaw("Vertical");

        // Aplica inversão vertical se desejada
        if (invertGamepadY) v = -v;

        Vector2 stick = new Vector2(h, v);

        // Aplica Deadzone circular para evitar deriva
        float mag = stick.magnitude;
        if (mag < gamepadDeadzone)
        {
            return Vector2.zero;
        }

        // Remapeia a resposta da zona morta até o limite máximo para não perder precisão
        stick = stick.normalized * Mathf.Clamp01((mag - gamepadDeadzone) / (1f - gamepadDeadzone));
        stick *= gamepadSensitivity;

        return Vector2.ClampMagnitude(stick, 1f);
    }

    /// <summary>
    /// Extrai o comando direcional da inclinação da cabeça com zona morta angular e calibração suave.
    /// </summary>
    private Vector2 ReadHeadTilt()
    {
        Vector3 euler = HeadRotation.eulerAngles;

        // Normaliza os ângulos para o intervalo [-180, +180]
        float pitch = euler.x > 180f ? euler.x - 360f : euler.x; // Olhar cima (-)/baixo (+)
        float yaw   = euler.y > 180f ? euler.y - 360f : euler.y; // Girar esquerda (-)/direita (+)
        float roll  = euler.z > 180f ? euler.z - 360f : euler.z; // Inclinar orelha no ombro

        // Para virar a nave para os lados: combina o giro suave da cabeça (yaw) e leve inclinação (roll).
        // Com o campo de visão limitado para frente o roll é zerado, então o yaw puro assume o comando.
        float steerX = restrictLookForward ? yaw : (yaw * 0.7f) + (roll * 0.3f);
        // Para subir/descer: inclinação vertical (pitch)
        float steerY = -pitch; // Inclinar para cima sobe a nave, para baixo desce

        if (invertHeadY) steerY = -steerY;

        // Aplica zona morta angular (ignora micro-movimentos naturais da respiração/pescoço)
        if (Mathf.Abs(steerX) < headDeadzoneDegrees) steerX = 0f;
        else steerX = Mathf.Sign(steerX) * ((Mathf.Abs(steerX) - headDeadzoneDegrees) / (maxTiltAngleDegrees - headDeadzoneDegrees));

        if (Mathf.Abs(steerY) < headDeadzoneDegrees) steerY = 0f;
        else steerY = Mathf.Sign(steerY) * ((Mathf.Abs(steerY) - headDeadzoneDegrees) / (maxTiltAngleDegrees - headDeadzoneDegrees));

        steerX = Mathf.Clamp(steerX * headSensitivity, -1f, 1f);
        steerY = Mathf.Clamp(steerY * headSensitivity, -1f, 1f);

        return new Vector2(steerX, steerY);
    }

    /// <summary>
    /// Aplica tratamento anti-enjoo com curva exponencial e amortecimento temporal (SmoothDamp).
    /// </summary>
    private void ProcessAntiMotionSickness(Vector2 rawInput)
    {
        Vector2 target = rawInput;

        // Curva exponencial: precisão cirúrgica em movimentos pequenos, sem solavancos bruscos
        if (useExponentialCurve)
        {
            float curvedX = Mathf.Sign(target.x) * Mathf.Pow(Mathf.Abs(target.x), 1.4f);
            float curvedY = Mathf.Sign(target.y) * Mathf.Pow(Mathf.Abs(target.y), 1.4f);
            target = new Vector2(curvedX, curvedY);
        }

        // Amortecimento temporal suave: transição fluida entre comandos
        _smoothedMoveInput.x = Mathf.SmoothDamp(_smoothedMoveInput.x, target.x, ref _smoothDampVelocity.x, inputSmoothTime);
        _smoothedMoveInput.y = Mathf.SmoothDamp(_smoothedMoveInput.y, target.y, ref _smoothDampVelocity.y, inputSmoothTime);

        MoveInput = Vector2.ClampMagnitude(_smoothedMoveInput, 1f);
    }

    /// <summary>
    /// Lê todos os botões de ação do controle Bluetooth (Disparo, Boost, Freio, Troca de Câmera e Menu).
    /// </summary>
    private void GatherActionButtons()
    {
        // DISPARO: Botão de tiro do controle Bluetooth (A, X, R1, Gatilho R2) OU Mouse0 OU Tecla F
        //          OU toque na tela (o botão do óculos Cardboard encosta no vidro do celular).
        //          Toques duplos ficam reservados ao Recenter e não disparam.
        bool touchFire = false;
        try
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                if (Input.GetTouch(i).tapCount <= 1) { touchFire = true; break; }
            }
        }
        catch {}

        IsFiring = UniversalInput.GetGamepadFireButton()
                || UniversalInput.GetMouseButton(0)
                || UniversalInput.GetKey(KeyCode.F)
                || touchFire;

        // BOOST / ACELERAÇÃO: Botão B (1), R1 (5) OU Shift
        //        No controle, os botões de face ficam todos para o tiro.
        IsBoosting = UniversalInput.GetKey(KeyCode.LeftShift)
                  || UniversalInput.GetKey(KeyCode.RightShift);

        // FREIO: Botão X/Quadrado (2), L1 (4), Gatilho L2 (6) OU Barra de Espaço
        IsBraking = UniversalInput.GetJoystickButton(4)
                 || UniversalInput.GetJoystickButton(6)
                 || UniversalInput.GetKey(KeyCode.Space);

        // TROCAR VISÃO (Cockpit <-> Atrás da nave): Botão Y/Triângulo (3) OU Tecla V
        IsSwitchView = UniversalInput.GetKeyDown(KeyCode.V);

        // RECENTRALIZAR ORIENTAÇÃO: Botão Select/Back (8) OU Tecla R OU Toque duplo na tela do celular
        bool doubleTap = Input.touchCount > 0 && Input.GetTouch(0).tapCount >= 2;
        IsRecenter = UniversalInput.GetJoystickButtonDown(8)
                  || UniversalInput.GetJoystickButtonDown(9)
                  || UniversalInput.GetJoystickButtonDown(11)
                  || UniversalInput.GetKeyDown(KeyCode.R)
                  || doubleTap;
    }

    /// <summary>
    /// Calibra o ponto frontal da cabeça e zera os offsets de orientação.
    /// Chame este método sempre que o jogador vestir os óculos ou sentar em posição confortável.
    /// </summary>
    public void Recenter()
    {
        if (_gyroAvailable && Input.gyro.enabled)
        {
            Quaternion rawAttitude = Input.gyro.attitude;
            float magSq = rawAttitude.x * rawAttitude.x + rawAttitude.y * rawAttitude.y + rawAttitude.z * rawAttitude.z + rawAttitude.w * rawAttitude.w;
            if (magSq > 0.4f)
            {
                GyroAngles(rawAttitude, out _baseYaw, out float pitch);
                _basePitch = Mathf.Clamp(pitch, -25f, 25f);   // celular deitado na mesa não vira "frente"
                _isCalibrated = true;
            }
        }

        HeadRotation = Quaternion.identity;
        Debug.Log("[VRInputProvider] Visão VR e giroscópio recentralizados.");
    }
}
