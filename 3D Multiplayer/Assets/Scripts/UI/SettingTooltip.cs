using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingTooltip : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI descriptionText;
    [SerializeField] RectTransform page;
    [SerializeField] float gap = 4f;

    readonly Vector3[] targetCorners = new Vector3[4];

    CanvasGroup myCanvasGroup;
    RectTransform myRect;

    void Awake()
    {
        myCanvasGroup = GetComponent<CanvasGroup>();
        myRect = GetComponent<RectTransform>();

        Hide();
    }

    public void Show(string description, RectTransform target)
    {
        descriptionText.text = description;
        LayoutRebuilder.ForceRebuildLayoutImmediate(myRect);

        target.GetWorldCorners(targetCorners);
        Vector2 bottomLeft = page.InverseTransformPoint(targetCorners[0]);
        Vector2 topLeft = page.InverseTransformPoint(targetCorners[1]);

        Rect area = page.rect;
        float x = Mathf.Clamp(bottomLeft.x, area.xMin + gap, area.xMax - gap - myRect.rect.width);
        float y = bottomLeft.y - gap;
        if (y - myRect.rect.height < area.yMin + gap)
        {
            y = topLeft.y + gap + myRect.rect.height;
        }

        myRect.localPosition = new Vector3(x, y, 0f);
        myCanvasGroup.alpha = 1f;
    }

    public void Hide()
    {
        myCanvasGroup.alpha = 0f;
    }
}
