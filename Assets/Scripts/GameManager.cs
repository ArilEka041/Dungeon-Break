using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    // Define the differemt states of the game
    public enum GameState
    {
        Gameplay,
        Paused,
        GameOver,
        LevelUp,
        TreasureChest,
    }

    // Store the current state of the game
    public GameState currentState;

    // Store the previous state of the game
    public GameState previousState;

    [Header("Damage Text Settings")]
    public Canvas damageTextCanvas;
    public float textFontSize = 40;
    public TMP_FontAsset textFont;
    public Camera referenceCamera;

    [Header("Screens")]
    public GameObject pauseScreen;
    public GameObject resultsScreen;
    public GameObject levelUpScreen;
    int stackedLevelUps = 0; // if we try to StartLevelUp() multiple times.

    [Header("Current Stat Displays")]
    // Current stat displays
    public TMP_Text currentHealthDisplay;
    public TMP_Text currentRecoveryDisplay;
    public TMP_Text currentMoveSpeedDisplay;
    public TMP_Text currentMightDisplay;
    public TMP_Text currentProjectileSpeedDisplay;
    public TMP_Text currentMagnetDisplay;

    [Header("Results Screen Display")]
    public Image chosenCharacterImage;
    public TMP_Text chosenCharacterName;
    public TMP_Text levelReachedDisplay;
    public TMP_Text timeSurvivedDisplay;

    const float DEFAULT_TIME_LIMIT = 1800f;
    const float DEFAULT_CLOCK_SPEED = 1f;
    float ClockSpeed => UILevelSelector.currentLevel?.clockSpeed ?? DEFAULT_CLOCK_SPEED;
    float TimeLimit => UILevelSelector.currentLevel?.timeLimit ?? DEFAULT_TIME_LIMIT;

    [Header("Stopwatch")]
    public float timeLimit; // Time limit in seconds
    float stopwatchTime; // THe current time elapse since the stiowatch started
    public TMP_Text stopwatchDisplay;

    bool levelEnded = false; // Has the time limit been reached?
    public GameObject reaperPrefab; // Spawns after time limit has been reached.

    PlayerStats[] players; // Track all players

    // Getters for parity with older scripts.
    public bool isGameOver
    {
        get { return currentState == GameState.GameOver; }
    }
    public bool choosingUpgrade
    {
        get { return currentState == GameState.LevelUp; }
    }

    public float GetElapsedTime()
    {
        return stopwatchTime;
    }

    // Sums up the curse stat of all players and returns the value.
    public static float GetCumulativeCurse()
    {
        if (!instance)
            return 1;

        float totalCurse = 0;
        foreach (PlayerStats p in instance.players)
        {
            totalCurse += p.Actual.curse;
        }
        return Mathf.Max(1, 1 + totalCurse);
    }

    // Sum up the levels of all players and returns the value.
    public static int GetCumulativeLevels()
    {
        if (!instance)
            return 1;

        int totalLevel = 0;
        foreach (PlayerStats p in instance.players)
        {
            totalLevel += p.level;
        }
        return Mathf.Max(1, totalLevel);
    }

    void Awake()
    {
        // Set instance FIRST before anything else
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Debug.LogWarning("Multiple GameManager instances detected.");
            Destroy(gameObject);
            return; // Early return so we don't run setup on the duplicate
        }

        players = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);

        // Set the level's Time Limit
        timeLimit = TimeLimit;

        DisableScreens();
    }

    void Update()
    {
        // Define the behavior based on the current game state
        switch (currentState)
        {
            case GameState.Gameplay:
                // Handle gameplay logic
                CheckForPauseAndResume();
                UpdateStopwatch();
                break;

            case GameState.Paused:
                // Handle paused logic
                CheckForPauseAndResume();
                break;

            case GameState.GameOver:
            case GameState.TreasureChest:
                Time.timeScale = 0f; // Freeze the game
                break;
            case GameState.LevelUp:
                break;

            default:
                Debug.LogWarning("Unknown Game State.");
                break;
        }
    }

    IEnumerator GenerateFloatingTextCoroutine(
        string text,
        Transform target,
        float duration = 1f,
        float speed = 50f
    )
    {
        GameObject textObj = new GameObject("Damage Floating Text");
        RectTransform rect = textObj.AddComponent<RectTransform>();
        TextMeshProUGUI tmPro = textObj.AddComponent<TextMeshProUGUI>();
        tmPro.text = text;
        tmPro.horizontalAlignment = HorizontalAlignmentOptions.Center;
        tmPro.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmPro.fontSize = textFontSize;
        if (textFont)
            tmPro.font = textFont;
        rect.position = referenceCamera.WorldToScreenPoint(target.position);

        // Makes sure this is destroyed after the duration finishes.
        Destroy(textObj, duration);

        // Parent the generated text object to the canvas.
        textObj.transform.SetParent(instance.damageTextCanvas.transform);
        textObj.transform.SetSiblingIndex(0);

        // Pan the text upwards and fade it away over time.
        WaitForEndOfFrame w = new WaitForEndOfFrame();
        float t = 0;
        float yOffset = 0;
        Vector3 lastKnownPosition = target.position;
        while (t < duration)
        {
            // if rect object is missing for whatever reason, terminate this loop.
            if (!rect)
                break;
            // Fade the text to the right alpha value.
            tmPro.color = new Color(tmPro.color.r, tmPro.color.g, tmPro.color.b, 1 - t / duration);

            // if target exist, then save its position.
            if (target)
                lastKnownPosition = target.position;

            // Pan the text upwards
            yOffset += speed * Time.deltaTime;
            rect.position = referenceCamera.WorldToScreenPoint(
                lastKnownPosition + Vector3.up * yOffset
            );

            // Wait for a frame and update the time
            yield return w;
            t += Time.deltaTime;
        }
    }

    public static void GenerateFloatingText(
        string text,
        Transform target,
        float duration = 1f,
        float speed = 1f
    )
    {
        // If the canvas is not set, end the function so we don't
        // generate any floating text
        if (!instance.damageTextCanvas)
            return;

        // FInd a relevant camera that we can use to convert the world
        // position to a screen text.
        if (!instance.referenceCamera)
            instance.referenceCamera = Camera.main;

        instance.StartCoroutine(
            instance.GenerateFloatingTextCoroutine(text, target, duration, speed)
        );
    }

    // Define methods to change game states
    public void ChangeState(GameState newState)
    {
        previousState = currentState;
        currentState = newState;
    }

    public void PauseGame()
    {
        if (currentState != GameState.Paused)
        {
            ChangeState(GameState.Paused);
            Time.timeScale = 0f; // Freeze the game
            pauseScreen.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        if (currentState == GameState.Paused)
        {
            ChangeState(previousState);
            Time.timeScale = 1f; // Resume the game
            pauseScreen.SetActive(false);
        }
    }

    // Define the method to check for pause and resume input
    void CheckForPauseAndResume()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (currentState == GameState.Paused)
                ResumeGame();
            else
                PauseGame();
        }
        else if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
        {
            if (currentState == GameState.Paused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    void DisableScreens()
    {
        pauseScreen.SetActive(false);
        resultsScreen.SetActive(false);
        levelUpScreen.SetActive(false);
    }

    public void GameOver()
    {
        timeSurvivedDisplay.text = stopwatchDisplay.text;

        //set the game over variables here
        ChangeState(GameState.GameOver);
        Time.timeScale = 0f; //stop the game entirely
        DisplayResults();

        // Save all the coins of all the players to the save file.
        foreach (PlayerStats p in players)
        {
            p.GetComponentInChildren<PlayerCollector>().SaveCoinsToStash();
        }

        // Add all players' coins to their save file, since the game has ended.
        foreach (PlayerStats p in players)
        {
            if (p.TryGetComponent(out PlayerCollector c))
            {
                c.SaveCoinsToStash();
            }
        }
    }

    void DisplayResults()
    {
        resultsScreen.SetActive(true);
    }

    public void AssignChosenCharacterUI(CharacterData chosenCharacterData)
    {
        chosenCharacterImage.sprite = chosenCharacterData.Icon;
        chosenCharacterName.text = chosenCharacterData.Name;
    }

    public void AssignedLevelReachedUI(int levelReachedData)
    {
        levelReachedDisplay.text = levelReachedData.ToString();
    }

    public Vector2 GetRandomPlayerLocation()
    {
        int chosenPlayer = Random.Range(0, players.Length);
        return new Vector2(
            players[chosenPlayer].transform.position.x,
            players[chosenPlayer].transform.position.y
        );
    }

    void UpdateStopwatch()
    {
        stopwatchTime += Time.deltaTime * ClockSpeed;

        UpdateStopwatchhDisplay();

        if (!levelEnded && stopwatchTime >= timeLimit)
        {
            levelEnded = true;

            FindAnyObjectByType<SpawnManager>().gameObject.SetActive(false);
            foreach (EnemyStats e in FindObjectsByType<EnemyStats>(FindObjectsSortMode.None))
                e.SendMessage("Kill");

            Vector2 reaperOffset = Random.insideUnitCircle * 50f;
            Vector2 spawnPosition = GetRandomPlayerLocation() + reaperOffset;
            Instantiate(reaperPrefab, spawnPosition, Quaternion.identity);
        }
    }

    void UpdateStopwatchhDisplay()
    {
        // Calcutale the number of miunute and second taht have elapse
        int minutes = Mathf.FloorToInt(stopwatchTime / 60);
        int seconds = Mathf.FloorToInt(stopwatchTime % 60);

        stopwatchDisplay.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    public void StartLevelUp()
    {
        ChangeState(GameState.LevelUp);

        // if the level up screen it already active, record it
        if (levelUpScreen.activeSelf)
            stackedLevelUps++;
        else
        {
            levelUpScreen.SetActive(true);
            Time.timeScale = 0f;
            foreach (PlayerStats p in players)
                p.SendMessage("RemoveAndApplyUpgrades");
        }
    }

    public void EndLevelUp()
    {
        Time.timeScale = 1f; // Resume the game
        levelUpScreen.SetActive(false);
        ChangeState(GameState.Gameplay);

        if (stackedLevelUps > 0)
        {
            stackedLevelUps--;
            StartLevelUp();
        }
    }
}
