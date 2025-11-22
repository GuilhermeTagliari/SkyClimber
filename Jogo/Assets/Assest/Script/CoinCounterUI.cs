using UnityEngine;
using TMPro;

public class CoinCounterUI : MonoBehaviour
{
    public TMP_Text coinText;   // TextMeshPro que mostra a quantidade

    private int lastCoins = -1;

    void Update()
    {
        var sm = SkinManager.Instance;
        if (sm == null || coinText == null)
            return;

        // Só atualiza quando o valor muda
        if (sm.coins != lastCoins)
        {
            lastCoins = sm.coins;
            coinText.text = lastCoins.ToString();
        }
    }
}
