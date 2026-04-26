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

    [Tooltip("Optional: Name of the scene to transition to when this flag is marked done.")]
    public string transitionToScene;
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

    private static readonly Dictionary<string, bool> globalFlags = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> localFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private void Awake()
    {
        foreach (string flag in defaultProgressionFlags)
        {
            if (!string.IsNullOrWhiteSpace(flag))
            {
                RegisterFlag(flag);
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

        return globalFlags.TryGetValue(flagId, out bool done) && done;
    }

    public void DebugPrintFlags()
    {
        if (localFlags.Count == 0)
        {
            Debug.Log("RoomProgressionManager: no flags registered.");
            return;
        }

        var flagStates = localFlags.Select(f => $"{f}: {(IsFlagDone(f) ? "done" : "pending")}");
        Debug.Log($"RoomProgressionManager local flags ({localFlags.Count}): {string.Join(", ", flagStates)}");
    }

    public void RegisterFlag(string flagId)
    {
        if (string.IsNullOrWhiteSpace(flagId))
        {
            return;
        }

        localFlags.Add(flagId);
        if (!globalFlags.ContainsKey(flagId))
        {
            globalFlags[flagId] = false;
        }
    }

    public void MarkFlagDone(string flagId)
    {
        if (string.IsNullOrWhiteSpace(flagId))
        {
            return;
        }

        if (!globalFlags.ContainsKey(flagId))
        {
            globalFlags[flagId] = false;
        }

        if (globalFlags.TryGetValue(flagId, out bool alreadyDone) && alreadyDone)
        {
            return;
        }

        globalFlags[flagId] = true;
        Debug.Log($"Progression flag '{flagId}' marked done globally. ({CompletedFlagCount}/{TotalFlagCount} in this room)");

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

                if (!string.IsNullOrWhiteSpace(flagEvent.transitionToScene))
                {
                    SceneTransitioner.Instance.SaveAndTransition(flagEvent.transitionToScene);
                }
            }
        }
    }

    public int CompletedFlagCount => localFlags.Count(f => IsFlagDone(f));
    public int TotalFlagCount => localFlags.Count;
    public bool IsRoomComplete => localFlags.Count > 0 && localFlags.All(f => IsFlagDone(f));

    private void EvaluateRoomProgress()
    {
        if (IsRoomComplete)
        {
            onRoomComplete?.Invoke();
        }
    }
}
