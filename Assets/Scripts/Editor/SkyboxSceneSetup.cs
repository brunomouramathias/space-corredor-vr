using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Configura automaticamente o skybox customizado SpaceSkybox na cena ativa.
/// Garante que o SkyboxSetup está anexado e o SkyboxMat está sendo usado.
/// Menu: Space Corridor → 🌌 Setup Skybox Customizado
/// </summary>
[InitializeOnLoad]
public static class SkyboxSceneSetup
{
    static SkyboxSceneSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying) return;
            ApplySkyboxIfNeeded(silent: true);
        };
    }

    [MenuItem("Space Corridor/🌌 Setup Skybox Customizado")]
    public static void ApplySkyboxMenu() => ApplySkyboxIfNeeded(silent: false);

    static void ApplySkyboxIfNeeded(bool silent)
    {
        // 1. Localiza SkyboxMat que usa o SpaceSkybox.shader
        Material skyboxMat = FindSkyboxMat();
        if (skyboxMat == null)
        {
            if (!silent)
                Debug.LogWarning("[SkyboxSetup] SkyboxMat não encontrado nos assets.");
            return;
        }

        // 2. Verifica se o shader é o correto
        bool usesCustomShader = skyboxMat.shader != null
            && skyboxMat.shader.name.Contains("SpaceSkybox");

        if (!usesCustomShader)
        {
            Shader customSkybox = FindSpaceSkyboxShader();
            if (customSkybox != null)
            {
                skyboxMat.shader = customSkybox;
                EditorUtility.SetDirty(skyboxMat);
                AssetDatabase.SaveAssets();
                if (!silent) Debug.Log("[SkyboxSetup] SpaceSkybox.shader aplicado ao SkyboxMat.");
            }
        }

        // Garante que o Cubemap HDRI NightSkyHDRI008_4K_HDR.exr esteja vinculado ao SkyboxMat
        const string HDRI_PATH = "Assets/Materials/NightSkyHDRI008_4K_HDR.exr";
        var cubemap = AssetDatabase.LoadAssetAtPath<Cubemap>(HDRI_PATH);
        if (cubemap != null && skyboxMat.GetTexture("_Tex") != cubemap)
        {
            skyboxMat.SetTexture("_Tex", cubemap);
            EditorUtility.SetDirty(skyboxMat);
            AssetDatabase.SaveAssets();
            if (!silent) Debug.Log("[SkyboxSetup] Cubemap HDRI vinculado ao SkyboxMat.");
        }

        // 3. Aplica na RenderSettings
        if (RenderSettings.skybox != skyboxMat)
        {
            RenderSettings.skybox = skyboxMat;
            if (!silent) Debug.Log("[SkyboxSetup] RenderSettings.skybox definido para SkyboxMat.");
        }

        // 4. Adiciona SkyboxSetup ao GameManager (se existir)
        EnsureSkyboxSetupComponent(skyboxMat);

        DynamicGI.UpdateEnvironment();

        if (!silent)
        {
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[SkyboxSetup] ✅ Skybox customizado configurado com sucesso.");
        }
    }

    static void EnsureSkyboxSetupComponent(Material skyboxMat)
    {
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm == null) return;

        var setup = gm.GetComponent<SkyboxSetup>();
        if (setup == null) setup = gm.gameObject.AddComponent<SkyboxSetup>();

        if (setup.skyboxMaterial == null)
        {
            setup.skyboxMaterial = skyboxMat;
            EditorUtility.SetDirty(gm.gameObject);
        }

        // Tenta ligar ao ShipFlightController
        if (setup.shipController == null)
        {
            setup.shipController = Object.FindAnyObjectByType<ShipFlightController>();
            if (setup.shipController != null) EditorUtility.SetDirty(setup);
        }
    }

    static Material FindSkyboxMat()
    {
        string[] guids = AssetDatabase.FindAssets("SkyboxMat t:Material");
        foreach (var g in guids)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if (mat != null) return mat;
        }
        return null;
    }

    static Shader FindSpaceSkyboxShader()
    {
        string[] guids = AssetDatabase.FindAssets("SpaceSkybox t:Shader");
        foreach (var g in guids)
        {
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g));
            if (sh != null) return sh;
        }
        return null;
    }
}
