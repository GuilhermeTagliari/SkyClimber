using System.Collections.Generic;
using UnityEngine;

public class PlatformSpawner : MonoBehaviour
{
    [Header("Prefabs e Hierarquia")]
    public GameObject platformPrefab;
    public GameObject basePlatformPrefab;
    public Transform parent;
    public Camera cam;

    [Header("3 Colunas (X fixo)")]
    public float leftX = -3f;
    public float middleX = 0f;
    public float rightX = 3f;

    [Header("Alturas")]
    public float startY = -4f;
    public float yStep = 2.5f;
    public int rows = 8;

    [Header("Por linha")]
    [Range(1, 3)] public int minPerRow = 1;
    [Range(1, 3)] public int maxPerRow = 3;

    // ======== FASES ========
    [Header("Fases de dificuldade (por progresso)")]
    // PRESET A (recomendado)
    public int phase2StartRow = 40;
    public int phase3StartRow = 120;
    public int phase4StartRow = 240;

    [Header("Tempos por Fase (seg até cair)")]
    // PRESET A (recomendado)
    public float phase1FallTime = 3.8f;
    public float phase2FallTime = 2.8f;
    public float phase3FallTime = 2.0f;
    public float phase4FallTime = 1.4f;

    [Header("Aviso / Tremor por Fase")]
    // PRESET A (recomendado)
    public float phase1WarnTime = 0.7f;
    public float phase2WarnTime = 0.5f;
    public float phase3WarnTime = 0.4f;
    public float phase4WarnTime = 0.3f;

    public float phase1TrembleAmp = 0.06f;
    public float phase2TrembleAmp = 0.08f;
    public float phase3TrembleAmp = 0.10f;
    public float phase4TrembleAmp = 0.12f;

    public float phase1TrembleFreq = 16f;
    public float phase2TrembleFreq = 20f;
    public float phase3TrembleFreq = 24f;
    public float phase4TrembleFreq = 26f;

    [Header("Queda")]
    public float fallStartSpeed = 3f;
    public float fallAcceleration = 20f;
    public float killY = -30f;

    [Header("Timers em cascata")]
    public bool cascadeTimersOnSameLaneBelow = true;

    [Header("Inimigos")]
    public GameObject enemyPrefab;
    [Range(0f, 1f)] public float enemySpawnChance = 0.22f; // sugestão A
    public float enemyYOffset = 0.35f;

    [Range(0.5f, 1.2f)] public float enemyScale = 0.85f; // escala do inimigo
    [Tooltip("Ajuste fino somado ao topo da plataforma (metros).")]
    public float enemyYExtra = 0.02f;

    [Header("Moedas")]
    public GameObject coinPrefab;
    [Range(0f, 1f)] public float coinSpawnChance = 0.25f; // chance de moeda por plataforma
    public float coinYOffset = 0.7f;                      // altura extra acima da plataforma
    public float coinScale = 1.0f;

    [Header("Política de caminho")]
    [Tooltip("Quantas linhas futuras devem ter caminho garantido e sem inimigo.")]
    [Range(1, 4)] public int pathDepth = 2;

    // ===== SKINS DO TEMA ATUAL (preenchidas via evento do Background) =====
    [Header("Skins atuais (auto)")]
    public Sprite currentPlatformSprite;
    public Sprite currentBasePlatformSprite;
    public Sprite currentEnemySprite;

    // ---- internals ----
    float[] _lanes;
    readonly Dictionary<int, List<Transform>> _rowToTransforms = new();
    readonly Dictionary<int, HashSet<int>> _rowToLanes = new();
    public readonly Dictionary<int, Dictionary<int, Platform>> _platformMap = new();

    int _lastPathLane = 1;
    int _bottomRow = 0;
    int _topRow;

    // lane segura por linha
    readonly Dictionary<int, int> _safeLaneForRow = new();

    // ========= PRESETS =========
    [ContextMenu("Apply Preset A (Recomendado)")]
    void ApplyPresetA()
    {
        phase2StartRow = 40; phase3StartRow = 120; phase4StartRow = 240;
        phase1FallTime = 3.8f; phase2FallTime = 2.8f; phase3FallTime = 2.0f; phase4FallTime = 1.4f;
        phase1WarnTime = 0.7f; phase2WarnTime = 0.5f; phase3WarnTime = 0.4f; phase4WarnTime = 0.3f;
        phase1TrembleAmp = 0.06f; phase2TrembleAmp = 0.08f; phase3TrembleAmp = 0.10f; phase4TrembleAmp = 0.12f;
        phase1TrembleFreq = 16f; phase2TrembleFreq = 20f; phase3TrembleFreq = 24f; phase4TrembleFreq = 26f;
        enemySpawnChance = 0.22f;
        pathDepth = 2;
    }

    [ContextMenu("Apply Preset B (Hardcore)")]
    void ApplyPresetB()
    {
        phase2StartRow = 30; phase3StartRow = 90; phase4StartRow = 180;
        phase1FallTime = 3.5f; phase2FallTime = 2.5f; phase3FallTime = 1.8f; phase4FallTime = 1.2f;
        phase1WarnTime = 0.6f; phase2WarnTime = 0.45f; phase3WarnTime = 0.35f; phase4WarnTime = 0.25f;
        phase1TrembleAmp = 0.07f; phase2TrembleAmp = 0.09f; phase3TrembleAmp = 0.11f; phase4TrembleAmp = 0.13f;
        phase1TrembleFreq = 18f; phase2TrembleFreq = 22f; phase3TrembleFreq = 26f; phase4TrembleFreq = 30f;
        enemySpawnChance = 0.24f;
        pathDepth = 2;
    }

    void OnEnable()
    {
        // hook do tema
        BackgroundManager2D.OnThemeChanged += HandleThemeChanged;
    }
    void OnDisable()
    {
        BackgroundManager2D.OnThemeChanged -= HandleThemeChanged;
    }

    void Awake()
    {
        if (!cam) cam = Camera.main;
        if (!parent) parent = new GameObject("PlatformRoot").transform;
        _lanes = new float[] { leftX, middleX, rightX };
    }

    void Start()
    {
        // aplica tema atual (caso o BG já tenha escolhido um)
        if (BackgroundManager2D.CurrentTheme) ApplyThemeSkins(BackgroundManager2D.CurrentTheme);

        SpawnBaseRow();
        for (int r = 1; r <= rows; r++)
        {
            float f, w, a, fr;
            GetPhaseSettingsForRow(0, out f, out w, out a, out fr);
            SpawnRow(r, _lastPathLane, f, w, a, fr);
        }
        _topRow = rows;

        EnsureFuturePath(_lastPathLane, 0, pathDepth);
    }

    // ---------- Evento do tema ----------
    void HandleThemeChanged(int stageIndex, BackgroundThemeSO theme)
    {
        if (!theme) return;
        ApplyThemeSkins(theme);
        // atualiza TUDO que já existe
        if (parent)
        {
            foreach (Transform child in parent)
            {
                var plat = child.GetComponent<Platform>();
                if (!plat) continue;
                var sr = child.GetComponentInChildren<SpriteRenderer>();
                if (!sr) continue;
                sr.sprite = plat.IsBase ? currentBasePlatformSprite : currentPlatformSprite;
            }
        }
        var enemies = Object.FindObjectsByType<Enemy>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var e in enemies)
        {
            if (!e) continue;
            // aplica sprite do tema
            e.SetThemeSprite(currentEnemySprite);

            // reencaixa no topo da plataforma pai (se houver)
            if (e.transform && e.transform.parent)
            {
                var parentPlat = e.transform.parent;
                PlaceEnemyOnTop(e.transform, parentPlat);
            }
        }
    }

    void ApplyThemeSkins(BackgroundThemeSO theme)
    {
        currentPlatformSprite = theme.platformSprite;
        currentBasePlatformSprite = theme.basePlatformSprite ? theme.basePlatformSprite : theme.platformSprite;
        currentEnemySprite = theme.enemySprite;
    }

    // ---------- API ----------
    public bool HasPlatformAt(int lane, int row, out Vector2 worldPos)
    {
        worldPos = Vector2.zero;
        if (!_rowToLanes.ContainsKey(row)) return false;
        if (!_rowToLanes[row].Contains(lane)) return false;
        worldPos = GetWorldPos(lane, row);
        return true;
    }

    public bool HasEnemyAt(int lane, int row)
    {
        if (_platformMap.TryGetValue(row, out var byLane) &&
            byLane != null &&
            byLane.TryGetValue(lane, out var plat) &&
            plat != null)
        {
            return plat.HasEnemy;
        }
        return false;
    }

    public Vector2 GetWorldPos(int lane, int row) => new Vector2(_lanes[lane], startY + row * yStep);
    public Vector2 GetBasePos() => new Vector2(_lanes[1], startY);

    public void ActivatePlatformTimer(int lane, int row)
    {
        if (_platformMap.TryGetValue(row, out var byLane)
            && byLane != null && byLane.TryGetValue(lane, out var plat) && plat != null)
        {
            plat.ActivateTimer();
        }

        if (cascadeTimersOnSameLaneBelow)
        {
            for (int r = _bottomRow; r < row; r++)
            {
                if (_platformMap.TryGetValue(r, out var map) && map != null && map.TryGetValue(lane, out var p) && p != null)
                    p.ActivateTimer();
            }
        }
    }

    public void AdvanceIfNeeded(int playerLane, int playerRow)
    {
        float f, w, a, fr;
        GetPhaseSettingsForRow(playerRow, out f, out w, out a, out fr);

        while (playerRow + (rows - 1) > _topRow)
        {
            _topRow++;
            SpawnRow(_topRow, playerLane, f, w, a, fr);
        }

        while (_topRow - _bottomRow > rows)
        {
            DeleteRow(_bottomRow);
            _bottomRow++;
        }

        EnsureFuturePath(playerLane, playerRow, pathDepth);
    }

    // ---------- geração ----------
    void SpawnBaseRow()
    {
        float x = _lanes[1];
        float y = startY;
        var prefab = basePlatformPrefab ? basePlatformPrefab : platformPrefab;

        var t = Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, parent).transform;
        t.name = "Platform_Base (row 0, lane 1)";

        var p = t.gameObject.GetComponent<Platform>();
        if (!p) p = t.gameObject.AddComponent<Platform>();
        p.Init(this, 0, 1, true, 0f, 0f, 0f, 0f, 0f, 0f, killY);

        // aplica skin de base
        SkinPlatformInstance(t.gameObject, true);

        _rowToTransforms[0] = new List<Transform> { t };
        _rowToLanes[0] = new HashSet<int> { 1 };

        if (!_platformMap.ContainsKey(0)) _platformMap[0] = new Dictionary<int, Platform>();
        _platformMap[0][1] = p;

        _lastPathLane = 1;
        _bottomRow = 0;
        _safeLaneForRow[0] = 1;
    }

    void SpawnRow(int row, int ensureFromLane, float fallTime, float warnTime, float trembleAmp, float trembleFreq)
    {
        int count = Mathf.Clamp(Random.Range(minPerRow, maxPerRow + 1), 1, 3);
        var free = new List<int> { 0, 1, 2 };
        var chosen = new List<int>();

        var viable = new List<int> { ensureFromLane };
        if (ensureFromLane > 0) viable.Add(ensureFromLane - 1);
        if (ensureFromLane < 2) viable.Add(ensureFromLane + 1);

        int guaranteedLane;
        if (_safeLaneForRow.TryGetValue(row, out var preSafe))
            guaranteedLane = Mathf.Clamp(preSafe, 0, 2);
        else
            guaranteedLane = viable[Random.Range(0, viable.Count)];

        chosen.Add(guaranteedLane);
        free.Remove(guaranteedLane);

        while (chosen.Count < count && free.Count > 0)
        {
            int pick = free[Random.Range(0, free.Count)];
            chosen.Add(pick);
            free.Remove(pick);
        }

        float y = startY + row * yStep;
        var list = new List<Transform>();
        var lanes = new HashSet<int>();

        foreach (int lane in chosen)
        {
            float x = _lanes[lane];
            var t = Instantiate(platformPrefab, new Vector3(x, y, 0f), Quaternion.identity, parent).transform;
            t.name = $"Platform (row {row}, lane {lane})";
            list.Add(t);
            lanes.Add(lane);

            var p = t.gameObject.GetComponent<Platform>();
            if (!p) p = t.gameObject.AddComponent<Platform>();

            float f, w, a, fr;
            GetPhaseSettingsForRow(row, out f, out w, out a, out fr);
            p.Init(this, row, lane, false, f, w, fallStartSpeed, fallAcceleration, trembleAmp, trembleFreq, killY);

            // aplica skin normal
            SkinPlatformInstance(t.gameObject, false);

            if (!_platformMap.ContainsKey(row)) _platformMap[row] = new Dictionary<int, Platform>();
            _platformMap[row][lane] = p;

            bool isSafeLane = lane == guaranteedLane || (_safeLaneForRow.TryGetValue(row, out var s) && s == lane);

            // INIMIGO
            if (enemyPrefab && !isSafeLane && Random.value < enemySpawnChance)
            {
                var enemyObj = Instantiate(enemyPrefab, t);

                // aplica skin do inimigo ANTES de medir bounds
                SkinEnemyInstance(enemyObj);

                // encaixa em cima
                PlaceEnemyOnTop(enemyObj.transform, t);

                p.HasEnemy = true;

                var enemy = enemyObj.GetComponent<Enemy>();
                if (enemy) enemy.ApplySkinForRow(row, this);
            }

            // MOEDA – só se não tiver inimigo nessa plataforma
            if (coinPrefab && !p.HasEnemy && Random.value < coinSpawnChance)
            {
                var coinObj = Instantiate(coinPrefab, t);
                PlaceCoinOnTop(coinObj.transform, t);
            }
        }

        _safeLaneForRow[row] = guaranteedLane;

        _rowToTransforms[row] = list;
        _rowToLanes[row] = lanes;
        _lastPathLane = guaranteedLane;
    }

    // === Helper de encaixe do inimigo sobre a plataforma ===
    void PlaceEnemyOnTop(Transform enemy, Transform platform)
    {
        if (!enemy || !platform) return;

        // topo real da plataforma (Collider2D se existir; senão SpriteRenderer)
        float topY = platform.position.y;
        var platCol = platform.GetComponentInChildren<Collider2D>();
        if (platCol) topY = platCol.bounds.max.y;
        else
        {
            var platSr = platform.GetComponentInChildren<SpriteRenderer>();
            if (platSr) topY = platSr.bounds.max.y;
        }

        // aplica escala do inimigo antes de medir bounds
        enemy.localScale = Vector3.one * enemyScale;

        // metade da altura do inimigo
        float half = 0.5f;
        var enemySr = enemy.GetComponentInChildren<SpriteRenderer>();
        if (enemySr) half = enemySr.bounds.size.y * 0.5f;

        // posição final
        float y = topY + half + enemyYOffset + enemyYExtra;
        enemy.position = new Vector3(platform.position.x, y, platform.position.z);

        // sorting acima da plataforma
        if (enemySr && enemySr.sortingOrder < 5) enemySr.sortingOrder = 5;
    }

    // === Helper de encaixe da moeda ===
    void PlaceCoinOnTop(Transform coin, Transform platform)
    {
        if (!coin || !platform) return;

        // topo da plataforma
        float topY = platform.position.y;
        var platCol = platform.GetComponentInChildren<Collider2D>();
        if (platCol) topY = platCol.bounds.max.y;
        else
        {
            var platSr = platform.GetComponentInChildren<SpriteRenderer>();
            if (platSr) topY = platSr.bounds.max.y;
        }

        // aplica escala da moeda
        coin.localScale = Vector3.one * coinScale;

        float half = 0.3f;
        var coinSr = coin.GetComponentInChildren<SpriteRenderer>();
        if (coinSr) half = coinSr.bounds.size.y * 0.5f;

        float y = topY + half + coinYOffset;
        coin.position = new Vector3(platform.position.x, y, platform.position.z);

        if (coinSr && coinSr.sortingOrder < 10) coinSr.sortingOrder = 10; // um pouco acima de tudo
    }

    void DeleteRow(int row)
    {
        if (_rowToTransforms.TryGetValue(row, out var list))
        {
            foreach (var t in list)
                if (t) Destroy(t.gameObject);
        }
        _rowToTransforms.Remove(row);
        _rowToLanes.Remove(row);
        _platformMap.Remove(row);
        _safeLaneForRow.Remove(row);
    }

    public void NotifyPlatformFell(int row, int lane, Transform t)
    {
        if (_rowToLanes.TryGetValue(row, out var lanes)) lanes.Remove(lane);
        if (_rowToTransforms.TryGetValue(row, out var list)) list.Remove(t);
        if (_platformMap.TryGetValue(row, out var dict)) dict.Remove(lane);
    }

    // ===== Helpers de fase =====
    public int GetPhaseForRow(int playerRow)
    {
        if (playerRow < phase2StartRow) return 1;
        if (playerRow < phase3StartRow) return 2;
        if (playerRow < phase4StartRow) return 3;
        return 4;
    }

    void GetPhaseSettingsForRow(int playerRow, out float fallTime, out float warnTime, out float trembleAmp, out float trembleFreq)
    {
        int phase = GetPhaseForRow(playerRow);
        switch (phase)
        {
            default:
            case 1:
                fallTime = phase1FallTime; warnTime = phase1WarnTime; trembleAmp = phase1TrembleAmp; trembleFreq = phase1TrembleFreq; break;
            case 2:
                fallTime = phase2FallTime; warnTime = phase2WarnTime; trembleAmp = phase2TrembleAmp; trembleFreq = phase2TrembleFreq; break;
            case 3:
                fallTime = phase3FallTime; warnTime = phase3WarnTime; trembleAmp = phase3TrembleAmp; trembleFreq = phase3TrembleFreq; break;
            case 4:
                fallTime = phase4FallTime; warnTime = phase4WarnTime; trembleAmp = phase4TrembleAmp; trembleFreq = phase4TrembleFreq; break;
        }
    }

    // ===================== Caminho futuro garantido =====================
    void EnsureFuturePath(int playerLane, int playerRow, int depth)
    {
        int fromLane = playerLane;

        for (int step = 1; step <= depth; step++)
        {
            int row = playerRow + step;

            float f, w, a, fr;
            GetPhaseSettingsForRow(row, out f, out w, out a, out fr);

            var viable = new List<int> { fromLane };
            if (fromLane > 0) viable.Add(fromLane - 1);
            if (fromLane < 2) viable.Add(fromLane + 1);

            int chosenLane = PickExistingOrAdd(row, viable, f, w, a, fr);

            _safeLaneForRow[row] = chosenLane;
            EnsureNoEnemy(row, chosenLane);

            fromLane = chosenLane;
        }

        _lastPathLane = fromLane;
    }

    int PickExistingOrAdd(int row, List<int> viable, float fallTime, float warnTime, float trembleAmp, float trembleFreq)
    {
        if (_rowToLanes.TryGetValue(row, out var lanes) && lanes != null)
        {
            foreach (int v in viable)
                if (lanes.Contains(v)) return v;
        }
        int laneToAdd = viable[Random.Range(0, viable.Count)];
        AddPlatformIfMissing(row, laneToAdd, fallTime, warnTime, trembleAmp, trembleFreq);
        return laneToAdd;
    }

    void AddPlatformIfMissing(int row, int lane, float fallTime, float warnTime, float trembleAmp, float trembleFreq)
    {
        if (_platformMap.TryGetValue(row, out var byLane) && byLane != null && byLane.ContainsKey(lane))
            return;

        float y = startY + row * yStep;
        float x = _lanes[lane];

        var t = Instantiate(platformPrefab, new Vector3(x, y, 0f), Quaternion.identity, parent).transform;
        t.name = $"Platform (row {row}, lane {lane}) [auto]";

        var p = t.gameObject.GetComponent<Platform>();
        if (!p) p = t.gameObject.AddComponent<Platform>();
        p.Init(this, row, lane, false, fallTime, warnTime, fallStartSpeed, fallAcceleration, trembleAmp, trembleFreq, killY);

        // skin
        SkinPlatformInstance(t.gameObject, false);

        if (!_platformMap.ContainsKey(row)) _platformMap[row] = new Dictionary<int, Platform>();
        _platformMap[row][lane] = p;

        if (!_rowToLanes.ContainsKey(row)) _rowToLanes[row] = new HashSet<int>();
        _rowToLanes[row].Add(lane);

        if (!_rowToTransforms.ContainsKey(row)) _rowToTransforms[row] = new List<Transform>();
        _rowToTransforms[row].Add(t);

        // garante que a plataforma "auto" também pode ter moeda
        if (coinPrefab && Random.value < coinSpawnChance)
        {
            var coinObj = Instantiate(coinPrefab, t);
            PlaceCoinOnTop(coinObj.transform, t);
        }
    }

    void EnsureNoEnemy(int row, int lane)
    {
        if (_platformMap.TryGetValue(row, out var byLane) &&
            byLane != null &&
            byLane.TryGetValue(lane, out var plat) &&
            plat != null &&
            plat.HasEnemy)
        {
            var enemies = plat.transform.GetComponentsInChildren<Enemy>(true);
            foreach (var e in enemies)
                if (e) Destroy(e.gameObject);

            plat.HasEnemy = false;
        }
    }

    // ===================== HELPERS COMPATÍVEIS COM PlayerController =====================

    public bool TryGetPlatform(int lane, int row, out Platform plat)
    {
        plat = null;
        if (_platformMap.TryGetValue(row, out var byLane) &&
            byLane != null &&
            byLane.TryGetValue(lane, out plat) &&
            plat != null)
        {
            return true;
        }
        return false;
    }

    public bool TryGetPlatformWorldPos(int lane, int row, out Platform plat, out Vector2 worldPos)
    {
        worldPos = Vector2.zero;
        if (TryGetPlatform(lane, row, out plat))
        {
            worldPos = GetWorldPos(lane, row);
            return true;
        }
        return false;
    }

    // ======= SKIN HELPERS =======
    void SkinPlatformInstance(GameObject go, bool isBase)
    {
        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (!sr) return;
        var sprite = isBase ? currentBasePlatformSprite : currentPlatformSprite;
        if (sprite) sr.sprite = sprite;
    }

    void SkinEnemyInstance(GameObject go)
    {
        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr && currentEnemySprite) sr.sprite = currentEnemySprite;

        var e = go.GetComponent<Enemy>();
        if (e && currentEnemySprite) e.SetThemeSprite(currentEnemySprite);
    }
}
