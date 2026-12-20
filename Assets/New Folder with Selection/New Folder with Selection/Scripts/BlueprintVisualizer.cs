using System.Collections.Generic;
using UnityEngine;

public class BlueprintVisualizer : MonoBehaviour
{
    [Header("Blueprint Look")]
    [Tooltip("Материал синей чертёжной бумаги")]
    [SerializeField] private Material blueprintMaterial;

    [Tooltip("Объекты на этих слоях НЕ будут перекрашиваться (например, эффекты, 3D-текст)")]
    [SerializeField] private LayerMask ignoreLayers;

    [Header("Camera Background")]
    [SerializeField] private bool changeCameraBackground = true;
    [SerializeField] private Color backgroundColor = new Color(0.04f, 0.18f, 0.42f);

    // Оригинальные материалы всех перекрашенных рендереров
    private readonly Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();

    private bool isActive;

    private Camera cam;
    private CameraClearFlags savedClearFlags;
    private Color savedBackground;

    /// <summary>Включить режим чертежа: все объекты становятся синими.</summary>
    public void Enable(Camera camera)
    {
        if (isActive || blueprintMaterial == null) return;
        isActive = true;

#if UNITY_2023_1_OR_NEWER
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
#else
        Renderer[] renderers = FindObjectsOfType<Renderer>();
#endif

        foreach (Renderer r in renderers)
        {
            if (!IsValidRenderer(r)) continue;

            originalMaterials[r] = r.sharedMaterials;
            ApplyBlueprint(r);
        }

        if (changeCameraBackground && camera != null)
        {
            cam = camera;
            savedClearFlags = cam.clearFlags;
            savedBackground = cam.backgroundColor;

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
        }
    }

    /// <summary>Выключить режим чертежа: вернуть все оригинальные материалы.</summary>
    public void Disable()
    {
        if (!isActive) return;
        isActive = false;

        foreach (var pair in originalMaterials)
        {
            if (pair.Key == null) continue; // объект мог быть удалён
            pair.Key.sharedMaterials = pair.Value;
        }
        originalMaterials.Clear();

        if (cam != null)
        {
            cam.clearFlags = savedClearFlags;
            cam.backgroundColor = savedBackground;
            cam = null;
        }
    }

    /// <summary>
    /// exclude = true  -> вернуть объекту родные материалы (он "выделен")
    /// exclude = false -> снова сделать объект синим
    /// </summary>
    public void SetExcluded(GameObject root, bool exclude)
    {
        if (!isActive || root == null) return;

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
        {
            if (!originalMaterials.TryGetValue(r, out Material[] original)) continue;

            if (exclude)
                r.sharedMaterials = original;
            else
                ApplyBlueprint(r);
        }
    }

    private void ApplyBlueprint(Renderer r)
    {
        int count = originalMaterials[r].Length;
        Material[] blueprintMats = new Material[count];
        for (int i = 0; i < count; i++)
            blueprintMats[i] = blueprintMaterial;

        r.sharedMaterials = blueprintMats;
    }

    private bool IsValidRenderer(Renderer r)
    {
        // Красим только обычные меши (без частиц, линий, trail и т.д.)
        if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) return false;

        // Пропускаем игнорируемые слои
        if ((ignoreLayers.value & (1 << r.gameObject.layer)) != 0) return false;

        return true;
    }

    private void OnDisable()
    {
        // Подстраховка: если скрипт выключили в режиме чертежа
        Disable();
    }
}