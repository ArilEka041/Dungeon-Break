using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStats : EntityStats
{
    CharacterData characterData;
    public CharacterData.Stats baseStats;

    [SerializeField]
    CharacterData.Stats actualStats;

    public CharacterData.Stats Stats
    {
        get { return actualStats; }
        set { actualStats = value; }
    }
    public CharacterData.Stats Actual
    {
        get { return actualStats; }
    }

    [Header("Base Health")]
    [SerializeField]
    private float baseMaxHealth = 100f; // <-- field baru

    public float MaxHealth => baseMaxHealth * actualStats.maxHealth; // <-- properti baru
    #region Current Stats Properties

    public float CurrentHealth
    {
        get { return health; }
        // If we try and set the current health, the UI interface
        // on the pause screen will also be updated.
        set
        {
            // Check if the value has changed
            if (health != value)
            {
                health = value;
                UpdateHealthBar();
            }
        }
    }

    #endregion

    [Header("Visual")]
    public ParticleSystem damageEffect; // if damage is dealt
    public ParticleSystem blockedEffect; // if armor completly block damage

    // Expirience and Level
    [Header("Experience/Level")]
    public int expirience = 0;
    public int level = 1;
    public int expirienceCap;

    // Class for defining a level range and the corresponding expirience cap increase for that range
    [System.Serializable]
    public class LevelRange
    {
        public int startLevel;
        public int endLevel;
        public int expirienceCapIncrease;
    }

    //I-Frames
    [Header("I-Frames")]
    public float invicibilityDuration;
    float invincibilityTimer;
    bool isInvincible;

    public List<LevelRange> levelRanges;

    PlayerCollector collector;
    PlayerInventory inventory;

    [Header("UI")]
    public Image healthBar;
    public Image expBar;
    public TMP_Text levelText;

    void Awake()
    {
        characterData = UICharacterSelector.GetData();

        inventory = GetComponent<PlayerInventory>();
        collector = GetComponentInChildren<PlayerCollector>();

        // Assign the variables
        baseStats = actualStats = characterData.stats;
        collector.SetRadius(actualStats.magnet);
        health = actualStats.maxHealth;
    }

    protected override void Start()
    {
        base.Start();

        // Addsthe global buff if there is any.
        if (UILevelSelector.globalBuff && !UILevelSelector.globalBuffAffectsPlayer)
            ApplyBuff(UILevelSelector.globalBuff);

        // Spawn starting weapon
        inventory.Add(characterData.StartingWeapon);

        // Initialize the expirience cap as the first expirience cap increase
        expirienceCap = levelRanges[0].expirienceCapIncrease;

        GameManager.instance.AssignChosenCharacterUI(characterData);

        UpdateHealthBar();
        UpdateExpBar();
        UpdateLevelText();
    }

    protected override void Update()
    {
        base.Update();

        if (invincibilityTimer > 0)
        {
            invincibilityTimer -= Time.deltaTime;
        }
        else if (isInvincible)
        {
            isInvincible = false;
        }

        Recover();
    }

    public override void RecalculateStats()
    {
        actualStats = baseStats;
        foreach (PlayerInventory.Slot s in inventory.passiveSlots)
        {
            Passive p = s.item as Passive;
            if (p)
            {
                actualStats += p.GetBoosts();
            }
        }

        // Add power-up stats from the inventory.
        foreach (PowerUp pow in inventory.powerUps)
        {
            actualStats += pow.GetBoosts();
        }
        // Create a variable to store all the cumulative multiplier values.
        CharacterData.Stats multiplier = new CharacterData.Stats
        {
            maxHealth = 1f,
            recovery = 1f,
            armor = 1f,
            moveSpeed = 1f,
            might = 1f,
            area = 1f,
            speed = 1f,
            duration = 1f,
            amount = 1,
            cooldown = 1f,
            luck = 1f,
            growth = 1f,
            greed = 1f,
            curse = 1f,
            magnet = 1f,
            revival = 1,
        };

        foreach (Buff b in activeBuffs)
        {
            BuffData.Stats bd = b.GetData();
            switch (bd.modifierType)
            {
                case BuffData.ModifierType.additive:
                    actualStats += bd.playerModifier;
                    break;
                case BuffData.ModifierType.multiplicative:
                    multiplier *= bd.playerModifier;
                    break;
            }
        }
        actualStats *= multiplier;

        // Update the PlayerCollecter's radius.
        collector.SetRadius(actualStats.magnet);
    }

    public void IncreaseExpirience(int amount)
    {
        expirience += amount;

        LevelUpChecker();
        UpdateExpBar();
    }

    void LevelUpChecker()
    {
        // Loop (bukan rekursi) supaya tidak stack overflow, plus safety-break
        // untuk jaga-jaga kalau levelRanges salah konfigurasi (expirienceCap
        // tidak pernah naik, misalnya bernilai 0 atau level melewati semua range).
        int safetyCounter = 0;

        while (expirience >= expirienceCap)
        {
            safetyCounter++;
            if (safetyCounter > 1000)
            {
                Debug.LogError(
                    "LevelUpChecker: expirienceCap sepertinya tidak pernah naik (cek konfigurasi Level Ranges). "
                        + "Loop dihentikan paksa untuk mencegah crash."
                );
                break;
            }

            level++;
            expirience -= expirienceCap;

            bool foundRange = false;
            foreach (LevelRange range in levelRanges)
            {
                if (level >= range.startLevel && level <= range.endLevel)
                {
                    expirienceCap = range.expirienceCapIncrease;
                    foundRange = true;
                    break;
                }
            }

            if (!foundRange)
                Debug.LogWarning(
                    $"LevelUpChecker: tidak ada Level Range untuk level {level}, expirienceCap tetap {expirienceCap}."
                );

            if (expirienceCap <= 0)
            {
                Debug.LogError(
                    "LevelUpChecker: expirienceCap <= 0, loop dihentikan paksa untuk mencegah infinite loop."
                );
                break;
            }

            UpdateLevelText();
            GameManager.instance.StartLevelUp();
        }
    }

    void UpdateExpBar()
    {
        expBar.fillAmount = (float)expirience / expirienceCap;
    }

    void UpdateLevelText()
    {
        levelText.text = "LV " + level.ToString();
    }

    public override void TakeDamage(float dmg)
    {
        // If the player is not currently invincible, reduce health and start invincibility
        if (!isInvincible)
        {
            // Take armor into account before dealing the damage
            dmg -= actualStats.armor;

            if (dmg > 0)
            {
                // Deal the damage
                CurrentHealth -= dmg;

                // Play damage effect if assigned
                if (damageEffect)
                    Destroy(Instantiate(damageEffect, transform.position, Quaternion.identity), 5f);

                // Check death
                if (CurrentHealth <= 0)
                {
                    Kill();
                }
            }
            else
            {
                // Damage blocked
                if (blockedEffect)
                    Destroy(
                        Instantiate(blockedEffect, transform.position, Quaternion.identity),
                        5f
                    );
            }

            invincibilityTimer = invicibilityDuration;
            isInvincible = true;
        }
    }

    void UpdateHealthBar()
    {
        healthBar.fillAmount = CurrentHealth / actualStats.maxHealth;
    }

    public override void Kill()
    {
        // Jika masih memiliki revive, bangkitkan
        if (actualStats.revival > 0)
        {
            Revive();
            return;
        }

        if (!GameManager.instance.isGameOver)
        {
            GameManager.instance.AssignedLevelReachedUI(level);
            GameManager.instance.GameOver();
        }
    }

    void Revive()
    {
        actualStats.revival--; // kurangi 1 revive
        CurrentHealth = MaxHealth * 0.5f; // darah kembali 50%
        invincibilityTimer = invicibilityDuration; // invincible sebentar
        isInvincible = true;

        // (Optional) efek visual / suara
        // if (reviveEffect) Instantiate(reviveEffect, transform.position, Quaternion.identity);

        UpdateHealthBar();
    }

    public override void RestoreHealth(float amount)
    {
        // Only heal the player if they are not at max health
        if (CurrentHealth < actualStats.maxHealth)
        {
            CurrentHealth += amount;

            // Ensure current health does not exceed max health
            if (CurrentHealth > actualStats.maxHealth)
            {
                CurrentHealth = actualStats.maxHealth;
            }

            UpdateHealthBar();
        }
    }

    void Recover()
    {
        if (CurrentHealth < actualStats.maxHealth)
        {
            CurrentHealth += Stats.recovery * Time.deltaTime;

            if (CurrentHealth > actualStats.maxHealth)
            {
                CurrentHealth = actualStats.maxHealth;
            }
            UpdateHealthBar();
        }
    }
}
