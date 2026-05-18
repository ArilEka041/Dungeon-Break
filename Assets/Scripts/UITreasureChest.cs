using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;


public class UITreasureChest : MonoBehaviour
{
    public static UITreasureChest instance;
    PlayerCollector collector;
    TreasureChest currentChest;
    TreasureChestDropProfile dropProfile;

    [Header("Visual Elements")]
    public GameObject openingVFX;
    public GameObject beamVFX;
    public GameObject fireworks;
    public GameObject doneButton;
    public GameObject curvedBeams;
    public List<ItemDisplays> items;
    Color originalColor = new Color32(0x42, 0x41, 0x87, 255);

    [Header("UI Elements")]
    public GameObject chestCover;
    public GameObject chestButton;

    [Header("UI Components")]
    public Image chestPanel;
    public TextMeshProUGUI coinText;
    private float coins;

    // Internal states
    private List<Sprite> icons = new List<Sprite>();
    private bool isAnimating = false;
    private Coroutine chestSequenceCoroutine;

    // Audio
    private AudioSource audioSource;
    public AudioClip pickUpSound;

    [System.Serializable]
    public struct ItemDisplays
    {
        public GameObject beam;
        public Image spriteImage;
        public GameObject sprite;
        public GameObject weaponBeam;
    }

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        gameObject.SetActive(false);

        // Ensure only 1 isntance of the chest exists at a time.
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Multiple instances of UITreasureChest detected! Destroying the new one.");
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    public static void Activate(PlayerCollector collector, TreasureChest chest)
    {
        if (!instance) Debug.LogWarning("No treasure chest UI GameObject found.");

        // Save the important variables;
        instance.collector = collector;
        instance.currentChest = chest;
        instance.dropProfile = chest.GetCurrentDropProfile();
        Debug.Log(instance.dropProfile);

        // Activate the GameObject.
        GameManager.instance.ChangeState(GameManager.GameState.TreasureChest);
        instance.gameObject.SetActive(true);
    }

    // Display the icon of all the items recieved from the treasure chest.
    public static void NotifyItemReceived(Sprite icon)
    {
        // Includes a warning message informing the user of what the issue is if
        // we ate unable to update this class with the icon.
        if (instance) instance.icons.Add(icon);
        else Debug.LogWarning("No treasure chest UI GameObject found to update with recieved item.");
    }

    // logic for chest to flash.
    private IEnumerator FlashWhite(Image image, int times, float flashDuration = 0.2f)
    {
        originalColor = image.color;

        // Flashes the chest panel for x amount of times.
        for (int i = 0; i < times; i++)
        {
            image.color = Color.white;
            yield return new WaitForSecondsRealtime(flashDuration);

            image.color = originalColor;
            yield return new WaitForSecondsRealtime(flashDuration);
        }
    }
    IEnumerator ActivateCurvedBeams(float spawnTime)
    {
        yield return new WaitForSecondsRealtime(spawnTime);
        curvedBeams.SetActive(true);

        // Wait for the curved beams to finish their own animation
        float longestParticleDuration = 0f;
        foreach (ParticleSystem ps in curvedBeams.GetComponentsInChildren<ParticleSystem>(true))
        {
            float duration = ps.main.duration + ps.main.startLifetime.constantMax;
            if (duration > longestParticleDuration)
                longestParticleDuration = duration;
        }

        yield return new WaitForSecondsRealtime(longestParticleDuration);

        // Clear and disable once done
        ClearTrailRenderers(curvedBeams);
        StopAndClearParticles(curvedBeams);
        curvedBeams.SetActive(false);
    }

    // Give coins to player.
    IEnumerator HandleCoinDisplay(float maxCoins)
    {
        coinText.gameObject.SetActive(true);
        float elapsedTime = 0;
        coins = maxCoins;

        // coin rolling up animation and will stop when it has reached maxcoins.
        while (elapsedTime < maxCoins)
        {
            elapsedTime += Time.unscaledDeltaTime * 20f;
            coinText.text = string.Format("{0:F2}", elapsedTime);
            yield return null;
        }

        // Only activate the done button when coins reach max
        yield return new WaitForSecondsRealtime(2f);
        doneButton.SetActive(true);
    }

    // Siplay beams.
    private void SetupBeam(int index)
    {
        if (dropProfile == null) return;

        items[index].weaponBeam.SetActive(true);
        items[index].beam.SetActive(true);
        items[index].spriteImage.sprite = icons[index];

        Image beamImage = items[index].beam.GetComponent<Image>();

        // If not found on the object itself, check children
        if (beamImage == null)
            beamImage = items[index].beam.GetComponentInChildren<Image>();

        if (beamImage == null)
        {
            Debug.LogError($"Item {index}'s beam GameObject '{items[index].beam.name}' is missing an Image component!");
            return;
        }

        Color beamColor = dropProfile.beamColors.Length > 0
            ? dropProfile.beamColors[Mathf.Min(index, dropProfile.beamColors.Length - 1)]
            : Color.white;

        beamImage.color = beamColor;
    }

    // Display delayed beams;
    private IEnumerator ShowDelayedBeams(int startIndex, int endIndex)
    {
        yield return new WaitForSecondsRealtime(dropProfile.delayTime);

        for (int i = startIndex; i < endIndex; i++)
        {
            SetupBeam(i);
        }
    }

    public void DisplayerBeam(float noOfBeams)
    {
        int delayedStartIndex = Mathf.Max(0, (int)noOfBeams - dropProfile.delayedBeams); // Ensure beams do not go out of index.

        // Show immediate beams.
        for (int i = 0; i < delayedStartIndex; i++)
        {
            SetupBeam(i);
        }

        // Delay the rest
        if (dropProfile.delayedBeams > 0)
        {
            StartCoroutine(ShowDelayedBeams(delayedStartIndex, (int)noOfBeams));
        }
        StartCoroutine(DisplayItems(noOfBeams));
    }

    private IEnumerator DisplayItems(float noOfBeams)
    {
        yield return new WaitForSecondsRealtime(dropProfile.animDuration);

        if (noOfBeams == 5)
        {
            // Show first item
            items[0].weaponBeam.SetActive(false);
            items[0].sprite.SetActive(true);
            yield return new WaitForSecondsRealtime(0.3f);

            // Show second and third at the same time.
            for (int i = 1; i <= 2; i++)
            {
                items[i].weaponBeam.SetActive(false);
                items[i].sprite.SetActive(true);
            }
            yield return new WaitForSecondsRealtime(0.3f);

            // Show fourth and fifth at the same time.
            for (int i = 3; i <= 4; i++)
            {
                items[i].weaponBeam.SetActive(false);
                items[i].sprite.SetActive(true);
            }
            yield return new WaitForSecondsRealtime(0.3f);
        }
        else
        {
            // Fallback for other item counts - show normally one by one.
            for (int i = 0; i < noOfBeams; i++)
            {
                items[i].weaponBeam.SetActive(false);
                items[i].sprite.SetActive(true);
                yield return new WaitForSecondsRealtime(0.3f);
            }
        }
    }

    // VFX logic.
    public IEnumerator Open()
    {
        // Trigger if hasFireworks beam is true
        if (dropProfile.hasFireworks)
        {
            isAnimating = false;
            StartCoroutine(FlashWhite(chestPanel, 5));
            fireworks.SetActive(true);
            yield return new WaitForSecondsRealtime(dropProfile.fireworksDelay);
        }

        isAnimating = true;

        // Trigger if hasCurvedBeams is true
        if (dropProfile.hasCurvedBeams)
        {
            StartCoroutine(ActivateCurvedBeams(dropProfile.curveBeamsSpawnTime));
        }

        StartCoroutine(HandleCoinDisplay(Random.Range(dropProfile.minCoins, dropProfile.maxCoins)));

        DisplayerBeam(dropProfile.noOfItems);
        openingVFX.SetActive(true);
        beamVFX.SetActive(true);

        yield return new WaitForSecondsRealtime(dropProfile.animDuration);
        openingVFX.SetActive(false);

        // Clear curved beams - trails and particles
        if (dropProfile.hasCurvedBeams)
        {
            ClearTrailRenderers(curvedBeams);
            StopAndClearParticles(curvedBeams);
            curvedBeams.SetActive(false);
        }
    }

    // Activates animations/
    public void Begin()
    {
        chestCover.SetActive(false);
        chestButton.SetActive(false);
        chestSequenceCoroutine = StartCoroutine(Open());
        audioSource.clip = dropProfile.openingSound;
        audioSource.Play();
    }

    private void SkipToRewards()
    {
        isAnimating = false; // Prevent re-entry FIRST before anything else

        if (chestSequenceCoroutine != null)
        {
            StopCoroutine(chestSequenceCoroutine);
            chestSequenceCoroutine = null;
        }
        StopAllCoroutines();
        ClearTrailRenderers(curvedBeams);
        StopAndClearParticles(curvedBeams);
        curvedBeams.SetActive(false);

        if (dropProfile == null) return; // Extra safety

        // Immediately show all beams and icons
        for (int i = 0; i < icons.Count; i++)
        {
            SetupBeam(i);
            items[i].weaponBeam.SetActive(false);
            items[i].sprite.SetActive(true);
        }

        coinText.gameObject.SetActive(true);
        coinText.text = coins.ToString("F2");
        doneButton.SetActive(true);
        openingVFX.SetActive(false);
        chestPanel.color = originalColor;

        if (audioSource != null && dropProfile.openingSound != null)
        {
            audioSource.clip = dropProfile.openingSound;
            float skipToTime = Mathf.Max(0, audioSource.clip.length - 3.55f);
            audioSource.time = skipToTime;
            audioSource.Play();
        }
    }

    private void Update()
    {
        if (isAnimating && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SkipToRewards();
        }

        // Replace Input.GetKeyDown with the new Input System
        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
        {
            TryPressButton(chestButton);
            TryPressButton(doneButton);
        }

        // Also support numpad Enter
        if (Keyboard.current != null && Keyboard.current.numpadEnterKey.wasPressedThisFrame)
        {
            TryPressButton(chestButton);
            TryPressButton(doneButton);
        }
    }

    private void TryPressButton(GameObject buttonObj)
    {
        if (buttonObj.activeInHierarchy)
        {
            Button btn = buttonObj.GetComponent<Button>();
            if (btn != null && btn.interactable)
            {
                btn.onClick.Invoke();
            }
        }
    }

    private void ClearTrailRenderers(GameObject parent)
    {
        foreach (TrailRenderer trail in parent.GetComponentsInChildren<TrailRenderer>(true))
        {
            trail.Clear();
            trail.emitting = false; // Stop emitting new trail
        }
    }

    private void StopAndClearParticles(GameObject parent)
    {
        foreach (ParticleSystem ps in parent.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    public void CloseUI()
    {
        // Display Coins earned
        collector.AddCoins(coins);

        // Reset UI & VFX to initial state
        chestCover.SetActive(true);
        chestButton.SetActive(true);
        icons.Clear();
        beamVFX.SetActive(false);
        coinText.gameObject.SetActive(false);
        gameObject.SetActive(false);
        doneButton.SetActive(false);
        fireworks.SetActive(false);
        ClearTrailRenderers(curvedBeams);
        curvedBeams.SetActive(false);
        ResetDisplay();

        // Reset audio
        audioSource.clip = pickUpSound;
        audioSource.time = 0f;
        audioSource.Play();

        isAnimating = false;

        GameManager.instance.ChangeState(GameManager.GameState.Gameplay);
        currentChest.NotifyComplete();
    }

    // Reset the items display()
    private void ResetDisplay()
    {
        foreach (var item in items)
        {
            item.beam.SetActive(false);
            item.sprite.SetActive(false);
            item.spriteImage.sprite = null;
        }
        dropProfile = null;
        icons.Clear();
    }
}
