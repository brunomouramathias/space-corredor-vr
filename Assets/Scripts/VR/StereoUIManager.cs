using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// =========================================================================================
/// GERENCIADOR DE UI ESTEREOSCÓPICA PARA ÓCULOS GOOGLE CARDBOARD (StereoUIManager)
/// =========================================================================================
/// Em modo estéreo (Side-by-Side para óculos Cardboard), a tela do celular é dividida em
/// duas metades (olho esquerdo / olho direito). Um Canvas em Screen Space Overlay aparece
/// UMA ÚNICA VEZ atravessando as duas metades — o jogador veria metade do menu em cada olho.
///
/// A SOLUÇÃO: cada Canvas de Overlay é primeiro ajustado à tela de um olho (Screen Space -
/// Camera) e em seguida vira World Space, travado à frente da cabeça. Um canvas em Screen
/// Space - Camera só é desenhado pela própria câmera; em World Space os DOIS olhos o veem.
///
/// Quando o modo estéreo é desligado, restaura todos os canvases para Overlay.
/// Também re-escaneia a cena periodicamente para capturar canvases criados em runtime
/// (vinheta de conforto, barra de vida do boss, etc).
/// =========================================================================================
/// </summary>
[DefaultExecutionOrder(10000)]
public class StereoUIManager : MonoBehaviour
{
    public static StereoUIManager Instance { get; private set; }

    private struct Pose
    {
        public RenderMode mode;
        public Camera     camera;
        public Vector3    localPosition;
        public Quaternion localRotation;
    }

    private const float UiDistance = 2f;     // metros à frente dos olhos

    private readonly Dictionary<Canvas, Pose> _converted = new Dictionary<Canvas, Pose>();
    private Camera  _uiCamera;
    private bool    _stereo;
    private float   _rescanTimer;
    private Vector2 _screen;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Ativa/desativa a conversão de UI para estéreo.
    /// Em modo estéreo, 'uiCamera' é a câmera do olho esquerdo; em mono passe null.
    /// </summary>
    public void Configure(bool stereo, Camera uiCamera)
    {
        if (!stereo || uiCamera != _uiCamera) RestoreAll();
        _stereo = stereo && uiCamera != null;
        _uiCamera = uiCamera;
        _screen = new Vector2(Screen.width, Screen.height);
        if (_stereo) ConvertNew();
    }

    void LateUpdate()
    {
        if (!_stereo || _uiCamera == null) return;

        // A tela mudou de tamanho (ex.: celular girando na abertura): recalcula o encaixe
        if (_screen.x != Screen.width || _screen.y != Screen.height)
        {
            RestoreAll();
            _screen = new Vector2(Screen.width, Screen.height);
            _rescanTimer = 0.1f;
        }

        // Re-escaneia periodicamente: canvases podem ser criados em runtime (vinheta, boss bar...)
        _rescanTimer -= Time.unscaledDeltaTime;
        if (_rescanTimer <= 0f)
        {
            _rescanTimer = 0.25f;
            ConvertNew();
        }

        Transform eye = _uiCamera.transform;
        foreach (var pair in _converted)
        {
            if (pair.Key == null) continue;
            pair.Key.transform.SetPositionAndRotation(eye.TransformPoint(pair.Value.localPosition),
                                                      eye.rotation * pair.Value.localRotation);
        }
    }

    private void ConvertNew()
    {
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
            var pose = new Pose { mode = canvas.renderMode, camera = canvas.worldCamera };

            canvas.renderMode    = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera   = _uiCamera;
            canvas.planeDistance = UiDistance;
            Canvas.ForceUpdateCanvases();

            Transform eye = _uiCamera.transform;
            Vector3 local = eye.InverseTransformPoint(canvas.transform.position);
            // Centraliza entre os dois olhos
            var view = VRCockpitView.Instance;
            if (view != null && view.rightEyeCamera != null)
                local.x += eye.InverseTransformPoint(view.rightEyeCamera.transform.position).x * 0.5f;
            pose.localPosition = local;
            pose.localRotation = Quaternion.Inverse(eye.rotation) * canvas.transform.rotation;

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _uiCamera;
            _converted[canvas] = pose;
        }
    }

    private void RestoreAll()
    {
        foreach (var pair in _converted)
        {
            if (pair.Key == null) continue;
            pair.Key.renderMode  = pair.Value.mode;
            pair.Key.worldCamera = pair.Value.camera;
        }
        _converted.Clear();
    }
}
