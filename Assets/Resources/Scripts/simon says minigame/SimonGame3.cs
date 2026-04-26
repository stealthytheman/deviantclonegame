using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SharedCloneSimon : MonoBehaviour
{
    [Header("All Buttons (9 total = 3 groups of 3)")]
    public List<Image> buttons;

    [Header("Colors")]
    public Color baseColor;
    public Color flashColor;

    [Header("Timing")]
    public float flashTime = 0.35f;
    public float delay = 0.15f;

    [Header("UI Reference")]
    public TextMeshProUGUI scoreText;

    [Header("Progression")]
    public string completionFlagId;

    private List<int> masterSequence = new List<int>();

    private int currentRound = 1;
    private int inputIndex = 0;
    private int totalScore = 0;

    private bool acceptingInput = false;

    private int activeGroups;
    private RoomProgressionManager roomProgressionManager;

    void Start()
    {
        roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.RegisterFlag(completionFlagId);
        }

        UpdateScoreUI();
        StartRound(1);
    }

    void StartRound(int round)
    {
        currentRound = round;

        // 1 group in round 1, 2 groups in round 2, 3 groups in round 3
        activeGroups = Mathf.Clamp(round, 1, 3);

        // smoother difficulty scaling
        masterSequence = GenerateSequence(3 + (round - 1));

        StartCoroutine(PlayRound());
    }

    List<int> GenerateSequence(int length)
    {
        List<int> seq = new List<int>();

        for (int i = 0; i < length; i++)
        {
            seq.Add(Random.Range(0, 3)); // button inside group (0–2)
        }

        return seq;
    }

    IEnumerator PlayRound()
    {
        acceptingInput = false;

        yield return new WaitForSeconds(0.5f);

        for (int i = 0; i < masterSequence.Count; i++)
        {
            int step = masterSequence[i];

            for (int g = 0; g < activeGroups; g++)
            {
                yield return StartCoroutine(Flash(g, step));
            }

            yield return new WaitForSeconds(0.4f);
        }

        inputIndex = 0;
        acceptingInput = true;
    }

    IEnumerator Flash(int group, int buttonInGroup)
    {
        int index = group * 3 + buttonInGroup;

        buttons[index].color = flashColor;
        yield return new WaitForSeconds(flashTime);

        buttons[index].color = baseColor;
        yield return new WaitForSeconds(delay);
    }

    public void OnButtonPressed(int globalIndex)
    {
        if (!acceptingInput) return;

        int group = globalIndex / 3;
        int btn = globalIndex % 3;

        if (group >= activeGroups) return;

        if (masterSequence[inputIndex] == btn)
        {
            totalScore += 10;
            UpdateScoreUI();
            inputIndex++;

            if (inputIndex >= masterSequence.Count)
            {
                acceptingInput = false;
                totalScore += 50; // Bonus for round completion
                UpdateScoreUI();

                if (currentRound >= 3)
                {
                    Debug.Log($"Minigame Complete - Marking Flag: {completionFlagId}");
                    if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
                    {
                        roomProgressionManager.MarkFlagDone(completionFlagId);
                    }
                    return;
                }

                StartRound(currentRound + 1);
            }
        }
        else
        {
            acceptingInput = false;
            totalScore = Mathf.Max(0, totalScore - 20); // Penalty for mistake
            UpdateScoreUI();
            StartRound(1);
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