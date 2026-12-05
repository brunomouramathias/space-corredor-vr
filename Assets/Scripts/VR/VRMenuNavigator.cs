using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// =========================================================================================
/// NAVEGADOR DE MENUS PARA CONTROLE BLUETOOTH & VR (VRMenuNavigator)
/// =========================================================================================
/// Permite navegar por botões de menu e telas de Game Over usando o analógico,
/// o direcional (D-pad) do controle Bluetooth ou as setas do teclado.
/// 
/// CARACTERÍSTICAS:
/// 1. Destaca visualmente o botão selecionado (aumento de escala 1.12x e realce de cor).
/// 2. Debounce temporal (0.22s) para navegação fluida sem pular opções acidentalmente.
/// 3. Confirmação instantânea com qualquer botão de ação do controle (A, X, R1, Gatilho R2)
///    ou tecla Enter/Espaço.
/// =========================================================================================
/// </summary>
public class VRMenuNavigator : MonoBehaviour
{
    [Header("--- BOTÕES GERENCIADOS ---")]
    [Tooltip("Lista de botões navegáveis na ordem de seleção")]
    public List<Button> buttons = new List<Button>();

    [Header("--- ÍNDICE SELECIONADO ---")]
    public int selectedIndex = 0;

    [Header("--- CORES DE DESTAQUE ---")]
    public Color selectedColor = new Color(0f, 0.95f, 1f, 1f); // Ciano neon brilhante
    public Color normalColor   = new Color(1f, 1f, 1f, 0.9f);

    [Header("--- ESCALA ---")]
    public float selectedScale = 1.12f;
    public float normalScale   = 1.0f;

    private float _navCooldown = 0f;
    private float _armTime;                       // evita confirmar com o tiro ainda sendo apertado
    private readonly Dictionary<Button, Vector3> _originalScales = new Dictionary<Button, Vector3>();
    private readonly Dictionary<Button, Color> _originalColors = new Dictionary<Button, Color>();
    private bool _initialized = false;

    void OnEnable()
    {
        InitializeButtons();
        HighlightCurrentSelection();
    }

    void OnDisable()
    {
        ResetAllHighlights();
    }

    /// <summary>
    /// Configura a lista de botões que o navegador controlará.
    /// </summary>
    public void SetButtons(params Button[] btns)
    {
        buttons.Clear();
        if (btns != null)
        {
            foreach (var b in btns)
            {
                if (b != null) buttons.Add(b);
            }
        }
        selectedIndex = 0;
        _armTime = Time.unscaledTime + 0.8f;
        InitializeButtons();
        HighlightCurrentSelection();
    }

    private void InitializeButtons()
    {
        if (buttons == null || buttons.Count == 0) return;

        foreach (var btn in buttons)
        {
            if (btn == null) continue;
            if (!_originalScales.ContainsKey(btn))
            {
                _originalScales[btn] = btn.transform.localScale;
            }

            var img = btn.GetComponent<Image>();
            if (img != null && !_originalColors.ContainsKey(btn))
            {
                _originalColors[btn] = img.color;
            }
        }
        _initialized = true;
    }

    void Update()
    {
        UpdateNavigation();
    }

    /// <summary>
    /// Processa a entrada direcional do controle analógico, D-pad e botões de confirmação.
    /// </summary>
    public void UpdateNavigation()
    {
        if (buttons == null || buttons.Count == 0) return;

        _navCooldown -= Time.unscaledDeltaTime;

        // Leitura direcional: Analógico vertical/horizontal, D-Pad, W/S/A/D e Setas
        float v = UniversalInput.GetAxisRaw("Vertical");
        float h = UniversalInput.GetAxisRaw("Horizontal");

        // Teclado / D-Pad direcional adicional
        if (UniversalInput.GetKeyDown(KeyCode.DownArrow)  || UniversalInput.GetKeyDown(KeyCode.S)) v = -1f;
        if (UniversalInput.GetKeyDown(KeyCode.UpArrow)    || UniversalInput.GetKeyDown(KeyCode.W)) v = 1f;
        if (UniversalInput.GetKeyDown(KeyCode.RightArrow) || UniversalInput.GetKeyDown(KeyCode.D)) h = 1f;
        if (UniversalInput.GetKeyDown(KeyCode.LeftArrow)  || UniversalInput.GetKeyDown(KeyCode.A)) h = -1f;

        float dir = 0f;
        if (Mathf.Abs(v) > 0.45f) dir = -Mathf.Sign(v); // Baixo avança, Cima recua
        else if (Mathf.Abs(h) > 0.45f) dir = Mathf.Sign(h); // Direita avança, Esquerda recua

        // Mudar de botão com cooldown de debounce confortável
        if (dir != 0f && _navCooldown <= 0f)
        {
            _navCooldown = 0.22f;
            if (dir > 0f)
            {
                selectedIndex = (selectedIndex + 1) % buttons.Count;
            }
            else
            {
                selectedIndex--;
                if (selectedIndex < 0) selectedIndex = buttons.Count - 1;
            }
            HighlightCurrentSelection();
        }

        // CONFIRMAÇÃO: qualquer botão de ação do controle Bluetooth (A, X, R1, Gatilho R2) ou Enter/Espaço.
        // Usa apenas versões "Down" (pressionado neste frame) para o botão segurado não
        // disparar o mesmo botão do menu a cada frame.
        bool confirmPressed = UniversalInput.GetGamepadFireButtonDown()
                           || UniversalInput.GetAnyJoystickButtonDown()
                           || UniversalInput.GetKeyDown(KeyCode.Return)
                           || UniversalInput.GetKeyDown(KeyCode.Space);

        if (confirmPressed && Time.unscaledTime >= _armTime && selectedIndex >= 0 && selectedIndex < buttons.Count)
        {
            Button current = buttons[selectedIndex];
            if (current != null && current.gameObject.activeInHierarchy && current.interactable)
            {
                Debug.Log($"[VRMenuNavigator] Botão ativado via controle: {current.name}");
                current.onClick.Invoke();
            }
        }
    }

    /// <summary>Marca o botão para o qual o jogador está olhando.</summary>
    public void Select(Button button)
    {
        int i = buttons.IndexOf(button);
        if (i < 0 || i == selectedIndex) return;
        selectedIndex = i;
        HighlightCurrentSelection();
    }

    private void HighlightCurrentSelection()
    {
        if (!_initialized) InitializeButtons();

        for (int i = 0; i < buttons.Count; i++)
        {
            Button btn = buttons[i];
            if (btn == null) continue;

            bool isSelected = (i == selectedIndex);
            Vector3 baseScale = _originalScales.ContainsKey(btn) ? _originalScales[btn] : Vector3.one;

            btn.transform.localScale = isSelected ? baseScale * selectedScale : baseScale * normalScale;

            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                Color baseCol = _originalColors.ContainsKey(btn) ? _originalColors[btn] : normalColor;
                img.color = isSelected ? selectedColor : baseCol;
            }
        }
    }

    private void ResetAllHighlights()
    {
        foreach (var btn in buttons)
        {
            if (btn == null) continue;
            if (_originalScales.ContainsKey(btn))
                btn.transform.localScale = _originalScales[btn];
            var img = btn.GetComponent<Image>();
            if (img != null && _originalColors.ContainsKey(btn))
                img.color = _originalColors[btn];
        }
    }
}
