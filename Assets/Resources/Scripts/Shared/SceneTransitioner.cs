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

    public static Vector3? SavedPlayerPosition;
    public static string SavedMainSceneName;

    private bool hasTransitioned = false;
    public static SceneTransitioner Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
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
        else
        {
            // Clear the next scene name so we don't accidentally transition 
            // based on a name left over from a previous scene.
            nextSceneName = null;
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

    public void SaveAndTransition(string targetScene)
    {
        if (hasTransitioned) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            SavedPlayerPosition = player.transform.position;
            SavedMainSceneName = SceneManager.GetActiveScene().name;
        }

        nextSceneName = targetScene;
        hasTransitioned = true;
        StartCoroutine(TransitionAfterFade());
    }

    public void ReturnToMainScene()
    {
        if (hasTransitioned || string.IsNullOrEmpty(SavedMainSceneName)) return;

        nextSceneName = SavedMainSceneName;
        hasTransitioned = true;
        StartCoroutine(TransitionAfterFade());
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
