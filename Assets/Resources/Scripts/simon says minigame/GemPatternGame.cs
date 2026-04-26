using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GemPatternGame : MonoBehaviour
{
    [Header("Top Pattern Display (3 slots)")]
    public Image[] patternSlots;

    [Header("Player Slots (clickable)")]
    public Image[] playerSlots;

    [Header("Gem Sprites")]
    public Sprite blankGem;
    public Sprite[] gemColors; // 0 = blue, 1 = red, 2 = yellow etc.

    [Header("Pattern Settings")]
    public int patternLength = 3;
    public float revealDelay = 0.6f;

    [Header("UI & Progression")]
    public TextMeshProUGUI scoreText;
    public GameObject startText;
    public string completionFlagId;

    private List<int> pattern = new List<int>();
    private int[] playerState;
    private int totalScore = 0;
    private int currentRound = 1;
    private const int maxRounds = 4;

    private bool inputEnabled = false;
    private RoomProgressionManager roomProgressionManager;

    void Start()
    {
        roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.RegisterFlag(completionFlagId);
        }

        UpdateScoreUI();
        playerState = new int[playerSlots.Length];

        if (scoreText != null)
            scoreText.gameObject.SetActive(false);

        if (startText != null)
            startText.SetActive(true);
    }

    public void OnStartClicked()
    {
        if (startText != null)
            startText.SetActive(false);

        if (scoreText != null)
            scoreText.gameObject.SetActive(true);

        StartRound();
    }

    void StartRound()
    {
        GeneratePattern();
        StartCoroutine(ShowPattern());
    }

    void GeneratePattern()
    {
        pattern.Clear();

        for (int i = 0; i < patternLength; i++)
        {
            pattern.Add(Random.Range(0, gemColors.Length));
        }
    }

    IEnumerator ShowPattern()
    {
        inputEnabled = false;

        // clear display first
        ClearPatternDisplay();

        yield return new WaitForSeconds(0.5f);

        // show one at a time
        for (int i = 0; i < pattern.Count; i++)
        {
            patternSlots[i].sprite = gemColors[pattern[i]];
            yield return new WaitForSeconds(revealDelay);
            patternSlots[i].sprite = blankGem;
            yield return new WaitForSeconds(0.2f);
        }

        // enable player phase
        ResetPlayerBoard();
        inputEnabled = true;
    }

    void ClearPatternDisplay()
    {
        for (int i = 0; i < patternSlots.Length; i++)
        {
            patternSlots[i].sprite = blankGem;
        }
    }

    void ResetPlayerBoard()
    {
        for (int i = 0; i < playerState.Length; i++)
        {
            playerState[i] = 0;
            playerSlots[i].sprite = gemColors[0];
        }
    }

    // Called by UI buttons
    public void OnPlayerGemClicked(int index)
    {
        if (!inputEnabled) return;

        playerState[index]++;

        if (playerState[index] >= gemColors.Length)
            playerState[index] = 0;

        playerSlots[index].sprite = gemColors[playerState[index]];

        CheckWin();
    }

    void CheckWin()
    {
        for (int i = 0; i < pattern.Count; i++)
        {
            if (playerState[i] != pattern[i])
                return;
        }

        inputEnabled = false;
        totalScore += 100;
        UpdateScoreUI();
        Debug.Log("Pattern matched!");

        StartCoroutine(NextRound());
    }

    IEnumerator NextRound()
    {
        yield return new WaitForSeconds(1f);

        if (currentRound >= maxRounds)
        {
            Debug.Log("Gem Pattern Game Complete!");
            if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
            {
                roomProgressionManager.MarkFlagDone(completionFlagId);
            }
        }
        else
        {
            currentRound++;
            patternLength = Mathf.Min(patternLength + 1, patternSlots.Length);
            StartRound();
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {totalScore}";
        }
    }
}