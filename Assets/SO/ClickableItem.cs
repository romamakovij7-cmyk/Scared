using UnityEngine;
using UnityEngine.EventSystems;

// ÷ей скрипт ч≥пл€Їмо зам≥сть або разом з SelectableItem
public class ClickableItem : MonoBehaviour, IPointerClickHandler
{
    public ItemData itemData;

    // ѕосиланн€ на панель Ч перет€гни в Inspector
    public ItemInfoPanel displayPanel;

    public void OnPointerClick(PointerEventData eventData)
    {

        if (itemData != null)
        {
            displayPanel.ShowItem(itemData);
            Debug.Log("¬ибрано: " + itemData.itemName);
        }
    }
}