using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KitchenFurniture : MonoBehaviour
{
    [Header("Outline")]
    [Tooltip("Толщина белой рамки (мировые единицы)")]
    [SerializeField] private float outlineWidth = 0.08f;
    [Tooltip("Насколько рамка выступает за границы тумбочки")]
    [SerializeField] private float outlinePadding = 0.05f;
    [Tooltip("Подъём рамки над верхом тумбочки (чтобы не мерцала)")]
    [SerializeField] private float outlineHeightOffset = 0.03f;

    private Collider furnitureCollider;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private LineRenderer outlineLine;
    private readonly List<Renderer> meshRenderers = new List<Renderer>();
    private bool outlineVisible;

    private void Awake()
    {
        furnitureCollider = GetComponent<Collider>();
    }

    public void SaveInitialState()
    {
        originalPosition = transform.position;
        originalRotation = transform.rotation;
    }

    public void RestoreInitialState()
    {
        transform.position = originalPosition;
        transform.rotation = originalRotation;
    }

    // Выключаем коллайдер во время перетаскивания,
    // чтобы луч (Raycast) проходил сквозь объект и падал ровно на пол
    public void SetSelected(bool isSelected)
    {
        if (furnitureCollider != null)
            furnitureCollider.enabled = !isSelected;
    }

    public void Rotate(float angle)
    {
        transform.Rotate(Vector3.up, angle, Space.World);
    }

    // ---------------- OUTLINE ----------------

    /// <summary>Показать / скрыть белую рамку вокруг тумбочки.</summary>
    public void SetOutline(bool visible, Material outlineMaterial)
    {
        outlineVisible = visible;

        if (visible && outlineLine == null)
        {
            if (outlineMaterial == null) return;
            BuildOutline(outlineMaterial);
        }

        if (outlineLine != null)
        {
            outlineLine.enabled = visible;
            if (visible) UpdateOutline();
        }
    }

    private void BuildOutline(Material outlineMaterial)
    {
        // Запоминаем рендереры самой тумбочки (до создания линии)
        meshRenderers.Clear();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
                meshRenderers.Add(r);
        }

        GameObject go = new GameObject("~Outline");
        go.transform.SetParent(transform, false);

        outlineLine = go.AddComponent<LineRenderer>();
        outlineLine.useWorldSpace = true;
        outlineLine.loop = true;
        outlineLine.positionCount = 4;
        outlineLine.widthMultiplier = outlineWidth;
        outlineLine.numCornerVertices = 0;
        outlineLine.numCapVertices = 0;
        outlineLine.sharedMaterial = outlineMaterial;
        outlineLine.startColor = Color.white;
        outlineLine.endColor = Color.white;
        outlineLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        outlineLine.receiveShadows = false;
    }

    private void LateUpdate()
    {
        // Рамка следует за тумбочкой, пока видна
        if (outlineVisible && outlineLine != null)
            UpdateOutline();
    }

    private void UpdateOutline()
    {
        bool hasBounds = false;
        Bounds bounds = new Bounds();

        foreach (Renderer r in meshRenderers)
        {
            if (r == null || !r.enabled) continue;

            if (!hasBounds)
            {
                bounds = r.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        if (!hasBounds) return;

        Vector3 min = bounds.min - new Vector3(outlinePadding, 0f, outlinePadding);
        Vector3 max = bounds.max + new Vector3(outlinePadding, 0f, outlinePadding);
        float y = bounds.max.y + outlineHeightOffset;

        outlineLine.SetPosition(0, new Vector3(min.x, y, min.z));
        outlineLine.SetPosition(1, new Vector3(min.x, y, max.z));
        outlineLine.SetPosition(2, new Vector3(max.x, y, max.z));
        outlineLine.SetPosition(3, new Vector3(max.x, y, min.z));
    }
}