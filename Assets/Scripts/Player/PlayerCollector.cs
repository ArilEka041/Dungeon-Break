using System.Collections;
using System.Collections.Generic;
using System.IO;
using Terresquall;
using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class PlayerCollector : MonoBehaviour
{
    PlayerStats player;
    CircleCollider2D detector;
    public float pullSpeed = 10;

    public delegate void OnCoinCollected();
    public OnCoinCollected onCoinCollected;

    float coins;

    // If SaveManager isn't available when we try to stash coins, keep them here and flush later.
    static float pendingStashCoins = 0f;
    bool subscribedToSaveManager = false;
    static string pendingCoinsFile =>
        Path.Combine(Application.persistentDataPath, "pending_coins.txt");
    const string pendingCoinsMetadataKey = "pending_coins";

    void Start()
    {
        player = GetComponentInParent<PlayerStats>();
        coins = 0;
    }

    void Update()
    {
        // If SaveManager becomes available later, flush any pending coins.
        if (!subscribedToSaveManager && SaveManager.Instance != null)
        {
            subscribedToSaveManager = true;
            FlushPendingStash();
        }
    }

    public void SetRadius(float r)
    {
        if (!detector)
            detector = GetComponent<CircleCollider2D>();
        detector.radius = r;
    }

    public float GetCoins()
    {
        return coins;
    }

    // Updates coins Display and information.
    public float AddCoins(float amount)
    {
        coins += amount;
        onCoinCollected?.Invoke();
        return coins;
    }

    // Saves the collectesd coins to the save file.
    public void SaveCoinsToStash(bool async)
    {
        // If SaveManager is available, stash directly into saved data.
        if (SaveManager.Instance != null && SaveManager.Instance.SavedData != null)
        {
            SaveManager.Instance.SavedData.totalCoins += coins;
            coins = 0;
            if (async)
                Bench.SaveGameAsync();
            else
                Bench.SaveGame();
            return;
        }

        // Otherwise, queue the coins to be flushed later when SaveManager is ready.
        pendingStashCoins += coins;
        coins = 0;

        // Persist pending coins to disk so they survive restarts before the save system initializes.
        try
        {
            File.WriteAllText(pendingCoinsFile, pendingStashCoins.ToString());
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Failed to write pending coins file: {e.Message}");
        }

        // Also register a one-shot handler to inject pending coins into Bench save metadata
        Terresquall.Bench.OnFormatSave += InjectPendingCoinsToSaveFile;

        Debug.LogWarning(
            "SaveManager not available: queued coins to be stashed when save system initializes."
        );
        if (async)
            Bench.SaveGameAsync();
        else
            Bench.SaveGame();
    }

    public void SaveCoinsToStash()
    {
        SaveCoinsToStash(false);
    }

    public void ResetRunCoins()
    {
        coins = 0;
        onCoinCollected?.Invoke();
    }

    void FlushPendingStash()
    {
        // First, read any persisted pending coins from disk.
        try
        {
            if (File.Exists(pendingCoinsFile))
            {
                string txt = File.ReadAllText(pendingCoinsFile);
                if (float.TryParse(txt, out float diskVal))
                {
                    pendingStashCoins += diskVal;
                }
                File.Delete(pendingCoinsFile);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Failed to read/delete pending coins file: {e.Message}");
        }

        if (pendingStashCoins <= 0f)
            return;
        if (SaveManager.Instance == null || SaveManager.Instance.SavedData == null)
            return;

        SaveManager.Instance.SavedData.totalCoins += pendingStashCoins;
        pendingStashCoins = 0f;
        Debug.Log("Flushed pending stash coins into SaveManager.");
        Bench.SaveGame(Bench.currentSlot, true);
    }

    void InjectPendingCoinsToSaveFile(Terresquall.Bench.SaveFile file)
    {
        if (file == null)
            return;
        try
        {
            if (file.metadata == null)
                file.metadata = new System.Collections.Generic.Dictionary<string, string>();
            file.metadata[pendingCoinsMetadataKey] = pendingStashCoins.ToString();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Failed to inject pending coins into save metadata: {e.Message}");
        }

        // Unregister ourselves; it's a one-shot injection.
        Terresquall.Bench.OnFormatSave -= InjectPendingCoinsToSaveFile;
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (col.TryGetComponent(out Pickup p))
        {
            // if it does, call the OnCollect method
            p.Collect(player, pullSpeed);
        }
    }
}
