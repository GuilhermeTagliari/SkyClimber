using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SkinDefinition
{
    public string id;           // "default", "astronauta"
    public string displayName;  // "Explorador", "Astronauta"
    public Sprite sprite;       // sprite da skin
    public bool defaultOwned;   // se vem desbloqueada
    public int price;           // custo em moedas
}

public class SkinManager : MonoBehaviour
{
    public static SkinManager Instance;

    [Header("Personagem")]
    public SpriteRenderer playerRenderer; // opcional (se quiser ligar direto aqui)

    [Header("Skins disponíveis")]
    public List<SkinDefinition> skins = new List<SkinDefinition>();

    [Header("Moedas")]
    public int coins;

    public int CurrentIndex { get; private set; } = 0;

    // controle interno de skins desbloqueadas
    private bool[] owned;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Init();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Init()
    {
        // carrega moedas
        coins = PlayerPrefs.GetInt("Coins", coins);

        // inicializa array de owned
        owned = new bool[skins.Count];

        for (int i = 0; i < skins.Count; i++)
        {
            var skin = skins[i];
            string key = $"SkinOwned_{skin.id}";

            if (skin.defaultOwned)
            {
                owned[i] = true;
                PlayerPrefs.SetInt(key, 1);
            }
            else
            {
                owned[i] = PlayerPrefs.GetInt(key, 0) == 1;
            }
        }

        // skin equipada
        CurrentIndex = Mathf.Clamp(PlayerPrefs.GetInt("EquippedSkin", 0), 0, skins.Count - 1);
        ApplyCurrentSkinToRenderer();
    }

    // ===== API usada pelo SkinsMenuUI =====

    public SkinDefinition GetSkin(int index)
    {
        if (index < 0 || index >= skins.Count) return null;
        return skins[index];
    }

    public bool IsOwned(int index)
    {
        if (owned == null || index < 0 || index >= owned.Length) return false;
        return owned[index];
    }

    public bool SpendCoins(int amount)
    {
        if (coins < amount) return false;
        coins -= amount;
        PlayerPrefs.SetInt("Coins", coins);
        PlayerPrefs.Save();
        return true;
    }

    public void UnlockSkin(int index)
    {
        if (index < 0 || index >= skins.Count) return;
        if (IsOwned(index)) return;

        owned[index] = true;

        string key = $"SkinOwned_{skins[index].id}";
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
    }

    public void EquipSkin(int index)
    {
        if (!IsOwned(index)) return;

        CurrentIndex = index;
        PlayerPrefs.SetInt("EquippedSkin", index);
        PlayerPrefs.Save();

        ApplyCurrentSkinToRenderer();
    }

    public void EquipDefault()
    {
        EquipSkin(0);
    }

    public void AddCoins(int amount)
    {
        coins += amount;
        PlayerPrefs.SetInt("Coins", coins);
        PlayerPrefs.Save();
    }

    void ApplyCurrentSkinToRenderer()
    {
        if (playerRenderer == null) return;

        var def = GetSkin(CurrentIndex);
        if (def != null && def.sprite != null)
        {
            playerRenderer.sprite = def.sprite;
        }
    }
}
