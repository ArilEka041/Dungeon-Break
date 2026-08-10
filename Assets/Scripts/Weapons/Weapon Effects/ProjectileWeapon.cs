using UnityEngine;
using UnityEngine.InputSystem;

public class ProjectileWeapon : Weapon
{
    protected float currentAttackInterval;
    protected int currentAttackCount; // Number of times this attack will happen.
    private bool advAim = false;

    protected override void Update()
    {
        base.Update();

        if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame)
            advAim = !advAim;
        else if (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame)
            advAim = !advAim;

        // Otherwise, if the attack interval goes from above 0 to bellow, we also call attack.
        if (currentAttackInterval > 0)
        {
            currentAttackInterval -= Time.deltaTime;
            // Debug.Log($"Interval = {currentAttackInterval}");
            if (currentAttackInterval <= 0)
                Attack(currentAttackCount);
        }
    }

    public override bool CanAttack()
    {
        if (currentAttackCount > 0)
            return true;
        return base.CanAttack();
    }

    protected override bool Attack(int attackCount = 1)
    {
        // If no projectile prefab is assigned, leave a warning message.
        if (!currentStats.projectilePrefab)
        {
            Debug.LogWarning(
                string.Format(
                    "Weapon {0} tried to attack, but no projectile prefab is assigned!",
                    name
                )
            );
            ActivateCooldown();
            return false;
        }

        // Can Attack?
        if (!CanAttack())
            return false;

        // Otherwise , calculate the angle and offset of our spawned projectile.
        float spawnAngle = GetSpawnAngle();

        // if there is a proc effect, play it on the player.
        if (currentStats.procEffect)
        {
            Destroy(Instantiate(currentStats.procEffect, owner.transform), 5f);
        }

        // And spawn a copy of the projectile.
        Projectile prefab = Instantiate(
            currentStats.projectilePrefab,
            owner.transform.position + (Vector3)GetSpawnOffset(spawnAngle),
            Quaternion.Euler(0, 0, spawnAngle)
        );

        prefab.weapon = this;
        prefab.owner = owner;

        ActivateCooldown();

        attackCount--;

        // Do we have more attacks to do in this sequence?
        if (attackCount > 0)
        {
            currentAttackCount = attackCount;
            currentAttackInterval = ((WeaponData)data).baseStats.projectileInterval;
        }

        return true;
    }

    // Gets which direction the projectile should face when spawning.
    protected virtual float GetSpawnAngle()
    {
        if (advAim)
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            return Mathf.Atan2(
                    mousePos.y - owner.transform.position.y,
                    mousePos.x - owner.transform.position.x
                ) * Mathf.Rad2Deg;
        }

        return Mathf.Atan2(movement.lastMovedVector.y, movement.lastMovedVector.x) * Mathf.Rad2Deg;
    }

    // Generates a random point to spawn the projectile on, and
    // rotates the facing od the point by spawnAngle
    protected virtual Vector2 GetSpawnOffset(float spawnAngle = 0)
    {
        return Quaternion.Euler(0, 0, spawnAngle)
            * new Vector2(
                Random.Range(currentStats.spawnVariance.xMin, currentStats.spawnVariance.xMax),
                Random.Range(currentStats.spawnVariance.yMin, currentStats.spawnVariance.yMax)
            );
    }
}
