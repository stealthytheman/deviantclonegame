using UnityEngine;
using UnityEngine.UI;
using System.Collections;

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
        }
    }

    public void StartFade()
    {
        if (fadeImage != null)
        {
            fadeImage.raycastTarget = true;
            StartCoroutine(Fade(0f, 1f));
        }
    }

    private IEnumerator Fade(float startAlpha, float endAlpha)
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
        fadeImage.raycastTarget = endAlpha > 0.5f;
    }
}
