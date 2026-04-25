using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoverToolTipHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public string description;
    public GameObject normalObject;
    public GameObject highlightObject;

    public DialogueManager dialogueManager;
    public RoomProgressionManager roomProgressionManager;
    public string progressionFlagId;
    public string dialogueId;
    public string jsonFilePath;

    void Start()
    {
        normalObject.SetActive(true);
        highlightObject.SetActive(false);

        if (dialogueManager == null)
        {
            dialogueManager = FindAnyObjectByType<DialogueManager>();
        }

        if (roomProgressionManager == null)
        {
            roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        }

        if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(progressionFlagId))
        {
            roomProgressionManager.RegisterFlag(progressionFlagId);
        }
    }

    private bool IsInteractionAllowed()
    {
        return string.IsNullOrWhiteSpace(progressionFlagId) || roomProgressionManager == null || !roomProgressionManager.IsFlagDone(progressionFlagId);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsInteractionAllowed())
        {
            return;
        }

        Debug.Log("Mouse Entered");

        ToolTip.Instance.Show(description);

        normalObject.SetActive(false);
        highlightObject.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Debug.Log("Mouse Exited");
        ToolTip.Instance.Hide();

        normalObject.SetActive(true);
        highlightObject.SetActive(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!IsInteractionAllowed())
        {
            return;
        }

        if (dialogueManager != null && !string.IsNullOrEmpty(dialogueId))
        {
            if (!string.IsNullOrWhiteSpace(progressionFlagId) && roomProgressionManager != null)
            {
                dialogueManager.DialogueComplete += OnDialogueComplete;
            }

            dialogueManager.LoadDialogue(jsonFilePath);
            dialogueManager.ShowDialogue(dialogueId);
        }
    }

    private void OnDialogueComplete(string completedDialogueId)
    {
        if (completedDialogueId == dialogueId)
        {
            if (roomProgressionManager != null && !string.IsNullOrWhiteSpace(progressionFlagId))
            {
                roomProgressionManager.MarkFlagDone(progressionFlagId);
            }

            dialogueManager.DialogueComplete -= OnDialogueComplete;
        }
    }
}
