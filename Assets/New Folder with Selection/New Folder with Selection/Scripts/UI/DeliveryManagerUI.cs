using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DeliveryManagerUI : MonoBehaviour
{
    [SerializeField] private Transform container;
    [SerializeField] private Transform recipeTemplate;

    private GameObject emptyStateObject;
    private TextMeshProUGUI emptyStateText;

    private void Awake()
    {
        if (recipeTemplate != null)
        {
            // RecipeTamplate is a source object only. Runtime orders are clones
            // of it, so the source must not occupy one of the visible slots.
            recipeTemplate.gameObject.SetActive(false);
        }

        CreateEmptyStateVisual();
    }

    private void Start()
    {
        if (DeliveryManager.Instance == null)
        {
            UpdateVisual();
            return;
        }

        DeliveryManager.Instance.OnRecipeSpawned += DeliveryManager_OnRecipeSpawned;
        DeliveryManager.Instance.OnRecipeCompleted += DeliveryManager_OnRecipeCompleted;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (container == null || recipeTemplate == null || DeliveryManager.Instance == null)
        {
            SetEmptyStateVisible(true);
            return;
        }

        foreach (Transform child in container)
        {
            if (child == recipeTemplate || child.gameObject == emptyStateObject)
            {
                continue;
            }

            Destroy(child.gameObject);
        }

        bool hasVisibleRecipe = false;
        foreach (RecipeSO recipeSO in DeliveryManager.Instance.GetWaitingRecipeSOList())
        {
            if (recipeSO == null)
            {
                continue;
            }

            Transform recipeTransform = Instantiate(recipeTemplate, container, false);
            recipeTransform.gameObject.SetActive(true);
            recipeTransform.localScale = Vector3.one;

            DeliveryManagerSingleUI singleUI = recipeTransform.GetComponent<DeliveryManagerSingleUI>();
            if (singleUI == null)
            {
                Debug.LogError("RecipeTamplate requires a DeliveryManagerSingleUI component.");
                Destroy(recipeTransform.gameObject);
                continue;
            }

            singleUI.SetRecipeSO(recipeSO);
            hasVisibleRecipe = true;
        }

        SetEmptyStateVisible(!hasVisibleRecipe);
    }

    private void CreateEmptyStateVisual()
    {
        if (container == null)
        {
            return;
        }

        emptyStateObject = new GameObject(
            "No Possible Orders",
            typeof(RectTransform),
            typeof(TextMeshProUGUI),
            typeof(LayoutElement));
        emptyStateObject.transform.SetParent(container, false);
        emptyStateObject.transform.SetAsFirstSibling();

        emptyStateText = emptyStateObject.GetComponent<TextMeshProUGUI>();
        emptyStateText.text = "No possible orders yet";
        emptyStateText.fontSize = 22f;
        emptyStateText.alignment = TextAlignmentOptions.Center;
        emptyStateText.color = Color.white;
        emptyStateText.raycastTarget = false;

        if (recipeTemplate != null)
        {
            TextMeshProUGUI templateText = recipeTemplate.GetComponentInChildren<TextMeshProUGUI>(true);
            if (templateText != null)
            {
                emptyStateText.font = templateText.font;
                emptyStateText.fontSize = Mathf.Max(18f, templateText.fontSize * 0.8f);
            }
        }

        LayoutElement layoutElement = emptyStateObject.GetComponent<LayoutElement>();
        layoutElement.preferredHeight = 54f;
        layoutElement.minHeight = 54f;
        SetEmptyStateVisible(false);
    }

    private void SetEmptyStateVisible(bool visible)
    {
        if (emptyStateObject != null)
        {
            emptyStateObject.SetActive(visible);
        }
    }

    private void DeliveryManager_OnRecipeSpawned(object sender, EventArgs e)
    {
        UpdateVisual();
    }

    private void DeliveryManager_OnRecipeCompleted(object sender, EventArgs e)
    {
        UpdateVisual();
    }

    private void OnDestroy()
    {
        if (DeliveryManager.Instance != null)
        {
            DeliveryManager.Instance.OnRecipeSpawned -= DeliveryManager_OnRecipeSpawned;
            DeliveryManager.Instance.OnRecipeCompleted -= DeliveryManager_OnRecipeCompleted;
        }
    }
}
