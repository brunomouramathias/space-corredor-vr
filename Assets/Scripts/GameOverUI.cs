using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Painel de Game Over em português.
/// Conecte este script a um GameObject vazio dentro do HUD_Canvas.
/// Exponha: gameOverPanel, titleText, scoreText, highScoreText, retryButton, menuButton.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [Header("Painel")]
    public GameObject      gameOverPanel;

    [Header("Textos")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI highScoreText;

    [Header("Botões")]
    public Button retryButton;
    public Button menuButton;

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (retryButton != null)
            retryButton.onClick.AddListener(TentarNovamente);

        if (menuButton != null)
            menuButton.onClick.AddListener(IrParaMenu);
    }

    public void MostrarGameOver(int pontuacao, int recorde)
    {
        if (gameOverPanel == null) return;
        gameOverPanel.SetActive(true);

        if (titleText     != null) titleText.text     = "FIM DE JOGO";
        if (scoreText     != null) scoreText.text     = $"PONTUAÇÃO\n<size=40>{pontuacao:D6}</size>";
        if (highScoreText != null) highScoreText.text = $"RECORDE\n<size=30>{recorde:D6}</size>";
    }

    void TentarNovamente()
    {
        Time.timeScale   = 1f;
        Cursor.visible   = false;
        Cursor.lockState = CursorLockMode.Confined;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void IrParaMenu()
    {
        Time.timeScale = 1f;
        // Recarrega a mesma cena — o MainMenuController vai exibir o menu inicial
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
