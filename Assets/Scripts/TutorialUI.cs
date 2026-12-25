using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The tutorial overlay, built entirely in code (no scene setup):
//   - a dark dim with a hole over the highlighted UI element (the dim blocks every tap outside the hole)
//   - a pulsing outline around the hole
//   - a speech bubble with a mascot, a pointer tail, and an optional Next button
//   - a Skip button
// Created by TutorialManager / LevelMenuTutorial. Placeholder art: assign sprites on TutorialManager later.
public class TutorialUI : MonoBehaviour
{
    public event Action NextClicked;
    public event Action SkipClicked;

    private const string DefaultNextLabel = "Next";

    // look
    private Sprite mascotSprite;
    private Sprite bubbleSprite;
    private Color dimColor = new Color(0f, 0f, 0f, 0.7f);
    private Color glowColor = new Color(1f, 0.85f, 0.2f, 1f);
    private readonly Color bubbleColor = Color.white;
    private readonly Color mascotColor = new Color(0.35f, 0.75f, 0.35f, 1f);
    private readonly Color textColor = new Color(0.1f, 0.1f, 0.1f, 1f);
    private readonly Color nextColor = new Color(0.25f, 0.6f, 0.25f, 1f);
    private readonly Color skipColor = new Color(0.15f, 0.15f, 0.15f, 0.9f);

    // pieces
    private RectTransform root;
    private Image dimTop, dimBottom, dimLeft, dimRight, dimFull, holeBlocker;
    private RectTransform glow;
    private readonly Image[] glowStrips = new Image[4];
    private RectTransform bubble;
    private Image bubbleImage, tail, mascot;
    private TMP_Text messageText, nextText;
    private Button nextButton, skipButton;

    // current step
    private bool active;
    private RectTransform target;
    private bool dim, showNext, blockTarget, hasMessage;
    private float lastBubbleHeight = -1f;
    private readonly Vector3[] corners = new Vector3[4];

    // ---------- setup ----------

    public void Init(Sprite mascotSpr, Sprite bubbleSpr, float dimAlpha, Color glowCol)
    {
        mascotSprite = mascotSpr;
        bubbleSprite = bubbleSpr;
        dimColor = new Color(0f, 0f, 0f, dimAlpha);
        glowColor = glowCol;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;                      // above the game's own UI
        gameObject.AddComponent<GraphicRaycaster>();

        root = NewRect("Root", transform);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0.5f);

        // dim pieces (raycast targets, so they block taps)
        dimTop = NewImage("DimTop", root, dimColor, true);
        dimBottom = NewImage("DimBottom", root, dimColor, true);
        dimLeft = NewImage("DimLeft", root, dimColor, true);
        dimRight = NewImage("DimRight", root, dimColor, true);
        dimFull = NewImage("DimFull", root, dimColor, true);
        holeBlocker = NewImage("HoleBlocker", root, new Color(0f, 0f, 0f, 0f), true);   // invisible, stops taps in the hole

        // pulsing outline (never blocks taps)
        glow = NewRect("Glow", root);
        for (int i = 0; i < 4; i++) glowStrips[i] = NewImage("Glow" + i, glow, glowColor, false);

        // speech bubble
        bubble = NewRect("Bubble", root);
        bubbleImage = bubble.gameObject.AddComponent<Image>();
        bubbleImage.sprite = bubbleSprite;
        bubbleImage.type = bubbleSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        bubbleImage.color = bubbleColor;

        tail = NewImage("Tail", bubble, bubbleColor, false);
        tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        mascot = NewImage("Mascot", bubble, mascotColor, false);
        mascot.preserveAspect = true;
        if (mascotSprite != null) { mascot.sprite = mascotSprite; mascot.color = Color.white; }

        messageText = NewText("Message", bubble, "", TextAlignmentOptions.Left, textColor);

        nextButton = NewButton("NextButton", bubble, DefaultNextLabel, nextColor, out nextText);
        nextButton.onClick.AddListener(() => { if (NextClicked != null) NextClicked(); });

        // skip button, created last so it is always on top
        TMP_Text skipText;
        skipButton = NewButton("SkipButton", root, "Skip", skipColor, out skipText);
        skipButton.onClick.AddListener(() => { if (SkipClicked != null) SkipClicked(); });

        HideStep();
        Canvas.ForceUpdateCanvases();
    }

    // ---------- showing and hiding ----------

    // target:  the UI element to highlight (null = no highlight)
    // dimBg:   darken everything else (and block taps outside the hole)
    // withNext: show a Next button in the bubble
    // blockHole: also block taps ON the highlighted element (used by info steps)
    public void ShowStep(RectTransform t, string message, bool dimBg, bool withNext, bool blockHole, string nextLabel = null)
    {
        target = t;
        dim = dimBg;
        showNext = withNext;
        blockTarget = blockHole;
        SetMessage(message);
        nextText.text = string.IsNullOrEmpty(nextLabel) ? DefaultNextLabel : nextLabel;
        active = true;
        LayoutStep(root.rect.size);
    }

    // A message with no highlight and no dim: the player keeps playing underneath.
    public void ShowMessageOnly(string message)
    {
        ShowStep(null, message, false, false, false);
    }

    public void SetMessage(string message)
    {
        hasMessage = !string.IsNullOrEmpty(message);
        messageText.text = hasMessage ? message : "";
    }

    public void HideStep()
    {
        active = false;
        target = null;
        SetStepElements(false);
    }

    private void SetStepElements(bool on)
    {
        dimTop.gameObject.SetActive(on);
        dimBottom.gameObject.SetActive(on);
        dimLeft.gameObject.SetActive(on);
        dimRight.gameObject.SetActive(on);
        dimFull.gameObject.SetActive(on);
        holeBlocker.gameObject.SetActive(on);
        glow.gameObject.SetActive(on);
        bubble.gameObject.SetActive(on);
    }

    // ---------- layout (every frame, so it follows moving targets and screen changes) ----------

    private void LateUpdate()
    {
        if (root == null) return;
        Vector2 size = root.rect.size;
        if (size.x < 1f || size.y < 1f) return;

        LayoutSkip(size);
        if (active) LayoutStep(size);
    }

    private void LayoutSkip(Vector2 size)
    {
        float scale = size.y / Mathf.Max(1f, Screen.height);
        Rect safe = Screen.safeArea;
        float topInset = (Screen.height - (safe.y + safe.height)) * scale;
        float rightInset = (Screen.width - (safe.x + safe.width)) * scale;

        float w = size.x * 0.2f;
        float h = size.y * 0.045f;
        float x = size.x * 0.5f - w * 0.5f - size.y * 0.015f - rightInset;
        float y = size.y * 0.5f - h * 0.5f - size.y * 0.015f - topInset;
        SetCentered(skipButton.GetComponent<RectTransform>(), new Vector2(x, y), new Vector2(w, h));
    }

    private void LayoutStep(Vector2 size)
    {
        if (size.x < 1f || size.y < 1f) return;
        Vector2 half = size * 0.5f;

        // where is the highlighted element, in this overlay's coordinates?
        bool hasTarget = target != null && target.gameObject.activeInHierarchy;
        Vector2 tmin = Vector2.zero, tmax = Vector2.zero;
        if (hasTarget) hasTarget = GetLocalRect(target, out tmin, out tmax);

        float thick = Mathf.Max(3f, size.y * 0.004f);
        if (hasTarget)
        {
            float pad = thick * 2f;
            tmin = Vector2.Max(tmin - Vector2.one * pad, -half);
            tmax = Vector2.Min(tmax + Vector2.one * pad, half);
        }

        // ----- dim with a hole -----
        bool holeMode = dim && hasTarget;
        dimFull.gameObject.SetActive(dim && !hasTarget);
        dimTop.gameObject.SetActive(holeMode);
        dimBottom.gameObject.SetActive(holeMode);
        dimLeft.gameObject.SetActive(holeMode);
        dimRight.gameObject.SetActive(holeMode);
        holeBlocker.gameObject.SetActive(holeMode && blockTarget);

        if (dim && !hasTarget) SetRect(dimFull.rectTransform, -half, size);
        if (holeMode)
        {
            float holeH = Mathf.Max(0f, tmax.y - tmin.y);
            SetRect(dimTop.rectTransform, new Vector2(-half.x, tmax.y), new Vector2(size.x, Mathf.Max(0f, half.y - tmax.y)));
            SetRect(dimBottom.rectTransform, new Vector2(-half.x, -half.y), new Vector2(size.x, Mathf.Max(0f, tmin.y + half.y)));
            SetRect(dimLeft.rectTransform, new Vector2(-half.x, tmin.y), new Vector2(Mathf.Max(0f, tmin.x + half.x), holeH));
            SetRect(dimRight.rectTransform, new Vector2(tmax.x, tmin.y), new Vector2(Mathf.Max(0f, half.x - tmax.x), holeH));
            SetRect(holeBlocker.rectTransform, tmin, tmax - tmin);
        }

        // ----- pulsing outline -----
        glow.gameObject.SetActive(hasTarget);
        if (hasTarget)
        {
            float w = tmax.x - tmin.x;
            float h = tmax.y - tmin.y;
            SetRect(glowStrips[0].rectTransform, new Vector2(tmin.x, tmax.y - thick), new Vector2(w, thick));   // top
            SetRect(glowStrips[1].rectTransform, new Vector2(tmin.x, tmin.y), new Vector2(w, thick));           // bottom
            SetRect(glowStrips[2].rectTransform, new Vector2(tmin.x, tmin.y), new Vector2(thick, h));           // left
            SetRect(glowStrips[3].rectTransform, new Vector2(tmax.x - thick, tmin.y), new Vector2(thick, h));   // right

            Color c = glowColor;
            c.a = Mathf.Lerp(0.35f, 1f, (Mathf.Sin(Time.unscaledTime * 5f) + 1f) * 0.5f);
            for (int i = 0; i < 4; i++) glowStrips[i].color = c;
        }

        // ----- speech bubble -----
        bool showBubble = hasMessage || showNext;
        bubble.gameObject.SetActive(showBubble);
        if (!showBubble) return;

        float bw = size.x * 0.88f;
        float bh = size.y * (showNext ? 0.24f : 0.18f);
        float gap = size.y * 0.035f;
        float margin = size.y * 0.02f;

        float cx = 0f, cy;
        bool above = false;
        Vector2 tc = Vector2.zero;
        if (hasTarget)
        {
            tc = (tmin + tmax) * 0.5f;
            above = tc.y < 0f;                                  // target in the lower half: bubble goes above it
            cy = above ? tmax.y + gap + bh * 0.5f : tmin.y - gap - bh * 0.5f;
            float maxX = Mathf.Max(0f, half.x - bw * 0.5f - margin);
            cx = Mathf.Clamp(tc.x, -maxX, maxX);
        }
        else
        {
            cy = dim ? 0f : half.y * 0.5f;                      // dimmed: middle of the screen; free play: upper area
        }
        float maxY = Mathf.Max(0f, half.y - bh * 0.5f - margin);
        cy = Mathf.Clamp(cy, -maxY, maxY);

        SetCentered(bubble, new Vector2(cx, cy), new Vector2(bw, bh));
        bubbleImage.raycastTarget = showNext;                   // a message-only bubble lets taps through

        float padIn = bh * 0.08f;

        // pointer tail on the edge that faces the target
        tail.gameObject.SetActive(hasTarget);
        if (hasTarget)
        {
            float tailSize = bh * 0.16f;
            float tx = Mathf.Clamp(tc.x - cx, -bw * 0.5f + bh * 0.2f, bw * 0.5f - bh * 0.2f);
            SetCentered(tail.rectTransform, new Vector2(tx, above ? -bh * 0.5f : bh * 0.5f), new Vector2(tailSize, tailSize));
        }

        // mascot on the left
        float ms = bh * 0.62f;
        SetCentered(mascot.rectTransform, new Vector2(-bw * 0.5f + padIn + ms * 0.5f, showNext ? bh * 0.06f : 0f), new Vector2(ms, ms));

        // message text to its right
        float left = -bw * 0.5f + padIn * 2f + ms;
        float right = bw * 0.5f - padIn;
        float textH = showNext ? bh * 0.58f : bh * 0.78f;
        SetCentered(messageText.rectTransform, new Vector2((left + right) * 0.5f, showNext ? bh * 0.12f : 0f), new Vector2(right - left, textH));
        if (!Mathf.Approximately(lastBubbleHeight, bh))
        {
            lastBubbleHeight = bh;
            messageText.fontSizeMin = Mathf.Max(10f, bh * 0.06f);
            messageText.fontSizeMax = bh * 0.2f;
        }

        // Next button, bottom right
        nextButton.gameObject.SetActive(showNext);
        if (showNext)
        {
            float nw = bw * 0.24f, nh = bh * 0.24f;
            SetCentered(nextButton.GetComponent<RectTransform>(),
                        new Vector2(bw * 0.5f - nw * 0.5f - padIn, -bh * 0.5f + nh * 0.5f + padIn),
                        new Vector2(nw, nh));
        }
    }

    // The element's rectangle in the overlay's local coordinates. Works for any canvas mode.
    private bool GetLocalRect(RectTransform t, out Vector2 min, out Vector2 max)
    {
        min = new Vector2(float.MaxValue, float.MaxValue);
        max = new Vector2(float.MinValue, float.MinValue);

        Canvas c = t.GetComponentInParent<Canvas>();
        Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;

        t.GetWorldCorners(corners);
        for (int i = 0; i < 4; i++)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out local)) return false;
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }
        return true;
    }

    // ---------- small builders ----------

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static Image NewImage(string name, Transform parent, Color color, bool raycast)
    {
        RectTransform rt = NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    private static TMP_Text NewText(string name, Transform parent, string text, TextAlignmentOptions align, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.alignment = align;
        tmp.color = color;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 12f;
        tmp.fontSizeMax = 60f;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button NewButton(string name, Transform parent, string label, Color color, out TMP_Text labelText)
    {
        Image img = NewImage(name, parent, color, true);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ButtonSfx.Ensure(b);

        labelText = NewText("Label", img.transform, label, TextAlignmentOptions.Center, Color.white);
        RectTransform lrt = labelText.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        return b;
    }

    // bottom-left pivot, positions relative to the screen centre
    private static void SetRect(RectTransform rt, Vector2 bottomLeft, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = bottomLeft;
        rt.sizeDelta = size;
    }

    // centre pivot, positions relative to the parent's centre
    private static void SetCentered(RectTransform rt, Vector2 center, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = center;
        rt.sizeDelta = size;
    }
}