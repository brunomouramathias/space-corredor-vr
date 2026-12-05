using UnityEngine;

/// <summary>
/// Gerencia e anima o Skybox HDRI no projeto (SpaceSkybox.shader).
/// Oferece rotação contínua e distorção procedural suave em tempo real,
/// reagindo opcionalmente à aceleração e velocidade da nave.
/// </summary>
[DefaultExecutionOrder(-50)]
public class SkyboxSetup : MonoBehaviour
{
    [Header("Skybox Material")]
    [Tooltip("Material de skybox configurado com o shader SpaceSkybox e o Cubemap HDRI")]
    public Material skyboxMaterial;

    [Header("Referência da Nave (Opcional)")]
    [Tooltip("Se fornecido, a nave acelera dinamicamente a rotação e a distorção no boost")]
    public ShipFlightController shipController;

    [Header("Controles de Orientação e Rotação")]
    [Tooltip("Velocidade de rotação contínua (graus por segundo)")]
    [Range(-30f, 30f)]
    public float orientationSpeed = 1.2f;

    [Tooltip("Eixo 3D de rotação personalizada")]
    public Vector3 orientationAxis = Vector3.up;

    [Tooltip("Rotação base inicial em graus")]
    [Range(0f, 360f)]
    public float baseRotation = 0f;

    [Header("Controles de Distorção Procedural")]
    [Tooltip("Intensidade da distorção ondulatória do HDRI")]
    [Range(0f, 0.5f)]
    public float distortionIntensity = 0.06f;

    [Tooltip("Velocidade de evolução da distorção")]
    [Range(0f, 2f)]
    public float distortionSpeed = 0.35f;

    [Tooltip("Escala espacial (frequência) da distorção")]
    [Range(0.5f, 8f)]
    public float distortionScale = 2.5f;

    [Header("Exposição e Iluminação")]
    [Tooltip("Exposição / brilho do HDRI")]
    [Range(0.1f, 5f)]
    public float exposure = 1.0f;

    [Header("Reatividade com a Nave")]
    [Tooltip("Multiplicador da intensidade de distorção durante o boost")]
    public float boostDistortionMultiplier = 1.8f;

    [Tooltip("Multiplicador da velocidade de rotação durante o boost")]
    public float boostRotationMultiplier = 2.2f;

    [Tooltip("Suavidade da transição de velocidade")]
    public float effectSmoothness = 4f;

    // IDs de propriedades no Shader
    private static readonly int ExposureID            = Shader.PropertyToID("_Exposure");
    private static readonly int RotationID            = Shader.PropertyToID("_Rotation");
    private static readonly int OrientationSpeedID    = Shader.PropertyToID("_OrientationSpeed");
    private static readonly int OrientationAxisID     = Shader.PropertyToID("_OrientationAxis");
    private static readonly int DistortionIntensityID = Shader.PropertyToID("_DistortionIntensity");
    private static readonly int DistortionSpeedID     = Shader.PropertyToID("_DistortionSpeed");
    private static readonly int DistortionScaleID     = Shader.PropertyToID("_DistortionScale");

    private Material _skyInstance;
    private float    _currentEffect;

    void Awake()
    {
        ApplySkybox();

        if (shipController == null)
            shipController = Object.FindAnyObjectByType<ShipFlightController>();
    }

    void ApplySkybox()
    {
        if (skyboxMaterial == null)
            skyboxMaterial = Resources.Load<Material>("SkyboxMat") ?? FindSkyboxMat();

        if (skyboxMaterial == null)
        {
            Debug.LogWarning("[SkyboxSetup] SkyboxMat não encontrado. Skybox mantido padrão.");
            return;
        }

        // Cria instância própria para isolar alterações em tempo de execução
        _skyInstance = new Material(skyboxMaterial)
        {
            name = skyboxMaterial.name + "_Runtime"
        };

        RenderSettings.skybox = _skyInstance;

        // Inicializa propriedades
        UpdateMaterialProperties(0f, false);

        DynamicGI.UpdateEnvironment();
        Debug.Log("[SkyboxSetup] Skybox HDRI animado aplicado com sucesso.");
    }

    void Update()
    {
        if (_skyInstance == null) return;

        float speedFrac = 0f;
        bool isBoosting = false;

        if (shipController != null)
        {
            speedFrac = Mathf.Clamp01(shipController.CurrentSpeed / Mathf.Max(1f, shipController.maxSpeed));
            isBoosting = shipController.IsBoosting;
        }

        float targetEffect = isBoosting
            ? Mathf.Lerp(speedFrac, 1f, 0.7f)
            : speedFrac * 0.35f;

        _currentEffect = Mathf.Lerp(_currentEffect, targetEffect, Time.deltaTime * effectSmoothness);

        UpdateMaterialProperties(_currentEffect, isBoosting);
    }

    private void UpdateMaterialProperties(float effectFactor, bool isBoosting)
    {
        if (_skyInstance == null) return;

        float activeDistortion = distortionIntensity * (1f + effectFactor * (boostDistortionMultiplier - 1f));
        float activeSpeed      = orientationSpeed * (1f + effectFactor * (boostRotationMultiplier - 1f));
        Vector3 activeAxis     = orientationAxis.sqrMagnitude > 0.001f ? orientationAxis.normalized : Vector3.up;

        _skyInstance.SetFloat(ExposureID, exposure);
        _skyInstance.SetFloat(RotationID, baseRotation);
        _skyInstance.SetFloat(OrientationSpeedID, activeSpeed);
        _skyInstance.SetVector(OrientationAxisID, activeAxis);
        _skyInstance.SetFloat(DistortionIntensityID, activeDistortion);
        _skyInstance.SetFloat(DistortionSpeedID, distortionSpeed);
        _skyInstance.SetFloat(DistortionScaleID, distortionScale);
    }

    static Material FindSkyboxMat()
    {
#if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("SkyboxMat t:Material");
        foreach (var g in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
        }
#endif
        return null;
    }

    void OnDestroy()
    {
        if (_skyInstance != null) Destroy(_skyInstance);
    }
}
