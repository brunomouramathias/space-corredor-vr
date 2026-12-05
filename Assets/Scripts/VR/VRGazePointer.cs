using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// =========================================================================================
/// MIRA DE OLHAR PARA OS ÓCULOS CARDBOARD (VRGazePointer)
/// =========================================================================================
/// Nos menus em modo óculos, um ponteiro segue o movimento da cabeça. Parar sobre um botão por
/// 1 segundo (o anel enche) aciona o botão. O botão do óculos (toque na tela) aciona na hora.
/// "Sair" e "Modo" ficam de fora para não serem acionados sem querer.
/// =========================================================================================
/// </summary>
public class VRGazePointer : MonoBehaviour
{
    public float dwellTime = 1f;

    private Canvas _canvas;
    private RectTransform _cursor;
    private Image _fill;
    private Button _current, _used;
    private Button[] _buttons = new Button[0];
    private float _dwell, _scan, _openTime = -1f;

#if UNITY_EDITOR
    public static Button debugLook;      // testes no editor: finge que o jogador olha para este botão
#endif

    private static bool MenuOpen
    {
        get
        {
            var gm = GameManager.Instance;
            return gm != null && (gm.WaitingToStart || gm.GameOver || gm.Victory || PauseManager.IsPaused);
        }
    }

    void Update()
    {
        var view = VRCockpitView.Instance;
        var input = VRInputProvider.Instance;
        bool active = view != null && view.renderStereo && input != null && MenuOpen;

        if (!active)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            _openTime = -1f; _current = _used = null; _dwell = 0f;
            return;
        }

        if (_canvas == null) Build();
        _canvas.gameObject.SetActive(true);
        if (_openTime < 0f) _openTime = Time.unscaledTime;

        Vector3 e = input.HeadRotation.eulerAngles;
        float x = Mathf.Clamp(Mathf.DeltaAngle(0f, e.y) / Mathf.Max(1f, input.maxYawDegrees), -1f, 1f);
        float y = Mathf.Clamp(-Mathf.DeltaAngle(0f, e.x) / Mathf.Max(1f, input.maxPitchDegrees), -1f, 1f);
        _cursor.anchorMin = _cursor.anchorMax = new Vector2(0.5f + x * 0.45f, 0.5f + y * 0.45f);

#if UNITY_EDITOR
        if (debugLook != null && debugLook.isActiveAndEnabled) _cursor.position = ((RectTransform)debugLook.transform).TransformPoint(((RectTransform)debugLook.transform).rect.center);
#endif
        _scan -= Time.unscaledDeltaTime;
        if (_scan <= 0f) { _scan = 0.25f; _buttons = FindObjectsByType<Button>(FindObjectsSortMode.None); }

        Vector2 point = RectTransformUtility.WorldToScreenPoint(CameraOf(_canvas), _cursor.position);
        Button hit = null;
        foreach (var b in _buttons)
        {
            if (b == null || !b.isActiveAndEnabled || !b.interactable) continue;
            if (b.name.Contains("Modo") || b.name.Contains("Sair")) continue;
            var canvas = b.GetComponentInParent<Canvas>();
            if (canvas != null && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform, point, CameraOf(canvas.rootCanvas)))
            {
                hit = b;
                break;
            }
        }

        if (hit != _current) { _current = hit; _dwell = 0f; }
        if (hit != _used) _used = null;                 // só repete depois de desviar o olhar

        if (hit != null)
        {
            foreach (var nav in FindObjectsByType<VRMenuNavigator>(FindObjectsSortMode.None)) nav.Select(hit);
        }

        bool ready = Time.unscaledTime - _openTime > 0.8f;
        if (hit != null && hit != _used && ready)
        {
            _dwell += Time.unscaledDeltaTime;
            bool tapped = Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
            if (_dwell >= dwellTime || tapped)
            {
                _used = hit;
                _dwell = 0f;
                Debug.Log($"[VRGaze] Botão acionado pelo olhar: {hit.name}");
                CombatAudio.Bonus();
                hit.onClick.Invoke();
            }
        }
        _fill.fillAmount = Mathf.Clamp01(_dwell / dwellTime);
    }

    private static Camera CameraOf(Canvas c) => c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;

    private void Build()
    {
        var go = new GameObject("GazeCanvas", typeof(Canvas));
        _canvas = go.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;     // o StereoUIManager leva para os dois olhos
        _canvas.sortingOrder = 500;

        Sprite ring = RingSprite(0.62f);
        _cursor = NewImage("Anel", go.transform, ring, new Color(1f, 1f, 1f, 0.45f), 54f).rectTransform;
        _fill = NewImage("Carga", _cursor, ring, new Color(0.2f, 1f, 0.45f, 1f), 54f);
        _fill.type = Image.Type.Filled;
        _fill.fillMethod = Image.FillMethod.Radial360;
        _fill.fillOrigin = (int)Image.Origin360.Top;
        NewImage("Ponto", _cursor, RingSprite(0f), Color.white, 10f);
        StereoUIManager.Instance?.Configure(true, VRCockpitView.Instance.leftEyeCamera);
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, float size)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(parent, false);
        img.rectTransform.sizeDelta = new Vector2(size, size);
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Sprite RingSprite(float inner)
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                float a = Mathf.Clamp01((1f - d) * 20f) * (inner > 0f ? Mathf.Clamp01((d - inner) * 20f) : 1f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }
}
