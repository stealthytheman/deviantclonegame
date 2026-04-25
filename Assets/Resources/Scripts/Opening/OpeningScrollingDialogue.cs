using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using TMPro;
using System;


public class OpeningScrollingDialogue : MonoBehaviour
{
    [System.Serializable]
    public class DialogueDataWrapper
    {
        public string[] lines;
    }

    [Tooltip("Resource name or filename in Resources/Dialogue.")]
    public string dialogueFileName;

    [Tooltip("Text component used to display dialogue.")]
    public TextMeshProUGUI dialogueText;

    [Tooltip("Typing speed in seconds per character.")]
    public float textScrollSpeed = 0.08f;

    [Tooltip("Delay after each line before advancing.")]
    public float autoAdvanceDelay = 1.0f;

    [Tooltip("Optional progression flag to mark done when dialogue finishes.")]
    public string completionFlagId;

    private RoomProgressionManager roomProgressionManager;
    private List<string> dialogueLines = new List<string>();
    private int currentLineIndex = -1;

    private Coroutine typingCoroutine;
    private bool isTyping = false;
    private bool skipTyping = false;

    private bool dialogueActive = false;

    public event Action<string> DialogueComplete;

    void Start()
    {
        if (roomProgressionManager == null)
        {
            roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        }

        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.RegisterFlag(completionFlagId);
        }

        if (!string.IsNullOrWhiteSpace(dialogueFileName))
        {
            LoadDialogue(dialogueFileName);
            if (dialogueLines.Count > 0)
            {
                StartDialogue();
            }
        }
    }

    void Update()
    {
        // No click-to-advance behavior for opening scrolling dialogue.
    }

    public void LoadDialogue(string filename)
    {
        string resourceName = Path.GetFileNameWithoutExtension(filename);
        TextAsset jsonAsset = Resources.Load<TextAsset>("Dialogue/" + resourceName);
        if (jsonAsset == null)
        {
            Debug.LogError($"Dialogue JSON not found in Resources/Dialogue: {resourceName}");
            return;
        }

        DialogueDataWrapper dataWrapper = JsonUtility.FromJson<DialogueDataWrapper>(jsonAsset.text);
        dialogueLines = new List<string>(dataWrapper?.lines ?? Array.Empty<string>());
    }

    public void StartDialogue()
    {
        if (dialogueLines == null || dialogueLines.Count == 0)
        {
            Debug.LogWarning("OpeningScrollingDialogue has no lines to display.");
            return;
        }

        currentLineIndex = 0;
        dialogueActive = true;
        StartTypingCurrentLine();
    }

    private void StartTypingCurrentLine()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        typingCoroutine = StartCoroutine(TypeLine(dialogueLines[currentLineIndex]));
    }

    IEnumerator TypeLine(string line)
    {
        isTyping = true;
        skipTyping = false;

        if (dialogueText != null)
        {
            dialogueText.text = string.Empty;
        }

        foreach (char c in line)
        {
            if (skipTyping)
            {
                if (dialogueText != null)
                {
                    dialogueText.text = line;
                }
                break;
            }

            if (dialogueText != null)
            {
                dialogueText.text += c;
            }

            yield return new WaitForSeconds(textScrollSpeed);
        }

        isTyping = false;

        if (currentLineIndex + 1 < dialogueLines.Count)
        {
            yield return new WaitForSeconds(autoAdvanceDelay);
            currentLineIndex++;
            StartTypingCurrentLine();
        }
        else
        {
            yield return new WaitForSeconds(autoAdvanceDelay);
            CompleteDialogue();
        }
    }

    private void CompleteDialogue()
    {
        dialogueActive = false;

        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.MarkFlagDone(completionFlagId);
        }

        DialogueComplete?.Invoke(dialogueFileName);
    }
}

