using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSettingRow : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI labelText;
    [Header("Number")]
    [SerializeField] TMP_InputField inputField;
    [SerializeField] Button minusButton;
    [SerializeField] Button plusButton;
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

    public void Setup(GameSettingDefinition newDefinition, SettingTooltip tooltip)
    {
        definition = newDefinition;
        labelText.text = definition.Label;
        AddDescription(gameObject, definition.Description, tooltip);

        if (definition.Type == GameSettingType.Choice)
        {
            CreateOptions(tooltip);
        }
        else
        {
            SetupNumber();
        }
    }

    void SetupNumber()
    {
        if (definition.IsTime)
        {
            inputField.contentType = TMP_InputField.ContentType.Standard;
        }
        else
        {
            inputField.contentType = definition.AllowDecimals ? TMP_InputField.ContentType.DecimalNumber : TMP_InputField.ContentType.IntegerNumber;
        }

        inputField.onEndEdit.AddListener(OnNumberEntered);
        minusButton.onClick.AddListener(() => ChangeNumber(-definition.Step));
        plusButton.onClick.AddListener(() => ChangeNumber(definition.Step));
    }

    void AddDescription(GameObject hoverObject, string description, SettingTooltip tooltip)
    {
        if (string.IsNullOrEmpty(description)) { return; }

        hoverObject.AddComponent<SettingTooltipTrigger>().Setup(tooltip, description);
    }

    void CreateOptions(SettingTooltip tooltip)
    {
        for (int i = 0; i < definition.Options.Length; i++)
        {
            int optionIndex = i;
            GameSettingOption option = definition.Options[i];

            Button button = Instantiate(optionTemplate, optionTemplate.transform.parent);
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<TextMeshProUGUI>().text = option.IsAvailable ? option.Label : option.Label + " (coming soon)";
            button.onClick.AddListener(() => GameSettings.Instance.SetValue(definition.Id, optionIndex));
            AddDescription(button.gameObject, option.Description, tooltip);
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
        if (!inputField.gameObject.activeInHierarchy) { return; }

        if (TryReadValue(text, out float value))
        {
            GameSettings.Instance.SetValue(definition.Id, value);
        }

        Refresh();
    }

    bool TryReadValue(string text, out float value)
    {
        if (!definition.IsTime)
        {
            return float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        value = 0f;
        MatchCollection numbers = Regex.Matches(text, "[0-9]+");
        if (numbers.Count == 0 || numbers.Count > 2) { return false; }

        // A single number is seconds, unless it is written as minutes
        float first = float.Parse(numbers[0].Value, CultureInfo.InvariantCulture);
        bool hasMinutes = numbers.Count == 2 || text.ToLowerInvariant().Contains("m");
        value = hasMinutes ? first * 60f : first;

        if (numbers.Count == 2)
        {
            value += float.Parse(numbers[1].Value, CultureInfo.InvariantCulture);
        }

        return true;
    }

    string GetValueText(float value)
    {
        if (!definition.IsTime) { return value.ToString("0.##", CultureInfo.InvariantCulture); }

        int seconds = Mathf.RoundToInt(value);
        return $"{seconds / 60} min {seconds % 60} sec";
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
            inputField.SetTextWithoutNotify(GetValueText(value));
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
