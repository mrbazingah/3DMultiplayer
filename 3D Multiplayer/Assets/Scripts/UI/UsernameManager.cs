using TMPro;
using UnityEngine;

public class UsernameManager : MonoBehaviour
{
    const string saveKey = "_Username";
    const string defaultUsername = "Player";

    [SerializeField] GameObject usernamePanel;
    [SerializeField] TMP_InputField usernameInputField;

    void Start()
    {
        usernameInputField.text = GetUsername();
        OnCloseClicked();
    }

    public void OnUsernameEdited(string text)
    {
        string username = string.IsNullOrWhiteSpace(text) ? defaultUsername : text.Trim();

        usernameInputField.text = username;
        PlayerPrefs.SetString(saveKey, username);
    }

    public void OnOpenClicked()
    {
        usernamePanel.SetActive(true);
    }

    public void OnCloseClicked()
    {
        usernamePanel.SetActive(false);
    }

    public static string GetUsername()
    {
        return PlayerPrefs.GetString(saveKey, defaultUsername);
    }
}
