using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Painel de Pause")]
    public GameObject pausePanel;   // painel que será mostrado/ocultado
    public KeyCode pauseKey = KeyCode.Escape; // tecla de pause

    bool _isPaused;

    void Start()
    {
        if (pausePanel) pausePanel.SetActive(false);
        _isPaused = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(pauseKey))
        {
            if (_isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        if (_isPaused) return;
        _isPaused = true;
        if (pausePanel) pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        if (!_isPaused) return;
        _isPaused = false;
        if (pausePanel) pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
