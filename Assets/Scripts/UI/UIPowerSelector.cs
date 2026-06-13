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

    [Header("Description Box")]
    public TextMeshProUGUI powerName;
    public TextMeshProUGUI powerDescription;
    public Image selectedPowerIcon;
    public TextMeshProUGUI powerPrice;
    public Button buyButton;

    void Start()
    {
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnPowerUpsChanged += SyncTicksForAll;
            SaveManager.Instance.OnPowerUpsChanged += RefreshUIAfterLoad;
        }

        SyncTicksForAll();

        if (defaultPowerUp)
            Select(defaultPowerUp);
    }

    void OnDestroy()
    {
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnPowerUpsChanged -= SyncTicksForAll;
            SaveManager.Instance.OnPowerUpsChanged -= RefreshUIAfterLoad;
        }
    }

    void RefreshUIAfterLoad()
    {
        if (selectedPowerUp != null)
        {
            purchasedLevel = SaveManager.Instance.GetLevel(selectedPowerUp);
            previewLevel = Mathf.Clamp(purchasedLevel + 1, 1, selectedPowerUp.maxLevel);
            RefreshUI();
        }
    }

    Toggle FindToggle(PowerUpData powerUp)
    {
        if (cachedTogglesButtons.ContainsKey(powerUp))
            return cachedTogglesButtons[powerUp];

        foreach (Transform child in transform)
        {
            if (child.name == powerUp.name)
            {
                if (child.TryGetComponent(out Toggle toggle))
                {
                    cachedTogglesButtons[powerUp] = toggle;
                    return toggle;
                }

                return null;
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
        {
            Debug.LogWarning("SaveManager is not available. Cannot sync ticks.");
            return;
        }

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

        purchasedLevel = SaveManager.Instance.GetLevel(powerUp);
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
        selectedPowerIcon.sprite = levelData.icon;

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
