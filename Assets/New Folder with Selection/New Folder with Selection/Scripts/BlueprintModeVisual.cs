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
    private static readonly Color BlueprintColor = new Color(0.08f, 0.42f, 1f, 1f);
    private static readonly Color BlueprintTint = new Color(0.01f, 0.18f, 0.82f, 0.5f);
    private static readonly Color BlueprintMinorGrid = new Color(0.45f, 0.88f, 1f, 0.22f);
    private static readonly Color BlueprintMajorGrid = new Color(0.75f, 0.98f, 1f, 0.55f);

    private readonly List<BlueprintOutline> outlines = new List<BlueprintOutline>();

    private Volume blueprintVolume;
    private VolumeProfile blueprintProfile;
    private ColorAdjustments colorAdjustments;
    private Canvas blueprintCanvas;
    private BlueprintGridGraphic gridGraphic;
    private Image blueprintTintImage;
    private RawImage colorizedSceneImage;
    private Material colorizeMaterial;

    private Camera sourceCamera;
    private Camera captureCamera;
    private GameObject captureCameraObject;
    private RenderTexture sceneCaptureTexture;
    private int captureWidth;
    private int captureHeight;
    private bool hasCapturedCamera;

    private void Awake()
    {
        CreateBlueprintVolume();
        CreateBlueprintOverlay();
        SetBlueprintMode(false);
    }

    public void SetBlueprintMode(bool enabled)
    {
        if (!enabled)
        {
            if (blueprintVolume != null)
            {
                blueprintVolume.weight = 0f;
            }

            if (blueprintCanvas != null)
            {
                blueprintCanvas.gameObject.SetActive(false);
            }

            foreach (BlueprintOutline outline in outlines)
            {
                if (outline != null)
                {
                    outline.SetVisible(false);
                }
            }

            ReleaseCameraCapture();
            return;
        }

        // A colorized camera copy is used instead of a dark tint. It remaps the
        // whole rendered map from blue paper to pale cyan technical ink.
        bool captureReady = PrepareCameraCapture();
        if (blueprintVolume != null)
        {
            // The custom ramp should receive the normal scene colors. Keep the
            // volume only as a fallback for platforms where a camera is missing.
            blueprintVolume.weight = captureReady ? 0f : 1f;
        }

        if (blueprintTintImage != null)
        {
            blueprintTintImage.color = new Color(
                BlueprintTint.r,
                BlueprintTint.g,
                BlueprintTint.b,
                captureReady ? 0.06f : BlueprintTint.a);
        }

        if (colorizedSceneImage != null)
        {
            colorizedSceneImage.gameObject.SetActive(captureReady);
        }

        if (blueprintCanvas != null)
        {
            blueprintCanvas.gameObject.SetActive(true);
        }

        RefreshOutlines(true);
    }

    private void CreateBlueprintVolume()
    {
        blueprintVolume = gameObject.AddComponent<Volume>();
        blueprintVolume.isGlobal = true;
        blueprintVolume.priority = 100f;
        blueprintVolume.weight = 0f;

        blueprintProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        blueprintProfile.name = "Runtime Blueprint Fallback Profile";
        blueprintProfile.hideFlags = HideFlags.HideAndDontSave;
        blueprintVolume.sharedProfile = blueprintProfile;

        colorAdjustments = blueprintProfile.Add<ColorAdjustments>(true);
        colorAdjustments.colorFilter.overrideState = true;
        colorAdjustments.colorFilter.value = BlueprintColor;
        colorAdjustments.saturation.overrideState = true;
        colorAdjustments.saturation.value = -25f;
        colorAdjustments.contrast.overrideState = true;
        colorAdjustments.contrast.value = 10f;
        colorAdjustments.postExposure.overrideState = true;
        colorAdjustments.postExposure.value = 0.75f;
    }

    private void CreateBlueprintOverlay()
    {
        GameObject canvasObject = new GameObject("Blueprint Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(null, false);

        blueprintCanvas = canvasObject.GetComponent<Canvas>();
        blueprintCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        blueprintCanvas.overrideSorting = true;
        // Keep the editing controls above the blueprint image and grid.
        blueprintCanvas.sortingOrder = -100;

        CanvasScaler canvasScaler = canvasObject.GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;

        GameObject sceneObject = new GameObject("Blueprint Colorized Scene", typeof(RectTransform), typeof(RawImage));
        sceneObject.transform.SetParent(canvasObject.transform, false);
        SetFullScreen(sceneObject.GetComponent<RectTransform>());

        colorizedSceneImage = sceneObject.GetComponent<RawImage>();
        colorizedSceneImage.color = Color.white;
        colorizedSceneImage.raycastTarget = false;
        colorizeMaterial = CreateColorizeMaterial();
        if (colorizeMaterial != null)
        {
            colorizedSceneImage.material = colorizeMaterial;
        }
        else
        {
            Debug.LogWarning("BlueprintModeVisual could not find the UI/Blueprint Colorize shader. Using the fallback tint.");
            colorizedSceneImage.gameObject.SetActive(false);
        }

        GameObject tintObject = new GameObject("Blueprint Tint", typeof(RectTransform), typeof(Image));
        tintObject.transform.SetParent(canvasObject.transform, false);
        SetFullScreen(tintObject.GetComponent<RectTransform>());

        blueprintTintImage = tintObject.GetComponent<Image>();
        blueprintTintImage.color = BlueprintTint;
        blueprintTintImage.raycastTarget = false;

        GameObject gridObject = new GameObject("Blueprint Grid", typeof(RectTransform), typeof(BlueprintGridGraphic));
        gridObject.transform.SetParent(canvasObject.transform, false);
        SetFullScreen(gridObject.GetComponent<RectTransform>());

        gridGraphic = gridObject.GetComponent<BlueprintGridGraphic>();
        // Dense construction-paper grid: small drafting squares plus stronger 5x lines.
        gridGraphic.Configure(16f, 5, BlueprintMinorGrid, BlueprintMajorGrid, 0.8f);
        gridGraphic.raycastTarget = false;

        canvasObject.SetActive(false);
    }

    private Material CreateColorizeMaterial()
    {
        // Loading from Resources also keeps the shader in a standalone player build;
        // Shader.Find is retained for editor projects that already imported the asset.
        Shader shader = Resources.Load<Shader>("BlueprintColorize");
        if (shader == null)
        {
            shader = Shader.Find("UI/Blueprint Colorize");
        }

        if (shader == null)
        {
            return null;
        }

        Material material = new Material(shader)
        {
            name = "Runtime Blueprint Colorize",
            hideFlags = HideFlags.HideAndDontSave,
        };

        material.SetColor("_PaperDark", new Color(0.01f, 0.16f, 0.72f, 1f));
        material.SetColor("_PaperMid", new Color(0.03f, 0.42f, 0.95f, 1f));
        material.SetColor("_PaperLight", new Color(0.68f, 0.95f, 1f, 1f));
        material.SetFloat("_PaperNoise", 0.18f);
        material.SetFloat("_LineStrength", 0.3f);
        return material;
    }

    private bool PrepareCameraCapture()
    {
        if (colorizedSceneImage == null || colorizeMaterial == null)
        {
            return false;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return false;
        }

        if (!hasCapturedCamera || sourceCamera != mainCamera || captureCamera == null || captureCameraObject == null)
        {
            ReleaseCameraCapture();

            sourceCamera = mainCamera;
            captureCameraObject = new GameObject("Blueprint Capture Camera");
            captureCameraObject.hideFlags = HideFlags.HideAndDontSave;
            captureCameraObject.transform.SetPositionAndRotation(
                sourceCamera.transform.position,
                sourceCamera.transform.rotation);

            captureCamera = captureCameraObject.AddComponent<Camera>();
            captureCamera.CopyFrom(sourceCamera);
            captureCamera.transform.SetPositionAndRotation(
                sourceCamera.transform.position,
                sourceCamera.transform.rotation);

            // The helper camera renders only into the temporary texture. The
            // actual Main Camera keeps rendering to Display 1 as before.
            UniversalAdditionalCameraData captureCameraData =
                captureCameraObject.AddComponent<UniversalAdditionalCameraData>();
            captureCameraData.renderPostProcessing = false;
            captureCamera.enabled = false;
            hasCapturedCamera = true;
        }

        int width = Mathf.Max(1, Screen.width);
        int height = Mathf.Max(1, Screen.height);
        if (sceneCaptureTexture == null || captureWidth != width || captureHeight != height)
        {
            RenderTexture oldTexture = sceneCaptureTexture;
            sceneCaptureTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "Runtime Blueprint Scene Capture",
                filterMode = FilterMode.Bilinear,
                useMipMap = false,
                autoGenerateMips = false,
            };
            sceneCaptureTexture.Create();
            captureWidth = width;
            captureHeight = height;

            if (oldTexture != null)
            {
                oldTexture.Release();
                Destroy(oldTexture);
            }
        }

        // Follow the existing camera during its edit-mode transition and copy
        // its projection settings without redirecting it away from Display 1.
        captureCamera.CopyFrom(sourceCamera);
        captureCamera.transform.SetPositionAndRotation(
            sourceCamera.transform.position,
            sourceCamera.transform.rotation);
        captureCamera.targetTexture = sceneCaptureTexture;
        captureCamera.enabled = true;
        colorizedSceneImage.texture = sceneCaptureTexture;
        return true;
    }

    private void LateUpdate()
    {
        if (blueprintCanvas == null || !blueprintCanvas.gameObject.activeSelf)
        {
            return;
        }

        bool captureReady = PrepareCameraCapture();
        if (!captureReady || hasCapturedCamera == false)
        {
            return;
        }

        // This also recovers if the scene camera was not available during the
        // first frame in which edit mode was requested.
        if (blueprintVolume != null)
        {
            blueprintVolume.weight = 0f;
        }
        if (blueprintTintImage != null)
        {
            blueprintTintImage.color = new Color(BlueprintTint.r, BlueprintTint.g, BlueprintTint.b, 0.06f);
        }
        if (colorizedSceneImage != null && !colorizedSceneImage.gameObject.activeSelf)
        {
            colorizedSceneImage.gameObject.SetActive(true);
        }
    }

    private void ReleaseCameraCapture()
    {
        if (colorizedSceneImage != null)
        {
            colorizedSceneImage.texture = null;
        }

        if (sceneCaptureTexture != null)
        {
            sceneCaptureTexture.Release();
            Destroy(sceneCaptureTexture);
        }

        if (captureCameraObject != null)
        {
            captureCameraObject.SetActive(false);
            Destroy(captureCameraObject);
        }

        sceneCaptureTexture = null;
        sourceCamera = null;
        captureCamera = null;
        captureCameraObject = null;
        captureWidth = 0;
        captureHeight = 0;
        hasCapturedCamera = false;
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
        ReleaseCameraCapture();

        if (colorizeMaterial != null)
        {
            Destroy(colorizeMaterial);
        }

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
