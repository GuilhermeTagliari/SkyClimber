using UnityEngine;

public class JumpCoinReward : MonoBehaviour
{
    public int jumpsPerCoin = 10;
    private int jumpCount = 0;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.D))
        {
            RegisterJump();
        }
    }

    void RegisterJump()
    {
        jumpCount++;

        if (jumpCount >= jumpsPerCoin)
        {
            jumpCount = 0;

            if (SkinManager.Instance != null)
            {
                SkinManager.Instance.AddCoins(1);
                Debug.Log("Ganhou 1 moeda! Total: " + SkinManager.Instance.coins);
            }
        }
    }
}
