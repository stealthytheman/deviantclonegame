using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class ToolTip : MonoBehaviour
{
     public static ToolTip Instance;

    public RectTransform tooltipRectTransform;
    public TextMeshProUGUI tooltipText;

    public Vector2 mousePosition;
    public Vector2 offset;

    public List<GameObject> children;
    private CanvasGroup tooltipCanvasGroup;

    void Awake()
    {
        Instance = this;
        Hide();

        tooltipCanvasGroup = GetComponent<CanvasGroup>();
        if (tooltipCanvasGroup == null)
        {
            tooltipCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        tooltipCanvasGroup.blocksRaycasts = false;

        children = new List<GameObject> { transform.GetChild(0).gameObject, transform.GetChild(1).gameObject };
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Mouse.current != null)
        {
            mousePosition = Mouse.current.position.ReadValue();
        }
        else
        {
            mousePosition = Vector2.zero;
        }
#else
        mousePosition = Input.mousePosition;
#endif
        foreach (GameObject child in children)
        {
            child.transform.position = mousePosition + offset;
        }
        //print($"Mouse Position: {mousePosition}");
    }

    public void Show(string text)
    {
        tooltipText.text = text;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
