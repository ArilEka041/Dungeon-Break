using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

public class ChunkSortingOrder : MonoBehaviour
{
    void Start()
    {
        UpdateSortingOrder();
    }

    public void UpdateSortingOrder()
    {
        // Chunks higher up on screen (larger Y) should render behind lower chunks
        int order = Mathf.RoundToInt(-transform.position.y * 100);

        foreach (var renderer in GetComponentsInChildren<TilemapRenderer>())
        {
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = order;
        }
    }
}