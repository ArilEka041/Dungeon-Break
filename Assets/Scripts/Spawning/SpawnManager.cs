using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    int currentWaveIndex; // The index of the the current wave [Rememeber, a list starts from 0]
    int currentWaveSpawnCount = 0; // Tracks how many enemies current wave has spawned.

    public WaveData[] data;
    public Camera referenceCamera;

    [SerializeField]
    private int maxSpawnPerTick = 5;

    [Header("Spawn Settings")]
    [Tooltip("Jarak minimum spawn dari player")]
    [SerializeField]
    private float minimumSpawnDistance = 12f;

    [Tooltip(
        "If there are more than this number of enemies, stop spawning any more. For performance."
    )]
    public int maximumEnemyCount = 300;
    float spawnTimer; // Timer used to determine when to spawn the next group of enemy.
    float currentWaveDuration = 0f;
    public bool boostedByCurse = true;

    public static SpawnManager instance;

    void Start()
    {
        if (instance)
            Debug.LogWarning(
                "There is more than 1 Spawn Manager in the Scene! Please remove the extras."
            );
        instance = this;
    }

    void Update()
    {
        // Updates the spawn timer at every frame.
        spawnTimer -= Time.deltaTime;
        currentWaveDuration += Time.deltaTime;

        if (spawnTimer <= 0)
        {
            // Check if we are ready to move on to the new wave.
            if (HasWaveEnded())
            {
                currentWaveIndex++;
                currentWaveDuration = currentWaveSpawnCount = 0;

                // If we have gone throught all the waves, disable this component.
                if (currentWaveIndex >= data.Length)
                {
                    Debug.Log("All waves have been spawned! Shutting down.", this);
                    enabled = false;
                }

                return;
            }

            // Do not spawn enemies if we do not meet the conditions to do so.
            if (!CanSpawn())
            {
                ActiveCooldown();
                return;
            }

            // Get the array of enemies that we are spawning for this tick.
            GameObject[] spawns = data[currentWaveIndex].GetSpawns(EnemyStats.count);

            // Loop through and spawn all the prefabs.
            int spawned = 0;
            foreach (GameObject prefab in spawns)
            {
                if (!CanSpawn())
                    break;
                if (spawned >= maxSpawnPerTick)
                    break;

                Instantiate(prefab, GeneratePosition(), Quaternion.identity);
                currentWaveSpawnCount++;
                spawned++;
            }

            ActiveCooldown();
        }
    }

    // Resets the spawn interval.
    public void ActiveCooldown()
    {
        float curseBoost = boostedByCurse ? GameManager.GetCumulativeCurse() : 1;
        spawnTimer = data[currentWaveIndex].GetSpawnInterval() / curseBoost;
    }

    // Do we meet the conditions to be able to continue spawning?
    public bool CanSpawn()
    {
        // Don't spawn anymore if we exceed the max limit.
        if (HasExceedMaxEnemies())
            return false;

        // Don't spawn if we exceed the max spawns for the wave.
        if (instance.currentWaveSpawnCount > instance.data[instance.currentWaveIndex].totalSpawns)
            return false;

        // Don't spawn if we exceed the wave's duration.
        if (instance.currentWaveDuration > instance.data[instance.currentWaveIndex].duration)
            return false;
        return true;
    }

    // Allow other scripts to check if we have exceed the maximum number of enemies.
    public static bool HasExceedMaxEnemies()
    {
        if (!instance)
            return false; // If there is no spawn manager, don;t limit max enemies.
        if (EnemyStats.count > instance.maximumEnemyCount)
            return true;
        return false;
    }

    public bool HasWaveEnded()
    {
        WaveData currentWave = data[currentWaveIndex];

        // If waveDuration is one of the exit conditions, check how long the wave has been running.
        // If current wave duration is not greater than wave duration, do not exit yet.
        if ((currentWave.exitConditions & WaveData.ExitConditions.waveDuration) > 0)
        {
            if (currentWaveSpawnCount < currentWave.totalSpawns)
                return false;
        }

        // Otherwise, if kill all is checked, we have to make sure there are no more nemies first.
        if (currentWave.mustKillAll && EnemyStats.count > 0)
            return false;

        return true;
    }

    void Reset()
    {
        referenceCamera = Camera.main;
    }

    // Creates a new location where we can place the enemy at.
    public static Vector3 GeneratePosition()
    {
        if (!instance.referenceCamera)
            instance.referenceCamera = Camera.main;

        if (!instance.referenceCamera.orthographic)
            Debug.LogWarning("The reference camera is not orthographic!");

        Vector3 position = Vector3.zero;

        const int maxAttempts = 20;

        for (int i = 0; i < maxAttempts; i++)
        {
            position = GeneratePositionInternal();

            if (
                Vector2.Distance(position, PlayerMovement.instance.transform.position)
                >= instance.minimumSpawnDistance
            )
            {
                break;
            }
        }

        return position;
    }

    private static Vector3 GeneratePositionInternal()
    {
        Camera cam = instance.referenceCamera;

        float x = Random.Range(0f, 1f);
        float y = Random.Range(0f, 1f);

        Vector3 position;

        switch (Random.Range(0, 2))
        {
            case 0:
            default:
                position = cam.ViewportToWorldPoint(
                    new Vector3(Mathf.Round(x), y, cam.nearClipPlane)
                );
                break;

            case 1:
                position = cam.ViewportToWorldPoint(
                    new Vector3(x, Mathf.Round(y), cam.nearClipPlane)
                );
                break;
        }

        position.z = 0f;
        return position;
    }

    // Checking id the enemy is within the camera's boundaries.
    public static bool IsWithinBoundaries(Transform checkedObject)
    {
        // Get the camera to check if we are within boundaries.
        Camera c = instance && instance.referenceCamera ? instance.referenceCamera : Camera.main;

        Vector2 viewport = c.WorldToViewportPoint(checkedObject.position);
        if (viewport.x < 0f || viewport.x > 1f)
            return false;
        if (viewport.y < 0f || viewport.y > 1f)
            return false;
        return true;
    }
}
