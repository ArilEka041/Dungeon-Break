using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[CustomEditor(typeof(UIPowerSelector))]
public class UIPowerSelectorEditor : Editor
{
    UIPowerSelector selector;

    void OnEnable()
    {
        // Point to the UIPowerSelector when it's in the inspector so its variables can be edited.
        selector = target as UIPowerSelector;
    }

    public override void OnInspectorGUI()
    {
        // Create a button in the inspector with the name, that creates the toggle templates when clicked.
        base.OnInspectorGUI();
        if (GUILayout.Button("Generate Selectable PowerUps"))
        {
            CreateTogglesForPowerUpData();
        }
    }

    public void CreateTogglesForPowerUpData()
    {
        // Find the template toggle (first child or a specific template)
        Toggle toggleTemplate = selector.toggleTemplate;
        if (toggleTemplate == null)
        {
            Debug.LogError("Toggle template not assigned in UIPowerSelector.");
            return;
        }

        // Loop through all the children of the container,
        // and deleting everything under it except the template.
        for (int i = selector.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = selector.transform.GetChild(i);
            Toggle tog = child.GetComponent<Toggle>();
            if (tog == toggleTemplate)
                continue;
            Undo.DestroyObjectImmediate(child.gameObject); // Record the deletion for undo functionality
        }

        // Record the changes made to the UIPowerSelector for undo functionality.
        Undo.RecordObject(selector, "Generate Selectable PowerUps");

        PowerUpData[] powerUps = UIPowerSelector.GetAllPowerUps();

        // For every power up data asset in the project, we create a toggle for them in the power selector.
        for (int i = 0; i < powerUps.Length; i++)
        {
            Toggle tog;
            if (i == 0)
            {
                tog = toggleTemplate;
                Undo.RecordObject(tog.gameObject, "Modifying the template");
            }
            else
            {
                tog = Instantiate(toggleTemplate, selector.transform);
                Undo.RegisterCreatedObjectUndo(tog.gameObject, "Creating new toggle");
            }
            tog.group = selector.GetComponent<ToggleGroup>();

            // Find and assign the power up icon
            Transform content = tog.transform.Find("Content");
            if (content != null)
            {
                //Find and set the icon
                Transform iconTransform = content.Find("Icon");
                if (iconTransform && iconTransform.TryGetComponent(out Image icon))
                {
                    icon.sprite = powerUps[i].icon;
                }
                else
                {
                    Debug.LogWarning(
                        $"Could not find 'Icon' under {tog.name}/Content or it does not have an Image component."
                    );
                }

                // Find and set the name (if there is a text component for it)
                Transform nameTransform = content.Find("Name");
                if (nameTransform && nameTransform.TryGetComponent(out TextMeshProUGUI name))
                {
                    name.text = powerUps[i].name;
                }
                else
                {
                    Debug.LogWarning(
                        $"Could not find 'Name' under {tog.name}/Content or it does not have a TextMeshProUGUI component."
                    );
                }

                // Handle tick boxes based on maxLevel.
                Transform tickBoxesContainer = content.Find(selector.tickContainerName);
                if (tickBoxesContainer != null)
                {
                    // Clear existing tick boxes except the template.
                    Transform boxTemplate =
                        tickBoxesContainer.childCount > 0 ? tickBoxesContainer.GetChild(0) : null;

                    if (boxTemplate != null)
                    {
                        // Remove all existing boxes except the template
                        for (int j = tickBoxesContainer.childCount - 1; j >= 1; j--)
                        {
                            Undo.DestroyObjectImmediate(tickBoxesContainer.GetChild(j).gameObject);
                        }

                        // Create the correct number of tick boxes based on maxLevel.
                        int maxLevel = powerUps[i].maxLevel;

                        for (int j = 0; j < maxLevel; j++)
                        {
                            Transform box;
                            if (j == 0)
                            {
                                box = boxTemplate;
                                Undo.RecordObject(box.gameObject, "Modifying tickbox template");
                            }
                            else
                            {
                                box = Instantiate(boxTemplate, tickBoxesContainer);
                                Undo.RegisterCreatedObjectUndo(
                                    box.gameObject,
                                    "Creating new tickbox"
                                );
                            }

                            // Optionally, you can rename the boxes for clarity.
                            box.gameObject.name = $"Box {j + 1}";

                            // Ensure the tick is initially disabled.
                            Transform tick = box.Find(selector.tickImageName);
                            if (tick != null)
                            {
                                tick.gameObject.SetActive(false);
                            }
                        }
                    }
                    else
                    {
                        Debug.LogWarning(
                            $"Could not find a tick box template under {tickBoxesContainer.name} for power up {powerUps[i].name}."
                        );
                    }
                }
            }

            // Remove all select events and add our own event that checks which power up toggle was clicked.
            for (int j = tog.onValueChanged.GetPersistentEventCount() - 1; j >= 0; j--)
            {
                if (tog.onValueChanged.GetPersistentMethodName(j) == "Select")
                {
                    UnityEventTools.RemovePersistentListener(tog.onValueChanged, j);
                }
            }
            UnityEventTools.AddObjectPersistentListener(
                tog.onValueChanged,
                selector.Select,
                powerUps[i]
            );
            // Name the toggle GameObject after the power up so runtime lookups can find it.
            tog.gameObject.name = powerUps[i].name;
        }

        // Registers the changes to be saved when done.
        EditorUtility.SetDirty(selector);

        Debug.Log($"Generated {powerUps.Length} toggles for power up selection.");
    }
}
