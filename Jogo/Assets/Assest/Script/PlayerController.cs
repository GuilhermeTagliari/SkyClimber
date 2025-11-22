using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
[DisallowMultipleComponent]
public class PlayerController : MonoBehaviour
{
    enum LifeState { Alive, Jumping, Dying, Dead }

    [Header("Referências")]
    public PlatformSpawner spawner;
    public DistanceCounter distanceCounter;

    [Header("Pulo")]
    [Range(0.05f, 0.5f)] public float jumpDuration = 0.14f;
    public AnimationCurve jumpCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [Range(0f, 2.5f)] public float arcHeight = 0.6f;

    [Header("Áudio")]
    public AudioSource sfxSource;
    public AudioClip jumpSfx;
    public AudioClip enemyDeathSfx;
    public AudioClip fallSfx;

    [Header("Queda reta (morte)")]
    public float fallAcceleration = 35f;
    public float fallInitialSpeed = 0f;
    public float killY = -30f;

    public bool rotateOnFall = true;
    [Range(0f, 1000f)] public float fallBaseRotVel = 240f;
    [Range(0f, 1000f)] public float fallRotAccel = 180f;

    [Header("Game Over")]
    [Tooltip("Se true, Game Over aparece na hora (sem delay).")]
    public bool gameOverInstant = false;          // AGORA: usamos delay
    [Tooltip("Delay para mostrar a tela de Game Over (segundos).")]
    public float gameOverDelay = 0.85f;           // AGORA: 0.85 s
    public bool useUnscaledDelay = true;

    [Header("Morte em arco (quando erra o salto)")]
    [Range(0.05f, 0.6f)] public float deathHopDuration = 0.22f;
    [Range(0f, 3f)] public float deathArcHeight = 1.1f;
    [Range(0f, 5f)] public float deathHorizontalPush = 1.2f;
    [Range(0f, 8f)] public float deathHorizontalVel = 2.4f;

    [Header("Feedback ao pisar no inimigo")]
    public bool  hitDoFlash  = true;
    public float hitFlashDur = 0.08f;
    public Color hitFlashColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Header("Detecção de inimigo (backups)")]
    public LayerMask enemyMask;
    [Range(0.05f, 0.6f)] public float footProbeRadius = 0.28f;
    [Range(0.0f, 1.0f)] public float footProbeDownFactor = 0.55f;

    // estado
    int _lane = 1, _row = 0;
    bool _ready;
    LifeState _state = LifeState.Alive;

    SpriteRenderer _sr;
    Rigidbody2D _rb;
    Collider2D _col;

    bool _gameOverFired;

    // Exposto para a câmera
    public bool IsDying => _state == LifeState.Dying;

    IEnumerator Start()
    {
        _sr  = GetComponent<SpriteRenderer>();
        _col = GetComponent<Collider2D>();
        if (!_col) _col = gameObject.AddComponent<BoxCollider2D>();
        _col.isTrigger = false;

        _rb  = GetComponent<Rigidbody2D>();
        if (!_rb) _rb = gameObject.AddComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;

        if (!spawner) spawner = Object.FindFirstObjectByType<PlatformSpawner>();
        if (!spawner) { Debug.LogError("[PlayerController] Sem PlatformSpawner."); enabled = false; yield break; }

        yield return null; // dá 1 frame pro spawner

        // nasce na base (meio)
        Vector2 basePos = spawner.GetBasePos();
        float offsetY = _sr.bounds.size.y * 0.5f;
        transform.position = new Vector3(basePos.x, basePos.y + offsetY, 0f);

        spawner.AdvanceIfNeeded(_lane, _row);
        yield return null;
        _ready = true;
        _state = LifeState.Alive;

        if (enemyMask == 0)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) enemyMask = 1 << enemyLayer;
        }
    }

    void Update()
    {
        if (!_ready || _state != LifeState.Alive) return;

        // plataforma atual sumiu? morre
        if (!spawner.HasPlatformAt(_lane, _row, out _))
        {
            KillWithArc(Vector2.down);
            return;
        }

        spawner.AdvanceIfNeeded(_lane, _row);

        if (Input.GetKeyDown(KeyCode.W)) TryJumpStrict(_lane, _row + 1, Vector2.up);
        if (Input.GetKeyDown(KeyCode.A)) TryJumpStrict(_lane - 1, _row + 1, Vector2.left);
        if (Input.GetKeyDown(KeyCode.D)) TryJumpStrict(_lane + 1, _row + 1, Vector2.right);
    }

    void TryJumpStrict(int targetLane, int targetRow, Vector2 dir)
    {
        if (_state != LifeState.Alive) return;

        if (targetLane < 0 || targetLane > 2) { KillWithArc(dir); return; }
        if (!spawner.HasPlatformAt(targetLane, targetRow, out var worldPos)) { KillWithArc(dir); return; }

        JumpToWorld(worldPos, targetLane, targetRow);
    }

    void JumpToWorld(Vector2 worldPos, int targetLane, int targetRow)
    {
        float offsetY = _sr.bounds.size.y * 0.5f;
        Vector3 target = new Vector3(worldPos.x, worldPos.y + offsetY, 0f);
        StartCoroutine(JumpTo(target, targetLane, targetRow));
    }

    IEnumerator JumpTo(Vector3 target, int targetLane, int targetRow)
    {
        _state = LifeState.Jumping;

        if (jumpSfx && sfxSource) sfxSource.PlayOneShot(jumpSfx, 1f);

        Vector3 start = transform.position;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / jumpDuration;
            float k = Mathf.Clamp01(t);
            float eased = jumpCurve.Evaluate(k);

            Vector3 pos = Vector3.Lerp(start, target, eased);
            if (arcHeight > 0f)
            {
                float arc = 4f * k * (1f - k);
                pos.y += arcHeight * arc;
            }
            transform.position = pos;
            yield return null;
        }

        // pouso
        transform.position = target;
        _lane = targetLane;
        _row  = targetRow;

        // (1) Checagem física no pé
        var bounds = _col ? _col.bounds : _sr.bounds;
        float radius = Mathf.Max(footProbeRadius, 0.45f);
        Vector2 center = new Vector2(bounds.center.x, bounds.min.y + radius * 0.5f);
        int mask = (enemyMask.value != 0) ? enemyMask.value : Physics2D.AllLayers;
        var hits = Physics2D.OverlapCircleAll(center, radius, mask);
        for (int i = 0; i < hits.Length; i++)
        {
            if (!hits[i]) continue;
            if (hits[i].GetComponentInParent<Enemy>() != null)
            {
                KillByEnemy();
                yield break;
            }
        }

        // (2) Checagem pelo mapa do Spawner (garante kill mesmo sem colisão perfeita)
        if (IsEnemyHereGuaranteed())
        {
            KillByEnemy();
            yield break;
        }

        // sobreviveu
        _state = LifeState.Alive;
        if (GameManager.Instance != null) GameManager.Instance.OnSuccessfulJump();
        else if (distanceCounter != null) distanceCounter.AddMeter();

        spawner.ActivatePlatformTimer(_lane, _row);
        spawner.AdvanceIfNeeded(_lane, _row);
    }

    bool IsEnemyHereGuaranteed()
    {
        if (spawner.HasEnemyAt(_lane, _row)) return true;

        if (spawner.TryGetPlatform(_lane, _row, out var plat) && plat != null && plat.HasEnemy) return true;

        Platform tmp;
        if (spawner.TryGetPlatform(_lane, _row, out tmp) && tmp != null)
        {
            var sr = tmp.GetComponentInChildren<SpriteRenderer>();
            var col = tmp.GetComponentInChildren<Collider2D>();
            float width = 1.6f;
            if (col) width = Mathf.Max(width, col.bounds.size.x * 0.9f);
            else if (sr) width = Mathf.Max(width, sr.bounds.size.x * 0.9f);

            float height = 0.5f;
            Vector2 center = new Vector2(tmp.transform.position.x, tmp.transform.position.y + 0.25f);
            int mask = (enemyMask.value != 0) ? enemyMask.value : Physics2D.AllLayers;
            var box = Physics2D.OverlapBoxAll(center, new Vector2(width, height), 0f, mask);

            for (int i = 0; i < box.Length; i++)
                if (box[i] && box[i].GetComponentInParent<Enemy>() != null) return true;
        }

        return false;
    }

    IEnumerator FlashOnly()
    {
        if (_sr == null) yield break;
        Color baseColor = _sr.color;
        float t = 0f;
        while (t < hitFlashDur)
        {
            t += Time.deltaTime;
            _sr.color = Color.Lerp(baseColor, hitFlashColor, Mathf.PingPong(t * 12f, 1f));
            yield return null;
        }
        _sr.color = baseColor;
    }

    // ====== KILL API ======
    void KillByEnemy()
    {
        if (_state == LifeState.Dead || _state == LifeState.Dying) return;

        StopAllCoroutines();
        _state = LifeState.Dying;

        if (_rb) _rb.simulated = false;
        if (_col) _col.enabled = false;

        if (enemyDeathSfx) AudioSource.PlayClipAtPoint(enemyDeathSfx, transform.position, 1f);
        if (hitDoFlash) StartCoroutine(FlashOnly());

        if (gameOverInstant) FireGameOver();

        StartCoroutine(DeathStraightDown_WithOptionalDelay());
    }

    public void KillByEnemyFromContact() => KillByEnemy();

    void KillStraightDown()
    {
        if (_state == LifeState.Dead || _state == LifeState.Dying) return;

        StopAllCoroutines();
        _state = LifeState.Dying;

        if (_rb) _rb.simulated = false;
        if (_col) _col.enabled = false;

        if (fallSfx) AudioSource.PlayClipAtPoint(fallSfx, transform.position, 1f);

        if (gameOverInstant) FireGameOver();

        StartCoroutine(DeathStraightDown_WithOptionalDelay());
    }

    void KillWithArc(Vector2 dir)
    {
        if (_state == LifeState.Dead || _state == LifeState.Dying) return;

        StopAllCoroutines();
        _state = LifeState.Dying;

        if (_rb) _rb.simulated = false;
        if (_col) _col.enabled = false;

        if (fallSfx) AudioSource.PlayClipAtPoint(fallSfx, transform.position, 1f);

        if (gameOverInstant) FireGameOver();

        StartCoroutine(DeathArcAndFall_WithOptionalDelay(dir));
    }
    // ======================

    // ====== EFEITOS VISUAIS + DELAY ======
    IEnumerator DeathStraightDown_WithOptionalDelay()
    {
        float vy = -fallInitialSpeed;
        float rotVel = fallBaseRotVel;

        while (transform.position.y > killY)
        {
            float dt = Time.deltaTime;
            vy -= fallAcceleration * dt;
            transform.position += new Vector3(0f, vy * dt, 0f);

            if (rotateOnFall)
            {
                rotVel += Mathf.Sign(rotVel) * fallRotAccel * dt;
                transform.Rotate(0f, 0f, rotVel * dt);
            }
            yield return null;
        }

        if (!gameOverInstant)
        {
            yield return DelayScaled();
            FireGameOver();
        }
    }

    IEnumerator DeathArcAndFall_WithOptionalDelay(Vector2 dir)
    {
        dir = dir.sqrMagnitude < 0.0001f ? Vector2.up : dir.normalized;

        Vector3 start = transform.position;
        Vector3 apex  = start + (Vector3)(dir * deathHorizontalPush) + Vector3.up * deathArcHeight;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, deathHopDuration);
            float k = Mathf.Clamp01(t);
            float eased = jumpCurve.Evaluate(k);

            Vector3 pos = Vector3.Lerp(start, apex, eased);
            float arc   = 4f * k * (1f - k);
            pos.y += 0.25f * arc;

            transform.position = pos;

            if (rotateOnFall)
                transform.Rotate(0f, 0f, fallBaseRotVel * Time.deltaTime);

            yield return null;
        }

        float vx = deathHorizontalVel * Mathf.Sign(dir.x);
        float vy = -fallInitialSpeed;
        float rotVel = fallBaseRotVel;

        while (transform.position.y > killY)
        {
            float dt = Time.deltaTime;
            vy -= fallAcceleration * dt;
            transform.position += new Vector3(vx * dt, vy * dt, 0f);

            if (rotateOnFall)
            {
                rotVel += Mathf.Sign(rotVel) * fallRotAccel * dt;
                transform.Rotate(0f, 0f, rotVel * dt);
            }
            yield return null;
        }

        if (!gameOverInstant)
        {
            yield return DelayScaled();
            FireGameOver();
        }
    }
    // ===============================

    IEnumerator DelayScaled()
    {
        if (useUnscaledDelay) yield return new WaitForSecondsRealtime(gameOverDelay);
        else yield return new WaitForSeconds(gameOverDelay);
    }

    void FireGameOver()
    {
        if (_gameOverFired) return;
        _gameOverFired = true;

        _state = LifeState.Dead;
        try { GameManager.Instance?.GameOver(); } catch { }
        StartCoroutine(DisableNextFrame());
    }

    IEnumerator DisableNextFrame()
    {
        yield return null;
        enabled = false;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (_col == null && _sr == null) return;
        var bounds = _col ? _col.bounds : _sr.bounds;
        float radius = Mathf.Max(footProbeRadius, 0.45f);
        Vector2 center = new Vector2(bounds.center.x, bounds.min.y + radius * 0.5f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, radius);
    }
#endif
}
