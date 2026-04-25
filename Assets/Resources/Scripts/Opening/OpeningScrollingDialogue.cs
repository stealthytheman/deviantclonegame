using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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

    [Tooltip("Text component used to display the scrolling dialogue.")]
    public TextMeshProUGUI dialogueText;

    [Tooltip("Viewport used for clipping the scrolling content.")]
    public RectTransform viewport;

    [Tooltip("Scrolling speed in units per second.")]
    public float scrollSpeed = 50f;

    [Tooltip("Optional progression flag to mark done when dialogue finishes.")]
    public string completionFlagId;

    private RoomProgressionManager roomProgressionManager;
    private List<string> dialogueLines = new List<string>();
    private RectTransform dialogueRect;
    private RectTransform viewportRect;
    private bool scrollingActive = false;
    private float endY = 0f;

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
        if (!scrollingActive || dialogueRect == null)
        {
            return;
        }

        float newY = dialogueRect.anchoredPosition.y + scrollSpeed * Time.deltaTime;
        dialogueRect.anchoredPosition = new Vector2(dialogueRect.anchoredPosition.x, newY);

        if (newY >= endY)
        {
            CompleteDialogue();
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
        dialogueLines = new List<string>(dataWrapper?.lines ?? Array.Empty<string>());
    }

    public void StartDialogue()
    {
        if (dialogueText == null)
        {
            Debug.LogError("OpeningScrollingDialogue requires a TextMeshProUGUI to display lines.");
            return;
        }

        if (dialogueLines == null || dialogueLines.Count == 0)
        {
            Debug.LogWarning("OpeningScrollingDialogue has no lines to display.");
            return;
        }

        for (int i = 0; i < dialogueLines.Count; i++)
        {
            if (string.IsNullOrEmpty(dialogueLines[i]))
            {
                dialogueLines[i] = "\u00A0";
            }
        }

        dialogueText.text = string.Join("\n\n", dialogueLines);
        dialogueRect = dialogueText.rectTransform;
        viewportRect = viewport != null ? viewport : dialogueRect.parent as RectTransform;

        dialogueRect.anchorMin = dialogueRect.anchorMax = new Vector2(0.5f, 0f);
        dialogueRect.pivot = new Vector2(0.5f, 0f);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(dialogueRect);
        dialogueText.ForceMeshUpdate();

        float contentHeight = Mathf.Max(dialogueText.textBounds.size.y, dialogueRect.rect.height);
        float viewHeight = viewportRect != null ? viewportRect.rect.height : Screen.height;

        float startY = 0f;
        endY = viewHeight + contentHeight;

        dialogueRect.anchoredPosition = new Vector2(0f, startY);
        scrollingActive = true;
    }

    private void CompleteDialogue()
    {
        scrollingActive = false;

        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.MarkFlagDone(completionFlagId);
        }

        DialogueComplete?.Invoke(dialogueFileName);
    }
}

