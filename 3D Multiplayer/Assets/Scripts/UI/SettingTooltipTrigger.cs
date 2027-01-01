using UnityEngine;
using UnityEngine.EventSystems;

public class SettingTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    SettingTooltip tooltip;
    string description;

    public void Setup(SettingTooltip newTooltip, string newDescription)
    {
        tooltip = newTooltip;
        description = newDescription;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltip.Show(description, (RectTransform)transform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tooltip.Hide();
    }

    void OnDisable()
    {
        if (tooltip == null) { return; }

        tooltip.Hide();
    }
}
