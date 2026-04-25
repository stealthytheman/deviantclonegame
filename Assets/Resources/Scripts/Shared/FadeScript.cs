using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

public class FadeHandler : MonoBehaviour
{
    public Image fadeImage;
    public float fadeDuration = 1f;

    private void Start()
    {
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 0f;
            fadeImage.color = color;
            fadeImage.raycastTarget = false;
        }
    }

    public void StartFadeOut()
    {
        if (fadeImage != null)
        {
            fadeImage.raycastTarget = true;
            StartCoroutine(Fade(0f, 1f));
        }
    }

    public void StartFadeIn()
    {
        if (fadeImage != null)
        {
            fadeImage.raycastTarget = true;
            StartCoroutine(Fade(1f, 0f, () => fadeImage.raycastTarget = false));
        }
    }

    private IEnumerator Fade(float startAlpha, float endAlpha, Action onComplete = null)
    {
        float t = 0f;
        Color color = fadeImage.color;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, endAlpha, t / fadeDuration);
            color.a = alpha;
            fadeImage.color = color;
            yield return null;
        }

        color.a = endAlpha;
        fadeImage.color = color;
        onComplete?.Invoke();
    }
}
