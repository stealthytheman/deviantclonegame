using System.Collections;
using System.Diagnostics;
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
    private static SceneTransitioner instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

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

    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        roomProgressionManager = FindAnyObjectByType<RoomProgressionManager>();
        
        SceneConfig config = FindAnyObjectByType<SceneConfig>();

        if (config != null)
        {
            nextSceneName = config.nextSceneName;
        }

        if (fadeHandler == null)
        {
            fadeHandler = FindAnyObjectByType<FadeHandler>();
        }

        hasTransitioned = false;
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
            fadeHandler.StartFadeOut();
            yield return new WaitForSeconds(fadeHandler.fadeDuration);
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(nextSceneName);
        while (!operation.isDone)
        {
            yield return null;
        }

        if (fadeHandler == null)
        {
            fadeHandler = FindAnyObjectByType<FadeHandler>();
        }

        if (fadeHandler != null)
        {
            fadeHandler.StartFadeIn();
        }
    }
}
