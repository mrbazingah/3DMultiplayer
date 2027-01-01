using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class GameSettings : NetworkBehaviour
{
    public static GameSettings Instance { get; private set; }

    public const string GameModeId = "GameMode";
    public const string TeamSelectionId = "TeamSelection";
    public const string HideTimeId = "HideTime";
    public const string SearchTimeId = "SearchTime";
    public const string MaxDecoysId = "MaxDecoys";

    const string saveKeyPrefix = "_GameSetting_";

    // The order must match the options of the setting with the same name
    public enum GameMode { Elimination, Infection }
    public enum TeamSelection { Random, PlayersChoose }

    [SerializeField] List<GameSettingDefinition> definitions = new List<GameSettingDefinition>();
    [Tooltip("The abilities on this prefab get their own duration and cooldown settings")]
    [SerializeField] AbilityManager playerPrefab;

    public event Action OnSettingsChanged;

    // One value per entry in allDefinitions, in the same order
    NetworkList<float> values;

    readonly List<GameSettingDefinition> allDefinitions = new List<GameSettingDefinition>();
    readonly Dictionary<string, int> indexById = new Dictionary<string, int>();

    void Awake()
    {
        Instance = this;
        values = new NetworkList<float>();

        foreach (GameSettingDefinition definition in definitions)
        {
            AddDefinition(definition);
        }

        AddAbilityDefinitions(playerPrefab.GetHunterAbilities(), "Hunter abilities");
        AddAbilityDefinitions(playerPrefab.GetPropAbilities(), "Hider abilities");
    }

    void AddAbilityDefinitions(Ability[] abilities, string section)
    {
        foreach (Ability ability in abilities)
        {
            if (ability == null) { continue; }

            string abilityName = ability.GetAbilityName();
            if (ability.HasDuration())
            {
                AddDefinition(new GameSettingDefinition(ability.GetDurationSettingId(), section, abilityName + " duration", ability.GetDefaultDuration()));
            }

            AddDefinition(new GameSettingDefinition(ability.GetCooldownSettingId(), section, abilityName + " cooldown", ability.GetDefaultCooldown()));
        }
    }

    void AddDefinition(GameSettingDefinition definition)
    {
        if (indexById.ContainsKey(definition.Id))
        {
            Debug.LogError("[GameSettings] Two settings have the id " + definition.Id);
            return;
        }

        indexById.Add(definition.Id, allDefinitions.Count);
        allDefinitions.Add(definition);
    }

    public override void OnNetworkSpawn()
    {
        values.OnListChanged += OnValuesChanged;

        if (IsServer && values.Count == 0)
        {
            foreach (GameSettingDefinition definition in allDefinitions)
            {
                values.Add(LoadSavedValue(definition));
            }
        }

        OnSettingsChanged?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        values.OnListChanged -= OnValuesChanged;
    }

    void OnValuesChanged(NetworkListEvent<float> changeEvent)
    {
        OnSettingsChanged?.Invoke();
    }

    public float GetValue(string id)
    {
        if (!indexById.TryGetValue(id, out int index))
        {
            Debug.LogError("[GameSettings] No setting has the id " + id);
            return 0f;
        }

        GameSettingDefinition definition = allDefinitions[index];
        float value = IsSpawned && index < values.Count ? values[index] : definition.DefaultValue;

        if (definition.Type == GameSettingType.Choice) { return value; }

        return Mathf.Clamp(value, definition.Min, GetMax(definition));
    }

    public float GetMax(GameSettingDefinition definition)
    {
        return definition.MaxIsSearchTime ? GetValue(SearchTimeId) : definition.Max;
    }

    public bool GetPlayersChooseTeam()
    {
        return Mathf.RoundToInt(GetValue(TeamSelectionId)) == (int)TeamSelection.PlayersChoose;
    }

    public List<GameSettingDefinition> GetDefinitions()
    {
        return allDefinitions;
    }

    public static string GetTimeText(int seconds)
    {
        return seconds < 60 ? $"{seconds}s" : $"{seconds / 60}m {seconds % 60}s";
    }

    public bool CanEdit()
    {
        if (!IsSpawned || !IsServer || GameManager.Instance.GetGameStarted()) { return false; }

        return TeamSelectManager.Instance == null || !TeamSelectManager.Instance.GetIsOpen();
    }

    public void SetValue(string id, float value)
    {
        if (!CanEdit() || !indexById.TryGetValue(id, out int index)) { return; }

        GameSettingDefinition definition = allDefinitions[index];
        if (!TrySanitize(definition, value, out float newValue)) { return; }

        if (definition.MaxIsSearchTime)
        {
            newValue = Mathf.Min(newValue, GetMax(definition));
        }

        // Saving an unchanged value would replace a saved one that is only lowered by a short search time
        if (newValue == GetValue(id)) { return; }

        values[index] = newValue;

        PlayerPrefs.SetFloat(saveKeyPrefix + id, newValue);
        PlayerPrefs.Save();
    }

    public void ResetValue(string id)
    {
        if (!CanEdit() || !indexById.TryGetValue(id, out int index)) { return; }

        values[index] = allDefinitions[index].DefaultValue;

        PlayerPrefs.DeleteKey(saveKeyPrefix + id);
        PlayerPrefs.Save();
    }

    public void ResetAllValues()
    {
        foreach (GameSettingDefinition definition in allDefinitions)
        {
            ResetValue(definition.Id);
        }
    }

    float LoadSavedValue(GameSettingDefinition definition)
    {
        string saveKey = saveKeyPrefix + definition.Id;
        if (!PlayerPrefs.HasKey(saveKey)) { return definition.DefaultValue; }

        return TrySanitize(definition, PlayerPrefs.GetFloat(saveKey), out float value) ? value : definition.DefaultValue;
    }

    bool TrySanitize(GameSettingDefinition definition, float value, out float result)
    {
        result = definition.DefaultValue;
        if (float.IsNaN(value) || float.IsInfinity(value)) { return false; }

        if (definition.Type == GameSettingType.Choice)
        {
            int option = Mathf.RoundToInt(value);
            if (option < 0 || option >= definition.Options.Length || !definition.Options[option].IsAvailable) { return false; }

            result = option;
            return true;
        }

        // The highest search time, not the current one, because GetValue clamps to the current one
        float max = definition.MaxIsSearchTime ? allDefinitions[indexById[SearchTimeId]].Max : definition.Max;
        result = Mathf.Clamp(definition.AllowDecimals ? value : Mathf.Round(value), definition.Min, max);
        return true;
    }
}
