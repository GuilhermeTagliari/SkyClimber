using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(20)] // roda antes do BG, depois do Player
public class CameraFollowY : MonoBehaviour
{
    [Header("Target")]
    public Transform target;          // arraste o Personagem aqui
    public PlayerController player;   // arraste o PlayerController aqui (para detectar morte)

    [Header("Movimento")]
    [Range(0.05f, 0.6f)] public float smoothTime = 0.18f;
    [Range(0.01f, 0.6f)] public float dyingSmoothTime = 0.06f;
    public float offsetY = 1f;

    [Header("Regras")]
    public bool onlyMoveUp = true;    // só sobe (não desce mesmo se o player cair)
    public bool followOnDeath = true; // se verdadeiro, segue o jogador caindo

    float _vel;

    void LateUpdate()
    {
        if (!target) return;

        float desired = target.position.y + offsetY;

        // se só sobe e o jogador ainda está vivo ou não queremos seguir morte
        if (onlyMoveUp && (!followOnDeath || (player != null && !player.IsDying)))
        {
            if (desired < transform.position.y)
                desired = transform.position.y;
        }

        // se o player está morrendo, acelera a câmera (dyingSmoothTime)
        float smooth = smoothTime;
        if (player != null && player.IsDying)
            smooth = dyingSmoothTime;

        float newY = Mathf.SmoothDamp(transform.position.y, desired, ref _vel, smooth);
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }
}
