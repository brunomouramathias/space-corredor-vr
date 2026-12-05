using UnityEngine;

/// <summary>
/// =========================================================================================
/// MIRA HOLOGRÁFICA 3D VR & HORIZONTE DE VOO (VRCrosshair)
/// =========================================================================================
/// Projeta um retículo holográfico com horizonte artificial e indicadores de curva
/// a 18 metros à frente da nave espacial.
/// 
/// RESOLVE O PROBLEMA DE "NÃO SABER QUANDO ESTÁ VIRANDO":
/// 1. Horizonte Artificial: linha horizontal dinâmica que inclina no ângulo exato de Roll.
/// 2. Arcos Dinâmicos de Curva (Turn Cues): chevrons luminosos nas laterais que acendem
///    conforme a nave manobra para a esquerda ou direita.
/// 3. Retículo 3D com profundidade estéreo: elimina visão dupla em óculos VR.
/// =========================================================================================
/// </summary>
public class VRCrosshair : MonoBehaviour
{
    [Header("--- ALVO & DISTÂNCIA ---")]
    [Tooltip("Transform da nave do jogador")]
    public Transform playerShip;

    [Tooltip("Transform da malha da nave para ler o roll/inclinação")]
    public Transform shipVisual;

    [Tooltip("Distância à frente da nave no eixo Z onde o holograma da mira é projetado")]
    public float targetDistance = 18f;

    [Tooltip("Suavização do acompanhamento da mira")]
    public float followSmooth = 22f;

    [Header("--- APARÊNCIA VISUAL ---")]
    [Tooltip("Cor do retículo holográfico de mira")]
    public Color reticleColor = new Color(1f, 1f, 0f, 1f); // Amarelo neon — máxima visibilidade no espaço escuro

    [Tooltip("Cor do indicador de curva ativa")]
    public Color activeTurnColor = new Color(1f, 0.3f, 0f, 1f); // Laranja intenso

    [Tooltip("Tamanho do anel central da mira")]
    public float reticleSize = 0.9f; // Maior para ver melhor no celular

    [Tooltip("Largura da linha do horizonte artificial")]
    public float horizonWidth = 4.5f;

    [Header("--- SETAS LATERAIS DE CURVA (TURN CUES) ---")]
    [Tooltip("Mostra as setas laterais de curva. Desligado por padrão: as setas ficavam paradas nas bordas da visão e pareciam objetos soltos no canto da tela")]
    public bool showTurnCues = false;

    // Renderizadores dos elementos holográficos
    private LineRenderer _circleRenderer;
    private LineRenderer _horizonRenderer;
    private LineRenderer _leftTurnCue;
    private LineRenderer _rightTurnCue;
    private Material _hologramMat;

    // Trava da mira assistida
    private static readonly Color LockColor = new Color(1f, 0.18f, 0.1f, 1f);
    private PlayerGun _gun;
    private LineRenderer _lockMarker;
    private bool _locked;

    void Awake()
    {
        if (playerShip == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerShip = p.transform;
        }

        if (shipVisual == null && playerShip != null)
        {
            shipVisual = playerShip.Find("ShipVisual");
        }

        SetupHolographicElements();
    }

    /// <summary>
    /// Constrói todos os elementos do HUD 3D: Círculo Central, Linha de Horizonte e Chevrons de Curva.
    /// </summary>
    private void SetupHolographicElements()
    {
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        _hologramMat = new Material(unlitShader);
        _hologramMat.color = reticleColor;

        // 1. Círculo Central — mais grosso e maior para ser visto no celular
        _circleRenderer = CreateLineElement("Central_Ring", 36, true, 0.10f);
        for (int i = 0; i < 36; i++)
        {
            float rad = (i / 36f) * Mathf.PI * 2f;
            _circleRenderer.SetPosition(i, new Vector3(Mathf.Cos(rad) * reticleSize, Mathf.Sin(rad) * reticleSize, 0f));
        }

        // 1b. Cruz central pequena — ponto de mira no centro
        var crossH = CreateLineElement("Cross_H", 2, false, 0.07f);
        crossH.SetPosition(0, new Vector3(-reticleSize * 0.35f, 0f, 0f));
        crossH.SetPosition(1, new Vector3( reticleSize * 0.35f, 0f, 0f));

        var crossV = CreateLineElement("Cross_V", 2, false, 0.07f);
        crossV.SetPosition(0, new Vector3(0f, -reticleSize * 0.35f, 0f));
        crossV.SetPosition(1, new Vector3(0f,  reticleSize * 0.35f, 0f));

        // 2. Linha do Horizonte Artificial (com vão no centro)
        _horizonRenderer = CreateLineElement("Artificial_Horizon", 4, false, 0.06f);
        float hw = horizonWidth * 0.5f;
        float gap = reticleSize * 1.5f;
        _horizonRenderer.SetPosition(0, new Vector3(-hw, 0f, 0f));
        _horizonRenderer.SetPosition(1, new Vector3(-gap, 0f, 0f));
        _horizonRenderer.SetPosition(2, new Vector3(gap, 0f, 0f));
        _horizonRenderer.SetPosition(3, new Vector3(hw, 0f, 0f));

        // 3. Indicador de Curva Esquerda (<) — só se showTurnCues estiver ativo
        if (showTurnCues)
        {
            _leftTurnCue = CreateLineElement("TurnCue_Left", 3, false, 0.09f);
            float lx = -(reticleSize * 2.0f);
            _leftTurnCue.SetPosition(0, new Vector3(lx, 0.4f, 0f));
            _leftTurnCue.SetPosition(1, new Vector3(lx - 0.4f, 0f, 0f));
            _leftTurnCue.SetPosition(2, new Vector3(lx, -0.4f, 0f));

            // 4. Indicador de Curva Direita (>)
            _rightTurnCue = CreateLineElement("TurnCue_Right", 3, false, 0.09f);
            float rx = (reticleSize * 2.0f);
            _rightTurnCue.SetPosition(0, new Vector3(rx, 0.4f, 0f));
            _rightTurnCue.SetPosition(1, new Vector3(rx + 0.4f, 0f, 0f));
            _rightTurnCue.SetPosition(2, new Vector3(rx, -0.4f, 0f));
        }
    }

    /// <summary>Retículo vermelho e um losango em volta do alvo quando o tiro vai ser corrigido.</summary>
    private void UpdateTargetLock()
    {
        if (_gun == null) _gun = playerShip.GetComponent<PlayerGun>();
        ICombatTarget target = _gun != null ? _gun.LockTarget : null;
        if (target != null && !target.IsAimable) target = null;
        bool locked = target != null;

        if (locked != _locked)
        {
            _locked = locked;
            Color c = locked ? LockColor : reticleColor;
            _hologramMat.color = c;
            foreach (var lr in GetComponentsInChildren<LineRenderer>())
                lr.startColor = lr.endColor = Color.white;
        }
        transform.localScale = Vector3.one * (locked ? 0.88f + 0.06f * Mathf.Sin(Time.time * 18f) : 1f);

        if (_lockMarker == null)
            _lockMarker = CombatFx.Circle("TargetLock", null, 1f, 0.07f, new Color(1f, 0.2f, 0.12f, 0.95f), 4);
        _lockMarker.gameObject.SetActive(locked);
        if (!locked) return;

        Transform marker = _lockMarker.transform;
        marker.position = CombatWorld.ToWorld(target.Rel + new Vector3(0f, 0f, -target.HitRadius * 0.6f));
        marker.localScale = Vector3.one * (target.HitRadius + 0.35f) * (1f + 0.07f * Mathf.Sin(Time.time * 11f));
    }

    private LineRenderer CreateLineElement(string objName, int points, bool loop, float width)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(transform, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = loop;
        lr.positionCount = points;
        lr.startWidth = width;
        lr.endWidth   = width;
        lr.material   = _hologramMat;
        lr.startColor = reticleColor;
        lr.endColor   = reticleColor;
        return lr;
    }

    void LateUpdate()
    {
        // No menu a mira de voo fica oculta (nos óculos quem aponta é a mira de olhar)
        bool inMenu = GameManager.Instance != null && GameManager.Instance.WaitingToStart;
        foreach (var lr in GetComponentsInChildren<LineRenderer>(true)) lr.enabled = !inMenu;
        if (inMenu) return;

        if (playerShip == null) return;

        // 1. Posicionamento 3D à frente da nave
        Vector3 targetPos = playerShip.position + Vector3.forward * targetDistance;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSmooth);

        // 2. ROTAÇÃO DO HORIZONTE ARTIFICIAL:
        // A mira se orienta para frente, mas o Horizonte Artificial inclina no mesmo Roll da nave
        float rollAngle = 0f;
        float pitchAngle = 0f;

        if (shipVisual != null)
        {
            Vector3 visualEuler = shipVisual.localEulerAngles;
            rollAngle = visualEuler.z;
            pitchAngle = visualEuler.x;
        }

        transform.rotation = Quaternion.Euler(0f, 0f, rollAngle);

        UpdateTargetLock();

        // 3. ATUALIZAÇÃO DOS INDICADORES DE CURVA (Turn Cues):
        // Mostra em tempo real a intensidade do esterçamento — apenas se as setas existirem
        if (!showTurnCues || _leftTurnCue == null || _rightTurnCue == null) return;

        float steerX = 0f;
        if (VRInputProvider.Instance != null)
        {
            steerX = VRInputProvider.Instance.MoveInput.x;
        }

        // Curva para a Esquerda
        if (steerX < -0.1f)
        {
            float intensity = Mathf.Abs(steerX);
            Color c = Color.Lerp(reticleColor, activeTurnColor, intensity);
            _leftTurnCue.startColor = c;
            _leftTurnCue.endColor   = c;
            _leftTurnCue.transform.localScale = Vector3.one * (1f + intensity * 0.4f);
        }
        else
        {
            _leftTurnCue.startColor = reticleColor * 0.45f;
            _leftTurnCue.endColor   = reticleColor * 0.45f;
            _leftTurnCue.transform.localScale = Vector3.one;
        }

        // Curva para a Direita
        if (steerX > 0.1f)
        {
            float intensity = steerX;
            Color c = Color.Lerp(reticleColor, activeTurnColor, intensity);
            _rightTurnCue.startColor = c;
            _rightTurnCue.endColor   = c;
            _rightTurnCue.transform.localScale = Vector3.one * (1f + intensity * 0.4f);
        }
        else
        {
            _rightTurnCue.startColor = reticleColor * 0.45f;
            _rightTurnCue.endColor   = reticleColor * 0.45f;
            _rightTurnCue.transform.localScale = Vector3.one;
        }
    }
}
