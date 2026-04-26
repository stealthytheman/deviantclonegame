using UnityEngine;

public class RoomInteractionManager : MonoBehaviour
{
    private bool[] flags = new bool[4];
    public UnityEngine.UI.Image screenOverlay;
    public GameObject room;

    public DialogueManager dialogueManager;

    void Start()
    {
        
    }

    public void MarkFlagDone(int identifier)
    {
        flags[identifier] = true;
        Debug.Log($"Flag {identifier} marked as done!");

        if (AllFlagsDone())
        {
            Debug.Log("All flags are done! Advancing room...");
            AdvanceRoom();
        }
    }

    private bool AllFlagsDone()
    {
        foreach (bool flag in flags)
        {
            if (!flag)
                return false;
        }
        return true;
    }

    private void AdvanceRoom()
    {
        //advance room here *might not use*
    }

    private System.Collections.IEnumerator FadeAndFlash(GameObject obj)
    {
        yield return new WaitForSeconds(3f);

        SpriteRenderer[] sprites = obj.GetComponentsInChildren<SpriteRenderer>(true);
        obj.SetActive(true);

        // Fade in
        float duration = 1f;
        float t = 0;
        while (t < duration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Lerp(0, 1, t / duration);
            foreach (var sr in sprites)
            {
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = alpha;
                    sr.color = c;
                }
            }
            yield return null;
        }

        foreach (var sr in sprites)
        {
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 1f;
                sr.color = c;
            }
        }

        // Flash (blink)
        int flashes = 4;
        float flashDuration = 0.5f;
        for (int i = 0; i < flashes; i++)
        {
            foreach (var sr in sprites)
            {
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = 0f;
                    sr.color = c;
                }
            }
            yield return new WaitForSeconds(flashDuration);

            foreach (var sr in sprites)
            {
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = 1f;
                    sr.color = c;
                }
            }
            yield return new WaitForSeconds(flashDuration);
        }

        obj.SetActive(false);

        // Fade to black
        if (screenOverlay != null)
        {
            screenOverlay.gameObject.SetActive(true);
            Color overlayColor = Color.black;
            overlayColor.a = 0f;
            screenOverlay.color = overlayColor;

            float fadeDuration = 1f;
            t = 0;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                overlayColor.a = Mathf.Lerp(0f, 1f, t / fadeDuration);
                screenOverlay.color = overlayColor;
                yield return null;
            }
            overlayColor.a = 1f;
            screenOverlay.color = overlayColor;

            // Pulse red
            int pulses = 4;
            float pulseDuration = 0.5f;
            for (int i = 0; i < pulses; i++)
            {
                t = 0;
                while (t < pulseDuration)
                {
                    t += Time.deltaTime;
                    screenOverlay.color = Color.Lerp(Color.black, Color.red, t / pulseDuration);
                    yield return null;
                }
                t = 0;
                while (t < pulseDuration)
                {
                    t += Time.deltaTime;
                    screenOverlay.color = Color.Lerp(Color.red, Color.black, t / pulseDuration);
                    yield return null;
                }
            }

            // Ensure black
            screenOverlay.color = Color.black;

            // Move room
            if (room != null)
            {
                room.transform.position = new Vector3(-0.88867f, -0.72f, room.transform.position.z);
            }

            // Disable overlay
            screenOverlay.gameObject.SetActive(false);

            foreach (var script in FindObjectsByType<HoverToolTipHighlight>(FindObjectsSortMode.None))
                script.enabled = false;
        }
    }
}
