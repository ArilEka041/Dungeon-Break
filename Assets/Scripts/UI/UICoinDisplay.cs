using TMPro;
using UnityEngine;

/// <summary>
/// Component that is attached to GameObjects to make ot dosplay the player coinds.
/// Either in-game, or total number of coins the player has depending on whether
/// the collector variable is set.
/// </summary>
public class UICoinDisplay : MonoBehaviour
{
    TextMeshProUGUI displayTarget;
    public PlayerCollector collector;
    bool subscribedToSaveManager = false;

    void Start()
    {
        displayTarget = GetComponentInChildren<TextMeshProUGUI>();
        UpdateDisplay();
        if (collector != null)
            collector.onCoinCollected += UpdateDisplay;
        if (SaveManager.Instance)
        {
            SaveManager.Instance.OnCoinsChanged += UpdateDisplay;
            subscribedToSaveManager = true;
        }
    }

    void Update()
    {
        if (!subscribedToSaveManager && SaveManager.Instance != null)
        {
            SaveManager.Instance.OnCoinsChanged += UpdateDisplay;
            subscribedToSaveManager = true;
            UpdateDisplay();
        }
    }

    public void UpdateDisplay()
    {
        // Ensure we have a text target to write to.
        if (displayTarget == null)
            displayTarget = GetComponentInChildren<TextMeshProUGUI>();

        if (displayTarget == null)
            return;

        // If a collector is assigned, display its coins.
        if (collector != null)
        {
            displayTarget.text = Mathf.RoundToInt(collector.GetCoins()).ToString();
            return;
        }

        // Otherwise display saved coins if available; if SaveManager isn't present
        // try to display any queued pending coins from disk so the UI isn't stale.
        if (SaveManager.Instance != null && SaveManager.Instance.SavedData != null)
        {
            float coins = SaveManager.Instance.SavedData.totalCoins;
            displayTarget.text = Mathf.RoundToInt(coins).ToString();
            return;
        }

        // Read pending coins file if present.
        string pendingFile = System.IO.Path.Combine(
            Application.persistentDataPath,
            "pending_coins.txt"
        );
        if (System.IO.File.Exists(pendingFile))
        {
            try
            {
                string txt = System.IO.File.ReadAllText(pendingFile);
                if (float.TryParse(txt, out float pending))
                {
                    displayTarget.text = Mathf.RoundToInt(pending).ToString();
                    return;
                }
            }
            catch { }
        }

        displayTarget.text = "0";
    }
}
