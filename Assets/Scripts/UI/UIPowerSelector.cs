using System.Collections.Generic;
using Terresquall;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(ToggleGroup))]
public class UIPowerSelector : MonoBehaviour
{
    public PowerUpData defaultPowerUp;
    public static PowerUpData selectedPowerUp;

    [Header("Template")]
    public Toggle toggleTemplate;

    [Tooltip("Name of tick container (e.g., 'Tick Boxes')")]
    public string tickContainerName = "Tick Boxes";

    [Tooltip("Name pattern of tick images (e.g., 'tick')")]
    public string tickImageName = "tick";

    Dictionary<PowerUpData, List<Image>> cachedTicks = new Dictionary<PowerUpData, List<Image>>();
    Dictionary<PowerUpData, Toggle> cachedTogglesButtons = new Dictionary<PowerUpData, Toggle>();

    private int purchasedLevel = 0;
    private int previewLevel = 1;
    private bool subscribedToSaveManager = false;

    [Header("Description Box")]
    public TextMeshProUGUI powerName;
    public TextMeshProUGUI powerDescription;
    public Image selectedPowerIcon;
    public TextMeshProUGUI powerPrice;
    public Button buyButton;

    // Cached reference to any TextMeshProUGUI inside the buy button (optional)
    private TextMeshProUGUI buyButtonText;

    void Start()
    {
        SubscribeToSaveManagerIfAvailable();

        // If SaveManager is already available, initialize now; otherwise defer
        if (SaveManager.Instance != null)
        {
            SyncTicksForAll();
            if (defaultPowerUp)
                Select(defaultPowerUp);
        }
        else
        {
            // Set the selected power locally and wait for SaveManager to trigger full refresh.
            if (defaultPowerUp)
                selectedPowerUp = defaultPowerUp;
        }

        // Ensure buy button is not interactable until SaveManager is ready
        if (buyButton != null)
        {
            buyButtonText = buyButton.GetComponentInChildren<TextMeshProUGUI>();
            if (SaveManager.Instance == null)
                SetLoadingState(true);
        }
    }

    void OnDestroy()
    {
        UnsubscribeFromSaveManager();
    }

    void Update()
    {
        // If SaveManager wasn't available during Start, try to subscribe when it appears.
        if (!subscribedToSaveManager)
            SubscribeToSaveManagerIfAvailable();
    }

    void SubscribeToSaveManagerIfAvailable()
    {
        if (SaveManager.Instance != null && !subscribedToSaveManager)
        {
            SaveManager.Instance.OnPowerUpsChanged += SyncTicksForAll;
            SaveManager.Instance.OnPowerUpsChanged += RefreshUIAfterLoad;
            subscribedToSaveManager = true;
            // Sync now that we have save data available.
            SyncTicksForAll();
            RefreshUIAfterLoad();
        }
    }

    void UnsubscribeFromSaveManager()
    {
        if (subscribedToSaveManager && SaveManager.Instance != null)
        {
            SaveManager.Instance.OnPowerUpsChanged -= SyncTicksForAll;
            SaveManager.Instance.OnPowerUpsChanged -= RefreshUIAfterLoad;
        }
        subscribedToSaveManager = false;
    }

    void RefreshUIAfterLoad()
    {
        if (selectedPowerUp != null)
        {
            purchasedLevel = SaveManager.Instance.GetLevel(selectedPowerUp);
            previewLevel = Mathf.Clamp(purchasedLevel + 1, 1, selectedPowerUp.maxLevel);
            RefreshUI();
            // Enable buy button only after UI has been refreshed with save data
            if (buyButton != null)
            {
                SetLoadingState(false);
                Debug.Log(
                    $"UIPowerSelector: save loaded, enabled buy button at: {Time.realtimeSinceStartup}"
                );
            }
        }
    }

    void SetLoadingState(bool loading)
    {
        if (buyButton != null)
            buyButton.interactable = !loading;

        if (powerPrice != null)
            powerPrice.text = loading ? "Loading..." : powerPrice.text;

        if (buyButtonText != null)
            buyButtonText.text = loading ? "Loading..." : "Buy";
    }

    Toggle FindToggle(PowerUpData powerUp)
    {
        if (cachedTogglesButtons.ContainsKey(powerUp))
            return cachedTogglesButtons[powerUp];

        foreach (Transform child in transform)
        {
            // First try direct name match on the toggle GameObject
            if (child.name == powerUp.name)
            {
                if (child.TryGetComponent(out Toggle toggle))
                {
                    cachedTogglesButtons[powerUp] = toggle;
                    return toggle;
                }

                return null;
            }

            // Otherwise try to match by the displayed Name text under Content/Name
            if (child.TryGetComponent(out Toggle t2))
            {
                Transform content = child.Find("Content");
                if (content != null)
                {
                    Transform nameTransform = content.Find("Name");
                    if (
                        nameTransform != null
                        && nameTransform.TryGetComponent(out TextMeshProUGUI nameText)
                    )
                    {
                        if (nameText.text == powerUp.name)
                        {
                            cachedTogglesButtons[powerUp] = t2;
                            return t2;
                        }
                    }
                }
            }
        }

        Debug.LogWarning($"Could not find toggle for power up {powerUp.name}");
        return null;
    }

    List<Image> FindTicks(PowerUpData powerUp)
    {
        if (cachedTicks.ContainsKey(powerUp))
            return cachedTicks[powerUp];

        List<Image> ticks = new List<Image>();

        Toggle toggleButton = FindToggle(powerUp);
        if (toggleButton == null)
            return ticks;

        Transform content = toggleButton.transform.Find("Content");

        if (content == null)
        {
            Debug.LogWarning($"Could not find content for power up {powerUp.name}");
            return ticks;
        }

        Transform tickBoxesContainer = content.Find(tickContainerName);
        if (tickBoxesContainer == null)
        {
            Debug.LogWarning($"Could not find '{tickContainerName}' under {powerUp.name}/Content");
            return ticks;
        }

        foreach (Transform box in tickBoxesContainer)
        {
            foreach (Transform child in box)
            {
                if (child.name.ToLower().Contains(tickImageName.ToLower()))
                {
                    Image img = child.GetComponent<Image>();
                    if (img != null)
                        ticks.Add(img);
                }
            }
        }

        cachedTicks[powerUp] = ticks;

        Debug.LogWarning($"Found {ticks.Count} ticks for power up {powerUp.name}");
        return ticks;
    }

    public void SyncTicksForAll()
    {
        if (SaveManager.Instance == null)
            return;

#if UNITY_EDITOR
        PowerUpData[] allPowerUps = GetAllPowerUps();
        foreach (PowerUpData powerUp in allPowerUps)
        {
            SyncTicks(powerUp);
        }
#else
        if (selectedPowerUp != null)
            SyncTicksForPowerUp(selectedPowerUp);
#endif
    }

    void SyncTicks(PowerUpData powerUp)
    {
        if (powerUp == null)
            return;

        if (SaveManager.Instance == null)
            return;

        int currentLevel = SaveManager.Instance.GetLevel(powerUp);
        List<Image> ticks = FindTicks(powerUp);

        for (int i = 0; i < ticks.Count; i++)
        {
            if (ticks[i] != null)
                ticks[i].gameObject.SetActive(i < currentLevel);
        }
    }

    public void Select(PowerUpData powerUp)
    {
        if (!powerUp)
            return;

        selectedPowerUp = powerUp;

        if (SaveManager.Instance != null)
        {
            purchasedLevel = SaveManager.Instance.GetLevel(powerUp);
        }
        else
        {
            purchasedLevel = 0;
            // SaveManager not yet available; purchasedLevel remains 0 until save loads.
        }

        previewLevel = Mathf.Clamp(purchasedLevel + 1, 1, powerUp.maxLevel);

        RefreshUI();
    }

    void RefreshUI()
    {
        if (!selectedPowerUp)
            return;

        Item.LevelData levelData;

        if (purchasedLevel >= selectedPowerUp.maxLevel)
        {
            levelData = selectedPowerUp.GetLevelData(selectedPowerUp.maxLevel);
            powerPrice.text = "MAX";

            if (buyButton != null)
                buyButton.gameObject.SetActive(false);
        }
        else
        {
            levelData = selectedPowerUp.GetLevelData(previewLevel);

            float cost = selectedPowerUp.GetCost(purchasedLevel);
            powerPrice.text = cost.ToString("0");

            if (buyButton != null)
                buyButton.gameObject.SetActive(true);
        }

        powerName.text = selectedPowerUp.name;
        powerDescription.text = levelData.description;
        if (selectedPowerIcon != null)
            selectedPowerIcon.sprite = selectedPowerUp.icon;

        UpdateLevelTicks();
    }

    void UpdateLevelTicks()
    {
        if (!selectedPowerUp)
            return;

        List<Image> ticks = FindTicks(selectedPowerUp);

        for (int i = 0; i < ticks.Count; i++)
        {
            if (ticks[i] != null)
                ticks[i].gameObject.SetActive(i < purchasedLevel);
        }
    }

    public void Buy()
    {
        if (!selectedPowerUp)
            return;

        if (SaveManager.Instance == null)
        {
            Debug.LogWarning("SaveManager not initialized. Can't purchase power up yet.");
            return;
        }

        if (purchasedLevel >= selectedPowerUp.maxLevel)
        {
            powerPrice.text = "MAX";
            if (buyButton != null)
                buyButton.gameObject.SetActive(false);
            return;
        }

        float cost = selectedPowerUp.GetCost(purchasedLevel);
        if (!SaveManager.Instance.TrySpendCoins(cost))
        {
            Debug.Log("Not enough coins to purchase this power up.");
            return;
        }

        SaveManager.Instance.LevelUp(selectedPowerUp);

        purchasedLevel = SaveManager.Instance.GetLevel(selectedPowerUp);
        previewLevel = Mathf.Clamp(purchasedLevel + 1, 1, selectedPowerUp.maxLevel);

        RefreshUI();

        Bench.SaveGame(Bench.currentSlot, true);
    }

    public static PowerUpData GetSelected()
    {
        return selectedPowerUp;
    }

#if UNITY_EDITOR
    public static PowerUpData[] GetAllPowerUps()
    {
        List<PowerUpData> powerUps = new List<PowerUpData>();
        string[] guids = AssetDatabase.FindAssets("t:PowerUpData");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            PowerUpData powerUp = AssetDatabase.LoadAssetAtPath<PowerUpData>(path);
            if (powerUp != null)
                powerUps.Add(powerUp);
        }
        return powerUps.ToArray();
    }
#endif
}
