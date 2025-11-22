using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SkinsMenuUI : MonoBehaviour
{
    [Header("Slots de imagem")]
    public Image defaultSkinSlot;    // quadrado da esquerda (Explorador)
    public Image previewSkinSlot;    // quadrado da direita (Astronauta)

    [Header("Overlay de bloqueio (apenas na skin da direita)")]
    public Image lockOverlay;        // overlay cinza em cima do slot da direita

    [Header("Highlights (borda de seleção)")]
    public Image defaultHighlight;   // borda no slot da esquerda
    public Image previewHighlight;   // borda no slot da direita

    [Header("Botões")]
    public Button buyButton;
    public Button equipButton;
    public Button unequipButton;

    [Header("UI de moedas e preço")]
    public TMP_Text coinText;        // texto de moedas do jogador (canto superior)
    public TMP_Text priceText;       // texto de preço da skin selecionada (ex: 200)

    [Header("Índice da skin da direita")]
    public int previewSkinIndex = 1; // Astronauta (índice no SkinManager)

    // Índice da skin atualmente SELECIONADA no menu:
    // 0 = default, 1 = astronauta, etc.
    private int selectedIndex = 0;

    private SkinManager sm;

    private void Start()
    {
        sm = SkinManager.Instance;
        selectedIndex = 0; // começa selecionando a default
        RefreshUI();
    }

    private void OnEnable()
    {
        sm = SkinManager.Instance;
        RefreshUI();
    }

    // =====================================================================
    //  SELEÇÃO DE SKIN  (chamado pelo SkinSlotButton)
    // =====================================================================
    public void SelectSkin(int index)
    {
        if (sm == null) sm = SkinManager.Instance;
        if (sm == null) return;

        // garante índice válido
        if (index < 0 || index >= sm.skins.Count) return;

        selectedIndex = index;
        RefreshUI();
    }

    // =====================================================================
    //  ATUALIZAÇÃO DA UI
    // =====================================================================
    void RefreshUI()
    {
        if (sm == null) sm = SkinManager.Instance;
        if (sm == null) return;

        // ----------------------------------------------------------
        // Sprite da skin default no slot esquerdo
        // ----------------------------------------------------------
        var defaultDef = sm.GetSkin(0);
        if (defaultDef != null && defaultSkinSlot != null)
        {
            defaultSkinSlot.sprite = defaultDef.sprite;
            defaultSkinSlot.color = Color.white;
        }

        // ----------------------------------------------------------
        // Sprite da skin "preview" (astronauta) no slot direito
        // ----------------------------------------------------------
        var previewDef = sm.GetSkin(previewSkinIndex);
        if (previewDef != null && previewSkinSlot != null)
        {
            previewSkinSlot.sprite = previewDef.sprite;
            previewSkinSlot.color = Color.white;
        }

        // ----------------------------------------------------------
        // Overlay cinza APENAS na skin da direita (se não for owned)
        // ----------------------------------------------------------
        bool previewOwned = sm.IsOwned(previewSkinIndex);
        if (lockOverlay != null)
            lockOverlay.gameObject.SetActive(!previewOwned);

        // ----------------------------------------------------------
        // Dados da SKIN SELECIONADA (é nela que os botões atuam)
        // ----------------------------------------------------------
        var selectedDef = sm.GetSkin(selectedIndex);
        bool selectedOwned = sm.IsOwned(selectedIndex);
        bool selectedEquipped = (sm.CurrentIndex == selectedIndex);

        int price = selectedDef != null ? selectedDef.price : 0;

        // preço automático vindo do SkinManager (inspector)
        if (priceText != null)
            priceText.text = price.ToString();

        // moedas atuais do jogador
        if (coinText != null)
            coinText.text = sm.coins.ToString();

        // ----------------------------------------------------------
        // Estados dos botões
        // ----------------------------------------------------------
        if (buyButton != null)
            buyButton.interactable = !selectedOwned && sm.coins >= price;

        if (equipButton != null)
            equipButton.interactable = selectedOwned && !selectedEquipped;

        // UNEQUIP sempre volta para default (0)
        if (unequipButton != null)
            unequipButton.interactable = (sm.CurrentIndex != 0);

        // ----------------------------------------------------------
        // Highlight (borda amarela) na SKIN SELECIONADA
        // ----------------------------------------------------------
        bool isDefaultSelected = (selectedIndex == 0);
        bool isPreviewSelected = (selectedIndex == previewSkinIndex);

        if (defaultHighlight != null)
            defaultHighlight.gameObject.SetActive(isDefaultSelected);

        if (previewHighlight != null)
            previewHighlight.gameObject.SetActive(isPreviewSelected);
    }

    // =====================================================================
    //  BOTÕES
    // =====================================================================

    // Comprar a skin selecionada
    public void OnBuyClicked()
    {
        if (sm == null) sm = SkinManager.Instance;
        if (sm == null) return;

        var selectedDef = sm.GetSkin(selectedIndex);
        if (selectedDef == null) return;

        int price = selectedDef.price;

        if (!sm.IsOwned(selectedIndex) && sm.SpendCoins(price))
        {
            sm.UnlockSkin(selectedIndex);
        }

        RefreshUI();
    }

    // Equipar a skin selecionada
    public void OnEquipClicked()
    {
        if (sm == null) sm = SkinManager.Instance;
        if (sm == null) return;

        if (sm.IsOwned(selectedIndex))
        {
            sm.EquipSkin(selectedIndex);
        }

        RefreshUI();
    }

    // Voltar para a skin default
    public void OnUnequipClicked()
    {
        if (sm == null) sm = SkinManager.Instance;
        if (sm == null) return;

        sm.EquipDefault();
        selectedIndex = 0; // opcional: volta a seleção visual pra default
        RefreshUI();
    }
}
