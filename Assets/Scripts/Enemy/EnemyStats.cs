using System.Collections;
using UnityEngine;

public class EnemyStats : EntityStats
{
    [System.Serializable]
    public struct Resistances
    {
        [Range(-1f, 1f)]
        public float freeze,
            kill,
            debuff;

        // To allow us to multiply the resistances.
        public static Resistances operator *(Resistances r, float factor)
        {
            r.freeze = Mathf.Min(1, r.freeze * factor);
            r.kill = Mathf.Min(1, r.kill * factor);
            r.debuff = Mathf.Min(1, r.debuff * factor);
            return r;
        }

        public static Resistances operator +(Resistances r, Resistances r2)
        {
            r.freeze += r2.freeze;
            r.kill += r2.kill;
            r.debuff += r2.debuff;
            return r;
        }

        // Allows us to multiply resistances by one another, for multiplicative buffs.
        public static Resistances operator *(Resistances r1, Resistances r2)
        {
            r1.freeze = Mathf.Min(1, r1.freeze * r2.freeze);
            r1.kill = Mathf.Min(1, r1.kill * r2.kill);
            r1.debuff = Mathf.Min(1, r1.debuff * r2.debuff);
            return r1;
        }
    }

    [System.Serializable]
    public struct Stats
    {
        public float maxHealth,
            moveSpeed,
            damage,
            knockbackMultiplier;
        public Resistances resistances;

        [System.Flags]
        public enum Boostable
        {
            health = 1,
            moveSpeed = 2,
            damage = 4,
            knockbackMultiplier = 8,
            resistances = 16,
        }

        public Boostable curseBoosts,
            levelBoosts;

        private static Stats Boost(Stats s1, float factor, Boostable boostable)
        {
            if ((boostable & Boostable.health) != 0)
                s1.maxHealth *= factor;
            if ((boostable & Boostable.moveSpeed) != 0)
                s1.moveSpeed *= factor;
            if ((boostable & Boostable.damage) != 0)
                s1.damage *= factor;
            if ((boostable & Boostable.knockbackMultiplier) != 0)
                s1.knockbackMultiplier /= factor;
            if ((boostable & Boostable.resistances) != 0)
                s1.resistances *= factor;
            return s1;
        }

        // Use the multiply operator for curse.
        public static Stats operator *(Stats s1, float factor)
        {
            return Boost(s1, factor, s1.curseBoosts);
        }

        // Use the XDR operator for level boosted stats.
        public static Stats operator ^(Stats s1, float factor)
        {
            return Boost(s1, factor, s1.levelBoosts);
        }

        // Use the add operator to add stats to the enemy.
        public static Stats operator +(Stats s1, Stats s2)
        {
            s1.maxHealth += s2.maxHealth;
            s1.moveSpeed += s2.moveSpeed;
            s1.damage += s2.damage;
            s1.knockbackMultiplier += s2.knockbackMultiplier;
            s1.resistances += s2.resistances;
            return s1;
        }

        // Use the multiply operator to scale stats.
        // Used by the buff / debuff system.
        public static Stats operator *(Stats s1, Stats s2)
        {
            s1.maxHealth *= s2.maxHealth;
            s1.moveSpeed *= s2.moveSpeed;
            s1.damage *= s2.damage;
            s1.knockbackMultiplier *= s2.knockbackMultiplier;
            s1.resistances *= s2.resistances;
            return s1;
        }
    }

    public Stats baseStats = new Stats
    {
        maxHealth = 10,
        moveSpeed = 1,
        damage = 3,
        knockbackMultiplier = 1,
    };
    Stats actualStats;
    public Stats Actual
    {
        get { return actualStats; }
    }

    public BuffInfo[] attackEffects;

    [Header("Damage Feedback")]
    public Color damageColor = new Color(1f, 1f, 1f, 1f); // What color the damage flash should be
    public float damageFlashDuration = 0.2f; // How long the damage flash should last
    public float deathFadeTime = 0.6f; // How much time it takes for the enemy to fade out
    EnemyMovement movement;

    public static int count; // Track the number of enemies on the screen.

    private void Awake()
    {
        count++;
    }

    protected override void Start()
    {
        base.Start();

        // Adds the global buff if there is any.
        if (UILevelSelector.globalBuff && !UILevelSelector.globalBuffAffectsEnemies)
            ApplyBuff(UILevelSelector.globalBuff);

        RecalculateStats();
        health = actualStats.maxHealth;

        movement = GetComponent<EnemyMovement>();
    }

    public override bool ApplyBuff(BuffData data, int variant = 0, float durationMultiplier = 1f)
    {
        // If the debuff is a freeze, we check for freeze resistance.
        // Roll a number and if it succeeds, we ignore the freeze.
        if ((data.type & BuffData.Type.freeze) > 0)
            if (Random.value <= Actual.resistances.freeze)
                return false;

        // If the debuff is a debuff, we check for debuff resistance.
        if ((data.type & BuffData.Type.debuff) > 0)
            if (Random.value <= Actual.resistances.debuff)
                return false;

        return base.ApplyBuff(data, variant, durationMultiplier);
    }

    // Calculates the actual stats of the enemy based on a variety of factors.
    public override void RecalculateStats()
    {
        // Calculate curse boosts.
        float curse = GameManager.GetCumulativeCurse(),
            level = GameManager.GetCumulativeLevels();
        actualStats = (baseStats * curse) ^ level;

        // Create a variable to store all the cumulative multiplier values.
        Stats multiplier = new Stats()
        {
            maxHealth = 1f,
            moveSpeed = 1f,
            damage = 1f,
            knockbackMultiplier = 1,
            resistances = new Resistances
            {
                freeze = 1f,
                debuff = 1f,
                kill = 1f,
            },
        };

        foreach (Buff b in activeBuffs)
        {
            BuffData.Stats bd = b.GetData();
            switch (bd.modifierType)
            {
                case BuffData.ModifierType.additive:
                    actualStats += bd.enemyModifier;
                    break;
                case BuffData.ModifierType.multiplicative:
                    multiplier *= bd.enemyModifier;
                    break;
            }
        }

        // Apply the multiplier last.
        actualStats *= multiplier;
    }

    public override void TakeDamage(float dmg)
    {
        health -= dmg;

        // If damage is exacly equal to maximum health, we assume it is an insta-kill and check for the kill resistance to see if we can dodge this damage.
        if (Mathf.Approximately(dmg, actualStats.maxHealth))
        {
            // Roll a die to check if we can dodge the damage.
            // Gets a random value between 0 to 1, and if the number is below the kill resistance, the we avoid getting killed.
            if (Random.value < actualStats.resistances.kill)
            {
                // If we successfully dodge the insta-kill, we just return from the function without applying any damage or knockback.
                return;
            }
        }

        // Create the text popup when enemy takes damage
        if (dmg > 0)
        {
            StartCoroutine(DamageFlash());
            GameManager.GenerateFloatingText(Mathf.FloorToInt(dmg).ToString(), transform);
        }

        // Kills the enemy if health is 0 or below
        if (health <= 0)
        {
            Kill();
        }
    }

    // This function always need at least 2 values, the amount of damage dealt <dmg>, as well as where the damage is coming from,
    // which is passed as <sourcePosition>. The <sourcePosition> is necessary because it is used to calculate the direction of the knockback.
    public void TakeDamage(
        float dmg,
        Vector2 sourcePosition,
        float knockbackForce = 5f,
        float knockbackDuration = 0.2f
    )
    {
        TakeDamage(dmg);

        // Apply knockback if it is not zero
        if (knockbackForce > 0)
        {
            // Get direction of knockback
            Vector2 dir = (Vector2)transform.position - sourcePosition;
            movement.Knockbak(dir.normalized * knockbackForce, knockbackDuration);
        }
    }

    public override void RestoreHealth(float amount)
    {
        if (health < actualStats.maxHealth)
        {
            health += amount;
            if (health > actualStats.maxHealth)
                health = actualStats.maxHealth;
        }
    }

    // This is a coroutine to handle the damage flash effect
    IEnumerator DamageFlash()
    {
        ApplyTint(damageColor);
        yield return new WaitForSeconds(damageFlashDuration);
        RemoveTint(damageColor);
    }

    public override void Kill()
    {
        // Enable drops if the enemy is killed,
        // since drops are disabled by default.
        DropRateManager drops = GetComponent<DropRateManager>();
        if (drops)
            drops.active = true;

        StartCoroutine(KillFade());
    }

    IEnumerator KillFade()
    {
        WaitForEndOfFrame w = new WaitForEndOfFrame();
        float t = 0f;

        // Save the original alpha for each sprite
        float[] originalAlpha = new float[sprites.Length];

        for (int i = 0; i < sprites.Length; i++)
        {
            originalAlpha[i] = sprites[i].color.a;
        }

        while (t < deathFadeTime)
        {
            yield return w;
            t += Time.deltaTime;

            float alpha = 1f - (t / deathFadeTime);

            for (int i = 0; i < sprites.Length; i++)
            {
                Color c = sprites[i].color;
                c.a = originalAlpha[i] * alpha;
                sprites[i].color = c;
            }
        }

        Destroy(gameObject);
    }

    private void OnCollisionStay2D(Collision2D col)
    {
        if (Mathf.Approximately(Actual.damage, 0))
            return;

        // Check for whether there is a PlayerStats object we can damage.
        if (col.collider.TryGetComponent(out PlayerStats p))
        {
            // If there is, damage the player.
            p.TakeDamage(Actual.damage);
            foreach (BuffInfo b in attackEffects)
                p.ApplyBuff(b);
        }
    }

    private void OnDestroy()
    {
        count--;
    }
}
