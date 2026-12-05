using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interface das fases, criada por código: aviso de setor/chefe, mapa do túnel no topo
/// (com os 3 chefes marcados) e mensagens rápidas durante o combate.
/// </summary>
public class PhaseHud : MonoBehaviour
{
    public static PhaseHud Instance { get; private set; }

    private const float StripWidth = 640f;

    private Canvas _canvas;
    private CanvasGroup _banner;
    private TextMeshProUGUI _title, _subtitle, _tip, _popup, _stripLabel;
    private RectTransform _strip, _marker;
    private Image[] _fills, _bossMarks;
    private float _bannerTime, _bannerDuration, _popupTime, _popupDuration;
    private Color _popupColor = Color.white;
    private string _lastLabel;

    public static PhaseHud GetOrCreate()
    {
        if (Instance == null) new GameObject("PhaseHud").AddComponent<PhaseHud>();
        return Instance;
    }

    void Awake()
    {
        Instance = this;
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 9;                    // abaixo do HUD: pausa e fim de jogo ficam por cima
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        BuildStrip();
        BuildBanner();
        _popup = Label(transform, "Mensagem", 32f, new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(1400f, 60f));
        _popup.gameObject.SetActive(false);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    // ─── Construção ──────────────────────────────────────────────────────────
    private void BuildStrip()
    {
        _strip = NewRect(transform, "MapaDoTunel", new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(StripWidth, 10f));
        var phases = PhaseDirector.Phases;
        float total = phases[phases.Length - 1].end;
        _fills = new Image[phases.Length];
        _bossMarks = new Image[phases.Length];

        float start = 0f;
        for (int i = 0; i < phases.Length; i++)
        {
            float x = start / total * StripWidth;
            float w = (phases[i].end - start) / total * StripWidth - 4f;
            Color c = phases[i].color;
            Box(_strip, "Setor" + i, x, w, new Color(c.r, c.g, c.b, 0.25f));
            _fills[i] = Box(_strip, "Avanco" + i, x, 0f, new Color(c.r, c.g, c.b, 0.95f));
            _fills[i].rectTransform.sizeDelta = new Vector2(0f, 10f);
            start = phases[i].end;
        }

        for (int i = 0; i < phases.Length; i++)
        {
            if (phases[i].boss == PhaseDirector.BossKind.None) continue;
            float size = phases[i].boss == PhaseDirector.BossKind.Dreadnought ? 22f : 16f;
            var mark = NewRect(_strip, "Chefe" + i, new Vector2(0f, 0.5f), new Vector2(phases[i].end / total * StripWidth - 2f, 0f), new Vector2(size, size));
            mark.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _bossMarks[i] = mark.gameObject.AddComponent<Image>();
            _bossMarks[i].raycastTarget = false;
        }

        _marker = NewRect(_strip, "Nave", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 26f));
        var img = _marker.gameObject.AddComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = false;

        _stripLabel = Label(transform, "NomeDoSetor", 21f, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(900f, 30f));
    }

    private static Image Box(RectTransform parent, string name, float x, float width, Color color)
    {
        var rt = NewRect(parent, name, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(width, 10f));
        rt.pivot = new Vector2(0f, 0.5f);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private void BuildBanner()
    {
        var root = NewRect(transform, "Aviso", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        _banner = root.gameObject.AddComponent<CanvasGroup>();
        _banner.blocksRaycasts = false;

        var back = NewRect(root, "Faixa", new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(2600f, 250f));
        var img = back.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0.01f, 0.04f, 0.42f);
        img.raycastTarget = false;

        _title    = Label(root, "Titulo", 74f, new Vector2(0.5f, 0.5f), new Vector2(0f, 276f), new Vector2(1500f, 90f));
        _subtitle = Label(root, "Subtitulo", 40f, new Vector2(0.5f, 0.5f), new Vector2(0f, 204f), new Vector2(1500f, 52f));
        _tip      = Label(root, "Dica", 27f, new Vector2(0.5f, 0.5f), new Vector2(0f, 126f), new Vector2(1500f, 80f));
        _tip.fontStyle = FontStyles.Normal;
        root.gameObject.SetActive(false);
    }

    private static RectTransform NewRect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    private static TextMeshProUGUI Label(Transform parent, string name, float size, Vector2 anchor, Vector2 position, Vector2 box)
    {
        var rt = NewRect(parent, name, anchor, position, box);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        t.color = Color.white;
        t.outlineWidth = 0.18f;
        t.outlineColor = new Color32(0, 0, 0, 220);
        return t;
    }

    // ─── API ─────────────────────────────────────────────────────────────────
    public void ShowBanner(string title, string subtitle, string tip, Color color, float duration)
    {
        _title.text = title;
        _title.color = Color.Lerp(color, Color.white, 0.25f);
        _subtitle.text = subtitle;
        _tip.text = tip;
        _bannerTime = 0f;
        _bannerDuration = duration;
        _banner.gameObject.SetActive(true);
        _banner.alpha = 0f;
    }

    public void ShowPopup(string text, Color color, float duration = 1.6f)
    {
        _popup.text = text;
        _popupColor = color;
        _popupTime = 0f;
        _popupDuration = duration;
        _popup.color = color;
        _popup.gameObject.SetActive(true);
    }

    // ─── Atualização ─────────────────────────────────────────────────────────
    void Update()
    {
        var gm = GameManager.Instance;
        bool visible = gm == null || (!gm.GameOver && !gm.Victory && !gm.WaitingToStart);
        if (_canvas.enabled != visible) _canvas.enabled = visible;
        if (!visible) return;

        float dt = Time.deltaTime;
        if (_banner.gameObject.activeSelf)
        {
            _bannerTime += dt;
            _banner.alpha = Mathf.Min(Mathf.Clamp01(_bannerTime / 0.25f), Mathf.Clamp01((_bannerDuration - _bannerTime) / 0.5f));
            if (_bannerTime >= _bannerDuration) _banner.gameObject.SetActive(false);
        }
        if (_popup.gameObject.activeSelf)
        {
            _popupTime += dt;
            Color c = _popupColor;
            c.a = Mathf.Clamp01((_popupDuration - _popupTime) / 0.4f);
            _popup.color = c;
            _popup.rectTransform.localScale = Vector3.one * (1f + 0.2f * Mathf.Clamp01(1f - _popupTime / 0.18f));
            if (_popupTime >= _popupDuration) _popup.gameObject.SetActive(false);
        }
        UpdateStrip();
    }

    private void UpdateStrip()
    {
        var d = PhaseDirector.Instance;
        if (d == null) return;

        bool boss = d.Boss != null;                     // a barra de vida do chefe usa o mesmo espaço
        if (_strip.gameObject.activeSelf == boss)
        {
            _strip.gameObject.SetActive(!boss);
            _stripLabel.gameObject.SetActive(!boss);
        }
        if (boss) return;

        var phases = PhaseDirector.Phases;
        float total = d.TotalLength, start = 0f;
        for (int i = 0; i < phases.Length; i++)
        {
            float full = (phases[i].end - start) / total * StripWidth - 4f;
            float k = Mathf.InverseLerp(start, phases[i].end, d.Distance);
            _fills[i].rectTransform.sizeDelta = new Vector2(full * k, 10f);
            start = phases[i].end;

            if (_bossMarks[i] == null) continue;
            bool beaten = i < d.Index;
            _bossMarks[i].color = beaten ? new Color(0.35f, 1f, 0.5f) : new Color(1f, 0.18f, 0.15f);
        }
        _marker.anchoredPosition = new Vector2(d.Progress * StripWidth, 0f);

        var p = d.Current;
        string next = p.boss == PhaseDirector.BossKind.None ? "próximo setor" : "chefe";
        string label;
        if (d.BlockadeActive)   label = $"BLOQUEIO DA ENTRADA  -  destrua as naves: restam {d.BlockadeLeft} de {d.BlockadeTotal}";
        else if (d.BossSequence) label = "CHEFE SE APROXIMANDO";
        else                     label = $"FASE {d.Index + 1}/{phases.Length}  -  {p.title}  -  {next} em {Mathf.CeilToInt(p.end - d.Distance)} m";
        if (label != _lastLabel) { _lastLabel = label; _stripLabel.text = label; }
    }
}
