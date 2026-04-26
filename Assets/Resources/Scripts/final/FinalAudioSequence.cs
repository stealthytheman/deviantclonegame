using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class FinalAudioSequence : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip[] audioClips;
    public float[] pausesBetweenClips; // same size or one less than clips

    [Tooltip("Specific delay after the final clip/pause ends before the video starts.")]
    public float delayBeforeVideo = 0.5f;

    [Header("Video")]
    public VideoPlayer videoPlayer;

    void Start()
    {
        StartCoroutine(PlaySequence());
    }

    IEnumerator PlaySequence()
    {
        if (audioSource == null || audioClips == null || audioClips.Length == 0)
        {
            Debug.LogWarning("FinalAudioSequence: Missing audio setup.");
            PlayVideo();
            yield break;
        }

        for (int i = 0; i < audioClips.Length; i++)
        {
            if (audioClips[i] != null)
            {
                audioSource.clip = audioClips[i];
                audioSource.Play();
                yield return new WaitForSeconds(audioClips[i].length);
            }

            if (pausesBetweenClips != null && i < pausesBetweenClips.Length)
            {
                yield return new WaitForSeconds(pausesBetweenClips[i]);
            }
        }

        if (delayBeforeVideo > 0)
        {
            yield return new WaitForSeconds(delayBeforeVideo);
        }

        PlayVideo();
    }

    void PlayVideo()
    {
        if (videoPlayer != null)
        {
            videoPlayer.gameObject.SetActive(true);
            videoPlayer.Play();
        }
    }
}