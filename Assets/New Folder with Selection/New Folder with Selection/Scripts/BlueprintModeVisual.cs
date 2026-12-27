using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Applies the blueprint presentation used by the kitchen editing mode.
/// The effect is deliberately runtime-only: no scene materials are replaced or modified.
/// </summary>
public sealed class BlueprintModeVisual : MonoBehaviour
{
    private static readonly Color BlueprintColor = new Color(0.16f, 0.48f, 1f, 1f);
    private static readonly Color BlueprintTint = new Color(0.015f, 0.075f, 0.24f, 0.28f);
    private static readonly Color BlueprintMinorGrid = new Color(0.42f, 0.72f, 1f, 0.12f);
    private static readonly Color BlueprintMajorGrid = new Color(0.72f, 0.9f, 1f, 0.28f);

    private readonly List<BlueprintOutline> outlines = new List<BlueprintOutline>();

    private Volume blueprintVolume;
    private VolumeProfile blueprintProfile;
    private ColorAdjustments colorAdjustments;
    private Canvas blueprintCanvas;
    private BlueprintGridGraphic gridGraphic;

    private void Awake()
    {
        CreateBlueprintVolume();
        CreateBlueprintOverlay();
        SetBlueprintMode(false);
    }

    public void SetBlueprintMode(bool enabled)
    {
        if (blueprintVolume != null)
        {
            blueprintVolume.weight = enabled ? 1f : 0f;
        }

        if (blueprintCanvas != null)
        {
            blueprintCanvas.gameObject.SetActive(enabled);
        }

        if (enabled)
        {
            RefreshOutlines(true);
        }
        else
        {
            foreach (BlueprintOutline outline in outlines)
            {
                if (outline != null)
                {
                    outline.SetVisible(false);
                }
            }
        }
    }

    private void CreateBlueprintVolume()
    {
        blueprintVolume = gameObject.AddComponent<Volume>();
        blueprintVolume.isGlobal = true;
        blueprintVolume.priority = 100f;
        blueprintVolume.weight = 0f;

        blueprintProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        blueprintProfile.name = "Runtime Blueprint Profile";
        blueprintProfile.hideFlags = HideFlags.HideAndDontSave;
        blueprintVolume.sharedProfile = blueprintProfile;

        colorAdjustments = blueprintProfile.Add<ColorAdjustments>(true);
        colorAdjustments.colorFilter.overrideState = true;
        colorAdjustments.colorFilter.value = BlueprintColor;
        colorAdjustments.saturation.overrideState = true;
        colorAdjustments.saturation.value = -100f;
        colorAdjustments.contrast.overrideState = true;
        colorAdjustments.contrast.value = 25f;
        colorAdjustments.postExposure.overrideState = true;
        colorAdjustments.postExposure.value = 0.1f;
    }

    private void CreateBlueprintOverlay()
    {
        GameObject canvasObject = new GameObject("Blueprint Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(null, false);

        blueprintCanvas = canvasObject.GetComponent<Canvas>();
        blueprintCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        blueprintCanvas.overrideSorting = true;
        // Keep the editing controls above the blueprint tint and grid.
        blueprintCanvas.sortingOrder = -100;

        CanvasScaler canvasScaler = canvasObject.GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;

        GameObject tintObject = new GameObject("Blueprint Tint", typeof(RectTransform), typeof(Image));
        tintObject.transform.SetParent(canvasObject.transform, false);
        SetFullScreen(tintObject.GetComponent<RectTransform>());

        Image tintImage = tintObject.GetComponent<Image>();
        tintImage.color = BlueprintTint;
        tintImage.raycastTarget = false;

        GameObject gridObject = new GameObject("Blueprint Grid", typeof(RectTransform), typeof(BlueprintGridGraphic));
        gridObject.transform.SetParent(canvasObject.transform, false);
        SetFullScreen(gridObject.GetComponent<RectTransform>());

        gridGraphic = gridObject.GetComponent<BlueprintGridGraphic>();
        gridGraphic.Configure(32f, 5, BlueprintMinorGrid, BlueprintMajorGrid, 1f);
        gridGraphic.raycastTarget = false;

        canvasObject.SetActive(false);
    }

    private void RefreshOutlines(bool visible)
    {
        KitchenFurniture[] furnitureObjects = FindObjectsByType<KitchenFurniture>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (KitchenFurniture furniture in furnitureObjects)
        {
            if (furniture == null)
            {
                continue;
            }

            BlueprintOutline outline = furniture.GetComponent<BlueprintOutline>();
            if (outline == null)
            {
                outline = furniture.gameObject.AddComponent<BlueprintOutline>();
            }

            if (!outlines.Contains(outline))
            {
                outlines.Add(outline);
            }

            outline.SetVisible(visible);
        }

        for (int i = outlines.Count - 1; i >= 0; i--)
        {
            if (outlines[i] == null)
            {
                outlines.RemoveAt(i);
            }
        }
    }

    private static void SetFullScreen(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        rectTransform.localScale = Vector3.one;
    }

    private void OnDestroy()
    {
        if (blueprintProfile != null)
        {
            Destroy(blueprintProfile);
        }

        if (blueprintCanvas != null)
        {
            Destroy(blueprintCanvas.gameObject);
        }
    }
}
