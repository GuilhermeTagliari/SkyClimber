using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Painéis")]
    public GameObject mainMenuPanel;  // painel principal
    public GameObject skinsPanel;     // painel de skins

    [Header("Cena do Jogo")]
    public string gameSceneName = "Jogo";

    void Start()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (skinsPanel != null) skinsPanel.SetActive(false);
    }

    public void PlayGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenSkins()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (skinsPanel != null) skinsPanel.SetActive(true);
    }

    public void CloseSkins()
    {
        if (skinsPanel != null) skinsPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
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
