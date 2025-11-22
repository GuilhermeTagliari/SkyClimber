using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI em jogo")]
    public DistanceCounter distanceCounter;      // Text_Meters (com DistanceCounter)
    public GameObject gameOverPanel;             // GameOverPanel (ATIVO na cena)
    public TextMeshProUGUI gameOverScoreText;    // “Você fez X m”
    public TextMeshProUGUI gameOverBestText;     // “Recorde: Y m”

    [Header("Cenas")]
    public string mainMenuSceneName = "MainMenu";

    [Header("PlayerPrefs")]
    public string bestKey = "BestMeters";

    Animator _gameOverAnim;
    CanvasGroup _gameOverGroup;
    bool _isGameOver;

    // Botões (amarrar por código, à prova de erro)
    Button _btnRestart, _btnMenu, _btnQuit;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        _isGameOver = false;

        if (gameOverPanel)
        {
            _gameOverAnim  = gameOverPanel.GetComponent<Animator>();
            _gameOverGroup = gameOverPanel.GetComponent<CanvasGroup>();
            if (_gameOverAnim) _gameOverAnim.enabled = false;

            if (_gameOverGroup == null) _gameOverGroup = gameOverPanel.AddComponent<CanvasGroup>();
            _gameOverGroup.alpha = 0f;
            _gameOverGroup.interactable = false;
            _gameOverGroup.blocksRaycasts = false;

            if (!gameOverPanel.activeSelf) gameOverPanel.SetActive(true);
        }

        AutoWireButtons();
    }

    void AutoWireButtons()
    {
        if (!gameOverPanel) return;

        _btnRestart = FindButtonChild(gameOverPanel.transform, "BtnReiniciar");
        _btnMenu    = FindButtonChild(gameOverPanel.transform, "BtnMenu");
        _btnQuit    = FindButtonChild(gameOverPanel.transform, "BtnSair");

        if (_btnRestart) { _btnRestart.onClick.RemoveAllListeners(); _btnRestart.onClick.AddListener(() => { Debug.Log("✅ Restart clicado"); Restart(); }); }
        if (_btnMenu)    { _btnMenu.onClick.RemoveAllListeners();    _btnMenu.onClick.AddListener(() => { Debug.Log("✅ Menu clicado");    ToMainMenu(); }); }
        if (_btnQuit)    { _btnQuit.onClick.RemoveAllListeners();    _btnQuit.onClick.AddListener(() => { Debug.Log("✅ Sair clicado");    QuitGame(); }); }
    }

    Button FindButtonChild(Transform root, string childName)
    {
        var t = root.Find(childName);
        if (!t)
        {
            foreach (Transform c in root)
            {
                var r = FindButtonChild(c, childName);
                if (r) return r;
            }
            return null;
        }
        return t.GetComponent<Button>();
    }

    public void OnSuccessfulJump()
    {
        if (_isGameOver) return;
        if (distanceCounter) distanceCounter.AddMeter();
    }
    

    public void GameOver()
    {
        if (_isGameOver) return;
        _isGameOver = true;

        int score = GetCurrentMeters();
        int best  = PlayerPrefs.GetInt(bestKey, 0);
        if (score > best)
        {
            best = score;
            PlayerPrefs.SetInt(bestKey, best);
            PlayerPrefs.Save();
        }

        Debug.Log($"[LB] GameOver, score atual: {score}");
        
        if (gameOverScoreText) gameOverScoreText.text = $"Você fez {score} m";
        if (gameOverBestText)  gameOverBestText.text  = $"Recorde: {best} m";

        if (_gameOverAnim) _gameOverAnim.enabled = false;

        if (_gameOverGroup == null) _gameOverGroup = gameOverPanel.AddComponent<CanvasGroup>();
        _gameOverGroup.alpha = 1f;
        _gameOverGroup.interactable = true;
        _gameOverGroup.blocksRaycasts = true;
    }

    int GetCurrentMeters() => distanceCounter ? distanceCounter.TargetValue : 0;

    // -------- Ações dos botões --------
    public void Restart()
    {
        var idx = SceneManager.GetActiveScene().buildIndex;
        Debug.Log($"[GameManager] Recarregando cena #{idx}...");
        SceneManager.LoadScene(idx);
    }

    public void ToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError($"[GameManager] Cena '{mainMenuSceneName}' não está em File > Build Settings.");
            return;
        }
        Debug.Log($"[GameManager] Carregando '{mainMenuSceneName}'...");
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        Debug.Log("[GameManager] QuitGame chamado");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
