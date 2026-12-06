using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerUIManager : NetworkBehaviour
{
    public static string SaveKey = "PlayerUI";

    [Header("HUD")]
    [SerializeField] TextMeshProUGUI healthText;
    [SerializeField] TextMeshProUGUI ammoText;
    [SerializeField] GameObject playerCanvas;
    [SerializeField] GameObject interactField;
    [SerializeField] GameObject lockRotField;
    [SerializeField] GameObject tauntField;
    [SerializeField] GameObject crossair;
    [Header("Pause Menu")]
    [SerializeField] GameObject pauseMenu;
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject optionsPanel;
    [SerializeField] GameObject controlsPanel;
    [Space]
    [SerializeField] Slider sfxSlider;
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sensitivitySlider;
    [Header("Field Pos")]
    [SerializeField] Vector3 startPos;
    [SerializeField] float yOffset;

    TextMeshProUGUI interactFieldText;
    TextMeshProUGUI lockRotFieldText;
    TextMeshProUGUI tauntFieldText;

    bool pauseMenuActive;
    bool canPause;

    List<RectTransform> keyFields;
    List<GameObject> menus;

    PlayerMovement myMovement;
    LobbyUIManager lobbyUIManager;

    void Awake()
    {
        myMovement = GetComponent<PlayerMovement>();

        if (PlayerPrefs.HasKey(SaveKey + "_SfxVolume"))
        {
            float value = PlayerPrefs.GetFloat(SaveKey + "_SfxVolume");
            sfxSlider.value = value;
            AudioManager.Instance.SetSfxVolume(value);
        }

        if (PlayerPrefs.HasKey(SaveKey + "_MusicVolume"))
        {
            float value = PlayerPrefs.GetFloat(SaveKey + "_MusicVolume");
            musicSlider.value = value;
            AudioManager.Instance.SetMusicVolume(value);
        }

        interactFieldText = interactField.GetComponent<TextMeshProUGUI>();
        lockRotFieldText = lockRotField.GetComponent<TextMeshProUGUI>();
        tauntFieldText = tauntField.GetComponent<TextMeshProUGUI>();

        keyFields = new List<RectTransform> {interactField.GetComponent<RectTransform>(), lockRotField.GetComponent<RectTransform>(), tauntField.GetComponent<RectTransform>() };

        canPause = true;

        SetAmmoTextActive(false);
        SetHealthTextActive(false);
        SetInteractField(false, "");
        SetLockRotField(false, "");

        menus = new List<GameObject> { pausePanel, optionsPanel, controlsPanel };
        foreach (GameObject menu in menus)
        {
            if (menu == null || menu == pausePanel) { continue; }
            menu.SetActive(false);
        }

        pauseMenu.SetActive(false); 
        pausePanel.SetActive(true);
    }

    public override void OnNetworkSpawn()
    {
        playerCanvas.SetActive(IsOwner);
    }

    void Start()
    {
        lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();

        // Placed here so it syncs with the PlayerPrefs load in PlayerMovement
        sensitivitySlider.value = myMovement.GetLookSpeed();
    }

    #region HUD
    public void SetHealthTextActive(bool isActive)
    {
        healthText.gameObject.SetActive(isActive);
    }

    public void SetAmmoTextActive(bool isActive)
    {
        ammoText.gameObject.SetActive(isActive);
    }

    public void UpdateHealthText(string currentHealth)
    {
        healthText.text = currentHealth;
    }

    public void UpdateAmmoText(string newAmmo, string maxAmmo)
    {
        ammoText.text = newAmmo + "/" + maxAmmo;
    }
    #endregion

    #region Fields
    void Update()
    {
        SortFields();
    }

    void SortFields()
    {
        List<RectTransform> activeFields = new List<RectTransform>();
        foreach (RectTransform rt in keyFields)
        {
            if (rt == null) { continue; }

            if (rt.gameObject.activeInHierarchy)
            {
                activeFields.Add(rt);
            }
            else
            {
                activeFields.Remove(rt);
            }
        }

        for (int i = 0; i < activeFields.Count; i++)
        {
            Vector3 offset = new Vector3(0, i * -yOffset, 0);
            activeFields[i].anchoredPosition = startPos + offset;
        }
    }

    public void SetInteractField(bool isActive, string action)
    {
        SetField(interactField, interactFieldText, "E", isActive, action);
    }

    public void SetLockRotField(bool isActive, string action)
    {
        SetField(lockRotField, lockRotFieldText, "R", isActive, action);
    }

    public void SetTauntField(bool isActive, string action)
    {
        SetField(tauntField, tauntFieldText, "T", isActive, action);
    }

    void SetField(GameObject field, TextMeshProUGUI fieldText, string key, bool isActive, string action)
    {
        field.SetActive(isActive);
        fieldText.text = $"[{key}] {action}";
    }
    #endregion

    public void OnEscape(InputValue value)
    {
        if (!IsOwner || !canPause) { return; }

        foreach (GameObject menu in menus)
        {
            if (menu == null) { continue; }
            if (menu.activeInHierarchy) 
            {
                menu.transform.Find("Return Button").GetComponent<Button>().onClick.Invoke();
                return;
            }
        }

        if (lobbyUIManager != null && lobbyUIManager.GetIsOpen())
        {
            lobbyUIManager.OpenCloseCanvas(gameObject);
            return;
        }

        OpenClosePauseMenu();
    }

    void OpenClosePauseMenu()
    {
        pauseMenuActive = !pauseMenuActive;
        pauseMenu.SetActive(pauseMenuActive);
        SetCanMoveRpc(!pauseMenuActive);
        SetCrossairVisibleRpc(!pauseMenuActive);
    }

    [Rpc(SendTo.Owner)]
    public void SetCanMoveRpc(bool canMove)
    {
        myMovement.SetCanMove(canMove && !pauseMenuActive);
    }

    [Rpc(SendTo.Owner)]
    public void SetCrossairVisibleRpc(bool isVisible)
    {
        crossair.SetActive(isVisible && !pauseMenuActive);
    }

    public void OnResumeButtonClicked()
    {
        if (!IsOwner) { return; }

        OpenClosePauseMenu();
    }

    public void OnOptionsButtonClicked()
    {
        if (!IsOwner) { return; }

        Debug.Log("Options Button Clicked");
    }

    public void OnMainMenuButtonClicked()
    {
        if (!IsOwner) { return; }

        Debug.Log("Main Menu Button Clicked");

        string sceneName = ConnectionManager.Instance.mainMenuSceneName;
        ConnectionManager.Instance.LeaveGame(sceneName);
    }

    public void OnMenu(GameObject menu)
    {
        menu.SetActive(!menu.activeSelf);
    }

    public void OnSfxSliderChanged()
    {
        if (!IsOwner) { return; }
        
        float value = sfxSlider.value;
        AudioManager.Instance.SetSfxVolume(value);

        PlayerPrefs.SetFloat(SaveKey + "_SfxVolume", value);
    }

    public void OnMusicSliderChanged()
    {
        if (!IsOwner) { return; }

        float value = musicSlider.value;
        AudioManager.Instance.SetMusicVolume(value);

        PlayerPrefs.SetFloat(SaveKey + "_MusicVolume", value);
    }

    public void OnSensitivitySliderChanged()
    {
        if (!IsOwner) { return; }

        float value = sensitivitySlider.value;
        myMovement.SetSensitivity(value);

        PlayerPrefs.SetFloat(SaveKey + "_Sensitivity", value);
    }

    public void OnQuitButtonClicked()
    {
        if (!IsOwner) { return; }

        ConnectionManager.Instance.LeaveGame();

        Application.Quit();
    }

    public void SetCanPause(bool b)
    {
        canPause = b;

        if (!b)
        {
            pauseMenuActive = false;
            pauseMenu.SetActive(false);
        }
    }
}