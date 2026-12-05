#pragma warning disable CS0618
using UnityEngine;

/// <summary>
/// Anexe este script a qualquer GameObject na cena.
/// No Start(), substitui TODOS os materiais rosas/corrompidos por materiais
/// criados com os shaders customizados do projeto (SpaceCorridor/GridCube e NeonRing).
/// Também garante que o Rigidbody da nave tenha FreezeRotation.
/// </summary>
public class RuntimeMaterialFixer : MonoBehaviour
{
    [Header("Cores dos materiais")]
    public Color gridCubeBase      = new Color(0.02f, 0.02f, 0.08f, 1f);
    public Color gridCubeGrid      = new Color(1f,    0.45f, 0f,    1f);
    public Color neonOrangeColor   = new Color(1f,    0.50f, 0f,    1f);
    public Color neonBlueColor     = new Color(0f,    0.65f, 1f,    1f);
    public Color shipColor         = new Color(0f,    0.70f, 1f,    1f);

    Material _cubeMat, _neonOrangeMat, _neonBlueMat, _shipMat, _fallbackMat;

    void Start()
    {
        BuildMaterials();
        FixAllRenderers();
        FixShipRigidbody();
        FixShipCollider();
    }

    void BuildMaterials()
    {
        // Shader de grade (obstáculos cúbicos)
        var cubeShader = Shader.Find("SpaceCorridor/GridCube");
        if (cubeShader == null || cubeShader.name.Contains("Error"))
            cubeShader = Shader.Find("Unlit/Color");

        _cubeMat = new Material(cubeShader) { name = "RT_GridCubeMat" };
        if (_cubeMat.HasProperty("_BaseColor")) _cubeMat.SetColor("_BaseColor", gridCubeBase);
        if (_cubeMat.HasProperty("_GridColor")) _cubeMat.SetColor("_GridColor", gridCubeGrid);
        if (_cubeMat.HasProperty("_Color"))     _cubeMat.SetColor("_Color",     gridCubeGrid);

        // Shader neon (anéis e esferas)
        var neonShader = Shader.Find("SpaceCorridor/NeonRing");
        if (neonShader == null || neonShader.name.Contains("Error"))
            neonShader = Shader.Find("Unlit/Color");

        _neonOrangeMat = new Material(neonShader) { name = "RT_NeonOrangeMat" };
        SetNeonColor(_neonOrangeMat, neonOrangeColor);

        _neonBlueMat = new Material(neonShader) { name = "RT_NeonBlueMat" };
        SetNeonColor(_neonBlueMat, neonBlueColor);

        // Nave usa ShipBody.shader (metallic + Fresnel + emissão pulsante)
        var shipBodyShader = Shader.Find("SpaceCorridor/ShipBody");
        if (shipBodyShader == null || shipBodyShader.name.Contains("Error"))
            shipBodyShader = neonShader;

        _shipMat = new Material(shipBodyShader) { name = "RT_ShipBodyMat" };
        if (_shipMat.HasProperty("_BaseColor"))    _shipMat.SetColor("_BaseColor",    new Color(0.04f, 0.06f, 0.18f));
        if (_shipMat.HasProperty("_AccentColor"))  _shipMat.SetColor("_AccentColor",  new Color(0f,    0.8f,  1f));
        if (_shipMat.HasProperty("_EmissionColor"))_shipMat.SetColor("_EmissionColor",new Color(0f,    0.65f, 1f));
        if (_shipMat.HasProperty("_EmissionMult")) _shipMat.SetFloat("_EmissionMult", 3.5f);
        if (_shipMat.HasProperty("_MetallicGloss"))_shipMat.SetFloat("_MetallicGloss",0.85f);
        if (_shipMat.HasProperty("_SmoothnessVal"))_shipMat.SetFloat("_SmoothnessVal",0.75f);
        if (_shipMat.HasProperty("_PulseSpeed"))   _shipMat.SetFloat("_PulseSpeed",   1.8f);
        if (_shipMat.HasProperty("_FresnelPow"))   _shipMat.SetFloat("_FresnelPow",   2.5f);

        // Fallback genérico Unlit/Color azul
        _fallbackMat = new Material(Shader.Find("Unlit/Color"))
        {
            name  = "RT_Fallback",
            color = neonBlueColor
        };
    }

    void SetNeonColor(Material mat, Color c)
    {
        if (mat.HasProperty("_Color"))       mat.SetColor("_Color",       c);
        if (mat.HasProperty("_BaseColor"))   mat.SetColor("_BaseColor",   c);
        if (mat.HasProperty("_EmissionMult")) mat.SetFloat("_EmissionMult", 3f);
        if (mat.HasProperty("_PulseSpeed"))  mat.SetFloat("_PulseSpeed",  2f);
    }

    void FixAllRenderers()
    {
        int count = 0;
        var renderers = FindObjectsByType<MeshRenderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var r in renderers)
        {
            if (!NeedsFix(r.sharedMaterial)) continue;

            string name = r.gameObject.name.ToLower();
            string parentName = r.transform.parent != null
                ? r.transform.parent.name.ToLower() : "";

            Material chosen;
            if (name.Contains("cube") || name.Contains("grid") || parentName.Contains("cube"))
                chosen = _cubeMat;
            else if (name.Contains("ring") || name.Contains("cylinder")
                  || parentName.Contains("ring") || name.Contains("seg"))
                chosen = _neonOrangeMat;
            else if (name.Contains("sphere") || parentName.Contains("sphere"))
                chosen = _neonBlueMat;
            else if (name.Contains("ship") || name.Contains("visual")
                  || parentName.Contains("ship") || parentName.Contains("visual"))
                chosen = _shipMat;
            else
                chosen = _fallbackMat;

            r.material = chosen;
            count++;
        }

        // Partículas também podem ficar rosas
        var psRenderers = FindObjectsByType<ParticleSystemRenderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var r in psRenderers)
        {
            if (NeedsFix(r.sharedMaterial))
            {
                r.material = new Material(Shader.Find("Unlit/Color"))
                {
                    color = new Color(0.3f, 0.8f, 1f, 0.7f)
                };
                count++;
            }
        }

        Debug.Log($"[RuntimeMaterialFixer] {count} materiais corrigidos em runtime.");
    }

    void FixShipRigidbody()
    {
        var ship = GameObject.FindWithTag("Player");
        if (ship == null) ship = GameObject.Find("PlayerShip");
        if (ship == null) return;

        var rb = ship.GetComponent<Rigidbody>();
        if (rb == null) return;

        rb.constraints    = RigidbodyConstraints.FreezeRotation;
        if (!rb.isKinematic)
        {
            rb.angularVelocity = Vector3.zero;
        }
        Debug.Log("[RuntimeMaterialFixer] Rigidbody da nave: FreezeRotation aplicado em runtime.");
    }

    void FixShipCollider()
    {
        var ship = GameObject.FindWithTag("Player");
        if (ship == null) ship = GameObject.Find("PlayerShip");
        if (ship == null) return;

        var col = ship.GetComponent<CapsuleCollider>();
        if (col != null)
        {
            col.radius = 0.38f;
            col.height = 2.4f;
            col.direction = 2; // Z-axis
            col.center = new Vector3(0f, 0.12f, 0.6f);
            Debug.Log("[RuntimeMaterialFixer] Colisor da nave ajustado para precisão milimétrica.");
        }
    }

    static bool NeedsFix(Material mat)
    {
        if (mat == null) return true;
        var shaderName = mat.shader != null ? mat.shader.name : "";
        if (string.IsNullOrEmpty(shaderName) || shaderName.Contains("Error") || shaderName.Contains("Hidden"))
            return true;

        if (mat.HasProperty("_Color"))
        {
            var c = mat.color;
            if (c.r > 0.8f && c.g < 0.2f && c.b > 0.8f) return true;
        }
        else if (mat.HasProperty("_BaseColor"))
        {
            var c = mat.GetColor("_BaseColor");
            if (c.r > 0.8f && c.g < 0.2f && c.b > 0.8f) return true;
        }
        return false;
    }
}
