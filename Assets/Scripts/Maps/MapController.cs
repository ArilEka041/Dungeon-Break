using UnityEngine;
using System.Collections.Generic;

public class MapController : MonoBehaviour
{
    public List<GameObject> terrainChunks;
    public GameObject player;
    public float checkerRadius;
    public LayerMask terrainMask;
    public GameObject currentChunk;
    Vector3 playerLastPosition;

    [Header("Optimization")]
    public List<GameObject> spawnedChunks;
    GameObject latestChunk;
    public float maxOpDist;
    float opDist;
    float optimizerCooldown;
    public float optimizeCooldownDuration;

    void Start()
    {
        playerLastPosition = player.transform.position;
    }

    void Update()
    {
        ChunkChecker();
        ChunkOptimizer();
    }

    void ChunkChecker()
    {
        if (!currentChunk) return;

        Vector3 moveDir = player.transform.position - playerLastPosition;
        playerLastPosition = player.transform.position;

        string directionName = GetDirectionName(moveDir);
        CheckAdjacentChunks(directionName);
    }

    void CheckAndSpawn(string direction)
    {
        Transform point = currentChunk.transform.Find(direction);
        if (point == null) return;

        if (!Physics2D.OverlapCircle(point.position, checkerRadius, terrainMask))
        {
            SpawnChunk(point.position);
        }
    }

    void CheckAdjacentChunks(string directionName)
    {
        CheckAndSpawn(directionName);

        bool up = directionName.Contains("Up");
        bool down = directionName.Contains("Down");
        bool left = directionName.Contains("Left");
        bool right = directionName.Contains("Right");

        if ((up || down) && (left || right))
        {
            if (up) CheckAndSpawn("Up");
            if (down) CheckAndSpawn("Down");
            if (left) CheckAndSpawn("Left");
            if (right) CheckAndSpawn("Right");
            return;
        }

        if (right)
        {
            CheckAndSpawn("Right Up");
            CheckAndSpawn("Right Down");
        }
        else if (left)
        {
            CheckAndSpawn("Left Up");
            CheckAndSpawn("Left Down");
        }
        else if (up)
        {
            CheckAndSpawn("Right Up");
            CheckAndSpawn("Left Up");
        }
        else if (down)
        {
            CheckAndSpawn("Right Down");
            CheckAndSpawn("Left Down");
        }
    }

    string GetDirectionName(Vector3 direction)
    {
        direction = direction.normalized;

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            if (direction.y > 0.5f)
                return direction.x > 0 ? "Right Up" : "Left Up";
            else if (direction.y < -0.5f)
                return direction.x > 0 ? "Right Down" : "Left Down";
            else
                return direction.x > 0 ? "Right" : "Left";
        }
        else
        {
            if (direction.x > 0.5f)
                return direction.y > 0 ? "Right Up" : "Right Down";
            else if (direction.x < -0.5f)
                return direction.y > 0 ? "Left Up" : "Left Down";
            else
                return direction.y > 0 ? "Up" : "Down";
        }
    }

    void SpawnChunk(Vector3 spawnPosition)
    {
        int rand = Random.Range(0, terrainChunks.Count);

        // Spawn as child of MapController
        latestChunk = Instantiate(terrainChunks[rand], spawnPosition, Quaternion.identity, transform);

        latestChunk.GetComponent<ChunkSortingOrder>()?.UpdateSortingOrder();
        spawnedChunks.Add(latestChunk);
    }

    void ChunkOptimizer()
    {
        optimizerCooldown -= Time.deltaTime;
        if (optimizerCooldown <= 0f)
            optimizerCooldown = optimizeCooldownDuration;
        else
            return;

        // Clean up destroyed chunks from the list
        spawnedChunks.RemoveAll(chunk => chunk == null);

        foreach (GameObject chunk in spawnedChunks)
        {
            opDist = Vector3.Distance(player.transform.position, chunk.transform.position);
            chunk.SetActive(opDist <= maxOpDist);
        }
    }
}