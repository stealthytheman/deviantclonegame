using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitioner : MonoBehaviour
{
    [Tooltip("The name of the next scene to load when the room is complete.")]
    public string nextSceneName;

    [Tooltip("Optional reference to the room progression manager in this scene.")]
    public RoomProgressionManager roomProgressionManager;

    private bool hasTransitioned = false;

    void Start()
    {
        if (roomProgressionManager == null)
        {
            roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        }

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogWarning("SceneTransitioner has no next scene assigned.");
        }
    }

    void Update()
    {
        if (hasTransitioned || roomProgressionManager == null || string.IsNullOrWhiteSpace(nextSceneName))
        {
            return;
        }

        if (roomProgressionManager.IsRoomComplete)
        {
            hasTransitioned = true;
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
