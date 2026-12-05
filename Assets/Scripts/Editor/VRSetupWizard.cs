#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// =========================================================================================
/// ASSISTENTE DE CONFIGURAÇÃO VR & CONTROLE BLUETOOTH (VRSetupWizard)
/// =========================================================================================
/// Script de Editor para automatizar 100% a configuração do modo VR na cena SpaceCorridorScene.
/// 
/// Acessível pelo menu do Unity:
/// 'Space Corridor > VR & Bluetooth > Configurar Modo VR Completo na Cena'
/// =========================================================================================
/// </summary>
public static class VRSetupWizard
{
    [MenuItem("Space Corridor/VR & Bluetooth/Configurar Modo VR Completo na Cena", false, 50)]
    public static void SetupVRInCurrentScene()
    {
        Debug.Log("[VRSetupWizard] === Configurando Modo VR & Controle Bluetooth na Cena Ativa ===");

        // 1. Localiza a nave do jogador (PlayerShip)
        GameObject playerShip = GameObject.FindWithTag("Player");
        if (playerShip == null)
            playerShip = GameObject.Find("PlayerShip");

        if (playerShip == null)
        {
            EditorUtility.DisplayDialog("Aviso", "Não foi encontrado nenhum GameObject 'PlayerShip' na cena atual.", "OK");
            return;
        }

        // Garante colisor justo e milimétrico da nave (elimina danos distantes)
        var col = playerShip.GetComponent<CapsuleCollider>();
        if (col != null)
        {
            col.radius = 0.38f;
            col.height = 2.4f;
            col.direction = 2; // Z-axis
            col.center = new Vector3(0f, 0.12f, 0.6f);
        }

        // Garante raio do corredor estreito (arcade intenso)
        var flight = playerShip.GetComponent<ShipFlightController>();
        if (flight != null)
        {
            flight.corridorRadius = 6.8f;
        }

        var obstGen = Object.FindAnyObjectByType<ObstacleGenerator>();
        if (obstGen != null)
        {
            obstGen.corridorRadius = 6.8f;
        }

        // 2. Garante o VRManager e VRInputProvider
        GameObject vrManagerGO = GameObject.Find("VRManager");
        if (vrManagerGO == null)
        {
            vrManagerGO = new GameObject("VRManager");
            Undo.RegisterCreatedObjectUndo(vrManagerGO, "Criar VRManager");
        }

        VRManager vrManager = vrManagerGO.GetComponent<VRManager>();
        if (vrManager == null)
            vrManager = Undo.AddComponent<VRManager>(vrManagerGO);

        VRInputProvider inputProvider = vrManagerGO.GetComponent<VRInputProvider>();
        if (inputProvider == null)
            inputProvider = Undo.AddComponent<VRInputProvider>(vrManagerGO);

        VRComfortVignette vignette = vrManagerGO.GetComponent<VRComfortVignette>();
        if (vignette == null)
            vignette = Undo.AddComponent<VRComfortVignette>(vrManagerGO);

        // 3. Localiza a Câmera Principal (MainCamera) e configura o VRCockpitView
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camGO = GameObject.Find("MainCamera");
            if (camGO != null) mainCam = camGO.GetComponent<Camera>();
        }

        Transform shipVisualTransform = playerShip.transform.Find("ShipVisual");

        // 3.1. Garante a moldura de cabine interna (VRCockpitFrame)
        VRCockpitFrame cockpitFrame = null;
        if (mainCam != null)
        {
            cockpitFrame = mainCam.GetComponent<VRCockpitFrame>();
            if (cockpitFrame == null)
                cockpitFrame = Undo.AddComponent<VRCockpitFrame>(mainCam.gameObject);

            cockpitFrame.playerShip = playerShip.transform;
            cockpitFrame.shipVisual = shipVisualTransform;
        }

        if (mainCam != null)
        {
            VRCockpitView cockpitView = mainCam.GetComponent<VRCockpitView>();
            if (cockpitView == null)
                cockpitView = Undo.AddComponent<VRCockpitView>(mainCam.gameObject);

            cockpitView.targetShip = playerShip.transform;
            cockpitView.mainCamera = mainCam;
            cockpitView.shipVisual = shipVisualTransform;
            cockpitView.cockpitFrame = cockpitFrame;
            cockpitView.currentView = VRCockpitView.ViewPoint.Cockpit;
            cockpitView.cockpitOffset = new Vector3(0f, 0.72f, 1.85f);
            cockpitView.renderStereo = false; // Inicia em mono (fácil para testar no PC), ativável com tecla S ou toggle

            vrManager.cockpitView = cockpitView;
            Debug.Log("[VRSetupWizard] VRCockpitView e VRCockpitFrame vinculados à MainCamera com sucesso.");
        }

        // 4. Configura a mira 3D holográfica com Horizonte Artificial (VRCrosshair)
        GameObject crosshairGO = GameObject.Find("VRCrosshair");
        if (crosshairGO == null)
        {
            crosshairGO = new GameObject("VRCrosshair");
            Undo.RegisterCreatedObjectUndo(crosshairGO, "Criar VRCrosshair");
        }

        VRCrosshair crosshair = crosshairGO.GetComponent<VRCrosshair>();
        if (crosshair == null)
            crosshair = Undo.AddComponent<VRCrosshair>(crosshairGO);

        crosshair.playerShip = playerShip.transform;
        crosshair.shipVisual = shipVisualTransform;
        vrManager.crosshair = crosshair;
        vrManager.inputProvider = inputProvider;
        vrManager.comfortVignette = vignette;

        // 4.1. Configura as guias visuais e anéis do corredor (CorridorVisualGuide)
        GameObject guideGO = GameObject.Find("CorridorVisualGuide");
        if (guideGO == null)
        {
            guideGO = new GameObject("CorridorVisualGuide");
            Undo.RegisterCreatedObjectUndo(guideGO, "Criar CorridorVisualGuide");
        }
        CorridorVisualGuide guide = guideGO.GetComponent<CorridorVisualGuide>();
        if (guide == null)
            guide = Undo.AddComponent<CorridorVisualGuide>(guideGO);
        guide.playerShip = playerShip.transform;

        // 5. Salva as alterações na cena
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[VRSetupWizard] === Modo VR & Controle Bluetooth configurado e salvo com 100% de sucesso! ===");
        EditorUtility.DisplayDialog("Sucesso", 
            "Modo VR & Controle Bluetooth configurado com sucesso na cena!\n\n" +
            "• Tecla V: Alterna entre Cockpit (1ª pessoa) e Atrás da nave (3ª pessoa)\n" +
            "• Tecla S: Alterna Modo Estereoscópico 3D (para óculos VR)\n" +
            "• Tecla R: Recentraliza visão e giroscópio\n" +
            "• Mouse Direito / Botão do Controle: Olha em volta e atira!", 
            "Excelente");
    }

    /// <summary>
    /// Método estático que pode ser executado via batchmode em linha de comando.
    /// </summary>
    public static void SetupVRBatchmode()
    {
        const string scenePath = "Assets/Scenes/SpaceCorridorScene.unity";
        EditorSceneManager.OpenScene(scenePath);
        SetupVRInCurrentScene();
    }

    /// <summary>
    /// Ponto de entrada batchmode para gerar o APK do Android diretamente.
    /// </summary>
    public static void BuildAPKBatchmode()
    {
        SetupVRBatchmode();
        AndroidBuilder.BuildAPK();
    }
}
#endif
