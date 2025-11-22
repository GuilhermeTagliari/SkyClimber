using System.Collections;
using UnityEngine;

public class Platform : MonoBehaviour
{
    PlatformSpawner _spawner;
    int _row;
    int _lane;
    bool _isBase;

    // Timers / Queda
    float _timeToFall;
    float _warnTime;
    float _fallSpeed;
    float _fallAccel;
    float _killY;

    // Tremor
    float _trembleAmp;
    float _trembleFreq;

    // Estado
    bool _timerArmed;
    bool _timerRunning;
    bool _startedFall;
    Vector3 _startPos;
    SpriteRenderer _sr;

    // marcação de inimigo (spawner preenche)
    public bool HasEnemy;

    // expositor para o spawner decidir skin
    public bool IsBase => _isBase;

    public void Init(
        PlatformSpawner spawner, int row, int lane, bool isBase,
        float timeToFall, float warnTime, float fallSpeed, float fallAccel,
        float trembleAmp, float trembleFreq, float killY
    )
    {
        _spawner = spawner;
        _row = row;
        _lane = lane;
        _isBase = isBase;

        _timeToFall = timeToFall;
        _warnTime = Mathf.Max(0f, warnTime);
        _fallSpeed = fallSpeed;
        _fallAccel = fallAccel;
        _trembleAmp = trembleAmp;
        _trembleFreq = trembleFreq;
        _killY = killY;

        _sr = GetComponent<SpriteRenderer>();
        _startPos = transform.position;

        _timerArmed = !_isBase && (_timeToFall > 0f);
        _timerRunning = false;
        _startedFall = false;
    }

    /// Chamada quando o player pousa nesta plataforma (e/ou em cascata debaixo).
    public void ActivateTimer()
    {
        if (!_timerArmed || _timerRunning || _isBase) return;
        _timerRunning = true;
        StartCoroutine(RunTimer());
    }

    IEnumerator RunTimer()
    {
        // Espera sem tremor
        float wait = Mathf.Max(0f, _timeToFall - _warnTime);
        if (wait > 0f) yield return new WaitForSeconds(wait);

        // Tremor de aviso
        if (_warnTime > 0f)
        {
            float t = 0f;
            while (t < _warnTime)
            {
                t += Time.deltaTime;
                float s = Mathf.Sin(t * _trembleFreq * 2f * Mathf.PI) * _trembleAmp;
                transform.position = _startPos + new Vector3(s, 0f, 0f);

                if (_sr) _sr.color = Color.Lerp(Color.white, new Color(1f, 0.9f, 0.9f), (Mathf.Sin(t * 18f) + 1f) * 0.2f);

                yield return null;
            }
        }

        // Restaura
        transform.position = _startPos;
        if (_sr) _sr.color = Color.white;

        StartFalling();
    }

    void StartFalling()
    {
        if (_startedFall) return;
        _startedFall = true;

        _spawner?.NotifyPlatformFell(_row, _lane, transform);

        var col = GetComponent<Collider2D>();
        if (col) col.enabled = false;

        StartCoroutine(FallLoop());
    }

    IEnumerator FallLoop()
    {
        float vy = -_fallSpeed;
        while (transform.position.y > _killY)
        {
            vy -= _fallAccel * Time.deltaTime;
            transform.position += new Vector3(0f, vy * Time.deltaTime, 0f);
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (!_startedFall && !_isBase)
            _spawner?.NotifyPlatformFell(_row, _lane, transform);
    }
}
