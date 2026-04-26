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

        // NEW: portrait control
        public bool movePortrait;
        public Vector2 portraitPosition;

        public bool scalePortrait;
        public Vector2 portraitScale = Vector2.one;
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

    public List<NamedObject> objectsToControl;

    private Dictionary<string, GameObject> sceneObjects = new Dictionary<string, GameObject>();

    public RoomProgressionManager roomProgressionManager;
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
        if (!dialogueMap.ContainsKey(id)) return;

        bool isStartingNewDialogue = !dialogueActive || string.IsNullOrWhiteSpace(currentDialogueRootId);
        if (isStartingNewDialogue)
        {
            currentDialogueRootId = id;
        }

        dialogueActive = true;
        currentEntry = dialogueMap[id];

        // Activate objects
        if (!string.IsNullOrEmpty(currentEntry.activateObject))
        {
            if (sceneObjects.TryGetValue(currentEntry.activateObject, out GameObject obj))
            {
                StartCoroutine(FadeInObject(obj));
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

        // MOVE portrait
        if (currentEntry.movePortrait)
        {
            StartCoroutine(MovePortrait(currentEntry.portraitPosition));
        }

        // SCALE portrait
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

        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(completionFlagId))
        {
            roomProgressionManager.MarkFlagDone(completionFlagId);
        }

        string completedId = !string.IsNullOrWhiteSpace(currentDialogueRootId) 
            ? currentDialogueRootId 
            : (currentEntry != null ? currentEntry.id : string.Empty);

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
        if (portraitImage == null) yield break;

        float elapsed = 0f;
        Color color = portraitImage.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            portraitImage.color = color;
            yield return null;
        }

        portraitImage.sprite = newSprite;
        portraitImage.SetNativeSize();

        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            portraitImage.color = color;
            yield return null;
        }

        color.a = 1f;
        portraitImage.color = color;
    }

    IEnumerator FadeInObject(GameObject obj, float duration = 0.5f)
    {
        obj.SetActive(true);

        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = obj.AddComponent<CanvasGroup>();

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