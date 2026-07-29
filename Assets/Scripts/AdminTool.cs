using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Admin/debug tool untuk testing progression, weapon, dan drop item secara cepat.
/// Attach script ini ke sebuah GameObject kosong (misal "AdminTool") di scene.
/// Panggil method public-nya dari UI Button, script lain, atau langsung lewat
/// [ContextMenu] di Inspector saat Play Mode. Ada juga panel debug on-screen
/// yang bisa dibuka dengan tombol F1.
/// </summary>
public class AdminTool : MonoBehaviour
{
    [Header("References")]
    public PlayerStats player;
    public PlayerInventory inventory;
    public PlayerCollector collector;

    [Header("Drop Prefabs")]
    [Tooltip("Prefab dengan komponen Pickup (atau turunannya) yang memberi experience.")]
    public GameObject xpOrbPrefab;

    [Tooltip("Prefab drop gold/coin. Sesuaikan komponennya dengan script Coin/Gold milikmu.")]
    public GameObject goldPrefab;

    [Tooltip("Prefab chest.")]
    public GameObject chestPrefab;

    [Header("Spawn Settings")]
    public float dropSpreadRadius = 1.5f;

    [Header("Weapon Testing")]
    public List<ItemData> testWeapons;

    void Reset()
    {
        // Auto-fill referensi biar tidak perlu drag manual di Inspector.
        player = FindFirstObjectByType<PlayerStats>();
        if (player)
        {
            inventory = player.GetComponent<PlayerInventory>();
            collector = player.GetComponentInChildren<PlayerCollector>();
        }
    }

    // ---------------------------------------------------------------
    // LEVEL UP
    // ---------------------------------------------------------------

    [ContextMenu("Level Up x1")]
    public void LevelUpOnce() => LevelUpPlayer(1);

    public void LevelUpPlayer(int levels = 1)
    {
        if (!player)
        {
            Debug.LogWarning("AdminTool: referensi PlayerStats belum di-assign.");
            return;
        }

        for (int i = 0; i < levels; i++)
        {
            // Memberi experience persis sejumlah yang dibutuhkan untuk melewati cap saat
            // ini, sehingga logic level-up bawaan PlayerStats (termasuk update UI) tetap
            // jalan normal — tidak perlu duplikasi logic level-up di sini.
            int needed = Mathf.Max(1, player.expirienceCap - player.expirience);
            player.IncreaseExpirience(needed);
        }
    }

    // ---------------------------------------------------------------
    // WEAPON / ITEM
    // ---------------------------------------------------------------

    public void GiveWeapon(ItemData weapon)
    {
        if (!inventory || !weapon)
        {
            Debug.LogWarning("AdminTool: inventory reference atau weapon data kosong.");
            return;
        }
        inventory.Add(weapon);
    }

    [ContextMenu("Give First Test Weapon")]
    public void GiveFirstTestWeapon()
    {
        if (testWeapons.Count > 0)
            GiveWeapon(testWeapons[0]);
        else
            Debug.LogWarning("AdminTool: list testWeapons masih kosong.");
    }

    public void GiveAllTestWeapons()
    {
        foreach (ItemData w in testWeapons)
            GiveWeapon(w);
    }

    // ---------------------------------------------------------------
    // SPAWN DROP (xp orb, gold, chest)
    // ---------------------------------------------------------------

    [ContextMenu("Spawn XP Orb At Player")]
    public void SpawnXPOrbAtPlayer() => SpawnXPOrb(10, PlayerPosition());

    public GameObject SpawnXPOrb(int experienceAmount, Vector3 position)
    {
        GameObject go = SpawnDrop(xpOrbPrefab, position);
        if (go && go.TryGetComponent(out Pickup pickup))
            pickup.experience = experienceAmount;
        return go;
    }

    [ContextMenu("Spawn Gold At Player")]
    public void SpawnGoldAtPlayer() => SpawnGold(5, PlayerPosition());

    public GameObject SpawnGold(int goldAmount, Vector3 position)
    {
        GameObject go = SpawnDrop(goldPrefab, position);
        if (!go)
            return null;

        // Kode "Pickup" yang kamu kirim hanya punya field experience & health,
        // belum ada field untuk gold. Sesuaikan baris di bawah dengan script
        // gold/coin pickup kamu yang sebenarnya, contoh:
        // if (go.TryGetComponent(out Coin coin)) coin.value = goldAmount;
        return go;
    }

    [ContextMenu("Spawn Chest At Player")]
    public void SpawnChestAtPlayer() => SpawnChest(PlayerPosition());

    public GameObject SpawnChest(Vector3 position)
    {
        // Sama seperti gold, kalau chest kamu punya script sendiri (misal untuk
        // menentukan isi loot), assign/ configure di sini setelah Instantiate.
        return SpawnDrop(chestPrefab, position);
    }

    // Spawn drop di suatu posisi dengan offset random kecil biar beberapa
    // drop tidak numpuk persis di satu titik.
    GameObject SpawnDrop(GameObject prefab, Vector3 position)
    {
        if (!prefab)
        {
            Debug.LogWarning("AdminTool: drop prefab belum di-assign.");
            return null;
        }

        Vector2 offset = Random.insideUnitCircle * dropSpreadRadius;
        Vector3 spawnPos = position + (Vector3)offset;
        return Instantiate(prefab, spawnPos, Quaternion.identity);
    }

    Vector3 PlayerPosition()
    {
        return player ? player.transform.position : Vector3.zero;
    }

    // ---------------------------------------------------------------
    // PANEL DEBUG DI LAYAR (opsional)
    // Tekan F1 untuk toggle. Bungkus dengan Debug.isDebugBuild kalau
    // tidak mau muncul di build release.
    // ---------------------------------------------------------------

    bool showPanel = false;

    void Update()
    {
        if (F1PressedThisFrame())
            showPanel = !showPanel;
    }

    // Bekerja baik project kamu pakai Input System package baru maupun
    // Input Manager lama (tergantung setting "Active Input Handling").
    bool F1PressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F1);
#endif
    }

    void OnGUI()
    {
        if (!showPanel)
            return;

        GUILayout.BeginArea(new Rect(10, 10, 220, 280), GUI.skin.box);
        GUILayout.Label("Admin Tool (F1 untuk sembunyikan)");

        if (GUILayout.Button("Level Up x1"))
            LevelUpPlayer(1);

        if (GUILayout.Button("Level Up x5"))
            LevelUpPlayer(5);

        GUILayout.Space(10);

        if (GUILayout.Button("Spawn XP Orb"))
            SpawnXPOrbAtPlayer();

        if (GUILayout.Button("Spawn Gold"))
            SpawnGoldAtPlayer();

        if (GUILayout.Button("Spawn Chest"))
            SpawnChestAtPlayer();

        GUILayout.Space(10);

        if (GUILayout.Button("Give First Test Weapon"))
            GiveFirstTestWeapon();

        if (GUILayout.Button("Give All Test Weapons"))
            GiveAllTestWeapons();

        GUILayout.EndArea();
    }
}
