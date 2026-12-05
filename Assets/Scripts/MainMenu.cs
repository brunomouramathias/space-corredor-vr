using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Menu inicial com seleção de dificuldade e animações.
/// Usa Input.GetKey para compatibilidade com qualquer Input Handler.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject mainPanel;
    public GameObject difficultyPanel;

    [Header("Main Panel")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subtitleText;
    public Button          playButton;
    public Button          quitButton;
    public TextMeshProUGUI creditsText;
    public TextMeshProUGUI highScoreText;

    [Header("Difficulty Panel")]
    public Button easyButton;
    public Button normalButton;
    public Button hardButton;
    public Button backButton;
    public TextMeshProUGUI difficultyDesc;

    [Header("Settings")]
    public string gameSceneName  = "SpaceCorridorScene";
    public float  titlePulseSpeed  = 1.2f;
    public float  titlePulseAmt    = 0.05f;
    private float _titleBaseSize;

    void Start()
    {
        if (titleText != null) _titleBaseSize = titleText.fontSize;

        if (playButton != null) playButton.onClick.AddListener(OpenDifficultyPanel);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

        if (easyButton   != null) easyButton  .onClick.AddListener(() => StartGame(GameManager.Difficulty.Easy));
        if (normalButton != null) normalButton .onClick.AddListener(() => StartGame(GameManager.Difficulty.Normal));
        if (hardButton   != null) hardButton   .onClick.AddListener(() => StartGame(GameManager.Difficulty.Hard));
        if (backButton   != null) backButton   .onClick.AddListener(CloseDifficultyPanel);

        if (creditsText  != null)
            creditsText.text = "UTFPR — BCC — Realidade Virtual";
        if (highScoreText != null)
        {
            int hs = PlayerPrefs.GetInt("HighScore", 0);
            highScoreText.text = $"RECORDE: {hs:D6}";
        }

        if (mainPanel       != null) mainPanel.SetActive(true);
        if (difficultyPanel != null) difficultyPanel.SetActive(false);

        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale   = 1f;
    }

    void Update()
    {
        if (titleText != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * titlePulseSpeed) * titlePulseAmt;
            titleText.fontSize = _titleBaseSize * pulse;
        }

        // Atalhos de teclado
        if (UniversalInput.GetKeyDown(KeyCode.Return))        OpenDifficultyPanel();
        if (UniversalInput.GetKeyDown(KeyCode.Escape))        QuitGame();
    }

    void OpenDifficultyPanel()
    {
        if (mainPanel       != null) mainPanel.SetActive(false);
        if (difficultyPanel != null) difficultyPanel.SetActive(true);
    }

    void CloseDifficultyPanel()
    {
        if (mainPanel       != null) mainPanel.SetActive(true);
        if (difficultyPanel != null) difficultyPanel.SetActive(false);
    }

    void StartGame(GameManager.Difficulty diff)
    {
        GameManager.CurrentDifficulty = diff;
        SceneManager.LoadScene(gameSceneName);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
