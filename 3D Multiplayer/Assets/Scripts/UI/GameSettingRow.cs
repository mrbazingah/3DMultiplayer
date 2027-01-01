using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSettingRow : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI labelText;
    [Header("Number")]
    [SerializeField] Button resetButton;
    [SerializeField] TextMeshProUGUI valueText;
    [SerializeField] HoldButton minusButton;
    [SerializeField] HoldButton plusButton;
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
        resetButton.onClick.AddListener(() => GameSettings.Instance.ResetValue(definition.Id));
        minusButton.OnStep += () => ChangeNumber(-1);
        plusButton.OnStep += () => ChangeNumber(1);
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

    void ChangeNumber(int direction)
    {
        GameSettings.Instance.SetValue(definition.Id, GetNextStep(GameSettings.Instance.GetValue(definition.Id), direction));
        Refresh();
    }

    // Always lands on a multiple of the step, also when the minimum is not one
    float GetNextStep(float value, int direction)
    {
        float steps = value / definition.Step;
        return (direction > 0 ? Mathf.Floor(steps) + 1f : Mathf.Ceil(steps) - 1f) * definition.Step;
    }

    string GetValueText(float value)
    {
        if (!definition.IsTime) { return value.ToString("0.##", CultureInfo.InvariantCulture); }

        int seconds = Mathf.RoundToInt(value);
        return seconds < 60 ? $"{seconds}s" : $"{seconds / 60}m {seconds % 60}s";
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

        resetButton.gameObject.SetActive(canEdit);
        minusButton.gameObject.SetActive(canEdit);
        plusButton.gameObject.SetActive(canEdit);

        valueText.text = GetValueText(value);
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
