using UnityEngine;

public class SelectionManager : MonoBehaviour
{
    public ItemInfoPanel infoPanel;
    private SelectableItem lastSelected;

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
            HandleClick();
    }

    void HandleClick()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            SelectableItem item = hit.transform.GetComponent<SelectableItem>();

            if (item != null && item.itemData != null)
            {
                // ѕовторний кл≥к по тому самому Ч закрити панель
                if (lastSelected == item)
                {
                    infoPanel.HidePanel();
                    lastSelected = null;
                    return;
                }

                lastSelected = item;
                infoPanel.ShowItem(item.itemData);
            }
            else
            {
                //  л≥к по об'Їкту без SO Ч закрити панель
                infoPanel.HidePanel();
                lastSelected = null;
            }
        }
        else
        {
            //  л≥к у порожньому м≥сц≥ Ч закрити панель
            infoPanel.HidePanel();
            lastSelected = null;
        }
    }
}