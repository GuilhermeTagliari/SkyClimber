using UnityEngine;
using UnityEngine.EventSystems;

public class SkinSlotButton : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Índice da skin neste slot (0 = default, 1 = astronauta, etc)")]
    public int skinIndex;

    [Tooltip("Referência ao SkinsMenuUI")]
    public SkinsMenuUI menu;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (menu == null) return;

        // APENAS SELECIONA. Os botões fazem o resto.
        menu.SelectSkin(skinIndex);
    }
}
