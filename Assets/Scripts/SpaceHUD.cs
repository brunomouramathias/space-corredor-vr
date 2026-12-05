using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// HUD futurista completo: velocidade, score, vidas, progresso, Game Over e Vitória.
/// </summary>
public class SpaceHUD : MonoBehaviour
{
    [Header("Score & Lives")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI livesText;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI speedText;

    [Header("Progress Bar")]
    public Image progressBar;

    [Header("Flash Messages")]
    public TextMeshProUGUI ringPassLabel;
    public Image           damageFlash;     // Painel vermelho semitransparente de dano

    [Header("Game Over Panel")]
    public GameObject      gameOverPanel;
    public TextMeshProUGUI gameOverTitle;
    public TextMeshProUGUI gameOverScore;
    public TextMeshProUGUI gameOverHigh;
    public Button          retryButton;
    public Button          menuButton;

    [Header("Victory Panel")]
    public GameObject      victoryPanel;
    public TextMeshProUGUI victoryScore;
    public TextMeshProUGUI victoryHigh;
    public Button          victoryRetryButton;
    public Button          victoryMenuButton;

    [Header("Style")]
    public Color boostColor  = new Color(1f, 0.45f, 0f, 1f);
    public Color normalColor = new Color(0f, 0.9f, 1f, 1f);
    public float maxDisplaySpeed = 200f;

    private ShipFlightController _ship;
    private Coroutine _damageRoutine;

    void Start()
    {
        _ship = FindAnyObjectByType<ShipFlightController>();
        EnsureDamageFlash();
        EnsureVictoryPanel();
        if (gameOverPanel  != null) gameOverPanel.SetActive(false);
        if (victoryPanel   != null) victoryPanel.SetActive(false);
        if (ringPassLabel  != null) ringPassLabel.gameObject.SetActive(false);
        if (damageFlash    != null) damageFlash.gameObject.SetActive(false);

        // CRÍTICO: garante GraphicRaycaster em todos os Canvas para toques Android
        MainMenuController.EnsureAllRaycasters();

        // Botões de Game Over — labels em português
        if (retryButton != null)
        {
            retryButton.onClick.AddListener(() =>
            {
                MainMenuController.RetryDirectly = true;
                GameManager.Instance?.RestartScene();
            });
            var lbl = retryButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (lbl != null) lbl.text = "TENTAR NOVAMENTE";
        }
        if (menuButton != null)
        {
            menuButton.onClick.AddListener(() =>
            {
                MainMenuController.RetryDirectly = false;
                GameManager.Instance?.GoToMenu();
            });
            var lbl = menuButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (lbl != null) lbl.text = "PÁGINA INICIAL";
        }

        // Botões de Vitória
        if (victoryRetryButton != null)
        {
            victoryRetryButton.onClick.AddListener(() => { MainMenuController.RetryDirectly = true; GameManager.Instance?.RestartScene(); });
            var lbl = victoryRetryButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null) lbl.text = "JOGAR DE NOVO";
        }
        if (victoryMenuButton != null)
        {
            victoryMenuButton.onClick.AddListener(() => { MainMenuController.RetryDirectly = false; GameManager.Instance?.GoToMenu(); });
            var lbl = victoryMenuButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null) lbl.text = "PÁGINA INICIAL";
        }
    }

    // ── Elementos que a cena não tinha ────────────────────────────

    /// <summary>Cria a moldura vermelha que pisca quando a nave leva dano.</summary>
    private void EnsureDamageFlash()
    {
        if (damageFlash != null) return;
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        var go = new GameObject("DamageFlash", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.rootCanvas.transform, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        damageFlash = go.AddComponent<Image>();
        damageFlash.sprite = Sprite.Create(VignetteTexture(128), new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
        damageFlash.color = new Color(1f, 0.05f, 0.03f, 0f);
        damageFlash.raycastTarget = false;
        go.SetActive(false);
    }

    private static Texture2D VignetteTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2((x - half) / half, (y - half) / half).magnitude;
                float edge = Mathf.Clamp01((d - 0.35f) / 0.75f);
                float alpha = 0.16f + 0.84f * edge * edge;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>A cena não tem painel de vitória: monta um a partir do painel de fim de jogo.</summary>
    private void EnsureVictoryPanel()
    {
        if (victoryPanel != null || gameOverPanel == null) return;
        victoryPanel = Instantiate(gameOverPanel, gameOverPanel.transform.parent);
        victoryPanel.name = "VictoryPanel";

        victoryScore       = Twin(gameOverScore);
        victoryHigh        = Twin(gameOverHigh);
        victoryRetryButton = Twin(retryButton);
        victoryMenuButton  = Twin(menuButton);

        var title = Twin(gameOverTitle);
        if (title != null) { title.text = "<b>MISSÃO CUMPRIDA!</b>"; title.color = new Color(1f, 0.84f, 0.2f); }

        if (victoryScore != null && victoryScore.transform.parent != victoryPanel.transform)
        {
            var box = victoryScore.transform.parent.GetComponent<Image>();
            if (box != null) box.color = new Color(0.02f, 0.15f, 0.2f, 0.96f);
        }
        foreach (var img in victoryPanel.GetComponentsInChildren<Image>(true))
            if (img.name == "Separator") img.color = new Color(1f, 0.84f, 0.2f, 0.8f);
    }

    /// <summary>Acha, dentro do painel de vitória clonado, o componente equivalente ao original.</summary>
    private T Twin<T>(T original) where T : Component
    {
        if (original == null) return null;
        var path = new System.Collections.Generic.List<int>();
        Transform t = original.transform;
        while (t != null && t != gameOverPanel.transform) { path.Add(t.GetSiblingIndex()); t = t.parent; }
        if (t == null) return null;
        Transform copy = victoryPanel.transform;
        for (int i = path.Count - 1; i >= 0; i--) copy = copy.GetChild(path[i]);
        return copy.GetComponent<T>();
    }

    void Update()
    {
        if ((gameOverPanel != null && gameOverPanel.activeInHierarchy) ||
            (victoryPanel != null && victoryPanel.activeInHierarchy))
        {
            // Navegação e seleção com o controle Bluetooth (Analógico/D-Pad para alternar entre Tentar Novamente e Menu)
            var nav = GetComponent<VRMenuNavigator>();
            if (nav != null)
            {
                nav.UpdateNavigation();
            }

            if (UniversalInput.GetKeyDown(KeyCode.Escape))
            {
                MainMenuController.RetryDirectly = false;
                GameManager.Instance?.GoToMenu();
                return;
            }

            // Fallback robusto para toque Android e clique do mouse
            if (UniversalInput.TryGetTapDown(out Vector2 tapPos))
            {
                if (gameOverPanel != null && gameOverPanel.activeInHierarchy)
                {
                    if (retryButton != null && RectTransformUtility.RectangleContainsScreenPoint(retryButton.GetComponent<RectTransform>(), tapPos, null))
                    {
                        MainMenuController.RetryDirectly = true;
                        GameManager.Instance?.RestartScene();
                        return;
                    }
                    if (menuButton != null && RectTransformUtility.RectangleContainsScreenPoint(menuButton.GetComponent<RectTransform>(), tapPos, null))
                    {
                        MainMenuController.RetryDirectly = false;
                        GameManager.Instance?.GoToMenu();
                        return;
                    }
                }

                if (victoryPanel != null && victoryPanel.activeInHierarchy)
                {
                    if (victoryRetryButton != null && RectTransformUtility.RectangleContainsScreenPoint(victoryRetryButton.GetComponent<RectTransform>(), tapPos, null))
                    {
                        MainMenuController.RetryDirectly = true;
                        GameManager.Instance?.RestartScene();
                        return;
                    }
                    if (victoryMenuButton != null && RectTransformUtility.RectangleContainsScreenPoint(victoryMenuButton.GetComponent<RectTransform>(), tapPos, null))
                    {
                        MainMenuController.RetryDirectly = false;
                        GameManager.Instance?.GoToMenu();
                        return;
                    }
                }
            }
        }
    }

    // ── Update callbacks ──────────────────────────────────────────

    public void RefreshAll(int score, int lives, float progress, float speed, int maxLives)
    {
        UpdateScore(score);
        UpdateLives(lives, maxLives);
        UpdateProgress(progress);
        UpdateSpeed(speed);
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null) scoreText.text = $"<size=10>SCORE</size>\n{score:D6}";
    }

    public void UpdateLives(int lives, int maxLives = 3)
    {
        if (livesText == null) return;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < maxLives; i++)
            sb.Append(i < lives ? "<color=#FF3355>♥</color> " : "<color=#333333>♥</color> ");
        livesText.text = sb.ToString().TrimEnd();
    }

    public void UpdateProgress(float progress)
    {
        float pct = progress * 100f;
        if (progressText != null) progressText.text = $"{pct:F0}%";
        if (progressBar  != null) progressBar.fillAmount = progress;
    }

    public void UpdateSpeed(float speed)
    {
        if (speedText != null) speedText.text = $"{speed * 10f:F0} <size=10>km/s</size>";
    }

    // ── Flash Events ─────────────────────────────────────────────

    public void FlashDamage()
    {
        if (damageFlash == null) return;
        if (_damageRoutine != null) StopCoroutine(_damageRoutine);
        _damageRoutine = StartCoroutine(DamageRoutine());
    }

    IEnumerator DamageRoutine()
    {
        damageFlash.gameObject.SetActive(true);
        var c = damageFlash.color;
        float t = 0f;
        const float duration = 0.7f;
        while (t < duration)
        {
            c.a = Mathf.Lerp(0.85f, 0f, t / duration);
            damageFlash.color = c;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        damageFlash.gameObject.SetActive(false);
    }

    public void FlashRingPass(int bonus)
    {
        if (ringPassLabel == null) return;
        StopCoroutine("RingPassRoutine");
        StartCoroutine(RingPassRoutine(bonus));
    }

    IEnumerator RingPassRoutine(int bonus)
    {
        ringPassLabel.gameObject.SetActive(true);
        ringPassLabel.text = $"<color=#FFB300>RING PASS  +{bonus}</color>";
        float t = 0f;
        while (t < 1.8f)
        {
            t += Time.deltaTime;
            float alpha = t < 1.4f ? 1f : Mathf.Lerp(1f, 0f, (t - 1.4f) / 0.4f);
            ringPassLabel.color = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }
        ringPassLabel.gameObject.SetActive(false);
    }

    // ── Game Over ────────────────────────────────────────────────

    public void ShowGameOver(int score, int highScore)
    {
        if (gameOverPanel == null) return;
        MainMenuController.EnsureAllRaycasters();
        gameOverPanel.SetActive(true);
        if (gameOverTitle != null) gameOverTitle.text = "FIM DE JOGO";
        if (gameOverScore != null) gameOverScore.text = $"PONTUAÇÃO\n<size=36>{score:D6}</size>";
        if (gameOverHigh  != null) gameOverHigh.text  = $"RECORDE\n<size=28>{highScore:D6}</size>";

        // Configura navegador do menu de Game Over para controle Bluetooth
        var nav = GetComponent<VRMenuNavigator>();
        if (nav == null) nav = gameObject.AddComponent<VRMenuNavigator>();
        nav.SetButtons(retryButton, menuButton);
    }

    public void ShowVictory(int score, int highScore)
    {
        if (victoryPanel == null) return;
        MainMenuController.EnsureAllRaycasters();
        victoryPanel.SetActive(true);
        int kills = GameManager.Instance != null ? GameManager.Instance.Kills : 0;
        if (victoryScore != null) victoryScore.text = $"PONTUAÇÃO FINAL\n<size=36>{score:D6}</size>";
        if (victoryHigh  != null) victoryHigh.text  = $"RECORDE\n<size=28>{highScore:D6}</size>\n<size=18>NAVES ABATIDAS: {kills}</size>";

        // Configura navegador do menu de Vitória para controle Bluetooth
        var nav = GetComponent<VRMenuNavigator>();
        if (nav == null) nav = gameObject.AddComponent<VRMenuNavigator>();
        nav.SetButtons(victoryRetryButton, victoryMenuButton);
    }
}
