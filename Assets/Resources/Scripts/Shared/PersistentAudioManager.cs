using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class PersistentAudioManager : MonoBehaviour
{
    public static PersistentAudioManager Instance { get; private set; }

    [Header("Audio Setup")]
    [Tooltip("The AudioSource that will play the persistent background music.")]
    public AudioSource audioSource;

    [Header("Scene Settings")]
    [Tooltip("List of scene names where this audio should continue playing.")]
    public List<string> persistentScenes = new List<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // If the old instance isn't allowed in this scene, replace it with this one
            if (!Instance.IsScenePersistent(SceneManager.GetActiveScene().name))
            {
                Destroy(Instance.gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        // Start playing if we have a source and it's not already playing
        if (audioSource != null && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Only the active singleton instance should evaluate scene persistence
        if (Instance != this) return;

        // Check if the current scene is in the allowed list
        if (!IsScenePersistent(scene.name))
        {
            Debug.Log($"Exited persistent audio zone. Stopping audio and destroying manager.");
            if (audioSource != null)
            {
                audioSource.Stop();
            }
            Destroy(gameObject);
        }
    }

    public bool IsScenePersistent(string sceneName)
    {
        if (persistentScenes == null || persistentScenes.Count == 0) return false;

        foreach (string name in persistentScenes)
        {
            if (string.Equals(name, sceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}