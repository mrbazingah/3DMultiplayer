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

    AbilityManager myAbilityManager;

    void Awake()
    {
        myAbilityManager = GetComponentInParent<AbilityManager>();
    }

    public void UpdateTeamIcons(GameManager.Team team)
    {
        if (team == GameManager.Team.None || hunterIcon == null || propIcon == null) { return; }

        isHunter = team == GameManager.Team.Hunters;
        iconImage.sprite = isHunter ? hunterIcon : propIcon;
    }

    void Update()
    {
        UpdateTimer();
        UpdateInput();
    }

    void UpdateTimer()
    {
        Ability[] abilities = myAbilityManager.GetTeamAbilities();
        if (abilities == null) { return; }

        Ability ability = abilities[abilityIndex];
        if (ability.IsDisabled())
        {
            timer.fillAmount = 1f;
        }
        else if (ability.IsActive() && ability.GetDuration() > 0f)
        {
            timer.fillAmount = 1f - ability.GetDurationRemaining() / ability.GetDuration();
        }
        else
        {
            float cooldown = ability.GetCooldown();
            timer.fillAmount = cooldown > 0f ? ability.GetCooldownRemaining() / cooldown : 0f;
        }
    }

    void UpdateInput()
    {
        string path = actionRef.action.bindings[0].effectivePath;
        inputText.text = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
    }
}
