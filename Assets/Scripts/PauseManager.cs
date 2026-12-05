using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sistema de pausa robusto: ESC pausa/despausa.
/// </summary>
public class PauseManager : MonoBehaviour
{
    public GameObject pausePanel;
    public Button     resumeButton;
    public Button     menuButton;

    public static bool IsPaused => _paused;
    private static bool _paused = false;

    void Start()
    {
        _paused = false;
        if (pausePanel   != null) pausePanel.SetActive(false);
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (menuButton   != null) menuButton  .onClick.AddListener(ReturnToMenu);
    }

    void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.GameOver || GameManager.Instance.Victory))
            return;
        // Retomar pelo olhar usa Resume() direto: garante que o painel feche junto
        if (!_paused && pausePanel != null && pausePanel.activeSelf) pausePanel.SetActive(false);

        // Pelo controle: START pausa; pausado, qualquer botão de tiro volta ao jogo
        if (_paused && UniversalInput.GetGamepadFireButtonDown()) { TogglePause(); return; }
        bool playing = GameManager.Instance != null && !GameManager.Instance.WaitingToStart;
        if (UniversalInput.GetKeyDown(KeyCode.Escape) || (playing && UniversalInput.GetJoystickButtonDown(10))) TogglePause();
    }

    void TogglePause()
    {
        _paused = !_paused;
        if (pausePanel != null) pausePanel.SetActive(_paused);
        Time.timeScale       = _paused ? 0f : 1f;
        Cursor.visible       = _paused;
        Cursor.lockState     = _paused ? CursorLockMode.None : CursorLockMode.Confined;
    }

    public static void Resume()
    {
        _paused          = false;
        Time.timeScale   = 1f;
        Cursor.visible   = false;
        Cursor.lockState = CursorLockMode.Confined;
    }

    void ReturnToMenu()
    {
        _paused        = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    void OnDestroy() => _paused = false;
}
