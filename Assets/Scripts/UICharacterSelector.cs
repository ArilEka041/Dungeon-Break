using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class UICharacterSelector : MonoBehaviour
{
    public CharacterData defaultCharacter;
    public static CharacterData selected;
    public UIStatDisplay statsUI;

    [Header("Template")]
    public Toggle toggleTemplate;
    public string characterNamePath = "Character Name";
    public string weaponIconPath = "Weapon Icon";
    public string characterIconPath = "Character Icon";
    public List<Toggle> selectableToggles = new List<Toggle>();

    [Header("DescriptionBox")]
    public TextMeshProUGUI characterFullName;
    public TextMeshProUGUI characterDescription;
    public Image selectedCharacterIcon;
    public Image selectedCharacterWeapon;

    void Start()
    {
        // If there is a default character assigned, select it on scene load.
        if (defaultCharacter)
            Select(defaultCharacter);
    }

    public static CharacterData[] GetAllCharaterDataAssets()
    {
        List<CharacterData> characters = new List<CharacterData>();

        // Populate the list with all CharacterData assets (Editor only).
#if UNITY_EDITOR
        string[] allAssetPaths = AssetDatabase.GetAllAssetPaths();
        foreach (string assetPath in allAssetPaths)
        {
            if (assetPath.EndsWith(".asset"))
            {
                CharacterData characterData = AssetDatabase.LoadAssetAtPath<CharacterData>(
                    assetPath
                );
                if (characterData != null)
                {
                    characters.Add(characterData);
                }
            }
        }
#else
        Debug.LogWarning("This function cannot be called on builds.");
#endif
        return characters.ToArray();
    }

    public static CharacterData GetData()
    {
        if (selected)
        {
            return selected;
        }
        else
        {
            // Randomly pick a character if we are playing from the Editor.
            CharacterData[] characters = GetAllCharaterDataAssets();
            if (characters.Length > 0)
                return characters[Random.Range(0, characters.Length)];
        }
        return null;
    }

    public void Select(CharacterData character)
    {
        selected = statsUI.character = character;
        statsUI.UpdateFields();

        characterFullName.text = character.FullName;
        characterDescription.text = character.CharacterDescription;
        selectedCharacterIcon.sprite = character.Icon;
        selectedCharacterWeapon.sprite = character.StartingWeapon.icon;
    }
}
