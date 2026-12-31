using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Used by both the number row and the choice row prefab, each only has the references for its own type
public class GameSettingRow : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI labelText;
    [Header("Number")]
    [SerializeField] TMP_InputField inputField;
    [SerializeField] Button minusButton;
    [SerializeField] Button plusButton;
    [SerializeField] TextMeshProUGUI unitText;
    [Header("Choice")]
    [SerializeField] Button optionTemplate;
    [SerializeField] Color selectedColor;
    [SerializeField] Color selectedTextColor;
    [SerializeField] Color normalColor;
    [SerializeField] Color normalTextColor;
    [SerializeField] Color unavailableColor;
    [SerializeField] Color unavailableTextColor;

    readonly List<Button> optionButtons = new List<Button>();

    GameSettingDefinition definition;

    public void Setup(GameSettingDefinition newDefinition)
    {
        definition = newDefinition;
        labelText.text = definition.Label;

        if (definition.Type == GameSettingType.Choice)
        {
            CreateOptions();
        }
        else
        {
            SetupNumber();
        }
    }

    void SetupNumber()
    {
        unitText.text = definition.Unit;

        inputField.contentType = definition.AllowDecimals ? TMP_InputField.ContentType.DecimalNumber : TMP_InputField.ContentType.IntegerNumber;
        inputField.onEndEdit.AddListener(OnNumberEntered);
        minusButton.onClick.AddListener(() => ChangeNumber(-definition.Step));
        plusButton.onClick.AddListener(() => ChangeNumber(definition.Step));
    }

    void CreateOptions()
    {
        for (int i = 0; i < definition.Options.Length; i++)
        {
            int optionIndex = i;
            GameSettingOption option = definition.Options[i];

            Button button = Instantiate(optionTemplate, optionTemplate.transform.parent);
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<TextMeshProUGUI>().text = option.IsAvailable ? option.Label : option.Label + " (coming soon)";
            button.onClick.AddListener(() => GameSettings.Instance.SetValue(definition.Id, optionIndex));
            optionButtons.Add(button);
        }
    }

    void ChangeNumber(float change)
    {
        GameSettings.Instance.SetValue(definition.Id, GameSettings.Instance.GetValue(definition.Id) + change);
        Refresh();
    }

    void OnNumberEntered(string text)
    {
        // Hiding the menu while typing also ends the edit, which should not apply a half-typed number
        if (!inputField.gameObject.activeInHierarchy) { return; }

        if (float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
        {
            GameSettings.Instance.SetValue(definition.Id, value);
        }

        // Also puts the current value back if the text was invalid
        Refresh();
    }

    public void Refresh()
    {
        bool canEdit = GameSettings.Instance.CanEdit();
        float value = GameSettings.Instance.GetValue(definition.Id);

        if (definition.Type == GameSettingType.Choice)
        {
            RefreshOptions(Mathf.RoundToInt(value), canEdit);
            return;
        }

        inputField.interactable = canEdit;
        minusButton.gameObject.SetActive(canEdit);
        plusButton.gameObject.SetActive(canEdit);

        if (!inputField.isFocused)
        {
            inputField.SetTextWithoutNotify(value.ToString("0.##", CultureInfo.InvariantCulture));
        }
    }

    void RefreshOptions(int selectedOption, bool canEdit)
    {
        for (int i = 0; i < optionButtons.Count; i++)
        {
            bool isAvailable = definition.Options[i].IsAvailable;
            optionButtons[i].interactable = canEdit && isAvailable;

            Color color = isAvailable ? normalColor : unavailableColor;
            Color textColor = isAvailable ? normalTextColor : unavailableTextColor;
            if (i == selectedOption)
            {
                color = selectedColor;
                textColor = selectedTextColor;
            }

            optionButtons[i].image.color = color;
            optionButtons[i].GetComponentInChildren<TextMeshProUGUI>().color = textColor;
        }
    }
}
