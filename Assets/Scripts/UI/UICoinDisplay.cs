using UnityEngine;
using TMPro;

/// <summary>
/// Component that is attached to GameObjects to make ot dosplay the player coinds.
/// Either in-game, or total number of coins the player has depending on whether
/// the collector variable is set.
/// </summary>
public class UICoinDisplay : MonoBehaviour
{
    TextMeshProUGUI displayTarget;
    public PlayerCollector collector;

    void Start()
    {
        displayTarget = GetComponentInChildren<TextMeshProUGUI>();
        UpdateDisplay();
        if (collector != null) collector.onCoinCollected += UpdateDisplay;
    }

    public void UpdateDisplay()
    {
        // If a acollector is assigned, we will display the number of coins the collector has.
        if (collector != null)
        {
            displayTarget.text = Mathf.RoundToInt(collector.GetCoins()).ToString();
        }
        else
        {
            // If not, we will get the current nyumber of coins that are saved.
            float coins = SaveManager.LastLoadedGameData.coins;
            displayTarget.text = Mathf.RoundToInt(coins).ToString();
        }
    }
}
