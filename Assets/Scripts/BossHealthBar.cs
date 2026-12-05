using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// =========================================================================================
/// BARRA DE VIDA DOS CHEFES (BossHealthBar)
/// =========================================================================================
/// Criada por código no topo da tela, com o nome do chefe e a vida em porcentagem.
/// Visível apenas durante os confrontos.
/// =========================================================================================
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    private static BossHealthBar _instance;

    private RectTransform _fill;
    private Image _fillImage;
    private TextMeshProUGUI _name, _percent;

    public static BossHealthBar GetOrCreate()
    {
        if (_instance == null) _instance = new GameObject("BossHealthBarCanvas").AddComponent<BossHealthBar>();
        return _instance;
    }

    void Awake() => CreateUI();

    private void CreateUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _name = NewText("NomeDoChefe", transform, 27f, new Vector2(0f, -64f), new Vector2(1000f, 34f));
        _name.color = new Color(1f, 0.55f, 0.5f);

        var back = Box("Fundo", transform, new Vector2(0.5f, 1f), new Vector2(0f, -98f), new Vector2(760f, 28f), new Color(0.16f, 0.01f, 0.02f, 0.9f));
        var outline = back.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.3f, 0.25f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        var area = Box("Area", back.transform, Vector2.zero, Vector2.zero, Vector2.zero, Color.clear);
        area.rectTransform.anchorMax = Vector2.one;
        area.rectTransform.offsetMin = new Vector2(4f, 4f);
        area.rectTransform.offsetMax = new Vector2(-4f, -4f);

        _fillImage = Box("Vida", area.transform, Vector2.zero, Vector2.zero, Vector2.zero, Color.red);
        _fill = _fillImage.rectTransform;
        _fill.anchorMax = Vector2.one;

        _percent = NewText("Percentual", transform, 20f, new Vector2(0f, -98f), new Vector2(200f, 28f));
    }

    private static Image Box(string objectName, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI NewText(string objectName, Transform parent, float size, Vector2 position, Vector2 box)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = position;
        rt.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(0, 0, 0, 230);
        return t;
    }

    public void Show(string bossName, int hp, int maxHp)
    {
        gameObject.SetActive(true);
        _name.text = bossName;
        UpdateHP(hp, maxHp);
    }

    public void UpdateHP(int hp, int maxHp)
    {
        float ratio = maxHp > 0 ? Mathf.Clamp01(hp / (float)maxHp) : 0f;
        _fill.anchorMax = new Vector2(ratio, 1f);
        _fillImage.color = Color.Lerp(new Color(0.85f, 0.04f, 0.06f), new Color(1f, 0.42f, 0.08f), ratio);
        _percent.text = $"{Mathf.CeilToInt(ratio * 100f)}%";
    }

    public void Hide() => gameObject.SetActive(false);

    void LateUpdate()
    {
        var gm = GameManager.Instance;
        if (gm != null && (gm.GameOver || gm.Victory)) Hide();
    }
}
