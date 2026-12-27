using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight runtime shop panel for the round-transition scaffold.
/// It is intentionally built from standard UI primitives so the layout can later
/// be replaced by a prefab without changing the progression/events underneath.
/// </summary>
public sealed class CounterShopUI : MonoBehaviour
{
    private readonly Color panelColor = new Color(0.08f, 0.11f, 0.16f, 0.97f);
    private readonly Color buttonColor = new Color(0.24f, 0.55f, 0.35f, 1f);
    private readonly Color buttonDisabledColor = new Color(0.25f, 0.27f, 0.3f, 1f);
    private readonly Color accentColor = new Color(1f, 0.67f, 0.2f, 1f);

    private GameObject uiRoot;
    private Transform optionContainer;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI moneyText;
    private TextMeshProUGUI roundText;
    private Button nextRoundButton;
    private Sprite solidSprite;

    private void Awake()
    {
        BuildVisual();
        Hide();
    }

    private void Start()
    {
        if (KitchenGameManager.Instance != null)
        {
            KitchenGameManager.Instance.OnStateChanged += KitchenGameManager_OnStateChanged;
        }
        if (KitchenEconomyManager.Instance != null)
        {
            KitchenEconomyManager.Instance.OnMoneyChanged += KitchenEconomyManager_OnMoneyChanged;
        }
        if (CounterUnlockManager.Instance != null)
        {
            CounterUnlockManager.Instance.OnUnlocksChanged += CounterUnlockManager_OnUnlocksChanged;
            CounterUnlockManager.Instance.OnCounterUnlocked += CounterUnlockManager_OnCounterUnlocked;
        }
    }

    private void BuildVisual()
    {
        solidSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f));

        uiRoot = new GameObject(
            "Counter Shop UI",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        uiRoot.transform.SetParent(null, false);

        Canvas canvas = uiRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 300;

        CanvasScaler scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panelObject = CreateImageObject("Shop Panel", uiRoot.transform, panelColor);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(900f, 620f);

        titleText = CreateText(
            "Kitchen Shop",
            panelObject.transform,
            36f,
            Color.white,
            TextAlignmentOptions.TopLeft);
        SetRect(titleText.rectTransform, new Vector2(35f, -25f), new Vector2(-250f, -85f),
            new Vector2(0f, 1f), new Vector2(1f, 1f));

        roundText = CreateText(
            "Round complete",
            panelObject.transform,
            23f,
            accentColor,
            TextAlignmentOptions.TopLeft);
        SetRect(roundText.rectTransform, new Vector2(35f, -78f), new Vector2(-35f, -120f),
            new Vector2(0f, 1f), new Vector2(1f, 1f));

        moneyText = CreateText(
            "Money: 0",
            panelObject.transform,
            25f,
            accentColor,
            TextAlignmentOptions.TopRight);
        SetRect(moneyText.rectTransform, new Vector2(-250f, -25f), new Vector2(-35f, -85f),
            new Vector2(0f, 1f), new Vector2(1f, 1f));

        GameObject viewportObject = new GameObject(
            "Purchase Viewport",
            typeof(RectTransform),
            typeof(Image),
            typeof(Mask),
            typeof(ScrollRect));
        viewportObject.transform.SetParent(panelObject.transform, false);
        SetRect(viewportObject.GetComponent<RectTransform>(), new Vector2(35f, 105f), new Vector2(-35f, -140f),
            new Vector2(0f, 0f), new Vector2(1f, 1f));

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.sprite = solidSprite;
        viewportImage.color = new Color(1f, 1f, 1f, 0.03f);
        viewportImage.raycastTarget = true;

        Mask viewportMask = viewportObject.GetComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        GameObject listObject = new GameObject(
            "Purchase Options",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        listObject.transform.SetParent(viewportObject.transform, false);
        optionContainer = listObject.transform;

        RectTransform listRect = listObject.GetComponent<RectTransform>();
        listRect.anchorMin = new Vector2(0f, 1f);
        listRect.anchorMax = new Vector2(1f, 1f);
        listRect.pivot = new Vector2(0.5f, 1f);
        listRect.anchoredPosition = Vector2.zero;
        listRect.sizeDelta = Vector2.zero;

        ContentSizeFitter contentSizeFitter = listObject.GetComponent<ContentSizeFitter>();
        contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        VerticalLayoutGroup layout = listObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ScrollRect scrollRect = viewportObject.GetComponent<ScrollRect>();
        scrollRect.viewport = viewportObject.GetComponent<RectTransform>();
        scrollRect.content = listRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 35f;

        nextRoundButton = CreateButton(
            "Start next round",
            panelObject.transform,
            buttonColor,
            24f);
        SetRect(nextRoundButton.GetComponent<RectTransform>(), new Vector2(250f, 30f), new Vector2(-250f, 95f),
            new Vector2(0f, 0f), new Vector2(1f, 0f));
        nextRoundButton.onClick.AddListener(OnNextRoundClicked);
    }

    private void Refresh()
    {
        if (optionContainer == null)
        {
            return;
        }

        foreach (Transform child in optionContainer)
        {
            Destroy(child.gameObject);
        }

        if (KitchenGameManager.Instance != null)
        {
            roundText.text = "Round " + KitchenGameManager.Instance.GetRoundNumber() + " complete";
        }
        if (KitchenEconomyManager.Instance != null)
        {
            moneyText.text = "Money: " + KitchenEconomyManager.Instance.Money;
        }

        if (CounterUnlockManager.Instance == null)
        {
            CreateMessage("Counter progression is not available yet.");
            return;
        }

        var purchases = CounterUnlockManager.Instance.GetAvailablePurchases();
        if (purchases.Count == 0)
        {
            CreateMessage("All available counters are unlocked.");
            return;
        }

        int money = KitchenEconomyManager.Instance == null ? 0 : KitchenEconomyManager.Instance.Money;
        foreach (CounterPurchaseOption purchase in purchases)
        {
            string purchaseId = purchase.stationId;
            bool canAfford = money >= purchase.price;
            string label = purchase.displayName + "    $" + purchase.price;
            if (!canAfford)
            {
                label += "  (not enough money)";
            }

            Button button = CreateButton(label, optionContainer, canAfford ? buttonColor : buttonDisabledColor, 20f);
            button.interactable = canAfford;
            button.onClick.AddListener(() =>
            {
                if (CounterUnlockManager.Instance != null &&
                    CounterUnlockManager.Instance.TryPurchase(purchaseId))
                {
                    Refresh();
                }
            });
        }
    }

    private void CreateMessage(string message)
    {
        TextMeshProUGUI text = CreateText(
            message,
            optionContainer,
            22f,
            Color.white,
            TextAlignmentOptions.Center);
        LayoutElement layoutElement = text.gameObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 64f;
    }

    private Button CreateButton(string label, Transform parent, Color color, float fontSize)
    {
        GameObject buttonObject = CreateImageObject(label, parent, color);
        LayoutElement layoutElement = buttonObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 64f;
        layoutElement.minHeight = 64f;

        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
        colors.disabledColor = buttonDisabledColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        TextMeshProUGUI text = CreateText(
            label,
            buttonObject.transform,
            fontSize,
            Color.white,
            TextAlignmentOptions.Center);
        SetRect(text.rectTransform, new Vector2(18f, 0f), new Vector2(-18f, 0f),
            Vector2.zero, Vector2.one);
        text.enableWordWrapping = false;
        return button;
    }

    private GameObject CreateImageObject(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.sprite = solidSprite;
        image.color = color;
        image.raycastTarget = true;
        return imageObject;
    }

    private TextMeshProUGUI CreateText(
        string text,
        Transform parent,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(text + " Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI textComponent = textObject.GetComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = color;
        textComponent.alignment = alignment;
        textComponent.raycastTarget = false;
        textComponent.enableWordWrapping = true;
        return textComponent;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
    }

    private void OnNextRoundClicked()
    {
        if (KitchenGameManager.Instance != null)
        {
            KitchenGameManager.Instance.StartNextRound();
        }
    }

    private void KitchenGameManager_OnStateChanged(object sender, EventArgs e)
    {
        if (KitchenGameManager.Instance != null && KitchenGameManager.Instance.IsRoundShop())
        {
            Refresh();
            Show();
        }
        else
        {
            Hide();
        }
    }

    private void KitchenEconomyManager_OnMoneyChanged(object sender, EventArgs e)
    {
        if (uiRoot != null && uiRoot.activeSelf)
        {
            Refresh();
        }
    }

    private void CounterUnlockManager_OnUnlocksChanged(object sender, EventArgs e)
    {
        if (uiRoot != null && uiRoot.activeSelf)
        {
            Refresh();
        }
    }

    private void CounterUnlockManager_OnCounterUnlocked(object sender, CounterUnlockedEventArgs e)
    {
        // Kept as a separate subscription point for future purchase animation/SFX.
        if (uiRoot != null && uiRoot.activeSelf)
        {
            Refresh();
        }
    }

    private void Show()
    {
        if (uiRoot != null)
        {
            uiRoot.SetActive(true);
        }
    }

    private void Hide()
    {
        if (uiRoot != null)
        {
            uiRoot.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (KitchenGameManager.Instance != null)
        {
            KitchenGameManager.Instance.OnStateChanged -= KitchenGameManager_OnStateChanged;
        }
        if (KitchenEconomyManager.Instance != null)
        {
            KitchenEconomyManager.Instance.OnMoneyChanged -= KitchenEconomyManager_OnMoneyChanged;
        }
        if (CounterUnlockManager.Instance != null)
        {
            CounterUnlockManager.Instance.OnUnlocksChanged -= CounterUnlockManager_OnUnlocksChanged;
            CounterUnlockManager.Instance.OnCounterUnlocked -= CounterUnlockManager_OnCounterUnlocked;
        }

        if (uiRoot != null)
        {
            Destroy(uiRoot);
        }
        if (solidSprite != null)
        {
            Destroy(solidSprite);
        }
    }
}
