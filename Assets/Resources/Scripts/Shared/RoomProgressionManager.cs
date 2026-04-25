using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class FlagProgressionEvent
{
    [Tooltip("The progression flag that triggers this event.")]
    public string flagId;

    [Tooltip("The event to invoke when the flag is marked done.")]
    public UnityEvent onFlagDone;
}

public class RoomProgressionManager : MonoBehaviour
{
    [Tooltip("Optional list of progression flags to register for this room.")]
    [SerializeField]
    private string[] defaultProgressionFlags = new string[0];

    [Tooltip("Optional flag-specific events. Assign actions for each flag without hardcoding.")]
    [SerializeField]
    private FlagProgressionEvent[] flagProgressionEvents = new FlagProgressionEvent[0];

    [Tooltip("Optional event invoked when the room is complete.")]
    [SerializeField]
    private UnityEvent onRoomComplete;

    private readonly Dictionary<string, bool> flags = new Dictionary<string, bool>();

    private void Awake()
    {
        foreach (string flag in defaultProgressionFlags)
        {
            if (!string.IsNullOrWhiteSpace(flag) && !flags.ContainsKey(flag))
            {
                flags[flag] = false;
            }
        }
    }

    private void Start()
    {
        DebugPrintFlags();
    }

    public bool IsFlagDone(string flagId)
    {
        if (string.IsNullOrWhiteSpace(flagId))
        {
            return false;
        }

        return flags.TryGetValue(flagId, out bool done) && done;
    }

    public void DebugPrintFlags()
    {
        if (flags.Count == 0)
        {
            Debug.Log("RoomProgressionManager: no flags registered.");
            return;
        }

        var flagStates = flags.Select(kvp => $"{kvp.Key}: {(kvp.Value ? "done" : "pending")}");
        Debug.Log($"RoomProgressionManager flags ({flags.Count}): {string.Join(", ", flagStates)}");
    }

    public void RegisterFlag(string flagId)
    {
        if (string.IsNullOrWhiteSpace(flagId))
        {
            return;
        }

        if (!flags.ContainsKey(flagId))
        {
            flags[flagId] = false;
        }
    }

    public void MarkFlagDone(string flagId)
    {
        if (string.IsNullOrWhiteSpace(flagId))
        {
            return;
        }

        if (!flags.ContainsKey(flagId))
        {
            flags[flagId] = false;
        }

        if (flags.TryGetValue(flagId, out bool alreadyDone) && alreadyDone)
        {
            return;
        }

        flags[flagId] = true;
        Debug.Log($"Progression flag '{flagId}' marked done. ({CompletedFlagCount}/{TotalFlagCount})");

        TriggerFlagProgressionEvent(flagId);
        EvaluateRoomProgress();
    }

    private void TriggerFlagProgressionEvent(string flagId)
    {
        if (string.IsNullOrWhiteSpace(flagId))
        {
            return;
        }

        foreach (FlagProgressionEvent flagEvent in flagProgressionEvents)
        {
            if (string.Equals(flagEvent.flagId, flagId, StringComparison.OrdinalIgnoreCase))
            {
                flagEvent.onFlagDone?.Invoke();
            }
        }
    }

    public int CompletedFlagCount => flags.Count(kvp => kvp.Value);
    public int TotalFlagCount => flags.Count;
    public bool IsRoomComplete => flags.Count > 0 && flags.All(kvp => kvp.Value);

    private void EvaluateRoomProgress()
    {
        if (IsRoomComplete)
        {
            onRoomComplete?.Invoke();
        }
    }
}
