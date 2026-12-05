#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class SkyboxVerifier
{
    private const string SCENE_PATH = "Assets/Scenes/SpaceCorridorScene.unity";
    private const string SCREENSHOT_PATH = "Assets/skybox_verification_screenshot.png";

    [MenuItem("Space Corridor/🌌 Verify Skybox and Capture View")]
    public static void VerifyAndCapture()
    {
        Debug.Log("[SkyboxVerifier] === INICIANDO TESTE E VALIDAÇÃO DO SKYBOX ===");

        // 1. Abrir a cena
        var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[SkyboxVerifier] Falha ao abrir cena: " + SCENE_PATH);
            return;
        }

        // 2. Verificar RenderSettings.skybox
        var skyMat = RenderSettings.skybox;
        if (skyMat == null)
        {
            Debug.LogError("[SkyboxVerifier] RenderSettings.skybox é NULO!");
            return;
        }
        Debug.Log($"[SkyboxVerifier] Material do Skybox: {skyMat.name}, Shader: {skyMat.shader.name}");

        var cubemapTex = skyMat.GetTexture("_Tex");
        if (cubemapTex == null)
        {
            Debug.LogError("[SkyboxVerifier] _Tex (Cubemap) não está atribuído no material do skybox!");
            return;
        }
        Debug.Log($"[SkyboxVerifier] Cubemap atribuído: {cubemapTex.name} (Tipo: {cubemapTex.GetType().Name}, Dimensão: {cubemapTex.dimension})");

        // 3. Testar parâmetros do shader
        float exp = skyMat.GetFloat("_Exposure");
        float rot = skyMat.GetFloat("_Rotation");
        float oSpeed = skyMat.GetFloat("_OrientationSpeed");
        float dIntens = skyMat.GetFloat("_DistortionIntensity");
        float dSpeed = skyMat.GetFloat("_DistortionSpeed");
        float dScale = skyMat.GetFloat("_DistortionScale");
        Vector4 axis = skyMat.GetVector("_OrientationAxis");

        Debug.Log($"[SkyboxVerifier] Parâmetros do Shader: Exposure={exp}, Rotation={rot}, OrientationSpeed={oSpeed}, DistortionIntensity={dIntens}, DistortionSpeed={dSpeed}, DistortionScale={dScale}, Axis={axis}");

        // 4. Localizar a Câmera e renderizar imagem de teste
        Camera cam = Camera.main;
        if (cam == null)
            cam = Object.FindAnyObjectByType<Camera>();

        if (cam == null)
        {
            Debug.LogError("[SkyboxVerifier] Nenhuma câmera encontrada na cena!");
            return;
        }

        Debug.Log($"[SkyboxVerifier] Câmera encontrada: {cam.name}, ClearFlags: {cam.clearFlags}");

        int width = 960;
        int height = 540;
        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevRT = RenderTexture.active;
        RenderTexture prevCamRT = cam.targetTexture;

        cam.targetTexture = rt;
        RenderTexture.active = rt;
        cam.Render();

        Texture2D screenTex = new Texture2D(width, height, TextureFormat.RGB24, false);
        screenTex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        screenTex.Apply();

        cam.targetTexture = prevCamRT;
        RenderTexture.active = prevRT;
        Object.DestroyImmediate(rt);

        byte[] pngData = screenTex.EncodeToPNG();
        Object.DestroyImmediate(screenTex);

        File.WriteAllBytes(SCREENSHOT_PATH, pngData);
        AssetDatabase.Refresh();

        Debug.Log($"[SkyboxVerifier] Screenshot de verificação salvo com sucesso em: {SCREENSHOT_PATH} ({pngData.Length} bytes)");
        Debug.Log("[SkyboxVerifier] === TESTE CONCLUÍDO COM SUCESSO! ===");
    }
}
#endif
