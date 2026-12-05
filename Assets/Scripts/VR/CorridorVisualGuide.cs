using UnityEngine;

/// <summary>
/// =========================================================================================
/// GUIAS VISUAIS & ANÉIS DO CORREDOR (CorridorVisualGuide)
/// =========================================================================================
/// Projeta anéis neon e guias cilíndricas ao longo do tubo do corredor de 12 metros de raio.
/// 
/// POR QUE É ESSENCIAL PARA O PILOTO?
/// 1. Transforma o "espaço preto vazio" em um corredor espacial com limites físicos visíveis.
/// 2. Fornece noção imediata de profundidade, velocidade e curvatura.
/// 3. Ao desviar para a esquerda, o piloto vê a parede do tubo se aproximando em tempo real.
/// =========================================================================================
/// </summary>
public class CorridorVisualGuide : MonoBehaviour
{
    [Header("--- REFERÊNCIAS ---")]
    [Tooltip("Transform da nave do jogador")]
    public Transform playerShip;

    [Header("--- DIMENSÕES DO CORREDOR ---")]
    [Tooltip("Raio do cilindro do corredor (deve bater com ShipFlightController)")]
    public float corridorRadius = 5.0f;

    [Tooltip("Distância entre cada anel de referência no eixo Z")]
    public float ringSpacing = 35f;

    [Tooltip("Quantidade de anéis ativos mantidos à frente do jogador")]
    public int ringCount = 10;

    [Header("--- APARÊNCIA VISUAL ---")]
    [Tooltip("Cor neon dos anéis do corredor")]
    public Color ringColor = new Color(0f, 0.85f, 1f, 0.65f); // Azul ciano neon visível

    [Tooltip("Cor das guias longitudinais")]
    public Color guideBeamColor = new Color(0f, 0.95f, 1f, 0.45f);

    // Desligadas: vistas de dentro da cabine, as guias longitudinais formavam um "V" na tela
    // sempre que a nave saía do centro. Os anéis já dão a noção de profundidade e de parede.
    [System.NonSerialized] public bool showBeams = false;

    private LineRenderer[] _rings;
    private LineRenderer[] _beams;
    private Material _guideMat;
    private Color _currentColor, _targetColor;
    private bool _tinted, _pulse;

    void Awake()
    {
        if (playerShip == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerShip = p.transform;
        }

        SetupCorridorGuides();
    }

    /// <summary>
    /// Constrói os anéis e as 4 guias longitudinais em volta do cilindro.
    /// </summary>
    private void SetupCorridorGuides()
    {
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        _guideMat = new Material(unlitShader);
        _guideMat.color = ringColor;

        // 1. ANÉIS CILÍNDRICOS (Ring Guides)
        _rings = new LineRenderer[ringCount];
        int segments = 32;

        for (int r = 0; r < ringCount; r++)
        {
            GameObject ringGO = new GameObject($"CorridorRing_{r}");
            ringGO.transform.SetParent(transform, false);

            LineRenderer lr = ringGO.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = segments;
            lr.startWidth = 0.16f;
            lr.endWidth   = 0.16f;
            lr.material   = _guideMat;
            lr.startColor = ringColor;
            lr.endColor   = ringColor;

            _rings[r] = lr;
        }

        // 2. GUIAS LONGITUDINAIS (Beams nas 4 direções: Topo, Fundo, Esquerda, Direita)
        _beams = new LineRenderer[showBeams ? 4 : 0];
        for (int b = 0; b < _beams.Length; b++)
        {
            GameObject beamGO = new GameObject($"GuideBeam_{b}");
            beamGO.transform.SetParent(transform, false);

            LineRenderer lr = beamGO.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = false;
            lr.positionCount = 2;
            lr.startWidth = 0.06f;
            lr.endWidth   = 0.06f;
            lr.material   = _guideMat;
            lr.startColor = guideBeamColor;
            lr.endColor   = guideBeamColor;

            _beams[b] = lr;
        }

        UpdateRingPositions(forceAll: true);
    }

    /// <summary>Troca a cor do túnel (cada setor tem a sua; nos chefes pisca em vermelho).</summary>
    public void SetColor(Color color, bool pulse)
    {
        if (_guideMat == null) return;
        if (!_tinted) { _tinted = true; _currentColor = ringColor; }
        _targetColor = color;
        _pulse = pulse;
        foreach (var lr in _rings) lr.startColor = lr.endColor = new Color(1f, 1f, 1f, ringColor.a);
        foreach (var lr in _beams) lr.startColor = lr.endColor = new Color(1f, 1f, 1f, guideBeamColor.a);
    }

    void Update()
    {
        if (playerShip == null) return;
        UpdateRingPositions(forceAll: false);

        if (!_tinted) return;
        Color goal = _pulse ? _targetColor * (0.6f + 0.4f * Mathf.Sin(Time.time * 7f)) : _targetColor;
        goal.a = ringColor.a;
        _currentColor = Color.Lerp(_currentColor, goal, Time.deltaTime * (_pulse ? 12f : 2.5f));
        _guideMat.color = _currentColor;
    }

    /// <summary>
    /// Reposiciona os anéis dinamicamente conforme a nave avança pelo corredor (Pool circular).
    /// </summary>
    private void UpdateRingPositions(bool forceAll)
    {
        float shipZ = playerShip.position.z;
        float baseZ = Mathf.Floor(shipZ / ringSpacing) * ringSpacing;

        // Atualiza os anéis
        for (int i = 0; i < ringCount; i++)
        {
            float targetZ = baseZ + (i * ringSpacing);
            if (targetZ < shipZ - ringSpacing * 0.5f)
            {
                targetZ += ringCount * ringSpacing;
            }

            LineRenderer lr = _rings[i];
            int segments = lr.positionCount;

            for (int s = 0; s < segments; s++)
            {
                float rad = (s / (float)segments) * Mathf.PI * 2f;
                float x = Mathf.Cos(rad) * corridorRadius;
                float y = Mathf.Sin(rad) * corridorRadius;
                lr.SetPosition(s, new Vector3(x, y, targetZ));
            }
        }

        if (_beams.Length == 0) return;

        // Atualiza as 4 guias longitudinais ao longo do trecho ativo
        float beamStart = shipZ - 10f;
        float beamEnd   = shipZ + (ringCount * ringSpacing);

        // Guia Topo (0, +12)
        _beams[0].SetPosition(0, new Vector3(0f, corridorRadius, beamStart));
        _beams[0].SetPosition(1, new Vector3(0f, corridorRadius, beamEnd));

        // Guia Fundo (0, -12)
        _beams[1].SetPosition(0, new Vector3(0f, -corridorRadius, beamStart));
        _beams[1].SetPosition(1, new Vector3(0f, -corridorRadius, beamEnd));

        // Guia Esquerda (-12, 0)
        _beams[2].SetPosition(0, new Vector3(-corridorRadius, 0f, beamStart));
        _beams[2].SetPosition(1, new Vector3(-corridorRadius, 0f, beamEnd));

        // Guia Direita (+12, 0)
        _beams[3].SetPosition(0, new Vector3(corridorRadius, 0f, beamStart));
        _beams[3].SetPosition(1, new Vector3(corridorRadius, 0f, beamEnd));
    }
}
