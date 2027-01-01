using System;
using UnityEngine;

public enum GameSettingType { Number, Choice }

[Serializable]
public class GameSettingOption
{
    [field: SerializeField] public string Label { get; private set; }
    [field: SerializeField] public bool IsAvailable { get; private set; }
    // Shown when hovering the option, leave empty for no description
    [field: SerializeField, TextArea] public string Description { get; private set; }
}

[Serializable]
public class GameSettingDefinition
{
    [field: SerializeField] public string Id { get; private set; }
    [field: SerializeField] public string Section { get; private set; }
    [field: SerializeField] public string Label { get; private set; }
    // Shown when hovering the row, leave empty for no description
    [field: SerializeField, TextArea] public string Description { get; private set; }
    [field: SerializeField] public GameSettingType Type { get; private set; }
    [field: SerializeField] public float DefaultValue { get; private set; }
    [field: SerializeField] public float Min { get; private set; }
    [field: SerializeField] public float Max { get; private set; }
    [field: SerializeField] public float Step { get; private set; }
    [field: SerializeField] public bool AllowDecimals { get; private set; }
    [field: SerializeField] public bool MaxIsSearchTime { get; private set; }
    [field: SerializeField] public bool IsTime { get; private set; }
    [field: SerializeField] public GameSettingOption[] Options { get; private set; }

    // Used by Unity
    public GameSettingDefinition() { }

    public GameSettingDefinition(string id, string section, string label, float defaultValue)
    {
        Id = id;
        Section = section;
        Label = label;
        Type = GameSettingType.Number;
        DefaultValue = defaultValue;
        Step = 1f;
        MaxIsSearchTime = true;
        IsTime = true;
    }
}
