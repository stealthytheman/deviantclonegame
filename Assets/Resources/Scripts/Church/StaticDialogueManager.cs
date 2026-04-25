using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using TMPro;
using UnityEngine.InputSystem;
using System;

/*
    * DialogueManager.cs
    * Written by: Luke Baxter (2025)
    * Written for: Unity 6.1
    * Date: 2025-05-17
    * This script was written to provide a modular way to handle dialogue for VN's in Unity.
    * It loads dialogue data stored in a JSON file from Resources/Dialogue.
    * ------------------------------------------------
    * Things to note:*
    * - Dialogue is displayed using a TextMeshProUGUI component.
    * - Portraits are loaded from the Resources folder.
    * - In order to load the dialogue, call LoadDialogue(*jsonFilePath*).
    * - In order to show the dialogue, call ShowDialogue(*dialogueId*).
    * IMPORTANT NOTE: THe JSON file must retain the same structure as the DialogueDataWrapper (DialogueEntry) class.
    *-------------------------------------------------

*/
public class StaticDialogueManager : MonoBehaviour
{   
    [System.Serializable]
    public class DialogueEntry
    {
        public string id;
        public string speaker;
        public string portrait;
        public string text;
        public string next;
    }

    [System.Serializable]
    public class DialogueDataWrapper
    {
        public DialogueEntry[] dialogue;
    }

    [Tooltip("JSON file name (or resource name) located in Resources/Dialogue.")]
    public string dialogueFileName;

    [Tooltip("Dialogue entry ID to start from on scene begin.")]
    public string startDialogueId;

    [Tooltip("Optional progression flag to mark done when dialogue completes.")]
    public string completionFlagId;

    public TextMeshProUGUI speakerText;
    public TextMeshProUGUI dialogueText;
    public Image portraitImage;

    private RoomProgressionManager roomProgressionManager;
    private Dictionary<string, DialogueEntry> dialogueMap;
    private DialogueEntry currentEntry;
    private string currentDialogueRootId;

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

        if (roomProgressionManager == null)
        {
            Debug.LogWarning("StaticDialogueManager could not find RoomProgressionManager in the scene.");
        }
        else if (!string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.RegisterFlag(completionFlagId);
            Debug.Log($"Registered dialogue completion flag: {completionFlagId}");
        }

        if (!string.IsNullOrWhiteSpace(dialogueFileName))
        {
            LoadDialogue(dialogueFileName);
            if (!string.IsNullOrWhiteSpace(startDialogueId))
            {
                StartDialogue(startDialogueId);
            }
        }
    }

    void Update()
    {
        // check for input only if the dialogue is active
        if (!dialogueActive)
        {
            return;
        }

        if (Keyboard.current.anyKey.wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (isTyping)
            {
                skipTyping = true;
            }
            else
            {
                OnNext();
            }
        }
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

        dialogueMap = new Dictionary<string, DialogueEntry>();
        foreach (var entry in dataWrapper.dialogue)
        {
            dialogueMap[entry.id] = entry;
        }
    }

    public void ShowDialogue(string id)
    {
        if (!dialogueMap.ContainsKey(id))
        {
            return;
        }

        bool isStartingNewDialogue = !dialogueActive || string.IsNullOrWhiteSpace(currentDialogueRootId);
        if (isStartingNewDialogue)
        {
            currentDialogueRootId = id;
        }

        dialogueActive = true;

        currentEntry = dialogueMap[id];
        if (speakerText != null)
        {
            speakerText.transform.parent.gameObject.SetActive(true); // show the text
            speakerText.text = currentEntry.speaker;
        }

        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(true);
        }

        LoadPortrait(currentEntry.portrait);

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        typingCoroutine = StartCoroutine(TypeLine(currentEntry.text));
    }

    IEnumerator TypeLine(string line)
    {
        isTyping = true;
        skipTyping = false;
        dialogueText.text = "";

        foreach (char c in line)
        {
            if (skipTyping)
            {
                dialogueText.text = line;
                break;
            }

            dialogueText.text += c;
            yield return new WaitForSeconds(0.08f); // typing speed
        }

        isTyping = false;
    }

    public void OnNext()
    {
        if (currentEntry != null && !string.IsNullOrWhiteSpace(currentEntry.next))
        {
            ShowDialogue(currentEntry.next);
        }
        else
        {
            CompleteDialogue();
        }
    }

    private void CompleteDialogue()
    {
        dialogueActive = false;
        HideDialogueUI();

        if (roomProgressionManager == null)
        {
            roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        }

        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.MarkFlagDone(completionFlagId);
            Debug.Log($"Dialogue completed and marked flag done: {completionFlagId}");
        }
        else if (!string.IsNullOrWhiteSpace(completionFlagId))
        {
            Debug.LogWarning($"Dialogue completion flag '{completionFlagId}' could not be marked because RoomProgressionManager is missing.");
        }

        string completedId = !string.IsNullOrWhiteSpace(currentDialogueRootId) ? currentDialogueRootId : (currentEntry != null ? currentEntry.id : string.Empty);
        DialogueComplete?.Invoke(completedId);
    }

    private void HideDialogueUI()
    {
        if (speakerText != null)
        {
            speakerText.gameObject.SetActive(false);
            if (speakerText.transform.parent != null)
            {
                speakerText.transform.parent.gameObject.SetActive(false);
            }
        }

        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(false);
            if (dialogueText.transform.parent != null)
            {
                dialogueText.transform.parent.gameObject.SetActive(false);
            }
        }

        if (portraitImage != null)
        {
            portraitImage.gameObject.SetActive(false);
        }
    }

    void LoadPortrait(string portraitName)
    {
        if (portraitImage == null || string.IsNullOrEmpty(portraitName))
        {
            return;
        }

        // If there is no portrait declared in the JSON, hide the image
        if (string.IsNullOrEmpty(portraitName))
        {
            StartCoroutine(FadePortrait(null));
            return;
        }

        Sprite sprite = Resources.Load<Sprite>("Portraits/" + portraitName);
        if(sprite == null)
        {
            Debug.LogError("Portrait not found: " + portraitName);
        }

        StartCoroutine(FadePortrait(sprite));
    }

    // call this method from anywhere where the dialogue algorithm should be summoned
    public void StartDialogue(string id)
    {
        ShowDialogue(id);
    }

    IEnumerator FadePortrait(Sprite newSprite, float fadeDuration = 0.5f)
    {
        if (portraitImage == null) yield break;

        // fade out
        float elapsed = 0f;
        Color color = portraitImage.color;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            portraitImage.color = color;
            yield return null;
        }

        // switch sprite
        portraitImage.sprite = newSprite;

        // fade in
        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            portraitImage.color = color;
            yield return null;
        }

        // ensure alpha is 1 at the end
        color.a = 1f;
        portraitImage.color = color;
    }
}

