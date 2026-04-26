using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using TMPro;
using UnityEngine.InputSystem;
using System;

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

        public string activateObject;
        public string deactivateObject;

        public bool movePortrait;
        public Vector2 portraitPosition;

        public bool scalePortrait;
        public Vector2 portraitScale;
    }

    [System.Serializable]
    public class DialogueDataWrapper
    {
        public DialogueEntry[] dialogue;
    }

    [System.Serializable]
    public class NamedObject
    {
        public string id;
        public GameObject obj;
    }

    public string dialogueFileName;
    public string startDialogueId;
    public string completionFlagId;

    public GameObject VN_Text;
    public TextMeshProUGUI speakerText;
    public TextMeshProUGUI dialogueText;
    public Image portraitImage;

    public AudioClip typeSound;

    public List<NamedObject> objectsToControl;

    private Dictionary<string, GameObject> sceneObjects = new Dictionary<string, GameObject>();

    public RoomProgressionManager roomProgressionManager;
    private Dictionary<string, DialogueEntry> dialogueMap;
    private DialogueEntry currentEntry;
    private string currentDialogueRootId;

    public AudioSource audioSource;
    private Coroutine typingCoroutine;
    private bool isTyping = false;
    private bool skipTyping = false;

    private bool dialogueActive = false;

    public event Action<string> DialogueComplete;

    void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        foreach (var entry in objectsToControl)
        {
            if (!sceneObjects.ContainsKey(entry.id))
                sceneObjects.Add(entry.id, entry.obj);
        }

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

            if (!string.IsNullOrWhiteSpace(startDialogueId))
            {
                // Only auto-play the start dialogue if the completion flag isn't already set.
                // This prevents the intro from re-playing every time you return to the scene.
                if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
                {
                    if (roomProgressionManager.IsFlagDone(completionFlagId))
                    {
                        HideDialogueUI();
                        return;
                    }
                }

                StartDialogue(startDialogueId);
            }
        }
    }

    void Update()
    {
        if (!dialogueActive) return;

        if (Keyboard.current.anyKey.wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (isTyping)
                skipTyping = true;
            else
                OnNext();
        }
    }

    public void LoadDialogue(string filename)
    {
        string resourceName = Path.GetFileNameWithoutExtension(filename);
        TextAsset jsonAsset = Resources.Load<TextAsset>("Dialogue/" + resourceName);

        if (jsonAsset == null)
        {
            Debug.LogError($"Dialogue JSON not found: {resourceName}");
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
        // Ensure dialogueMap is initialized. If LoadDialogue wasn't called or failed, 
        // returning here prevents a NullReferenceException.
        if (dialogueMap == null || !dialogueMap.ContainsKey(id)) return;

        if (VN_Text != null)
        {
            VN_Text.SetActive(true);
        }

        bool isStartingNewDialogue = !dialogueActive || string.IsNullOrWhiteSpace(currentDialogueRootId);
        if (isStartingNewDialogue)
        {
            currentDialogueRootId = id;
        }

        dialogueActive = true;
        currentEntry = dialogueMap[id];

        // ACTIVATE OBJECT
        if (!string.IsNullOrEmpty(currentEntry.activateObject))
        {
            if (sceneObjects.TryGetValue(currentEntry.activateObject, out GameObject obj))
            {
                StartCoroutine(FadeInObject(obj));
            }
        }

        // DEACTIVATE OBJECT
        if (!string.IsNullOrEmpty(currentEntry.deactivateObject))
        {
            if (sceneObjects.TryGetValue(currentEntry.deactivateObject, out GameObject obj))
            {
                StartCoroutine(FadeOutObject(obj));
            }
        }

        if (speakerText != null)
        {
            speakerText.transform.parent.gameObject.SetActive(true);
            speakerText.text = currentEntry.speaker;
        }

        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(true);
        }

        LoadPortrait(currentEntry.portrait);

        // MOVE PORTRAIT
        if (currentEntry.movePortrait)
        {
            StartCoroutine(MovePortrait(currentEntry.portraitPosition));
        }

        // SCALE PORTRAIT
        if (currentEntry.scalePortrait && portraitImage != null)
        {
            portraitImage.rectTransform.localScale = new Vector3(
                currentEntry.portraitScale.x,
                currentEntry.portraitScale.y,
                1f
            );
        }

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

            if (audioSource != null && typeSound != null && c != ' ')
            {
                audioSource.PlayOneShot(typeSound);
            }

            yield return new WaitForSeconds(0.08f);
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
        Debug.Log("dialogue completed");
        dialogueActive = false;
        HideDialogueUI();

        string completedId = !string.IsNullOrWhiteSpace(currentDialogueRootId) 
            ? currentDialogueRootId 
            : (currentEntry != null ? currentEntry.id : string.Empty);

        // Only mark the manager's completion flag if the dialogue that finished was the scene intro
        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            if (string.Equals(completedId, startDialogueId, StringComparison.OrdinalIgnoreCase))
                roomProgressionManager.MarkFlagDone(completionFlagId);
        }

        currentDialogueRootId = null; // Clear to prevent ID leakage
        DialogueComplete?.Invoke(completedId);
    }

    private void HideDialogueUI()
    {
        VN_Text.SetActive(false);
    }

    void LoadPortrait(string portraitName)
    {
        if (portraitImage == null) return;

        if (string.IsNullOrEmpty(portraitName))
        {
            StartCoroutine(FadePortrait(null));
            return;
        }

        Sprite sprite = Resources.Load<Sprite>("Portraits/" + portraitName);
        StartCoroutine(FadePortrait(sprite));
    }

    public void StartDialogue(string id)
    {
        ShowDialogue(id);
    }

    IEnumerator FadePortrait(Sprite newSprite, float fadeDuration = 0.5f)
    {
        float t = 0f;
        Color c = portraitImage.color;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / fadeDuration);
            portraitImage.color = c;
            yield return null;
        }

        portraitImage.sprite = newSprite;
        portraitImage.SetNativeSize();

        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / fadeDuration);
            portraitImage.color = c;
            yield return null;
        }

        c.a = 1f;
        portraitImage.color = c;
    }

    IEnumerator FadeInObject(GameObject obj, float duration = 0.5f)
    {
        obj.SetActive(true);

        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg == null) cg = obj.AddComponent<CanvasGroup>();

        float t = 0f;
        cg.alpha = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.SmoothStep(0f, 1f, t / duration);
            yield return null;
        }

        cg.alpha = 1f;
    }

    IEnumerator FadeOutObject(GameObject obj, float duration = 0.5f)
    {
        if (obj == null) yield break;

        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg == null) cg = obj.AddComponent<CanvasGroup>();

        float t = 0f;
        cg.alpha = 1f;

        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(1f, 0f, t / duration);
            yield return null;
        }

        cg.alpha = 0f;
        obj.SetActive(false);
    }

    IEnumerator MovePortrait(Vector2 target, float duration = 0.3f)
    {
        RectTransform rt = portraitImage.rectTransform;
        Vector2 start = rt.anchoredPosition;

        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            rt.anchoredPosition = Vector2.Lerp(start, target, t / duration);
            yield return null;
        }

        rt.anchoredPosition = target;
    }
}