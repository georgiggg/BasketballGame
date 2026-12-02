using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class BasketballMenuView
{
    internal enum Panel { Home, Courts, Controls, Match, Pause, Result }

    private static readonly Color Ink = new Color32(255, 240, 209, 255);
    private static readonly Color Muted = new Color32(196, 184, 164, 255);
    private static readonly Color Base = new Color32(32, 31, 29, 255);
    private static readonly Color Surface = new Color32(55, 51, 46, 255);
    private static readonly Color ButtonSurface = new Color32(66, 62, 57, 255);
    private static readonly Color Accent = new Color32(255, 137, 56, 255);
    private static readonly Color Mint = new Color32(160, 227, 120, 255);
    private static readonly Color Scrim = new Color32(24, 20, 17, 214);
    private static readonly Color Teal = new Color32(104, 193, 189, 255);
    private static readonly Color Tape = new Color32(225, 201, 147, 222);

    // same order as MenuManager.CourtScenes
    private static readonly string[] CourtNames = { "Midnight Blacktop", "Rooftop Sunset", "Sunset Beach",
        "Space Tower", "Underwater", "Frozen Lake", "Multiverse" };
    private static readonly string[] CourtDetails = { "Neon-lit street court", "City skyline at dusk", "Oceanfront at golden hour",
        "Low gravity in orbit", "Slow and floaty on the sea floor", "Slippery ice under the aurora", "New world every 2 points" };
    private const int CardsPerRow = 4;
    private readonly RectTransform[] pages = new RectTransform[6];
    private readonly Button[][] focusOrder = new Button[6][];
    private readonly Image[] courtMarkers = new Image[CourtNames.Length];
    private readonly Text[] courtStates = new Text[CourtNames.Length];
    private readonly RectTransform canvas;
    private readonly Font font;
    private Button startMatch;
    private Button courtBack;
    private Text result;
    private Text notice;
    private RectTransform noticePlate;

    internal BasketballMenuView(MenuManager menu, RectTransform canvas, bool inMainMenu)
    {
        this.canvas = canvas;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (inMainMenu)
        {
            BuildHome(menu);
            BuildCourts(menu);
        }
        else
        {
            BuildMatchHud(menu);
            BuildPause(menu);
            BuildResult(menu);
        }

        BuildControls(menu, inMainMenu);
    }

    internal void Show(Panel panel, Button focus)
    {
        Focus(null);
        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null) pages[i].gameObject.SetActive(i == (int)panel);
        }

        Focus(focus != null ? focus : FirstButton(panel));
    }

    internal void EnsureFocus(Panel panel)
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            Focus(FirstButton(panel));
    }

    internal void StepFocus(Panel panel, bool backwards)
    {
        Button[] order = focusOrder[(int)panel];
        if (order == null || EventSystem.current == null) return;

        GameObject current = EventSystem.current.currentSelectedGameObject;
        int index = Array.FindIndex(order, button => button.gameObject == current);
        index = index < 0 ? (backwards ? order.Length - 1 : 0)
            : (index + (backwards ? -1 : 1) + order.Length) % order.Length;
        Focus(order[index]);
    }

    internal void SetCourt(int selected)
    {
        Button[] order = focusOrder[(int)Panel.Courts];
        for (int i = 0; i < CourtNames.Length; i++)
        {
            bool isSelected = i == selected;
            courtMarkers[i].enabled = isSelected;
            courtStates[i].text = isSelected ? "SELECTED" : string.Empty;
        }

        SetNavigation(startMatch, up: order[selected], left: courtBack);
        SetNavigation(courtBack, up: order[selected], right: startMatch);
    }

    internal void SetMessage(string message)
    {
        if (notice == null) return;

        notice.text = message;
        notice.color = string.Equals(message, "PERFECT", StringComparison.OrdinalIgnoreCase) ? Mint : Ink;
        noticePlate.gameObject.SetActive(!string.IsNullOrEmpty(message));
    }

    internal void SetResult(string message)
    {
        if (result != null) result.text = message;
    }

    private Button FirstButton(Panel panel)
    {
        Button[] order = focusOrder[(int)panel];
        if (order == null) return null;

        if (panel == Panel.Courts)
        {
            for (int i = 0; i < courtMarkers.Length; i++)
                if (courtMarkers[i].enabled) return order[i];
        }

        return order[0];
    }

    private static void Focus(Button button)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button != null ? button.gameObject : null);
    }

    private void BuildHome(MenuManager menu)
    {
        RectTransform content = Centered(Page(Panel.Home, Base), "Home Content", 1512, 750);
        Paint(content, "Warm paint spray", -70, -55, 675, 465, StreetMenuGraphic.Design.Spray, WithAlpha(Accent, .55f));
        Paint(content, "Faded mural brush", -86, 79, 640, 212, StreetMenuGraphic.Design.Brush, WithAlpha(Teal, .10f));
        Paint(content, "AND1 HOOPS", 0, 0, 617, 345, StreetMenuGraphic.Design.Wordmark, Color.white);
        PlaceLabel(content, "ONE-ON-ONE STREET BASKETBALL", 15, 352, 599, 42, 29, Ink, true, italic: true);

        Button play = ActionButton(content, "Play", 15, 433, 429, 73, menu.Play, true);
        Button controls = ActionButton(content, "Controls", 15, 521, 429, 73, menu.ToggleControls);
        Button quit = ActionButton(content, "Quit", 15, 609, 429, 73, menu.Quit);
        SetVertical(Panel.Home, play, controls, quit);

        RectTransform photo = At(content, "Court photograph", 655, 10, 840, 638);
        photo.pivot = new Vector2(.5f, .5f);
        photo.anchoredPosition += new Vector2(420f, -319f);
        photo.localEulerAngles = new Vector3(0, 0, -3f);
        Tint(photo, Ink, true);
        AddPreview(photo, "Midnight Blacktop artwork", 15, 15, 810, 558, 0);
        PlaceLabel(photo, "MIDNIGHT BLACKTOP", 172, 581, 620, 43, 28, Base, true, italic: true);
        Paint(photo, "Upper photo tape", 584, -25, 223, 53, StreetMenuGraphic.Design.Tape, Tape, 10f);
        Paint(photo, "Lower photo tape", -39, 574, 193, 49, StreetMenuGraphic.Design.Tape, Tape, -12f);
        AddNavigationHint(content, 0, 712);
    }

    private void BuildCourts(MenuManager menu)
    {
        RectTransform content = Centered(Page(Panel.Courts, Base), "Court Selection Content", 1512, 765);
        Paint(content, "Title paint", -23, 0, 704, 124, StreetMenuGraphic.Design.Brush, WithAlpha(Teal, .24f));
        PlaceTitle(content, "SELECT COURT", 7, 22, 1000, 97, 83);
        int courtCount = CourtNames.Length;
        Button[] buttons = new Button[courtCount + 2];
        const float cardWidth = 354;
        const float cardHeight = 236;
        const float gap = 32;

        // cards in a grid: 4 on the first row, the rest centered on the second row
        for (int i = 0; i < courtCount; i++)
        {
            int index = i;
            int row = i / CardsPerRow;
            int column = i % CardsPerRow;
            int cardsInRow = Mathf.Min(CardsPerRow, courtCount - row * CardsPerRow);
            float rowWidth = cardsInRow * cardWidth + (cardsInRow - 1) * gap;
            float x = (1512 - rowWidth) * 0.5f + column * (cardWidth + gap);
            float y = 130 + row * (cardHeight + 18);

            Button card = CreateButton(content, CourtNames[i], x, y, cardWidth, cardHeight, Surface,
                () => menu.SelectCourt(index));
            buttons[i] = card;
            RectTransform cardRect = (RectTransform)card.transform;
            AddPreview(cardRect, "Court preview", 8, 8, 338, 146, index);
            Paint(cardRect, "Card tape", 254, -8, 90, 24, StreetMenuGraphic.Design.Tape, Tape, -6f);
            SurfaceAt(cardRect, "Chalk divider", 14, 160, 326, 2, WithAlpha(Ink, .37f));
            PlaceLabel(cardRect, CourtNames[i].ToUpperInvariant(), 16, 163, 322, 38, 26, Ink, true, italic: true);
            PlaceLabel(cardRect, CourtDetails[i], 16, 198, 240, 24, 16, Muted);
            courtMarkers[i] = SurfaceAt(cardRect, "Selected Marker", 8, 226, 338, 8, Accent, true);
            courtStates[i] = PlaceLabel(cardRect, string.Empty, 236, 198, 108, 24, 15, Accent,
                true, TextAnchor.MiddleRight, italic: true);
        }

        courtBack = ActionButton(content, "Back", 0, 640, 228, 72, menu.BackToHome);
        startMatch = ActionButton(content, "Start match", 1144, 640, 368, 72, menu.StartMatch, true);
        buttons[courtCount] = courtBack;
        buttons[courtCount + 1] = startMatch;
        focusOrder[(int)Panel.Courts] = buttons;

        // arrow keys: left/right stay in the row, up/down move between rows, down from the last row goes to Start
        for (int i = 0; i < courtCount; i++)
        {
            int row = i / CardsPerRow;
            int rowStart = row * CardsPerRow;
            int rowEnd = Mathf.Min(rowStart + CardsPerRow, courtCount) - 1;
            Button left = buttons[i == rowStart ? rowEnd : i - 1];
            Button right = buttons[i == rowEnd ? rowStart : i + 1];
            Button up = row > 0 ? buttons[i - CardsPerRow] : null;
            Button down = i + CardsPerRow < courtCount ? buttons[i + CardsPerRow]
                : row == 0 && rowEnd + 1 < courtCount ? buttons[courtCount - 1] : startMatch;
            SetNavigation(buttons[i], up: up, down: down, left: left, right: right);
        }

        AddNavigationHint(content, 0, 724);
    }

    private void BuildPause(MenuManager menu)
    {
        RectTransform box = Dialog(Panel.Pause, "Match paused", 650, 551, false);
        Button resume = ActionButton(box, "Resume", 48, 163, 554, 67, menu.Resume, true);
        Button restart = ActionButton(box, "Restart match", 48, 247, 554, 67, menu.Restart);
        Button controls = ActionButton(box, "Controls", 48, 331, 554, 67, menu.ToggleControls);
        Button home = ActionButton(box, "Return to main menu", 48, 415, 554, 67, menu.ReturnToMainMenu);
        SetVertical(Panel.Pause, resume, restart, controls, home);
    }

    private void BuildResult(MenuManager menu)
    {
        RectTransform box = Dialog(Panel.Result, "Final score", 650, 504, false);
        result = PlaceLabel(box, string.Empty, 48, 153, 554, 130, 49, Ink, true, italic: true);
        Button rematch = ActionButton(box, "Rematch", 48, 309, 554, 68, menu.Restart, true);
        Button changeCourt = ActionButton(box, "Change court", 48, 394, 554, 68, menu.ChangeCourt);
        SetVertical(Panel.Result, rematch, changeCourt);
    }

    private void BuildControls(MenuManager menu, bool inMainMenu)
    {
        RectTransform box = Dialog(Panel.Controls, "Controls", 1024, 872, inMainMenu);
        string[] keys = { "WASD", "LEFT SHIFT", "SPACE", "LEFT CLICK / J", "SHIFT + SHOOT", "R", "Q / E", "C", "ESC", "V" };
        string[] actions = { "Move", "Sprint", "Jump / contest a shot", "Hold, then release in the green zone",
            "Dunk near the rim while sprinting", "Attempt a steal", "Crossover left / right", "Stepback", "Pause / back",
            "Toggle wet asphalt on Midnight Blacktop" };

        for (int i = 0; i < keys.Length; i++)
        {
            float y = 132 + i * 46;
            SurfaceAt(box, "Binding", 48, y, 296, 40, ButtonSurface, true);
            SurfaceAt(box, "Binding stripe", 48, y, 4, 40, Teal);
            PlaceLabel(box, keys[i], 61, y, 270, 40, 22, Ink, true, italic: true);
            PlaceLabel(box, actions[i], 371, y, 620, 40, 27, Ink);
        }

        SurfaceAt(box, "Rules Divider", 48, 649, 928, 2, ButtonSurface);
        PlaceLabel(box, "Clear the ball past the arc after taking it from the opponent.\n"
            + "Inside the arc earns 1 point. Outside earns 2.", 49, 662, 927, 78, 26, Muted);
        SetVertical(Panel.Controls, ActionButton(box, "Back", 48, 787, 228, 58, menu.ToggleControls, true));
    }

    private void BuildMatchHud(MenuManager menu)
    {
        RectTransform page = Page(Panel.Match);
        RectTransform escape = Dock(page, "Pause Hint", new Vector2(1, 0), new Vector2(1, 0), -36, 31, 167, 37);
        Tint(escape, Base, true);
        SurfaceAt(escape, "Pause stripe", 0, 0, 4, 37, Teal);
        PlaceLabel(escape, "ESC   PAUSE", 0, 0, 167, 37, 20, Ink, true, TextAnchor.MiddleCenter, italic: true);

        noticePlate = Dock(page, "Match Feedback", new Vector2(.5f, 1), new Vector2(.5f, 1), 0, -35, 524, 76);
        Tint(noticePlate, Base, true);
        Paint(noticePlate, "Feedback paint", 0, 0, 524, 66, StreetMenuGraphic.Design.Brush, WithAlpha(Accent, .14f));
        notice = PlaceLabel(noticePlate, string.Empty, 14, 6, 496, 64, 30, Ink, true, TextAnchor.MiddleCenter, italic: true);
        SetMessage(null);

        // Keep the scene's shot meter and green zone wired to PlayerShooting.
        Slider[] sliders = UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Slider slider in sliders)
        {
            if (slider.gameObject.scene != menu.gameObject.scene || slider.name != "ShotMeter") continue;
            StyleShotMeter(slider, page);
            break;
        }

        // GameManager still has a serialized reference to the original message text.
        Text[] labels = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Text label in labels)
        {
            if (label.gameObject.scene == menu.gameObject.scene && label.name == "MessageText")
                label.enabled = false;
        }
    }

    private void StyleShotMeter(Slider slider, RectTransform parent)
    {
        RectTransform rect = (RectTransform)slider.transform;
        rect.SetParent(parent, false);
        SetRect(rect, new Vector2(.5f, 0), new Vector2(.5f, 0), 0, 49, 520, 32);
        slider.interactable = false;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };

        foreach (Image image in slider.GetComponentsInChildren<Image>(true))
        {
            image.raycastTarget = false;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = image.name == "GreenZone" ? Mint
                : image.rectTransform == slider.fillRect ? new Color32(164, 106, 72, 255) : ButtonSurface;
        }

        if (slider.fillRect != null && slider.fillRect.parent is RectTransform fillArea)
        {
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;
            slider.fillRect.sizeDelta = Vector2.zero;
        }

        RectTransform plate = Stretch(rect, "Shot Meter Plate");
        plate.offsetMin = new Vector2(-16, -13);
        plate.offsetMax = new Vector2(16, 37);
        Tint(plate, Base, true);
        plate.SetAsFirstSibling();
        Paint(plate, "Gauge stripe", 361, 0, 192, 30, StreetMenuGraphic.Design.Brush, WithAlpha(Accent, .72f), 1f);
        PlaceLabel(plate, "SHOT TIMING", 16, 1, 300, 33, 19, Ink, true, italic: true);

        RectTransform cursorArea = Stretch(rect, "Timing Cursor Area");
        Image cursor = SurfaceAt(cursorArea, "Timing Cursor", 0, -3, 5, 6, Ink);
        cursor.rectTransform.pivot = new Vector2(.5f, 1f);
        cursor.rectTransform.anchoredPosition = new Vector2(0f, 3f);
        slider.handleRect = cursor.rectTransform;
    }

    private RectTransform Dialog(Panel panel, string title, float width, float height, bool inMainMenu)
    {
        RectTransform box = Centered(Page(panel, inMainMenu ? Base : Scrim), title + " Panel", width, height);
        Tint(box, Surface, true);
        SurfaceAt(box, "Poster border", 0, height - 9, width, 9, WithAlpha(Accent, .76f), true);
        Paint(box, "Dialog overspray", width - 280, -36, 309, 168, StreetMenuGraphic.Design.Spray, WithAlpha(Accent, .45f));
        Paint(box, "Dialog title paint", 36, 53, width - 68, 75, StreetMenuGraphic.Design.Brush, WithAlpha(Teal, .18f));
        Paint(box, "Poster tape", width - 206, -24, 167, 45, StreetMenuGraphic.Design.Tape, Tape, -7f);
        PlaceTitle(box, title.ToUpperInvariant(), 48, 41, width - 96, 88, 61);
        return box;
    }

    private void AddNavigationHint(RectTransform parent, float x, float y)
    {
        PlaceLabel(parent, "ARROWS / WASD / TAB   NAVIGATE      ENTER   SELECT", x, y, 760, 30, 19, Muted, true, italic: true);
    }

    private static void AddPreview(RectTransform parent, string name, float x, float y, float width, float height, int court)
    {
        RectTransform rect = At(parent, name, x, y, width, height);
        Texture2D image = Resources.Load<Texture2D>($"CourtPreviews/{MenuManager.CourtScenes[court]}");
        if (image != null)
        {
            RawImage preview = rect.gameObject.AddComponent<RawImage>();
            preview.texture = image;
            preview.raycastTarget = false;
            float targetRatio = width / height;
            float imageRatio = (float)image.width / image.height;
            Vector2 crop = targetRatio < imageRatio ? new Vector2(targetRatio / imageRatio, 1f)
                : new Vector2(1f, imageRatio / targetRatio);
            preview.uvRect = new Rect((Vector2.one - crop) * .5f, crop);
            return;
        }

        CourtPreviewGraphic fallback = rect.gameObject.AddComponent<CourtPreviewGraphic>();
        fallback.SetCourt(court);
    }

    private void SetVertical(Panel panel, params Button[] buttons)
    {
        focusOrder[(int)panel] = buttons;
        for (int i = 0; i < buttons.Length; i++)
        {
            SetNavigation(buttons[i], up: buttons[(i + buttons.Length - 1) % buttons.Length],
                down: buttons[(i + 1) % buttons.Length]);
        }
    }

    private static void SetNavigation(Button item, Button up = null, Button down = null, Button left = null, Button right = null)
    {
        item.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down,
            selectOnLeft = left,
            selectOnRight = right
        };
    }

    private Button ActionButton(RectTransform parent, string label, float x, float y, float width, float height,
        Action action, bool primary = false)
    {
        Button button = CreateButton(parent, label, x, y, width, height, primary ? Accent : ButtonSurface, action);
        RectTransform rect = (RectTransform)button.transform;
        Paint(rect, "Button paint", -4f, 3f, width - 11f, height - 6f, StreetMenuGraphic.Design.Brush,
            primary ? WithAlpha(Ink, .26f) : WithAlpha(Teal, .22f));
        SurfaceAt(rect, "Sign edge", 0, height - 4f, width, 4f, WithAlpha(primary ? Ink : Accent, .72f));
        PlaceLabel(rect, label.ToUpperInvariant(), 23, 0, width - 40, height, 30, primary ? Base : Ink, true, italic: true);
        return button;
    }

    private static Button CreateButton(RectTransform parent, string label, float x, float y, float width, float height,
        Color background, Action action)
    {
        Image image = SurfaceAt(parent, label, x, y, width, height, background, true);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Outline focus = image.gameObject.AddComponent<Outline>();
        focus.effectDistance = new Vector2(5, -5);
        focus.effectColor = Ink;
        focus.enabled = false;

        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f);
        colors.selectedColor = new Color(1.18f, 1.18f, 1.18f);
        colors.pressedColor = new Color(.76f, .76f, .76f);
        colors.fadeDuration = .08f;
        button.colors = colors;
        button.onClick.AddListener(() => action());

        EventTrigger events = image.gameObject.AddComponent<EventTrigger>();
        EventTrigger.Entry select = new EventTrigger.Entry { eventID = EventTriggerType.Select };
        select.callback.AddListener(_ => focus.enabled = true);
        events.triggers.Add(select);
        EventTrigger.Entry deselect = new EventTrigger.Entry { eventID = EventTriggerType.Deselect };
        deselect.callback.AddListener(_ => focus.enabled = false);
        events.triggers.Add(deselect);
        return button;
    }

    private RectTransform Page(Panel panel, Color? color = null)
    {
        RectTransform page = Stretch(canvas, panel.ToString());
        if (color.HasValue)
        {
            bool concreteWall = color.Value == Base;
            Tint(page, color.Value, concreteWall).raycastTarget = true;
            if (concreteWall)
            {
                Paint(Stretch(page, "Painted court lines"), StreetMenuGraphic.Design.CourtLines, WithAlpha(Ink, .12f));
                RectTransform overspray = Dock(page, "Wall paint spray", Vector2.one, Vector2.one, 0, 0, 680, 490);
                Paint(overspray, StreetMenuGraphic.Design.Spray, WithAlpha(Teal, .38f));
            }
        }
        pages[(int)panel] = page;
        return page;
    }

    private Text PlaceLabel(RectTransform parent, string value, float x, float y, float width, float height,
        int size, Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft, bool italic = false)
    {
        RectTransform rect = At(parent, string.IsNullOrEmpty(value) ? "Label" : value, x, y, width, height);
        Text label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.fontStyle = italic ? (bold ? FontStyle.BoldAndItalic : FontStyle.Italic) : (bold ? FontStyle.Bold : FontStyle.Normal);
        label.color = color;
        label.alignment = alignment;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private void PlaceTitle(RectTransform parent, string value, float x, float y, float width, float height, int size)
    {
        PlaceLabel(parent, value, x + 4f, y + 5f, width, height, size, Base, true, italic: true);
        PlaceLabel(parent, value, x, y, width, height, size, Ink, true, italic: true);
    }

    private static Image SurfaceAt(RectTransform parent, string name, float x, float y, float width, float height,
        Color color, bool concrete = false) => Tint(At(parent, name, x, y, width, height), color, concrete);

    private static Image Tint(RectTransform rect, Color color, bool concrete = false)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        if (concrete) image.sprite = StreetMenuGraphic.Concrete;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Paint(RectTransform parent, string name, float x, float y, float width, float height,
        StreetMenuGraphic.Design design, Color tint, float tilt = 0f)
    {
        RectTransform rect = At(parent, name, x, y, width, height);
        rect.localEulerAngles = new Vector3(0f, 0f, tilt);
        Paint(rect, design, tint);
    }

    private static void Paint(RectTransform rect, StreetMenuGraphic.Design design, Color tint)
    {
        StreetMenuGraphic paint = rect.gameObject.AddComponent<StreetMenuGraphic>();
        paint.Configure(design, tint);
    }

    private static Color WithAlpha(Color color, float opacity) => new Color(color.r, color.g, color.b, opacity);

    private static RectTransform At(RectTransform parent, string name, float x, float y, float width, float height)
        => Dock(parent, name, Vector2.up, Vector2.up, x, -y, width, height);

    private static RectTransform Centered(RectTransform parent, string name, float width, float height)
        => Dock(parent, name, Vector2.one * .5f, Vector2.one * .5f, 0, 0, width, height);

    private static RectTransform Dock(RectTransform parent, string name, Vector2 anchor, Vector2 pivot,
        float x, float y, float width, float height)
    {
        RectTransform rect = NewRect(parent, name);
        SetRect(rect, anchor, pivot, x, y, width, height);
        return rect;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static RectTransform Stretch(RectTransform parent, string name)
    {
        RectTransform rect = NewRect(parent, name);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform NewRect(RectTransform parent, string name)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }
}
