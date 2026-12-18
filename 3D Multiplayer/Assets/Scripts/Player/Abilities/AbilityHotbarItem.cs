using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class AbilityHotbarItem : MonoBehaviour
{
    [SerializeField] Image iconImage;
    [SerializeField] Sprite propIcon;
    [SerializeField] Sprite hunterIcon;
    [SerializeField] Image timer;
    [SerializeField] TextMeshProUGUI inputText;
    [SerializeField] int abilityIndex;
    [SerializeField] PlayerInput playerInput;
    [SerializeField] InputActionReference actionRef;

    bool isHunter;
    float cooldown;
    float currentCooldown;

    AbilityManager myAbilityManager;
    GameManager gameManager;

    void Awake()
    {
        myAbilityManager = GetComponentInParent<AbilityManager>();
    }

    void Start()
    {
        gameManager = FindFirstObjectByType<GameManager>();
    }

    public void UpdateTeamIcons(GameManager.Team team)
    {
        if (team == GameManager.Team.None || hunterIcon == null || propIcon == null || !gameManager.GetGameStarted()) { return; }

        isHunter = team == GameManager.Team.Hunters;
        iconImage.sprite = isHunter ? hunterIcon : propIcon;
    }

    void Update()
    {
        if (!gameManager.GetGameStarted()) { return; }

        UpdateTimer();
        UpdateInput();
    }

    void UpdateTimer()
    {
        currentCooldown = myAbilityManager.GetTeamAbilities()[abilityIndex].GetCooldownRemaining();
        timer.fillAmount = currentCooldown / cooldown;
    }

    void UpdateInput()
    {
        string path = actionRef.action.bindings[0].effectivePath;
        inputText.text = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
    }
}
