using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Sistema completo e automatizado para troca e customização da nave espacial.
/// Suporta tanto Presets proceduralmente modelados em código (1-clique sem arquivos externos)
/// quanto importação e adaptação automática de qualquer modelo 3D externo (FBX, OBJ, Prefab).
/// </summary>
[ExecuteAlways]
public class ShipCustomizer : MonoBehaviour
{
    public enum ShipPreset
    {
        InterceptorAlpha = 0,   // Caça ágil estilo dardo com canards e asas anguladas
        HeavyCorsair     = 1,   // Cruzador blindado de casco largo e pods nas asas
        StealthPhantom   = 2,   // Nave furtiva V-Wing com geometria angular facetada
        VortexTwinHull   = 3,   // Nave futurista de casco duplo (catamarã espacial)
        CustomModel      = 4    // Modelo 3D importado (FBX/OBJ/Prefab)
    }

    public enum NeonTheme
    {
        CyanCyber        = 0,   // Azul Ciano Neon (Padrão)
        SolarGold        = 1,   // Dourado / Amarelo Solar
        CrimsonOverdrive = 2,   // Vermelho Crimson
        ToxicGreen       = 3,   // Verde Esmeralda Neon
        PlasmaPurple     = 4    // Roxo Ultravioleta Neon
    }

    [Header("Configuração Atual da Nave")]
    [Tooltip("Selecione o preset de nave ou use CustomModel para modelos externos")]
    public ShipPreset activePreset = ShipPreset.InterceptorAlpha;

    [Tooltip("Tema de cor e iluminação neon da nave e dos propulsores")]
    public NeonTheme activeTheme = NeonTheme.CyanCyber;

    [Header("Modelo 3D Externo (Opcional - FBX/OBJ/Prefab)")]
    [Tooltip("Arraste aqui qualquer modelo 3D (FBX, OBJ ou Prefab) para usá-lo automaticamente")]
    public GameObject customModelAsset;

    [Range(0.5f, 4f)]
    [Tooltip("Escala personalizada para o modelo importado (padrão 1.0)")]
    public float customModelScale = 1.0f;

    [Tooltip("Ajuste de rotação em Euler caso o modelo importado tenha vindo virado")]
    public Vector3 customModelRotationOffset = Vector3.zero;

    private const string PREFS_PRESET = "PlayerShip_Preset";
    private const string PREFS_THEME  = "PlayerShip_Theme";

    void Awake()
    {
        if (Application.isPlaying)
        {
            // Carregar preferência salva do jogador
            activePreset = (ShipPreset)PlayerPrefs.GetInt(PREFS_PRESET, (int)activePreset);
            activeTheme  = (NeonTheme)PlayerPrefs.GetInt(PREFS_THEME, (int)activeTheme);
        }
        ApplyCurrentConfiguration();
    }

    /// <summary>
    /// Aplica a configuração selecionada com 1 chamada limpa e determinística.
    /// </summary>
    public void ApplyCurrentConfiguration()
    {
        var shipVisual = transform.Find("ShipVisual");
        if (shipVisual == null)
        {
            var visGO = new GameObject("ShipVisual");
            visGO.transform.SetParent(transform, false);
            shipVisual = visGO.transform;
        }

        var mf = shipVisual.GetComponent<MeshFilter>();
        if (mf == null) mf = shipVisual.gameObject.AddComponent<MeshFilter>();

        var mr = shipVisual.GetComponent<MeshRenderer>();
        if (mr == null) mr = shipVisual.gameObject.AddComponent<MeshRenderer>();

        // Remove componente procedural antigo se presente para evitar sobrescritas
        var legacyProc = shipVisual.GetComponent<ProceduralShipMesh>();
        if (legacyProc != null) DestroyImmediate(legacyProc);

        // Limpa modelos externos instanciados anteriormente
        for (int i = shipVisual.childCount - 1; i >= 0; i--)
        {
            var child = shipVisual.GetChild(i);
            if (child.name.StartsWith("CustomImported_"))
            {
                DestroyImmediate(child.gameObject);
            }
        }

        Bounds shipBounds;

        if (activePreset == ShipPreset.CustomModel && customModelAsset != null)
        {
            // Oculta o renderer base e instancia a hierarquia customizada
            mr.enabled = false;
            shipBounds = InstantiateAndSetupCustomModel(shipVisual);
        }
        else
        {
            // Ativa o mesh renderer e gera o mesh procedural do preset selecionado
            mr.enabled = true;
            Mesh mesh = GeneratePresetMesh(activePreset);
            mf.sharedMesh = mesh;
            shipBounds = mesh != null ? mesh.bounds : new Bounds(Vector3.zero, new Vector3(3f, 1f, 4f));
        }

        // Aplica o material e tema neon escolhido
        ApplyThemeColors(shipVisual, activeTheme);

        // Auto-ajusta o colisor para a geometria da nova nave
        FitColliderToBounds(shipBounds);

        // Auto-posiciona os propulsores e luzes na traseira da nova nave
        RepositionThrusters(shipBounds);

        // Vincula a referência no ShipFlightController
        var flightCtrl = GetComponent<ShipFlightController>();
        if (flightCtrl != null)
        {
            flightCtrl.shipVisual = shipVisual;
        }

        // Salva persistência em Play Mode
        if (Application.isPlaying)
        {
            PlayerPrefs.SetInt(PREFS_PRESET, (int)activePreset);
            PlayerPrefs.SetInt(PREFS_THEME, (int)activeTheme);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Instancia e normaliza automaticamente qualquer modelo 3D externo (FBX, OBJ ou Prefab).
    /// </summary>
    private Bounds InstantiateAndSetupCustomModel(Transform parent)
    {
        GameObject instance = Instantiate(customModelAsset, parent);
        instance.name = "CustomImported_" + customModelAsset.name;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.Euler(customModelRotationOffset);
        instance.transform.localScale = Vector3.one * customModelScale;

        // Calcula os limites combinados de todos os MeshRenderers do modelo importado
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(Vector3.zero, new Vector3(3f, 1f, 4f));
        }

        Bounds combinedBounds = renderers[0].bounds;
        foreach (var r in renderers)
        {
            combinedBounds.Encapsulate(r.bounds);
        }

        // Auto-centralização se o pivô original estiver muito deslocado
        Vector3 centerOffset = combinedBounds.center - instance.transform.position;
        if (centerOffset.magnitude > 0.05f)
        {
            instance.transform.localPosition -= centerOffset;
        }

        // Retorna limites locais aproximados
        Vector3 size = combinedBounds.size * customModelScale;
        return new Bounds(Vector3.zero, size);
    }

    /// <summary>
    /// Ajusta automaticamente o CapsuleCollider para o tamanho exato da nova nave.
    /// </summary>
    private void FitColliderToBounds(Bounds bounds)
    {
        var col = GetComponent<CapsuleCollider>();
        if (col == null) col = gameObject.AddComponent<CapsuleCollider>();

        col.direction = 2; // Eixo Z (frente do corredor)
        col.center = new Vector3(bounds.center.x, bounds.center.y, bounds.center.z);
        
        // Garante margem de segurança para desvio fluído nos obstáculos do túnel
        float height = Mathf.Max(2.5f, bounds.size.z * 0.9f);
        float radius = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.y) * 0.40f, 0.45f, 1.4f);

        col.height = height;
        col.radius = radius;
    }

    /// <summary>
    /// Reposiciona os propulsores (efeito de fogo e luz neon) na traseira da nova nave.
    /// </summary>
    private void RepositionThrusters(Bounds bounds)
    {
        float rearZ = bounds.min.z - 0.15f;
        Vector3 thrusterPos = new Vector3(bounds.center.x, bounds.center.y, rearZ);

        var thrLight = transform.Find("ThrusterLight");
        if (thrLight != null)
        {
            thrLight.localPosition = thrusterPos;
            var lightComp = thrLight.GetComponent<Light>();
            if (lightComp != null)
            {
                lightComp.color = GetThemeColor(activeTheme);
                lightComp.intensity = 4.5f;
                lightComp.range = 8f;
            }
        }

        var thrFX = transform.Find("ThrusterFX");
        if (thrFX != null)
        {
            thrFX.localPosition = thrusterPos;
            var ps = thrFX.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                Color themeCol = GetThemeColor(activeTheme);
                main.startColor = new ParticleSystem.MinMaxGradient(themeCol, Color.white);
            }
        }
    }

    /// <summary>
    /// Aplica materiais URP Sci-Fi com o tema de cor selecionado, evitando 100% materiais rosas.
    /// </summary>
    private void ApplyThemeColors(Transform shipVisual, NeonTheme theme)
    {
        Color primaryCol = GetThemeColor(theme);
        var renderers = shipVisual.GetComponentsInChildren<Renderer>(true);

        Shader neonShader = Shader.Find("SpaceCorridor/NeonRing");
        if (neonShader == null) neonShader = Shader.Find("Universal Render Pipeline/Lit");

        foreach (var rend in renderers)
        {
            Material[] mats = rend.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null || m.shader == null || m.shader.name.Contains("Error") || m.shader.name.Contains("Hidden"))
                {
                    m = new Material(neonShader != null ? neonShader : Shader.Find("Sprites/Default"));
                    m.name = $"ShipMat_{theme}";
                    mats[i] = m;
                }

                if (m.HasProperty("_Color"))
                    m.SetColor("_Color", primaryCol);
                if (m.HasProperty("_BaseColor"))
                    m.SetColor("_BaseColor", primaryCol);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", primaryCol * 2.5f);
                }
            }
            rend.sharedMaterials = mats;
        }
    }

    public static Color GetThemeColor(NeonTheme theme)
    {
        return theme switch
        {
            NeonTheme.CyanCyber        => new Color(0.00f, 0.95f, 1.00f, 1f),
            NeonTheme.SolarGold        => new Color(1.00f, 0.88f, 0.05f, 1f),
            NeonTheme.CrimsonOverdrive => new Color(1.00f, 0.18f, 0.22f, 1f),
            NeonTheme.ToxicGreen       => new Color(0.15f, 1.00f, 0.40f, 1f),
            NeonTheme.PlasmaPurple     => new Color(0.85f, 0.25f, 1.00f, 1f),
            _                          => new Color(0.00f, 0.95f, 1.00f, 1f)
        };
    }

    /// <summary>
    /// Gerador dos modelos 3D proceduralmente desenhados para cada preset.
    /// </summary>
    public static Mesh GeneratePresetMesh(ShipPreset preset)
    {
        return preset switch
        {
            ShipPreset.InterceptorAlpha => BuildInterceptorMesh(),
            ShipPreset.HeavyCorsair     => BuildCorsairMesh(),
            ShipPreset.StealthPhantom   => BuildStealthMesh(),
            ShipPreset.VortexTwinHull   => BuildTwinHullMesh(),
            _                           => BuildInterceptorMesh()
        };
    }

    // ── 1. PRESET: INTERCEPTOR ALPHA (Caça Espacial Fino e Veloz) ─────────────
    private static Mesh BuildInterceptorMesh()
    {
        Mesh mesh = new Mesh { name = "Mesh_InterceptorAlpha" };
        var verts = new Vector3[]
        {
            // Bico alongado (0)
            new Vector3( 0.0f,  0.0f,  2.8f),
            // Fuselagem frontal (1..4)
            new Vector3(-0.35f, 0.0f,  1.0f),
            new Vector3( 0.35f, 0.0f,  1.0f),
            new Vector3( 0.0f,  0.28f, 1.0f),
            new Vector3( 0.0f, -0.15f, 1.0f),
            // Fuselagem traseira (5..8)
            new Vector3(-0.30f, 0.0f, -1.6f),
            new Vector3( 0.30f, 0.0f, -1.6f),
            new Vector3( 0.0f,  0.22f,-1.6f),
            new Vector3( 0.0f, -0.10f,-1.6f),
            // Asas principais esquadrinhadas (9..14)
            new Vector3(-2.6f, -0.05f, -0.6f), // Ponta asa esq
            new Vector3(-0.35f,-0.05f,  0.6f), // Raiz frente esq
            new Vector3(-0.30f,-0.05f, -1.4f), // Raiz trás esq
            new Vector3( 2.6f, -0.05f, -0.6f), // Ponta asa dir
            new Vector3( 0.35f,-0.05f,  0.6f), // Raiz frente dir
            new Vector3( 0.30f,-0.05f, -1.4f), // Raiz trás dir
            // Aletas verticais traseiras (15..17)
            new Vector3( 0.0f,  0.65f, -1.4f), // Topo leme
            new Vector3( 0.0f,  0.22f, -0.8f), // Frente leme
            new Vector3( 0.0f,  0.15f, -1.6f)  // Trás leme
        };

        var tris = new int[]
        {
            // Bico
            0,2,1,  0,3,2,  0,1,3,  0,1,4,  0,4,2,
            // Fuselagem
            1,2,6, 1,6,5,  3,2,6, 3,6,7,  1,3,7, 1,7,5,  4,1,5, 4,5,8,  2,4,8, 2,8,6,
            // Fechamento traseiro
            5,7,6,  5,6,8,
            // Asas
            9,10,11, 9,11,10,
            12,14,13, 12,13,14,
            // Leme dorsal
            15,16,17, 15,17,16
        };

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ── 2. PRESET: HEAVY CORSAIR (Cruzador Blindado e Canhões) ────────────────
    private static Mesh BuildCorsairMesh()
    {
        Mesh mesh = new Mesh { name = "Mesh_HeavyCorsair" };
        var verts = new Vector3[]
        {
            // Nariz trapezoidal maciço (0..3)
            new Vector3(-0.5f,  0.1f,  2.0f),
            new Vector3( 0.5f,  0.1f,  2.0f),
            new Vector3( 0.4f, -0.2f,  1.9f),
            new Vector3(-0.4f, -0.2f,  1.9f),
            // Meio da fuselagem larga (4..7)
            new Vector3(-0.9f,  0.35f, 0.2f),
            new Vector3( 0.9f,  0.35f, 0.2f),
            new Vector3( 0.8f, -0.25f, 0.2f),
            new Vector3(-0.8f, -0.25f, 0.2f),
            // Traseira com motores duplos (8..11)
            new Vector3(-0.8f,  0.30f,-1.8f),
            new Vector3( 0.8f,  0.30f,-1.8f),
            new Vector3( 0.7f, -0.20f,-1.8f),
            new Vector3(-0.7f, -0.20f,-1.8f),
            // Asas pesadas com pods de canhões (12..17)
            new Vector3(-3.2f,  0.0f, -0.8f), // Ponta canhão esq
            new Vector3(-3.2f,  0.0f,  0.0f), // Frente pod esq
            new Vector3(-0.9f,  0.0f,  0.4f), // Raiz asa esq
            new Vector3( 3.2f,  0.0f, -0.8f), // Ponta canhão dir
            new Vector3( 3.2f,  0.0f,  0.0f), // Frente pod dir
            new Vector3( 0.9f,  0.0f,  0.4f), // Raiz asa dir
        };

        var tris = new int[]
        {
            // Nariz frontal
            0,1,2,  0,2,3,
            // Casco superior
            0,4,5,  0,5,1,  4,8,9, 4,9,5,
            // Casco inferior
            3,2,6,  3,6,7,  7,6,10, 7,10,11,
            // Laterais
            0,3,7, 0,7,4,  1,5,6, 1,6,2,  4,7,11, 4,11,8,  5,9,10, 5,10,6,
            // Traseira
            8,11,10, 8,10,9,
            // Asas com canhões
            12,13,14, 12,14,13,
            15,17,16, 15,16,17
        };

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ── 3. PRESET: STEALTH PHANTOM (Nave Furtiva / V-Wing) ─────────────────────
    private static Mesh BuildStealthMesh()
    {
        Mesh mesh = new Mesh { name = "Mesh_StealthPhantom" };
        var verts = new Vector3[]
        {
            // Bico stealth afilado (0)
            new Vector3( 0.0f,  0.05f, 2.6f),
            // Cockpit facetado (1..4)
            new Vector3(-0.4f,  0.25f, 0.8f),
            new Vector3( 0.4f,  0.25f, 0.8f),
            new Vector3(-0.6f, -0.1f,  0.8f),
            new Vector3( 0.6f, -0.1f,  0.8f),
            // Asas V-Wing futuristas (5..8)
            new Vector3(-3.0f,  0.2f, -1.8f), // Ponta asa V esq
            new Vector3(-1.2f, -0.05f,-1.6f), // Entalhe traseiro esq
            new Vector3( 3.0f,  0.2f, -1.8f), // Ponta asa V dir
            new Vector3( 1.2f, -0.05f,-1.6f), // Entalhe traseiro dir
            // Centro traseiro (9)
            new Vector3( 0.0f,  0.15f,-1.2f)
        };

        var tris = new int[]
        {
            // Frente superior
            0,2,1,  0,1,3,  0,4,2,
            // Frente inferior
            0,3,4,
            // Asa esquerda V
            1,5,6,  1,6,9,  3,5,1,
            // Asa direita V
            2,8,7,  2,9,8,  4,2,7,
            // Fechamento traseiro angular
            6,8,9,  6,5,8,  5,7,8
        };

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ── 4. PRESET: VORTEX TWIN-HULL (Nave Duplo Casco / Catamarã Espacial) ────
    private static Mesh BuildTwinHullMesh()
    {
        Mesh mesh = new Mesh { name = "Mesh_VortexTwinHull" };
        var verts = new Vector3[]
        {
            // Casco Esquerdo (0..5)
            new Vector3(-1.4f, 0f,    2.2f), // Nariz esq
            new Vector3(-1.7f, 0.2f,  0.4f),
            new Vector3(-1.1f, 0.2f,  0.4f),
            new Vector3(-1.4f, -0.2f, 0.4f),
            new Vector3(-1.6f, 0.2f, -1.6f), // Traseira esq
            new Vector3(-1.2f, -0.1f,-1.6f),

            // Casco Direito (6..11)
            new Vector3( 1.4f, 0f,    2.2f), // Nariz dir
            new Vector3( 1.1f, 0.2f,  0.4f),
            new Vector3( 1.7f, 0.2f,  0.4f),
            new Vector3( 1.4f, -0.2f, 0.4f),
            new Vector3( 1.2f, 0.2f, -1.6f), // Traseira dir
            new Vector3( 1.6f, -0.1f,-1.6f),

            // Ponte Central de Conexão e Cockpit (12..15)
            new Vector3(-1.1f, 0.05f, 0.8f),
            new Vector3( 1.1f, 0.05f, 0.8f),
            new Vector3( 1.2f, 0.15f,-0.8f),
            new Vector3(-1.2f, 0.15f,-0.8f)
        };

        var tris = new int[]
        {
            // Casco esquerdo
            0,2,1, 0,1,3, 0,3,2,  1,2,4, 2,5,4, 1,4,3, 3,4,5,
            // Casco direito
            6,8,7, 6,7,9, 6,9,8,  7,8,10, 8,11,10, 7,10,9, 9,10,11,
            // Ponte central
            12,13,14, 12,14,15, 12,15,14, 12,14,13
        };

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
