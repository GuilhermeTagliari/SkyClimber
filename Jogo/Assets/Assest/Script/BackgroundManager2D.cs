using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
public class BackgroundManager2D : MonoBehaviour
{
    public static System.Action<int, BackgroundThemeSO> OnThemeChanged;
    public static BackgroundThemeSO CurrentTheme { get; private set; }

    [System.Serializable]
    public class Stage
    {
        [Min(0)] public int metersThreshold = 0;
        public BackgroundThemeSO theme;
    }

    [Header("Distância (opcional)")]
    public DistanceCounter distanceCounter;
    public int previewMeters = 0;

    [Header("Fases")]
    public List<Stage> stages = new();

    [Header("Transição (crossfade simples entre temas)")]
    [Min(0.05f)] public float transitionDuration = 1.0f;
    public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [Range(0f, 1f)] public float globalOpacity = 1f;

    [Header("Câmera/Âncora")]
    public Camera targetCam;
    public bool anchorToCamera = true;
    public float backgroundZ = 0f;        // z do quad (sprites do jogo normalmente estão em z=0)
    public bool persistUntilSceneLoads = false;
    public int releaseOnSceneIndex = -1;

    [Header("Quad de Fundo")]
    [Tooltip("Arraste aqui o objeto que tem MeshFilter (Quad) + MeshRenderer.")]
    public GameObject quadObject;
    [Tooltip("1.0 = sem zoom. >1 dá leve overscan (ex.: 1.05 cobre bordas em 4:3, 21:9 etc).")]
    [Range(1f, 1.2f)] public float overscan = 1.0f;
    public bool autoFitToViewport = true;

    // internos
    MeshRenderer _quadMR;
    int _currentStageIndex = -1;
    BackgroundThemeSO _currentTheme;
    Coroutine _xfadeCo;
    bool _isTransitioning;
    float _lastSize, _lastAspect;

    void Awake()
    {
        if (!targetCam) targetCam = Camera.main;

        if (!quadObject)
        {
            // cria um Quad vazio se não existir
            quadObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quadObject.name = "Background Quad";
            quadObject.transform.SetParent(transform, false);
            var col = quadObject.GetComponent<Collider>();
            if (col) Destroy(col); // não precisamos de collider
        }

        _quadMR = quadObject.GetComponent<MeshRenderer>();
        if (!_quadMR) _quadMR = quadObject.AddComponent<MeshRenderer>();

        if (persistUntilSceneLoads)
        {
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }

    void OnDestroy()
    {
        if (persistUntilSceneLoads)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        targetCam = Camera.main;
        ForceReevaluate();
        FitQuadIfNeeded();
        if (releaseOnSceneIndex >= 0 && s.buildIndex == releaseOnSceneIndex)
            Destroy(gameObject);
    }

    void Start()
    {
        if (!targetCam) targetCam = Camera.main;
        SortStages();

        // Tema inicial
        if (stages.Count > 0)
        {
            int idx = GetStageIndexForMeters(GetMeters());
            if (idx >= 0 && stages[idx].theme)
            {
                _currentStageIndex = idx;
                _currentTheme = stages[idx].theme;
                ApplyThemeInstant(_currentTheme, 1f);
            }
        }

        FitQuadIfNeeded();
    }

    void Update()
    {
        if (!targetCam) targetCam = Camera.main;

        // Segue a câmera no XY (mantém Z configurado)
        if (anchorToCamera && targetCam && quadObject)
        {
            Vector3 cp = targetCam.transform.position;
            quadObject.transform.position = new Vector3(cp.x, cp.y, backgroundZ);
        }

        // Refit quando a câmera muda de tamanho/aspect
        if (autoFitToViewport && targetCam)
        {
            if (Mathf.Abs(_lastSize - targetCam.orthographicSize) > 0.0001f ||
                Mathf.Abs(_lastAspect - targetCam.aspect) > 0.0001f)
            {
                FitQuadIfNeeded();
            }
        }

        // Troca de tema por distância
        if (!_isTransitioning && stages.Count > 0)
        {
            int idx = GetStageIndexForMeters(GetMeters());
            if (_currentStageIndex < 0 && idx >= 0 && stages[idx].theme)
            {
                _currentStageIndex = idx;
                _currentTheme = stages[idx].theme;
                ApplyThemeInstant(_currentTheme, 1f);
            }
            else if (idx != _currentStageIndex && idx >= 0 && stages[idx].theme)
            {
                _currentStageIndex = idx;
                TransitionTo(stages[idx].theme);
            }
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        SortStages();
        if (!targetCam) targetCam = Camera.main;
        if (!Application.isPlaying) FitQuadIfNeeded();
    }
#endif

    // ===== Core =====
    void SortStages() => stages.Sort((a, b) => a.metersThreshold.CompareTo(b.metersThreshold));

    int GetMeters()
    {
        if (distanceCounter != null)
        {
            try
            {
                var p = distanceCounter.GetType().GetProperty("CurrentMeters");
                if (p != null && p.PropertyType == typeof(int))
                    return (int)p.GetValue(distanceCounter);
            }
            catch { }
        }
        return previewMeters;
    }

    int GetStageIndexForMeters(int m)
    {
        int idx = -1;
        for (int i = 0; i < stages.Count; i++)
        {
            var s = stages[i]; if (s == null) continue;
            if (m >= s.metersThreshold) idx = i; else break;
        }
        return idx;
    }

    void ApplyThemeInstant(BackgroundThemeSO theme, float alpha)
    {
        if (!_quadMR) _quadMR = quadObject.GetComponent<MeshRenderer>();
        if (_quadMR && theme && theme.backgroundMaterial)
        {
            // usa uma instância do material para permitir fades por cor
            _quadMR.sharedMaterial = theme.backgroundMaterial;
            SetQuadAlpha(alpha);
        }

        CurrentTheme = theme;
        OnThemeChanged?.Invoke(_currentStageIndex, theme);
    }

    void TransitionTo(BackgroundThemeSO newTheme)
    {
        if (!newTheme) return;
        if (_xfadeCo != null) StopCoroutine(_xfadeCo);
        _xfadeCo = StartCoroutine(TransitionCo(newTheme));
    }

    System.Collections.IEnumerator TransitionCo(BackgroundThemeSO newTheme)
    {
        _isTransitioning = true;

        // crossfade simples pela cor do material atual
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, transitionDuration);
            float k = transitionCurve.Evaluate(Mathf.Clamp01(t));
            SetQuadAlpha(Mathf.Lerp(1f, 0f, k) * globalOpacity);
            yield return null;
        }

        ApplyThemeInstant(newTheme, 0f);

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, transitionDuration);
            float k = transitionCurve.Evaluate(Mathf.Clamp01(t));
            SetQuadAlpha(k * globalOpacity);
            yield return null;
        }

        _currentTheme = newTheme;
        _isTransitioning = false;
    }

    void SetQuadAlpha(float a)
    {
        if (!_quadMR || !_quadMR.sharedMaterial) return;

        // tenta usar _Color
        if (_quadMR.sharedMaterial.HasProperty("_Color"))
        {
            Color c = _quadMR.sharedMaterial.color;
            c.a = a;
            _quadMR.sharedMaterial.color = c;
        }
        // tenta BaseColor (HDRP/URP)
        else if (_quadMR.sharedMaterial.HasProperty("_BaseColor"))
        {
            Color c = _quadMR.sharedMaterial.GetColor("_BaseColor");
            c.a = a;
            _quadMR.sharedMaterial.SetColor("_BaseColor", c);
        }
    }

    public void ForceReevaluate()
    {
        if (stages.Count == 0) return;
        int m = GetMeters();
        int idx = GetStageIndexForMeters(m);
        if (idx < 0 || stages[idx].theme == null) return;

        if (_currentTheme == null)
        {
            _currentStageIndex = idx;
            _currentTheme = stages[idx].theme;
            ApplyThemeInstant(_currentTheme, 1f);
        }
        else if (stages[idx].theme != _currentTheme)
        {
            _currentStageIndex = idx;
            TransitionTo(stages[idx].theme);
        }
    }

    // ===== Fit do Quad à tela (sem zoom, com overscan opcional) =====
    void FitQuadIfNeeded()
    {
        if (!quadObject || !targetCam) return;

        float worldH = 2f * targetCam.orthographicSize * overscan;
        float worldW = worldH * targetCam.aspect;

        // Quad padrão é 1x1 unidade → escala deve ser (W, H, 1)
        quadObject.transform.localScale = new Vector3(worldW, worldH, 1f);

        // Anchor
        Vector3 cp = targetCam.transform.position;
        quadObject.transform.position = new Vector3(cp.x, cp.y, backgroundZ);

        _lastSize = targetCam.orthographicSize;
        _lastAspect = targetCam.aspect;
    }
}
