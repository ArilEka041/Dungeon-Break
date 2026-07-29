using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UILevelSelector : MonoBehaviour
{
    public UISceneDataDisplay statsUI;

    public static int selectedLevel = -1;
    public static SceneData currentLevel;
    public List<SceneData> levels = new List<SceneData>();

    [Header("Template")]
    public Toggle toggleTemplate;
    public string LevelNamePath = "Level Name";
    public string LevelNumberPath = "Level Number";
    public string LevelDescriptionPath = "Level Description";
    public string LevelImagePath = "Level Image";
    public List<Toggle> selectableToggles = new List<Toggle>();

    // The level modfiers will be applied to players and enemies using a buff.
    // The buff data is stored in this static variable.
    public static BuffData globalBuff;

    // Whemever a globalBuff is applies, we will check whether the buff has any effect on the player
    // or enemies and record the here. If there isn;t, we don' apply the buff to save overhead.
    public static bool globalBuffAffectsPlayer = false,
        globalBuffAffectsEnemies = false;

    // This is the regex which is used to identify which maps are level maps.
    public const string MAP_NAME_FORMAT = "^(level .*?) ?- ?(.*)$";

    [System.Serializable]
    public class SceneData
    {
#if UNITY_EDITOR
        public UnityEditor.SceneAsset scene;
#endif

        [HideInInspector]
        public string sceneName;

        [Header("UI Display")]
        public string displayName;
        public string label;

        [TextArea]
        public string description;
        public Sprite icon;

        [Header("Modifiers")]
        public CharacterData.Stats playerModifier;
        public EnemyStats.Stats enemyModifier;

        [Min(-1)]
        public float timeLimit = 0f,
            clockSpeed = 1f;

        [TextArea]
        public string extraNotes = "--";
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        foreach (var level in levels)
        {
            if (level.scene != null)
            {
                level.sceneName = level.scene.name;
            }
        }
    }
#endif

#if UNITY_EDITOR
    public static UnityEditor.SceneAsset[] GetAllMaps()
    {
        List<UnityEditor.SceneAsset> maps = new List<UnityEditor.SceneAsset>();

        string[] allAssetPaths = AssetDatabase.GetAllAssetPaths();
        foreach (string assetPath in allAssetPaths)
        {
            if (assetPath.EndsWith(".unity"))
            {
                UnityEditor.SceneAsset map = AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(
                    assetPath
                );

                if (
                    map != null
                    && Regex.IsMatch(map.name, MAP_NAME_FORMAT, RegexOptions.IgnoreCase)
                )
                {
                    maps.Add(map);
                }
            }
        }

        maps.Reverse();
        return maps.ToArray();
    }
#endif

    // For normal scene changes.
    public void SceneChange(string name)
    {
        SceneManager.LoadScene(name);
        Time.timeScale = 1;
    }

    // To load a level from the level select screen.
    public void LoadSelectedLevel()
    {
        if (selectedLevel >= 0)
        {
            SceneManager.LoadScene(levels[selectedLevel].sceneName);
            currentLevel = levels[selectedLevel];
            selectedLevel = -1;
            Time.timeScale = 1f;
        }
        else
        {
            Debug.LogWarning("No level was selected!");
        }
    }

    // Selects a scene that will be loaded with LoadSelectedLevel(). Also creates the buff that will be applies on that level,
    // and checks if the modifier variables are empty (which are used by PlayerStats and EnemyStats).
    public void Select(int sceneIndex)
    {
        selectedLevel = sceneIndex;
        statsUI.UpdateFields();
        globalBuff = GenerateGlobalBuffData();
        globalBuffAffectsPlayer =
            globalBuff && IsModifierEmpty(globalBuff.variations[0].playerModifier);
        globalBuffAffectsEnemies =
            globalBuff && IsModifierEmpty(globalBuff.variations[0].enemyModifier);
    }

    // Generate a BuffData object to wrap around the playerModifier and enemyModifier variables.
    public BuffData GenerateGlobalBuffData()
    {
        BuffData bd = ScriptableObject.CreateInstance<BuffData>();
        bd.name = "Global Level Buff";
        bd.variations[0].damagePerSecond = 0;
        bd.variations[0].duration = 0;
        bd.variations[0].playerModifier = levels[selectedLevel].playerModifier;
        bd.variations[0].enemyModifier = levels[selectedLevel].enemyModifier;
        return bd;
    }

    // Used to check if the playerModifier or enemyModifier of the global buff is empty.
    private static bool IsModifierEmpty(object obj)
    {
        Type type = obj.GetType();
        FieldInfo[] fields = type.GetFields();
        float sum = 0;
        foreach (FieldInfo f in fields)
        {
            object val = f.GetValue(obj);
            if (val is int)
                sum = +(int)val;
            else if (val is float)
                sum += (float)val;
        }

        return Mathf.Approximately(sum, 0);
    }
}
