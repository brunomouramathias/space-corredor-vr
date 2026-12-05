#if UNITY_EDITOR
#pragma warning disable CS0618
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Conserta todos os materiais rosas/magenta da cena e dos assets.
/// Menu: Space Corridor > Fix Materials (Anti-Rosa)
/// Também adiciona constraints ao Rigidbody da nave para evitar flip.
/// </summary>
public static class FixMaterials
{
    const string MAT_DIR = "Assets/Materials";

    [MenuItem("Space Corridor/Fix Materials (Anti-Rosa)")]
    public static void Fix()
    {
        Debug.Log("[FixMaterials] Iniciando correção de materiais...");

        // 1. Garantir pasta de materiais
        Directory.CreateDirectory(MAT_DIR);

        // 2. Criar/atualizar materiais com shaders seguros
        var cubeMat    = FixOrCreateMat("GridCubeMat",  "SpaceCorridor/GridCube",
                            "_BaseColor",  new Color(0.02f, 0.02f, 0.08f, 1f),
                            "_GridColor",  new Color(1f, 0.45f, 0f, 1f));

        var neonOrange = FixOrCreateNeonMat("NeonOrangeMat", new Color(1f, 0.45f, 0f, 1f));
        var neonBlue   = FixOrCreateNeonMat("NeonBlueMat",   new Color(0f, 0.65f, 1f, 1f));
        var shipMat    = FixOrCreateShipMat("ShipBodyMat");

        // 3. Aplicar nos objetos da cena ativa
        int fixed_count = 0;

        // Obstáculos: GridCube
        foreach (var go in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var mat = go.sharedMaterial;
            if (mat == null || IsPink(mat))
            {
                string goName = go.gameObject.name.ToLower();
                if (goName.Contains("cube") || goName.Contains("grid"))
                {
                    go.sharedMaterial = cubeMat;
                    fixed_count++;
                    Debug.Log($"[FixMaterials] Cube corrigido: {go.gameObject.name}");
                }
                else if (goName.Contains("ring") || goName.Contains("cylinder") || goName.Contains("seg"))
                {
                    go.sharedMaterial = neonOrange;
                    fixed_count++;
                }
                else if (goName.Contains("sphere"))
                {
                    go.sharedMaterial = neonBlue;
                    fixed_count++;
                }
                else if (goName.Contains("ship") || goName.Contains("visual"))
                {
                    go.sharedMaterial = shipMat;
                    fixed_count++;
                }
                else
                {
                    // Fallback genérico
                    go.sharedMaterial = neonBlue;
                    fixed_count++;
                }
            }
        }

        // 4. Também corrige os prefabs na hierarquia (estão ativos=false)
        foreach (var go in Object.FindObjectsByType<MeshRenderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go.sharedMaterial == null || IsPink(go.sharedMaterial))
            {
                string n = go.gameObject.name.ToLower();
                if (n.Contains("cube") || n.Contains("grid"))
                    go.sharedMaterial = cubeMat;
                else if (n.Contains("ring") || n.Contains("cylinder") || n.Contains("seg"))
                    go.sharedMaterial = neonOrange;
                else if (n.Contains("sphere"))
                    go.sharedMaterial = neonBlue;
                else
                    go.sharedMaterial = shipMat;
                fixed_count++;
            }
        }

        // 5. Corrigir o Rigidbody da nave (freeze rotation para não virar)
        FixShipRigidbody();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[FixMaterials] Concluído! {fixed_count} materiais corrigidos.");
        EditorUtility.DisplayDialog("Fix Materials", $"✓ {fixed_count} materiais corrigidos!\n\nRigidbody da nave também foi ajustado.", "OK");
    }

    [MenuItem("Space Corridor/Fix Ship Rigidbody (Anti-Flip)")]
    public static void FixShipRigidbody()
    {
        // Procura pela nave pelo tag Player ou nome
        var shipGO = GameObject.FindWithTag("Player");
        if (shipGO == null)
        {
            // Tenta pelo nome
            shipGO = GameObject.Find("PlayerShip");
        }

        if (shipGO == null)
        {
            Debug.LogWarning("[FixMaterials] Nave (tag Player) não encontrada na cena.");
            return;
        }

        var rb = shipGO.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogWarning("[FixMaterials] Rigidbody não encontrado na nave.");
            return;
        }

        // Congelar toda a rotação — o ShipFlightController já aplica rotação via MoveRotation
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.useGravity  = false;
        rb.linearDamping  = 0.5f;
        rb.angularDamping = 8f;

        EditorUtility.SetDirty(shipGO);
        Debug.Log("[FixMaterials] Rigidbody da nave: FreezeRotation aplicado.");
    }

    // ── Helpers ─────────────────────────────────────────────────

    static bool IsPink(Material mat)
    {
        if (mat == null) return true;
        string n = mat.shader?.name ?? "";
        return n.Contains("Error") || n.Contains("Hidden") || n == "" ||
               (n.Contains("Universal") && !n.Contains("Unlit") && !IsURPConfigured());
    }

    static bool IsURPConfigured()
    {
        // Verifica se existe um URP pipeline asset na pasta de Resources/Settings
        var assets = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
        return assets.Length > 0;
    }

    /// <summary>Conserta ou cria material usando SpaceCorridor/GridCube shader.</summary>
    static Material FixOrCreateMat(string assetName, string shaderName,
        string colorProp1, Color color1, string colorProp2, Color color2)
    {
        string path = $"{MAT_DIR}/{assetName}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        var shader = Shader.Find(shaderName);
        if (shader == null || shader.name.Contains("Error"))
        {
            Debug.LogWarning($"[FixMaterials] Shader '{shaderName}' não encontrado, usando fallback Unlit.");
            shader = Shader.Find("Unlit/Color");
        }

        if (mat == null)
        {
            mat = new Material(shader);
            mat.name = assetName;
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty(colorProp1)) mat.SetColor(colorProp1, color1);
        if (mat.HasProperty(colorProp2)) mat.SetColor(colorProp2, color2);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Conserta ou cria material usando SpaceCorridor/NeonRing shader.</summary>
    static Material FixOrCreateNeonMat(string assetName, Color neonColor)
    {
        string path = $"{MAT_DIR}/{assetName}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        var shader = Shader.Find("SpaceCorridor/NeonRing");
        if (shader == null || shader.name.Contains("Error"))
            shader = Shader.Find("Unlit/Color");

        if (mat == null)
        {
            mat = new Material(shader);
            mat.name = assetName;
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_Color"))      mat.SetColor("_Color",      neonColor);
        if (mat.HasProperty("_BaseColor"))  mat.SetColor("_BaseColor",  neonColor);
        if (mat.HasProperty("_EmissionMult")) mat.SetFloat("_EmissionMult", 3f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Conserta ou cria material da nave usando SpaceCorridor/ShipBody e texturas do casco.</summary>
    static Material FixOrCreateShipMat(string assetName)
    {
        string path = $"{MAT_DIR}/{assetName}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        var shader = Shader.Find("SpaceCorridor/ShipBody");
        if (shader == null || shader.name.Contains("Error"))
            shader = Shader.Find("SpaceCorridor/NeonRing");

        if (mat == null)
        {
            mat = new Material(shader);
            mat.name = assetName;
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Ship/ship_hull_diffuse.png");
        var emission = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Ship/ship_hull_emission.png");
        if (diffuse != null) mat.SetTexture("_MainTex", diffuse);
        if (emission != null) mat.SetTexture("_EmissionMap", emission);

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_AccentColor")) mat.SetColor("_AccentColor", new Color(0f, 0.8f, 1f));
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0f, 0.8f, 1f));
        if (mat.HasProperty("_EmissionMult")) mat.SetFloat("_EmissionMult", 2.5f);
        if (mat.HasProperty("_MetallicGloss")) mat.SetFloat("_MetallicGloss", 0.85f);
        if (mat.HasProperty("_SmoothnessVal")) mat.SetFloat("_SmoothnessVal", 0.75f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
#endif
