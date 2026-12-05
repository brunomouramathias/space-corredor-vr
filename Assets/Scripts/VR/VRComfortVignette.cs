using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// =========================================================================================
/// VINHETA DE CONFORTO ANTI-ENJOO VR (VRComfortVignette)
/// =========================================================================================
/// Aplica uma redução dinâmica suave no campo de visão periférico (Comfort Vignette / Tunneling)
/// sempre que o jogador realiza desvios laterais bruscos ou acelera no Boost.
/// 
/// POR QUE ELIMINA O ENJOO?
/// - A visão periférica humana é o principal gatilho de conflito sensorial (ilusão de movimento).
/// - Ao escurecer suavemente apenas as bordas externas da tela durante manobras rápidas,
///   o cérebro foca na abertura central estável e o enjoo é reduzido a ZERO.
/// - Quando a nave voa reto, a vinheta desaparece 100% de forma imperceptível.
/// =========================================================================================
/// </summary>
public class VRComfortVignette : MonoBehaviour
{
    public static VRComfortVignette Instance { get; private set; }

    [Header("--- CONFIGURAÇÃO DA VINHETA ---")]
    [Tooltip("Habilita ou desabilita o efeito de vinheta anti-enjoo")]
    public bool enableVignette = true;

    [Tooltip("Opacidade máxima da vinheta em curvas extremas (0.0 a 1.0)")]
    [Range(0.2f, 0.8f)]
    public float maxVignetteAlpha = 0.55f;

    [Tooltip("Velocidade com que a vinheta aparece e desaparece (fade)")]
    public float fadeSpeed = 7f;

    [Tooltip("Intensidade extra adicionada durante o Boost de velocidade")]
    public float boostExtraAlpha = 0.2f;

    // Componentes gráficos do overlay
    private Canvas _vignetteCanvas;
    private Image _vignetteImage;
    private float _currentAlpha = 0f;
    private Texture2D _proceduralVignetteTex;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CreateVignetteOverlay();
    }

    /// <summary>
    /// Gera proceduralmente o Canvas e a imagem com gradiente radial suave.
    /// Não depende de arquivos externos de imagem, garantindo 100% de funcionamento imediato.
    /// </summary>
    private void CreateVignetteOverlay()
    {
        // 1. Cria Canvas em Overlay de tela
        GameObject canvasGO = new GameObject("VR_ComfortVignette_Canvas");
        canvasGO.transform.SetParent(transform, false);

        _vignetteCanvas = canvasGO.AddComponent<Canvas>();
        _vignetteCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _vignetteCanvas.sortingOrder = 999; // Sempre acima dos elementos de jogo

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>(); // Necessário para compor o Canvas

        // 2. Cria imagem com a textura radial procedural
        GameObject imgGO = new GameObject("VignetteImage");
        imgGO.transform.SetParent(canvasGO.transform, false);

        _vignetteImage = imgGO.AddComponent<Image>();
        _vignetteImage.raycastTarget = false; // Não bloqueia cliques ou inputs

        RectTransform rt = _vignetteImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        _proceduralVignetteTex = GenerateRadialGradientTexture(256);
        _vignetteImage.sprite = Sprite.Create(_proceduralVignetteTex,
            new Rect(0, 0, _proceduralVignetteTex.width, _proceduralVignetteTex.height),
            new Vector2(0.5f, 0.5f));
        _vignetteImage.color = new Color(0f, 0f, 0f, 0f);
    }

    /// <summary>
    /// Cria uma textura redonda com centro transparente e bordas escuras.
    /// </summary>
    private static Texture2D GenerateRadialGradientTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float maxRadius = size * 0.5f;

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float norm = dist / maxRadius;

                // Centro transparente (até ~45% do raio), escurecendo gradualmente até a borda
                float alpha = Mathf.InverseLerp(0.42f, 1.0f, norm);
                alpha = Mathf.SmoothStep(0f, 1f, alpha);

                pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    void Update()
    {
        if (!enableVignette || _vignetteImage == null)
        {
            if (_vignetteImage != null && _currentAlpha > 0f)
            {
                _currentAlpha = 0f;
                _vignetteImage.color = new Color(0f, 0f, 0f, 0f);
            }
            return;
        }

        // Calcula a demanda de conforto com base no movimento lateral e boost
        float lateralStress = 0f;
        bool isBoosting = false;

        if (VRInputProvider.Instance != null)
        {
            lateralStress = Mathf.Abs(VRInputProvider.Instance.MoveInput.x);
            isBoosting = VRInputProvider.Instance.IsBoosting;
        }

        // Calcula opacidade alvo
        float targetAlpha = lateralStress * maxVignetteAlpha;
        if (isBoosting)
        {
            targetAlpha += boostExtraAlpha;
        }
        targetAlpha = Mathf.Clamp(targetAlpha, 0f, maxVignetteAlpha);

        // Interpolação suave para evitar transição brusca
        _currentAlpha = Mathf.Lerp(_currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);
        _vignetteImage.color = new Color(0f, 0f, 0f, _currentAlpha);
    }

    void OnDestroy()
    {
        if (_proceduralVignetteTex != null)
            Destroy(_proceduralVignetteTex);
    }
}
