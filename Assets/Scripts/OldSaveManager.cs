using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using UnityEngine;

/// <summary>
/// A simple SaveManager designed to save the total number of coins the player has.
/// In later parts, this will be used to store all the player's sace data, but we are
/// keeping it simple for now.
/// </summary>
[System.Obsolete(
    "This SaveManager is old and should not be used. It is only kept for reference and will be deleted in the future."
)]
public class OldSaveManager : MonoBehaviour
{
    // The data we want to save.
    public class GameData
    {
        public float coins;
    }

    const string SAVE_FILE_NAME = "SaveData.json";

    static GameData lasLoadedGameData;
    public static GameData LastLoadedGameData
    {
        get
        {
            if (lasLoadedGameData == null)
                Load();
            return lasLoadedGameData;
        }
    }

    public static string GetSavePath()
    {
        // Unity save data path.
        return string.Format("{0}/{1}", Application.persistentDataPath, SAVE_FILE_NAME);
    }

    // This function, when called witout an argument, will save into the las loaded game file
    // (this is how you should be calling Save() 99% of the time. But you can optionally
    // also provie an argument to it to if you want to overrite the save completely.)
    public static void Save(GameData data = null)
    {
        // Ensures that the save always works.
        if (data == null)
        {
            // If there is no last loaded game, we load the game to populate
            // lasLoadedGameData first, then we save.
            if (lasLoadedGameData == null)
                Load();
            data = lasLoadedGameData;
        }
        File.WriteAllText(GetSavePath(), JsonUtility.ToJson(data));
    }

    public static GameData Load(bool usePreviousLoadIfAvaible = false)
    {
        // usePreviousLoadIfAvaible is meant to speed up load calls,
        // since we don't need to read the save file every time we want to acces data.
        if (usePreviousLoadIfAvaible && lasLoadedGameData != null)
            return lasLoadedGameData;

        // Retrieve the load in the hard drive.
        string path = GetSavePath();
        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            lasLoadedGameData = JsonUtility.FromJson<GameData>(json);
            if (lasLoadedGameData == null)
                lasLoadedGameData = new GameData();
        }
        else
        {
            lasLoadedGameData = new GameData();
        }
        return lasLoadedGameData;
    }
}
