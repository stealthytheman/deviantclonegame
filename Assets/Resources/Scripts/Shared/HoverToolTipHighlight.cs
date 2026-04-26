using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoverToolTipHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public string description;
    public GameObject normalObject;
    public GameObject highlightObject;

    public StaticDialogueManager dialogueManager;
    public RoomProgressionManager roomProgressionManager;
    public string progressionFlagId;
    [Tooltip("The flag that must be completed before this object can be clicked.")]
    public string requiredFlagId;
    public string dialogueId;
    public string jsonFilePath;

    void Start()
    {
        normalObject.SetActive(true);
        highlightObject.SetActive(false);

        if (dialogueManager == null)
        {
            dialogueManager = FindAnyObjectByType<StaticDialogueManager>();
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
        if (roomProgressionManager == null) return true;

        // 1. If this interaction is already done, don't allow it again.
        if (!string.IsNullOrWhiteSpace(progressionFlagId) && roomProgressionManager.IsFlagDone(progressionFlagId))
            return false;

        // 2. If there is a requirement, check if that requirement is met.
        if (!string.IsNullOrWhiteSpace(requiredFlagId) && !roomProgressionManager.IsFlagDone(requiredFlagId))
            return false;

        return true;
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
                dialogueManager.DialogueComplete -= OnDialogueComplete; // Clean up old subscription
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
