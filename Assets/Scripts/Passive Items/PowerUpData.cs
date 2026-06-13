using UnityEngine;

/// <summary>
/// A specialised PassiveData class called PowerUpData, for power-ups that are purchased
/// from the Power Ups screen.
/// </summary>
[CreateAssetMenu(fileName = "Power Up Data", menuName = "2D Top-down Rogue-like/Power Up Data")]
public class PowerUpData : PassiveData
{
    // The cost of the power up is determined by the base cost and fee, which increases as the level increases.
    public float baseCost = 200f,
        baseFee = 20f,
        feeFactor = 1.1f;

    public virtual float GetCost(int level)
    {
        return GetBaseCost(level) + GetFeeCost(level);
    }

    public virtual float GetBaseCost(int level)
    {
        if (level < 0)
            return 0;
        return Mathf.Floor(baseCost * (1 + level));
    }

    // The fee cost is the additional cost that increases as the level increases. It is calculated using the base fee and fee factor.
    public virtual float GetFeeCost(int level)
    {
        if (level < 0)
            return 0;
        return Mathf.Floor(baseFee * Mathf.Pow(feeFactor, level));
    }

    // It works the same as the passive, but the warning message is different.
    public override Item.LevelData GetLevelData(int level)
    {
        if (level <= 1)
            return baseStats;

        // Pick the stats from the next level.
        if (level - 2 < growth.Length)
            return growth[level - 2];

        // Return an empty value and a warning.
        Debug.LogWarning(
            string.Format(
                "Power Up doesn't have it's level up stats configuredd for level {0}",
                level
            )
        );
        return new Passive.Modifier();
    }
}
