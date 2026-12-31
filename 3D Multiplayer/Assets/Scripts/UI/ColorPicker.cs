using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ColorPicker : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    enum DragMode { None, Hue, SaturationValue }

    [SerializeField] RawImage hueRing;
    [SerializeField] RawImage svSquare;
    [SerializeField] RectTransform hueHandle;
    [SerializeField] RectTransform svHandle;
    [SerializeField] Image hueHandleFill;
    [SerializeField] Image svHandleFill;
    [SerializeField] Image previewImage;
    [SerializeField] TMP_InputField hexInputField;

    const int ringTextureSize = 512;
    const int svTextureSize = 64;
    const float innerRadiusRatio = 0.8f;

    // Raised when a pick is finished (pointer released or hex entered), not while dragging
    public event Action<Color32> OnColorPicked;

    float hue;
    float saturation;
    float brightness;
    float svTextureHue = -1f;

    Color32 lastPickedColor;
    DragMode dragMode;

    Texture2D ringTexture;
    Texture2D svTexture;

    void Awake()
    {
        CreateRingTexture();

        svTexture = new Texture2D(svTextureSize, svTextureSize, TextureFormat.RGBA32, false);
        svTexture.wrapMode = TextureWrapMode.Clamp;
        svSquare.texture = svTexture;

        hexInputField.onValidateInput = ValidateHexCharacter;
        hexInputField.onSubmit.AddListener(OnHexEntered);
        hexInputField.onEndEdit.AddListener(OnHexEntered);

        UpdateVisuals();
    }

    void OnDisable()
    {
        // Closing the menu while dragging never sends a pointer up
        FinishDrag();
    }

    void OnDestroy()
    {
        Destroy(ringTexture);
        Destroy(svTexture);
    }

    public void SetColor(Color newColor)
    {
        SetHsvFromColor(newColor);
        lastPickedColor = GetColor();
        UpdateVisuals();
    }

    public Color32 GetColor()
    {
        Color32 color = Color.HSVToRGB(hue, saturation, brightness);
        color.a = 255;
        return color;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) { return; }
        if (!TryGetLocalPoint(eventData, out Vector2 localPoint)) { return; }

        dragMode = GetDragMode(localPoint);
        UpdateDrag(localPoint);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) { return; }
        if (!TryGetLocalPoint(eventData, out Vector2 localPoint)) { return; }

        UpdateDrag(localPoint);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) { return; }

        FinishDrag();
    }

    bool TryGetLocalPoint(PointerEventData eventData, out Vector2 localPoint)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(hueRing.rectTransform, eventData.position, eventData.pressEventCamera, out localPoint);
    }

    DragMode GetDragMode(Vector2 localPoint)
    {
        if (svSquare.rectTransform.rect.Contains(localPoint)) { return DragMode.SaturationValue; }

        float outerRadius = hueRing.rectTransform.rect.width / 2f;
        float distance = localPoint.magnitude;
        bool isOnRing = distance >= outerRadius * innerRadiusRatio && distance <= outerRadius;

        return isOnRing ? DragMode.Hue : DragMode.None;
    }

    void UpdateDrag(Vector2 localPoint)
    {
        if (dragMode == DragMode.None) { return; }

        if (dragMode == DragMode.Hue)
        {
            hue = Mathf.Repeat(Mathf.Atan2(localPoint.y, localPoint.x) / (2f * Mathf.PI), 1f);
        }
        else
        {
            Rect rect = svSquare.rectTransform.rect;
            saturation = Mathf.Clamp01(localPoint.x / rect.width + 0.5f);
            brightness = Mathf.Clamp01(localPoint.y / rect.height + 0.5f);
        }

        UpdateVisuals();
    }

    void FinishDrag()
    {
        if (dragMode == DragMode.None) { return; }

        dragMode = DragMode.None;
        PickCurrentColor();
    }

    void PickCurrentColor()
    {
        Color32 color = GetColor();
        if (color.Equals(lastPickedColor)) { return; }

        lastPickedColor = color;
        OnColorPicked?.Invoke(color);
    }

    char ValidateHexCharacter(string text, int charIndex, char addedChar)
    {
        return addedChar == '#' || Uri.IsHexDigit(addedChar) ? char.ToUpperInvariant(addedChar) : '\0';
    }

    void OnHexEntered(string text)
    {
        if (dragMode != DragMode.None) { return; }

        // Hiding the menu while typing also ends the edit, which should not apply a half-typed color
        if (!hexInputField.gameObject.activeInHierarchy) { return; }

        string digits = text.Trim('#');
        bool isValidLength = digits.Length == 3 || digits.Length == 6;

        if (isValidLength && ColorUtility.TryParseHtmlString("#" + digits, out Color color))
        {
            SetHsvFromColor(color);
        }

        // Also puts the last valid hex back if the text was invalid
        UpdateVisuals();
        PickCurrentColor();
    }

    void SetHsvFromColor(Color color)
    {
        Color.RGBToHSV(color, out float newHue, out float newSaturation, out float newBrightness);

        // Gray has no hue and black has no saturation, so keep the old ones
        if (newSaturation > 0f && newBrightness > 0f) { hue = newHue; }
        if (newBrightness > 0f) { saturation = newSaturation; }
        brightness = newBrightness;
    }

    void UpdateVisuals()
    {
        UpdateSvTexture();

        float handleRadius = hueRing.rectTransform.rect.width / 2f * (1f + innerRadiusRatio) / 2f;
        float angle = hue * 2f * Mathf.PI;
        hueHandle.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * handleRadius;

        Vector2 svSize = svSquare.rectTransform.rect.size;
        svHandle.anchoredPosition = new Vector2((saturation - 0.5f) * svSize.x, (brightness - 0.5f) * svSize.y);

        Color32 color = GetColor();
        hueHandleFill.color = Color.HSVToRGB(hue, 1f, 1f);
        svHandleFill.color = color;
        previewImage.color = color;
        hexInputField.SetTextWithoutNotify("#" + ColorUtility.ToHtmlStringRGB(color));
    }

    void CreateRingTexture()
    {
        ringTexture = new Texture2D(ringTextureSize, ringTextureSize, TextureFormat.RGBA32, false);
        ringTexture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[ringTextureSize * ringTextureSize];
        float outerRadius = ringTextureSize / 2f;
        float innerRadius = outerRadius * innerRadiusRatio;

        for (int y = 0; y < ringTextureSize; y++)
        {
            for (int x = 0; x < ringTextureSize; x++)
            {
                Vector2 offset = new Vector2(x + 0.5f - outerRadius, y + 0.5f - outerRadius);
                float distance = offset.magnitude;
                float pixelHue = Mathf.Repeat(Mathf.Atan2(offset.y, offset.x) / (2f * Mathf.PI), 1f);

                // Fade over one pixel at both edges so the ring looks smooth
                Color color = Color.HSVToRGB(pixelHue, 1f, 1f);
                color.a = Mathf.Clamp01(outerRadius - distance) * Mathf.Clamp01(distance - innerRadius);
                pixels[y * ringTextureSize + x] = color;
            }
        }

        ringTexture.SetPixels32(pixels);
        ringTexture.Apply(false, true);
        hueRing.texture = ringTexture;
    }

    void UpdateSvTexture()
    {
        if (Mathf.Approximately(svTextureHue, hue)) { return; }
        svTextureHue = hue;

        Color32[] pixels = new Color32[svTextureSize * svTextureSize];
        for (int y = 0; y < svTextureSize; y++)
        {
            for (int x = 0; x < svTextureSize; x++)
            {
                pixels[y * svTextureSize + x] = Color.HSVToRGB(hue, x / (svTextureSize - 1f), y / (svTextureSize - 1f));
            }
        }

        svTexture.SetPixels32(pixels);
        svTexture.Apply(false);
    }
}
