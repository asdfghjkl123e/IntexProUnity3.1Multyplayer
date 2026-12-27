using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws a thin white wireframe around a piece of kitchen furniture.
/// The wireframe is created at runtime and does not alter the furniture prefab.
/// </summary>
public sealed class BlueprintOutline : MonoBehaviour
{
    private const float BoundsPadding = 0.025f;
    private const float LineWidth = 0.018f;

    private static Material sharedMaterial;

    private Renderer[] sourceRenderers;
    private Collider[] sourceColliders;
    private GameObject outlineRoot;
    private LineRenderer[] edgeLines;
    private bool isVisible;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void SetVisible(bool visible)
    {
        EnsureInitialized();
        isVisible = visible;

        if (visible)
        {
            RefreshBounds();
        }

        if (edgeLines == null)
        {
            return;
        }

        foreach (LineRenderer edgeLine in edgeLines)
        {
            if (edgeLine != null)
            {
                edgeLine.enabled = visible;
            }
        }
    }

    private void LateUpdate()
    {
        if (isVisible)
        {
            RefreshBounds();
        }
    }

    private void EnsureInitialized()
    {
        if (edgeLines != null)
        {
            return;
        }

        // Cache the original geometry before creating the outline renderers.
        sourceRenderers = GetComponentsInChildren<Renderer>(true);
        sourceColliders = GetComponentsInChildren<Collider>(true);

        outlineRoot = new GameObject("Blueprint Outline");
        outlineRoot.transform.SetParent(transform, false);

        edgeLines = new LineRenderer[12];
        for (int i = 0; i < edgeLines.Length; i++)
        {
            GameObject edgeObject = new GameObject($"Edge {i}");
            edgeObject.transform.SetParent(outlineRoot.transform, false);

            LineRenderer edgeLine = edgeObject.AddComponent<LineRenderer>();
            edgeLine.useWorldSpace = false;
            edgeLine.positionCount = 2;
            edgeLine.widthMultiplier = LineWidth;
            edgeLine.startWidth = LineWidth;
            edgeLine.endWidth = LineWidth;
            edgeLine.startColor = Color.white;
            edgeLine.endColor = Color.white;
            edgeLine.alignment = LineAlignment.View;
            edgeLine.numCapVertices = 1;
            edgeLine.shadowCastingMode = ShadowCastingMode.Off;
            edgeLine.receiveShadows = false;
            edgeLine.lightProbeUsage = LightProbeUsage.Off;
            edgeLine.reflectionProbeUsage = ReflectionProbeUsage.Off;
            edgeLine.material = GetSharedMaterial();
            edgeLine.sortingOrder = 100;
            edgeLine.enabled = false;
            edgeLines[i] = edgeLine;
        }
    }

    private void RefreshBounds()
    {
        if (!TryGetLocalBounds(out Bounds localBounds))
        {
            return;
        }

        localBounds.Expand(BoundsPadding);

        Vector3 min = localBounds.min;
        Vector3 max = localBounds.max;

        Vector3 bottomFrontLeft = new Vector3(min.x, min.y, min.z);
        Vector3 bottomFrontRight = new Vector3(max.x, min.y, min.z);
        Vector3 bottomBackRight = new Vector3(max.x, min.y, max.z);
        Vector3 bottomBackLeft = new Vector3(min.x, min.y, max.z);
        Vector3 topFrontLeft = new Vector3(min.x, max.y, min.z);
        Vector3 topFrontRight = new Vector3(max.x, max.y, min.z);
        Vector3 topBackRight = new Vector3(max.x, max.y, max.z);
        Vector3 topBackLeft = new Vector3(min.x, max.y, max.z);

        SetEdge(0, bottomFrontLeft, bottomFrontRight);
        SetEdge(1, bottomFrontRight, bottomBackRight);
        SetEdge(2, bottomBackRight, bottomBackLeft);
        SetEdge(3, bottomBackLeft, bottomFrontLeft);
        SetEdge(4, topFrontLeft, topFrontRight);
        SetEdge(5, topFrontRight, topBackRight);
        SetEdge(6, topBackRight, topBackLeft);
        SetEdge(7, topBackLeft, topFrontLeft);
        SetEdge(8, bottomFrontLeft, topFrontLeft);
        SetEdge(9, bottomFrontRight, topFrontRight);
        SetEdge(10, bottomBackRight, topBackRight);
        SetEdge(11, bottomBackLeft, topBackLeft);
    }

    private bool TryGetLocalBounds(out Bounds localBounds)
    {
        bool hasBounds = false;
        localBounds = default;

        // Counter colliders give a much cleaner outline than decorative meshes.
        foreach (Collider sourceCollider in sourceColliders)
        {
            if (sourceCollider == null)
            {
                continue;
            }

            EncapsulateWorldBounds(sourceCollider.bounds, ref localBounds, ref hasBounds);
        }

        if (hasBounds)
        {
            return true;
        }

        foreach (Renderer sourceRenderer in sourceRenderers)
        {
            if (sourceRenderer == null)
            {
                continue;
            }

            EncapsulateWorldBounds(sourceRenderer.bounds, ref localBounds, ref hasBounds);
        }

        return hasBounds;
    }

    private void EncapsulateWorldBounds(Bounds worldBounds, ref Bounds localBounds, ref bool hasBounds)
    {
        Vector3 min = worldBounds.min;
        Vector3 max = worldBounds.max;

        EncapsulatePoint(new Vector3(min.x, min.y, min.z), ref localBounds, ref hasBounds);
        EncapsulatePoint(new Vector3(min.x, min.y, max.z), ref localBounds, ref hasBounds);
        EncapsulatePoint(new Vector3(min.x, max.y, min.z), ref localBounds, ref hasBounds);
        EncapsulatePoint(new Vector3(min.x, max.y, max.z), ref localBounds, ref hasBounds);
        EncapsulatePoint(new Vector3(max.x, min.y, min.z), ref localBounds, ref hasBounds);
        EncapsulatePoint(new Vector3(max.x, min.y, max.z), ref localBounds, ref hasBounds);
        EncapsulatePoint(new Vector3(max.x, max.y, min.z), ref localBounds, ref hasBounds);
        EncapsulatePoint(new Vector3(max.x, max.y, max.z), ref localBounds, ref hasBounds);
    }

    private void EncapsulatePoint(Vector3 worldPoint, ref Bounds localBounds, ref bool hasBounds)
    {
        Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
        if (!hasBounds)
        {
            localBounds = new Bounds(localPoint, Vector3.zero);
            hasBounds = true;
        }
        else
        {
            localBounds.Encapsulate(localPoint);
        }
    }

    private void SetEdge(int index, Vector3 start, Vector3 end)
    {
        if (edgeLines[index] == null)
        {
            return;
        }

        edgeLines[index].SetPosition(0, start);
        edgeLines[index].SetPosition(1, end);
    }

    private static Material GetSharedMaterial()
    {
        if (sharedMaterial != null)
        {
            return sharedMaterial;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            Debug.LogError("BlueprintOutline could not find an unlit shader.");
            return null;
        }

        sharedMaterial = new Material(shader)
        {
            name = "Runtime Blueprint Outline",
            hideFlags = HideFlags.HideAndDontSave,
            renderQueue = 3000,
        };

        if (sharedMaterial.HasProperty("_BaseColor"))
        {
            sharedMaterial.SetColor("_BaseColor", Color.white);
        }
        if (sharedMaterial.HasProperty("_Color"))
        {
            sharedMaterial.SetColor("_Color", Color.white);
        }
        if (sharedMaterial.HasProperty("_ZTest"))
        {
            sharedMaterial.SetFloat("_ZTest", (float)CompareFunction.Always);
        }
        if (sharedMaterial.HasProperty("_Cull"))
        {
            sharedMaterial.SetFloat("_Cull", (float)CullMode.Off);
        }

        return sharedMaterial;
    }

    private void OnDestroy()
    {
        if (outlineRoot != null)
        {
            Destroy(outlineRoot);
        }
    }
}
