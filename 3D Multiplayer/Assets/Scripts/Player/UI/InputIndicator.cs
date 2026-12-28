using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputIndicator : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI indicatorText;
    [SerializeField] GameObject indicatorObj;
    [SerializeField] PlayerInput playerInput;
    [SerializeField] InputActionReference actionRef;

    string inputKey;

    void Update()
    {
        string path = actionRef.action.bindings[0].effectivePath;
        inputKey = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
    }

    public void SetIndicator(bool isActive, string action)
    {
        indicatorObj.SetActive(isActive);
        indicatorText.text = $"[{inputKey}] {action}";
    }
}
