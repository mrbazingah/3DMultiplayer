using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerUIManager : NetworkBehaviour
{
    [Header("HUD")]
    [SerializeField] TextMeshProUGUI healthText;
    [SerializeField] TextMeshProUGUI ammoText;
    [SerializeField] GameObject playerCanvas;
    [SerializeField] GameObject crossair;
    [SerializeField] GameObject abilityHotbar;
    [SerializeField] RectTransform[] inputIndicators;
    [Header("Pause Menu")]
    [SerializeField] GameObject pauseMenu;
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject optionsPanel;
    [SerializeField] GameObject controlsPanel;
    [Space]
    [SerializeField] Slider sfxSlider;
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sensitivitySlider;
    [Header("Indicator Pos")]
    [SerializeField] Vector3 startPos;
    [SerializeField] float yOffset;

    bool pauseMenuActive;
    bool canPause;
    
    List<GameObject> menus;

    PlayerMovement myMovement;
    LobbyUIManager lobbyUIManager;
    PlayerData myData;

    void Awake()
    {
        myMovement = GetComponent<PlayerMovement>();
        myData = GetComponent<PlayerData>();

        float sfx = PlayerPrefs.GetFloat("_SfxVolume", AudioManager.Instance.GetSfxVolume());
        sfxSlider.value = sfx;
        AudioManager.Instance.SetSfxVolume(sfx);

        float music = PlayerPrefs.GetFloat("_MusicVolume", AudioManager.Instance.GetMusicVolume());
        musicSlider.value = music;
        AudioManager.Instance.SetMusicVolume(music);

        canPause = true;

        SetAmmoTextActive(false);
        SetHealthTextActive(false);

        menus = new List<GameObject> { pausePanel, optionsPanel, controlsPanel };
        foreach (GameObject menu in menus)
        {
            if (menu == null || menu == pausePanel) { continue; }
            menu.SetActive(false);
        }

        pauseMenu.SetActive(false); 
        pausePanel.SetActive(true);
        abilityHotbar.SetActive(false);
    }

    public override void OnNetworkSpawn()
    {
        playerCanvas.SetActive(IsOwner);
    }

    void Start()
    {
        lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();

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

    void Update()
    {
        SortIndicators();
        abilityHotbar.SetActive(myData.GetPlayerTeam().Value != GameManager.Team.None);
    }

    void SortIndicators()
    {
        List<RectTransform> activeFields = new List<RectTransform>();
        foreach (RectTransform rt in inputIndicators)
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
    public void ClosePanelsRpc()
    {
        ClosePanels();
    }

    public void ClosePanels()
    {
        if (lobbyUIManager != null && lobbyUIManager.GetIsOpen())
        {
            lobbyUIManager.OpenCloseCanvas(gameObject);
        }

        if (!pauseMenuActive) { return; }

        // So the next pause opens on the main panel, not on options or controls
        foreach (GameObject menu in menus)
        {
            if (menu != null) { menu.SetActive(menu == pausePanel); }
        }

        OpenClosePauseMenu();
    }

    [Rpc(SendTo.Owner)]
    public void SetCanMoveRpc(bool canMove)
    {
        myMovement.SetCanMove(canMove && !pauseMenuActive && !TeamSelectManager.Instance.GetIsOpen());
    }

    [Rpc(SendTo.Owner)]
    public void SetCrossairVisibleRpc(bool isVisible)
    {
        crossair.SetActive(isVisible && !pauseMenuActive && !TeamSelectManager.Instance.GetIsOpen());
    }

    public bool GetPauseMenuActive()
    {
        return pauseMenuActive;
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

        PlayerPrefs.SetFloat("_SfxVolume", value);
    }

    public void OnMusicSliderChanged()
    {
        if (!IsOwner) { return; }

        float value = musicSlider.value;
        AudioManager.Instance.SetMusicVolume(value);

        PlayerPrefs.SetFloat("_MusicVolume", value);
    }

    public void OnSensitivitySliderChanged()
    {
        if (!IsOwner) { return; }

        float value = sensitivitySlider.value;
        myMovement.SetSensitivity(value);

        PlayerPrefs.SetFloat("_Sensitivity", value);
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