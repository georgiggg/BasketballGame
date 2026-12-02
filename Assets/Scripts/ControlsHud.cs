using UnityEngine;
using UnityEngine.UI;

public class ControlsHud : MonoBehaviour
{
    private Canvas canvas;

    void Awake()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        GameObject panelObject = new GameObject("Panel");
        panelObject.transform.SetParent(transform, false);
        RectTransform panelRect = panelObject.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-24f, 24f);
        panelRect.sizeDelta = new Vector2(460f, 170f);

        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.03f, 0.08f, 0.82f);

        Text template = null;
        Text[] sceneTexts = FindObjectsOfType<Text>(true);
        for (int i = 0; i < sceneTexts.Length; i++)
        {
            if (sceneTexts[i].text == "CONTROLS" || sceneTexts[i].text == "Move")
            {
                template = sceneTexts[i];
                break;
            }
        }

        GameObject textObject;
        Text text;
        if (template != null)
        {
            textObject = Instantiate(template.gameObject, panelObject.transform, false);
            textObject.name = "Text";
            text = textObject.GetComponent<Text>();
        }
        else
        {
            textObject = new GameObject("Text");
            textObject.transform.SetParent(panelObject.transform, false);
            text = textObject.AddComponent<Text>();
        }

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(18f, 11f);
        textRect.offsetMax = new Vector2(-18f, -11f);

        text.font = template != null
            ? template.font
            : Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 20;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.02f;
        text.color = new Color(0.93f, 0.9f, 0.82f, 1f);
        text.text = "CONTROLS\nWASD  MOVE             SHIFT  SPRINT\nLEFT CLICK / J  SHOOT\nSHIFT + LEFT CLICK / J  DUNK\nQ / E  CROSSOVER\nC  STEPBACK";
        text.transform.SetAsLastSibling();
    }

    public void SetVisible(bool visible)
    {
        if (canvas != null)
        {
            canvas.enabled = visible;
        }
    }
}
