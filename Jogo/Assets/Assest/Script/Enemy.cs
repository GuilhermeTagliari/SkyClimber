using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
[DisallowMultipleComponent]
public class Enemy : MonoBehaviour
{
    [Header("Som (opcional)")]
    public AudioClip killSfx;
    AudioSource _audio;

    [Header("Skins por Fase (1..4)")]
    public Sprite[] skinsByPhase = new Sprite[4];

    [Header("Ajuste de posição e escala")]
    public float yOffsetAbovePlatform = 0.02f; // ajuste fino
    public float scaleMultiplier = 0.85f;      // diminui o inimigo

    SpriteRenderer _sr;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _audio = GetComponent<AudioSource>();
        if (!_audio)
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
        }

        var rb = GetComponent<Rigidbody2D>();
        if (!rb) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;

        var col = GetComponent<Collider2D>();
        col.isTrigger = true;

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) gameObject.layer = enemyLayer;

        transform.localScale = Vector3.one * scaleMultiplier;
    }

    public void ApplySkinForRow(int row, PlatformSpawner spawner)
    {
        if (skinsByPhase == null || skinsByPhase.Length == 0 || spawner == null) return;
        int phase = spawner.GetPhaseForRow(row);
        int idx = Mathf.Clamp(phase - 1, 0, skinsByPhase.Length - 1);

        if (_sr && skinsByPhase[idx])
            _sr.sprite = skinsByPhase[idx];
    }

    public void SetThemeSprite(Sprite s)
    {
        if (_sr && s) _sr.sprite = s;
    }

    public void SnapOnPlatform(PlatformSpawner spawner, int lane, int row)
    {
        if (!spawner) return;
        if (!spawner.HasPlatformAt(lane, row, out var wp)) return;

        if (_sr == null) _sr = GetComponent<SpriteRenderer>();
        if (_sr == null) return;

        float enemyHalf = _sr.bounds.size.y * 0.5f;
        float platformTop = spawner.GetWorldPos(lane, row).y + 0.5f; // topo aproximado da plataforma
        float correction = yOffsetAbovePlatform;

        transform.position = new Vector3(wp.x, platformTop + enemyHalf + correction, transform.position.z);
    }

    void Kill(GameObject other)
    {
        if (!other) return;
        var pc = other.GetComponentInParent<PlayerController>() ?? other.GetComponent<PlayerController>();
        if (!pc) return;

        if (killSfx) AudioSource.PlayClipAtPoint(killSfx, transform.position, 1f);
        pc.KillByEnemyFromContact(); // game over instantâneo
    }

    void OnTriggerEnter2D(Collider2D other)    => Kill(other.gameObject);
    void OnTriggerStay2D(Collider2D other)     => Kill(other.gameObject);
    void OnCollisionEnter2D(Collision2D other) => Kill(other.gameObject);
    void OnCollisionStay2D(Collision2D other)  => Kill(other.gameObject);
}
