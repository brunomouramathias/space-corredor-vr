using UnityEngine;

/// <summary>
/// =========================================================================================
/// VISÃO VR & COCKPIT (VRCockpitView)
/// =========================================================================================
/// Gerencia os pontos de vista da câmera em Realidade Virtual:
/// 1. MODO COCKPIT (1ª Pessoa): O jogador fica sentado dentro da cabine da nave espacial,
///    vendo os obstáculos virem direto na sua direção com profundidade estéreo real.
/// 2. MODO ATRÁS DA NAVE (3ª Pessoa VR): A câmera fica logo atrás e acima da nave,
///    permitindo ver as manobras e a inclinação da nave com liberdade total da cabeça.
/// 
/// SEGREDO ANTI-ENJOO FUNDAMENTAL:
/// - A nave pode inclinar (roll/pitch na malha visual para sensação de velocidade), mas
///   a BASE DA CÂMERA VR NUNCA ROLA COM A NAVE. O horizonte visual do jogador permanece
///   estável e nivelado com o corredor.
/// - A cabeça do jogador é 100% livre para olhar em 360° (yaw, pitch, roll do próprio pescoço),
///   eliminando qualquer conflito sensorial entre a visão e o sistema vestibular do ouvido.
/// =========================================================================================
/// </summary>
public class VRCockpitView : MonoBehaviour
{
    public static VRCockpitView Instance { get; private set; }

    /// <summary>
    /// Tipos de ponto de vista em VR.
    /// </summary>
    public enum ViewPoint
    {
        [Tooltip("Visão em 1ª Pessoa dentro do cockpit da nave")]
        Cockpit,

        [Tooltip("Visão em 3ª Pessoa VR logo atrás e acima da nave")]
        BehindShip
    }

    [Header("--- ALVO & REFERÊNCIA ---")]
    [Tooltip("Transform da nave do jogador (PlayerShip)")]
    public Transform targetShip;

    [Header("--- PONTO DE VISTA ATUAL ---")]
    [Tooltip("Alterna entre 1ª Pessoa (Cockpit) e 3ª Pessoa (Atrás da nave)")]
    public ViewPoint currentView = ViewPoint.Cockpit;

    [Header("--- POSICIONAMENTO COCKPIT (1ª PESSOA) ---")]
    [Tooltip("Posição local dos olhos do piloto em relação ao centro da nave (elevado e avançado para visão desobstruída)")]
    public Vector3 cockpitOffset = new Vector3(0f, 0.72f, 1.85f);

    [Header("--- POSICIONAMENTO ATRÁS DA NAVE (3ª PESSOA VR) ---")]
    [Tooltip("Posição local da câmera ao pairar logo atrás da nave")]
    public Vector3 behindShipOffset = new Vector3(0f, 1.9f, -5.2f);

    [Header("--- VISIBILIDADE DO BICO & CABINE ---")]
    [Tooltip("Visual da nave externa (ShipVisual) - ocultado em 1ª pessoa para liberar 100% da visão para baixo")]
    public Transform shipVisual;

    [Tooltip("Moldura da cabine com colunas laterais e dashboard (Rest Frame)")]
    public VRCockpitFrame cockpitFrame;

    [Header("--- SUAVIZAÇÃO DE SEGUIMENTO ---")]
    [Tooltip("Velocidade de acompanhamento da posição da nave no corredor")]
    public float positionSmoothSpeed = 25f;

    [Header("--- RENDERIZAÇÃO ESTEREOSCÓPICA 3D (VR SBS) ---")]
    [Tooltip("Ativa divisão da tela em Olho Esquerdo e Olho Direito para óculos VR (profundidade real)")]
    public bool renderStereo = false;

    [Tooltip("Distância interpupilar em metros (IPD médio humano = 64mm = 0.064m)")]
    [Range(0.04f, 0.08f)]
    public float eyeSeparation = 0.064f;

    [Header("--- CÂMERAS DE OLHO ---")]
    public Camera mainCamera;
    public Camera leftEyeCamera;
    public Camera rightEyeCamera;

    // Posição desejada calculada em espaço de mundo
    private Vector3 _currentCameraPos;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (mainCamera == null)
            mainCamera = GetComponent<Camera>() ?? Camera.main;

        // Auto-busca o Player caso não tenha sido associado no Inspector
        if (targetShip == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) targetShip = player.transform;
        }

        SetupEyeCameras();
    }

    void Start()
    {
        if (targetShip != null)
        {
            _currentCameraPos = targetShip.position + GetActiveOffset();
            transform.position = _currentCameraPos;
        }
        UpdateMeshVisibility();
        UpdateStereoMode();
    }

    /// <summary>
    /// Configura as câmeras dos olhos esquerdo e direito para visão 3D estereoscópica.
    /// </summary>
    private void SetupEyeCameras()
    {
        if (mainCamera == null) return;

        // Se já existirem câmeras filhas de olho, aproveita
        if (leftEyeCamera == null)
        {
            Transform tL = transform.Find("LeftEye");
            if (tL != null) leftEyeCamera = tL.GetComponent<Camera>();
        }

        if (rightEyeCamera == null)
        {
            Transform tR = transform.Find("RightEye");
            if (tR != null) rightEyeCamera = tR.GetComponent<Camera>();
        }
    }

    void LateUpdate()
    {
        if (targetShip == null) return;

        // 1. Checa comando de troca de visão (via controle Bluetooth ou botão do VRInputProvider)
        if (VRInputProvider.Instance != null && VRInputProvider.Instance.IsSwitchView)
        {
            ToggleView();
        }

        // 2. Calcula posição alvo no mundo (seguindo a translação da nave)
        Vector3 activeOffset = GetActiveOffset();
        Vector3 targetPos = targetShip.position + activeOffset;

        // Interpolação imediata e suave para não descolar da nave
        _currentCameraPos = Vector3.Lerp(_currentCameraPos, targetPos, Time.deltaTime * positionSmoothSpeed);
        transform.position = _currentCameraPos;

        // 3. ORIENTAÇÃO ANTI-ENJOO:
        // A base do olhar é o corredor espacial reto (Vector3.forward).
        // A inclinação da nave NÃO afeta a rotação da câmera!
        Quaternion baseCorridorOrientation = Quaternion.identity;

        // Aplica a rotação pura do pescoço do jogador sobre a base estável
        Quaternion headRot = VRInputProvider.Instance != null
            ? VRInputProvider.Instance.HeadRotation
            : Quaternion.identity;

        transform.rotation = baseCorridorOrientation * headRot;

        // 4. Se o modo estéreo estiver ativo, atualiza a separação dos olhos (IPD)
        if (renderStereo && leftEyeCamera != null && rightEyeCamera != null)
        {
            float halfIPD = eyeSeparation * 0.5f;
            leftEyeCamera.transform.localPosition  = new Vector3(-halfIPD, 0f, 0f);
            rightEyeCamera.transform.localPosition = new Vector3( halfIPD, 0f, 0f);
        }
    }

    /// <summary>
    /// Retorna o offset local relativo à nave conforme o ponto de vista escolhido.
    /// </summary>
    public Vector3 GetActiveOffset()
    {
        return currentView == ViewPoint.Cockpit ? cockpitOffset : behindShipOffset;
    }

    /// <summary>
    /// Alterna entre visão Cockpit e visão Atrás da Nave.
    /// </summary>
    public void ToggleView()
    {
        currentView = (currentView == ViewPoint.Cockpit) ? ViewPoint.BehindShip : ViewPoint.Cockpit;
        UpdateMeshVisibility();
        Debug.Log($"[VRCockpitView] Ponto de vista alterado para: {currentView}");
    }

    /// <summary>
    /// Oculta a fuselagem externa no modo Cockpit para liberar 100% da visão para baixo e para frente,
    /// e ativa a moldura interna da cabine (Rest Frame).
    /// </summary>
    public void UpdateMeshVisibility()
    {
        if (targetShip != null && shipVisual == null)
        {
            shipVisual = targetShip.Find("ShipVisual");
        }

        if (cockpitFrame == null)
        {
            cockpitFrame = FindAnyObjectByType<VRCockpitFrame>();
        }

        bool isCockpit = (currentView == ViewPoint.Cockpit);

        // Em Cockpit: oculta o bico grande ciano externo para permitir visão total do chão e frente!
        if (shipVisual != null)
        {
            shipVisual.gameObject.SetActive(!isCockpit);
        }

        // Os propulsores ficam atrás do piloto: na cabine são ocultados. Com a nave parada (fim de
        // jogo, vitória) as partículas passavam na frente da câmera como grandes quadrados.
        if (targetShip != null)
        {
            foreach (var fx in targetShip.GetComponentsInChildren<ParticleSystemRenderer>(true))
                fx.enabled = !isCockpit;
        }

        // A moldura fica sempre oculta: nada de barras na frente do jogador.
        if (cockpitFrame != null)
        {
            cockpitFrame.SetVisible(false);
        }
    }

    /// <summary>
    /// Alterna entre modo Mono (tela única para teste) e Estéreo (Split-Screen SBS para óculos VR).
    /// </summary>
    public void SetStereo(bool enable)
    {
        renderStereo = enable;
        UpdateStereoMode();

        // Converte/restaura toda a UI da cena (HUD, menu, game over, vinheta...) para
        // renderizar dentro de CADA olho quando os óculos Cardboard estão em uso.
        if (StereoUIManager.Instance != null)
        {
            StereoUIManager.Instance.Configure(renderStereo, renderStereo ? leftEyeCamera : null);
        }
    }

    /// <summary>
    /// Configura a viewport das câmeras para divisão estereoscópica lado a lado (Side-by-Side).
    /// </summary>
    public void UpdateStereoMode()
    {
        if (mainCamera == null) return;

        if (renderStereo)
        {
            // Cria câmeras de olho se ainda não existirem
            EnsureSubCameras();

            if (leftEyeCamera != null && rightEyeCamera != null)
            {
                mainCamera.enabled = false;

                // Olho Esquerdo: ocupa a metade esquerda da tela (X: 0.0 a 0.5)
                leftEyeCamera.enabled = true;
                leftEyeCamera.rect = new Rect(0f, 0f, 0.5f, 1f);

                // Olho Direito: ocupa a metade direita da tela (X: 0.5 a 1.0)
                rightEyeCamera.enabled = true;
                rightEyeCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            }
        }
        else
        {
            // Modo Mono: câmera principal renderiza a tela cheia
            mainCamera.enabled = true;
            mainCamera.rect = new Rect(0f, 0f, 1f, 1f);

            if (leftEyeCamera != null)  leftEyeCamera.enabled  = false;
            if (rightEyeCamera != null) rightEyeCamera.enabled = false;
        }
    }

    /// <summary>
    /// Cria dinamicamente as câmeras esquerda e direita caso não estejam na cena.
    /// </summary>
    private void EnsureSubCameras()
    {
        if (leftEyeCamera == null)
        {
            GameObject goL = new GameObject("LeftEye");
            goL.transform.SetParent(transform, false);
            leftEyeCamera = goL.AddComponent<Camera>();
            leftEyeCamera.CopyFrom(mainCamera);
        }

        if (rightEyeCamera == null)
        {
            GameObject goR = new GameObject("RightEye");
            goR.transform.SetParent(transform, false);
            rightEyeCamera = goR.AddComponent<Camera>();
            rightEyeCamera.CopyFrom(mainCamera);
        }

        // Pós-configuração de cada olho (não herdável pelo CopyFrom)
        foreach (Camera eye in new[] { leftEyeCamera, rightEyeCamera })
        {
            if (eye == null) continue;
            eye.stereoTargetEye = StereoTargetEyeMask.None; // Renderização SBS manual, não nativa
            eye.depth = mainCamera.depth;
            // Acompanha o FOV da câmera principal (inclusive o zoom de boost do ShipCamera)
            eye.fieldOfView = mainCamera.fieldOfView;
        }
    }
}
