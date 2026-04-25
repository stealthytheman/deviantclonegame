using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitioner : MonoBehaviour
{
    [Tooltip("The name of the next scene to load when the room is complete.")]
    public string nextSceneName;

    [Tooltip("Optional reference to the room progression manager in this scene.")]
    public RoomProgressionManager roomProgressionManager;

    [Tooltip("Optional FadeHandler used to fade out before scene transition.")]
    public FadeHandler fadeHandler;

    private bool hasTransitioned = false;

    void Start()
    {
        if (roomProgressionManager == null)
        {
            roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        }

        if (fadeHandler == null)
        {
            fadeHandler = FindAnyObjectByType<FadeHandler>();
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
            StartCoroutine(TransitionAfterFade());
        }
    }

    private IEnumerator TransitionAfterFade()
    {
        if (fadeHandler != null)
        {
            fadeHandler.StartFade();
            yield return new WaitForSeconds(fadeHandler.fadeDuration);
        }

        SceneManager.LoadScene(nextSceneName);
    }
}
