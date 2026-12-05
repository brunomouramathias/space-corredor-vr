using UnityEngine;

/// <summary>
/// =========================================================================================
/// MOLDURA DE CABINE & DASHBOARD VR (VRCockpitFrame)
/// =========================================================================================
/// Cria e gerencia a estrutura visual interna do cockpit (Canopy Struts & Dashboard).
/// 
/// POR QUE É CRUCIAL PARA VR E ANTI-ENJOO?
/// 1. O cérebro humano em movimento precisa de um "Rest Frame" (referencial do veículo).
///    Sem a moldura, mover-se no espaço escuro causa desorientação espacial.
/// 2. As colunas laterais e o painel rebaixado fornecem um referencial estático imediato:
///    ao virar para a esquerda, o jogador vê o espaço se mover EM RELAÇÃO À JANELA da nave.
/// 3. O painel fica rebaixado e a área do chão é desobstruída (vidro panorâmico), permitindo
///    visão 100% limpa para baixo e para frente.
/// =========================================================================================
/// </summary>
public class VRCockpitFrame : MonoBehaviour
{
    [Header("--- REFERÊNCIAS ---")]
    [Tooltip("Transform da nave do jogador (PlayerShip)")]
    public Transform playerShip;

    [Tooltip("Transform do visual da nave para sincronizar a inclinação visual")]
    public Transform shipVisual;

    [Header("--- APARÊNCIA DA CABINE ---")]
    [Tooltip("Cor do material metálico escuro da estrutura da cabine")]
    public Color frameColor = new Color(0.08f, 0.10f, 0.14f, 1f);

    [Tooltip("Cor das linhas neon futuristas nos instrumentos")]
    public Color neonTrimColor = new Color(0f, 0.85f, 1f, 0.9f); // Ciano neon

    [Header("--- PAINEL FRONTAL (DASHBOARD) ---")]
    [Tooltip("Se falso (padrão), o painel de instrumentos NÃO é criado: a visão frontal do piloto fica 100% livre, sem nenhum objeto na frente do jogador")]
    public bool showDashboard = false;

    [Tooltip("Se falso (padrão), as colunas em V e o arco do teto NÃO são criados")]
    public bool showStruts = false;

    private GameObject _frameRoot;
    private Material _frameMat;
    private Material _neonTrimMat;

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

        if (showStruts || showDashboard) BuildProceduralCockpit();
    }

    /// <summary>
    /// Constrói a geometria 3D da cabine proceduralmente (colunas laterais e painel rebaixado).
    /// Não depende de prefabs externos ou FBX.
    /// </summary>
    private void BuildProceduralCockpit()
    {
        _frameRoot = new GameObject("Cockpit_Canopy_Frame");
        _frameRoot.transform.SetParent(transform, false);

        // Materiais
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
        _frameMat = new Material(unlitShader);
        _frameMat.color = frameColor;

        _neonTrimMat = new Material(unlitShader);
        _neonTrimMat.color = neonTrimColor;

        if (!showStruts) return;

        // 1. COLUNA LATERAL ESQUERDA (Canopy Strut Left)
        CreateStrut("Strut_Left", 
            new Vector3(-0.65f, 0.15f, 0.9f), 
            new Vector3(0.06f, 0.95f, 0.06f), 
            Quaternion.Euler(15f, 0f, 32f));

        // 2. COLUNA LATERAL DIREITA (Canopy Strut Right)
        CreateStrut("Strut_Right", 
            new Vector3(0.65f, 0.15f, 0.9f), 
            new Vector3(0.06f, 0.95f, 0.06f), 
            Quaternion.Euler(15f, 0f, -32f));

        // 3. PAINEL DE INSTRUMENTOS (Dashboard) — OPCIONAL E DESLIGADO POR PADRÃO:
        // o painel criado a 0,95m da câmera aparecia na frente do jogador e bloqueava a visão frontal.
        if (showDashboard)
        {
            GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dash.name = "Dashboard_Console";
            dash.transform.SetParent(_frameRoot.transform, false);
            dash.transform.localPosition = new Vector3(0f, -0.42f, 0.95f);
            dash.transform.localScale = new Vector3(1.35f, 0.12f, 0.35f);
            dash.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            dash.GetComponent<Renderer>().material = _frameMat;
            Destroy(dash.GetComponent<Collider>());

            // Friso neon no painel (linha luminosa de horizonte local)
            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "Neon_Trim_Line";
            trim.transform.SetParent(dash.transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            trim.transform.localScale = new Vector3(0.98f, 0.06f, 0.98f);
            trim.GetComponent<Renderer>().material = _neonTrimMat;
            Destroy(trim.GetComponent<Collider>());
        }

        // 5. ARCOS SUPERIORES DO TETO (Canopy Top Arch)
        GameObject topArch = GameObject.CreatePrimitive(PrimitiveType.Cube);
        topArch.name = "Canopy_TopArch";
        topArch.transform.SetParent(_frameRoot.transform, false);
        topArch.transform.localPosition = new Vector3(0f, 0.62f, 0.85f);
        topArch.transform.localScale    = new Vector3(0.95f, 0.05f, 0.06f);
        topArch.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        topArch.GetComponent<Renderer>().material = _frameMat;
        Destroy(topArch.GetComponent<Collider>());
    }

    private void CreateStrut(string strutName, Vector3 localPos, Vector3 localScale, Quaternion localRot)
    {
        GameObject strut = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strut.name = strutName;
        strut.transform.SetParent(_frameRoot.transform, false);
        strut.transform.localPosition = localPos;
        strut.transform.localScale    = localScale;
        strut.transform.localRotation = localRot;
        strut.GetComponent<Renderer>().material = _frameMat;
        Destroy(strut.GetComponent<Collider>());

        // Linha neon decorativa na quina do strut
        GameObject neonLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        neonLine.name = "Neon_Edge";
        neonLine.transform.SetParent(strut.transform, false);
        neonLine.transform.localPosition = new Vector3(0f, 0f, 0.51f);
        neonLine.transform.localScale    = new Vector3(0.35f, 1f, 0.08f);
        neonLine.GetComponent<Renderer>().material = _neonTrimMat;
        Destroy(neonLine.GetComponent<Collider>());
    }

    void LateUpdate()
    {
        if (playerShip == null || _frameRoot == null) return;

        // A moldura da cabine fica sincronizada com o cockpit do jogador
        // e sutilmente acompanha a inclinação visual da nave (Roll & Pitch da manobra)
        if (shipVisual != null)
        {
            _frameRoot.transform.localRotation = Quaternion.Slerp(
                _frameRoot.transform.localRotation, 
                shipVisual.localRotation, 
                Time.deltaTime * 12f);
        }
    }

    /// <summary>
    /// Ativa ou desativa a moldura interna da cabine.
    /// </summary>
    public void SetVisible(bool visible)
    {
        if (_frameRoot != null)
            _frameRoot.SetActive(visible);
    }
}
