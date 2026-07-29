using System;
using System.Collections.Generic;
using System.Linq;
using Terresquall;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class SaveManager : PersistentObject
{
    static SaveManager _instance;
    public static SaveManager Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindFirstObjectByType<SaveManager>();
            return _instance;
        }
    }

    public event Action OnCoinsChanged;
    public event Action OnPowerUpsChanged;

    protected SaveData savedData = new SaveData();
    public SaveData SavedData => savedData;

    private void Awake()
    {
        Debug.Log($"SaveManager.Awake start: {Time.realtimeSinceStartup}");
        if (_instance)
        {
            Debug.LogWarning("Multiple instances of SaveManager found. Destroying the new one.");
            Destroy(this);
            return;
        }

        _instance = this;
        Time.timeScale = 1;
        if (Bench.SlotHasSave(Bench.currentSlot))
        {
            Bench.LoadGame(Bench.currentSlot);
            Debug.Log(
                $"Bench.LoadGame called from SaveManager.Awake at: {Time.realtimeSinceStartup}"
            );
        }
        else
        {
            Bench.SaveGame(true);
            Debug.Log(
                $"Bench.SaveGame called from SaveManager.Awake at: {Time.realtimeSinceStartup}"
            );
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    public float GetTotalCoins()
    {
        return savedData.totalCoins;
    }

    public void AddCoins(float amount)
    {
        savedData.totalCoins += amount;
        OnCoinsChanged?.Invoke();
    }

    // Whether we want to buy an item, we cakk this function to
    // see if we have enought coins. Returns true if we have enough, false otherwise.
    public bool TrySpendCoins(float amount)
    {
        if (amount <= 0)
            return true;
        if (savedData.totalCoins >= amount)
        {
            savedData.totalCoins -= amount;
            OnCoinsChanged?.Invoke();
            Bench.SaveGame(Bench.currentSlot, true);
            return true;
        }
        return false;
    }

    //Gets the level of a selected power up.
    public int GetLevel(PowerUpData data)
    {
        if (Find(data) == null)
            return 0;
        PowerUp.Data powerUp = Find(data);
        if (powerUp != null)
            return powerUp.level;
        return 0;
    }

    public void SetLevel(PowerUpData data, int level)
    {
        if (data == null)
            return;

        // Clamps the level range and finds an existing assigned powerup.
        int clampedLevel = Mathf.Clamp(level, 0, data.maxLevel);
        PowerUp.Data existing = Find(data);

        // Sets the level (and adds the power up if not assigned yet).
        if (clampedLevel > 0)
        {
            if (existing != null)
                existing.level = clampedLevel;
            else
                savedData.powerUps.Add(new PowerUp.Data(data.name, clampedLevel));
        }
        else if (existing != null)
        {
            savedData.powerUps.Remove(existing);
        }

        OnPowerUpsChanged?.Invoke();
    }

    //Finds and return any powerup data.
    public PowerUp.Data Find(PowerUpData data)
    {
        if (data == null)
            return null;
        return savedData.powerUps.FirstOrDefault(e => e.name == data.name && e.level > 0);
    }

    // Attempts to level up a power up
    public bool LevelUp(PowerUpData powerUp, int amount = 1)
    {
        if (powerUp == null)
            return false;

        int currentLevel = GetLevel(powerUp);
        if (currentLevel >= powerUp.maxLevel)
            return false;

        SetLevel(powerUp, currentLevel + amount);
        return true;
    }

    public List<PowerUp.Data> GetPowerUps()
    {
        return new List<PowerUp.Data>(savedData.powerUps);
    }

    public void ClearAllPowerUps()
    {
        savedData.powerUps.Clear();
        OnPowerUpsChanged?.Invoke();
    }

    [Serializable]
    public new class SaveData : PersistentObject.SaveData
    {
        public float totalCoins;
        public List<PowerUp.Data> powerUps = new List<PowerUp.Data>();
    }

    public override bool CanSave()
    {
        return base.CanSave();
    }

    public override PersistentObject.SaveData Save()
    {
        if (!CanSave())
        {
            Debug.LogWarning("SaveManager cannot save!");
            return null;
        }

        return savedData;
    }

    public override bool Load(PersistentObject.SaveData data)
    {
        if (data == null)
        {
            savedData = new SaveData { totalCoins = 0, powerUps = new List<PowerUp.Data>() };

            Debug.LogWarning("No save data found!");
            return false;
        }

        savedData = data as SaveData;
        if (savedData == null)
        {
            Debug.LogError("Failed to cast SaveData!");
            return false;
        }

        // Merge any pending coins injected into the save metadata by other systems.
        try
        {
            var currentSave = Terresquall.Bench.GetCurrentSaveFile();
            if (
                currentSave != null
                && currentSave.metadata != null
                && currentSave.metadata.ContainsKey("pending_coins")
            )
            {
                string txt = currentSave.metadata["pending_coins"];
                if (!string.IsNullOrEmpty(txt) && float.TryParse(txt, out float pending))
                {
                    savedData.totalCoins += pending;
                    // Remove metadata entry so we don't apply it again.
                    currentSave.metadata.Remove("pending_coins");
                    // Persist merged result.
                    Terresquall.Bench.SaveGame(Terresquall.Bench.currentSlot, true);
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Failed to merge pending coins from save metadata: {e.Message}");
        }

        OnCoinsChanged?.Invoke();
        OnPowerUpsChanged?.Invoke();

        Debug.Log($"SaveManager.Load completed at: {Time.realtimeSinceStartup}");

        return true;
    }
}
