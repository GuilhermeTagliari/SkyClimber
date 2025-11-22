using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CoinPickup : MonoBehaviour
{
    [Header("Configuração")]
    public int amount = 1;                  // quantas moedas vale
    public AudioClip pickupSfx;             // som ao pegar moeda
    public GameObject pickupVfxPrefab;      // prefab do CoinEffect

    [Header("Animação no player (opcional)")]
    public Transform playerToPunchScale;    // arrasta o transform do personagem aqui
    public float punchScale = 1.15f;
    public float punchTime = 0.12f;

    AudioSource _audioSource;
    bool _collected = false;

    void Awake()
    {
        // tenta achar um AudioSource no mesmo objeto ou no pai
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected) return;
        if (!other.CompareTag("Player")) return;

        _collected = true;

        // 1) LÓGICA DE MOEDA (deixa igual você já tinha)
        // Se você já incrementa moedas em outro script, mantenha isso lá.
        // Aqui vai um exemplo genérico:
        // CoinsController.Instance.AddCoins(amount);

        // 2) SOM
        if (pickupSfx != null)
        {
            _audioSource.PlayOneShot(pickupSfx);
        }

        // 3) EFEITO DE PARTÍCULAS NA POSIÇÃO DA MOEDA
        if (pickupVfxPrefab != null)
        {
            GameObject vfx = Instantiate(
                pickupVfxPrefab,
                transform.position,
                Quaternion.identity
            );
            Destroy(vfx, 1.0f); // destrói o efeito depois de 1s
        }

        // 4) ANIMAÇÃO RÁPIDA NO PLAYER (punch scale)
        if (playerToPunchScale != null)
        {
            StartCoroutine(PunchScale(playerToPunchScale));
        }

        // 5) Esconde a moeda imediatamente para não ficar embaixo do player
        //    Se quiser esperar o som acabar, dá pra usar Destroy(gameObject, _audioSource.clip.length)
        GetComponent<Collider2D>().enabled = false;
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.enabled = false;

        Destroy(gameObject, 0.3f);
    }

    System.Collections.IEnumerator PunchScale(Transform target)
    {
        Vector3 original = target.localScale;
        Vector3 targetScale = original * punchScale;
        float t = 0f;

        // cresce
        while (t < punchTime)
        {
            t += Time.deltaTime;
            float lerp = t / punchTime;
            target.localScale = Vector3.Lerp(original, targetScale, lerp);
            yield return null;
        }

        // volta
        t = 0f;
        while (t < punchTime)
        {
            t += Time.deltaTime;
            float lerp = t / punchTime;
            target.localScale = Vector3.Lerp(targetScale, original, lerp);
            yield return null;
        }

        target.localScale = original;
    }
}
