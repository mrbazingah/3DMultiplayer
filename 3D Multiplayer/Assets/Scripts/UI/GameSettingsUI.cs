using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSettingsUI : MonoBehaviour
{
    [SerializeField] Transform content;
    [SerializeField] TextMeshProUGUI headerPrefab;
    [SerializeField] GameSettingRow numberRowPrefab;
    [SerializeField] GameSettingRow choiceRowPrefab;
    [SerializeField] TextMeshProUGUI statusText;
    [SerializeField] Button resetAllButton;
    [SerializeField] ScrollRect scrollRect;
    [SerializeField] SettingTooltip tooltip;

    readonly List<GameSettingRow> rows = new List<GameSettingRow>();

    void Start()
    {
        scrollRect.onValueChanged.AddListener(_ => tooltip.Hide());
        resetAllButton.onClick.AddListener(() => GameSettings.Instance.ResetAllValues());
    }

    void OnEnable()
    {
        if (GameSettings.Instance == null || !GameSettings.Instance.IsSpawned) { return; }

        if (rows.Count == 0)
        {
            CreateRows();
        }

        GameSettings.Instance.OnSettingsChanged += Refresh;
        Refresh();

        scrollRect.verticalNormalizedPosition = 1f;
    }

    void OnDisable()
    {
        if (GameSettings.Instance == null) { return; }

        GameSettings.Instance.OnSettingsChanged -= Refresh;
    }

    void CreateRows()
    {
        string currentSection = null;
        foreach (GameSettingDefinition definition in GameSettings.Instance.GetDefinitions())
        {
            if (definition.Section != currentSection)
            {
                currentSection = definition.Section;
                Instantiate(headerPrefab, content).text = currentSection;
            }

            GameSettingRow prefab = definition.Type == GameSettingType.Choice ? choiceRowPrefab : numberRowPrefab;
            GameSettingRow row = Instantiate(prefab, content);
            row.Setup(definition, tooltip);
            rows.Add(row);
        }
    }

    void Refresh()
    {
        foreach (GameSettingRow row in rows)
        {
            row.Refresh();
        }

        statusText.text = GetStatus();
        resetAllButton.gameObject.SetActive(GameSettings.Instance.CanEdit());
    }

    string GetStatus()
    {
        if (!GameSettings.Instance.IsServer) { return "Only the host can change these"; }

        return GameSettings.Instance.CanEdit() ? "" : "Locked during the round";
    }
}
