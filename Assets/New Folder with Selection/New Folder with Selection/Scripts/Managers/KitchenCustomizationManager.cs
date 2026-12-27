using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class KitchenCustomizationManager : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("Ссылка на главную камеру")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Vector3 editCamPosition = new Vector3(0f, 30f, -30f);
    [SerializeField] private Vector3 editCamRotation = new Vector3(90f, 0f, 0f);
    [SerializeField] private float camTransitionSpeed = 4f;

    [Header("Layer Masks")]
    [Tooltip("Слой пола, по которому будем двигать мебель")]
    [SerializeField] private LayerMask floorLayer;
    [Tooltip("Слой мебели")]
    [SerializeField] private LayerMask furnitureLayer;

    [Header("Grid & Snapping")]
    [Tooltip("Размер шага сетки (0 - плавное движение, 1 - шаг в 1 метр)")]
    [SerializeField] private float gridSize = 1.0f;

    [Header("Blueprint")] // NEW
    [SerializeField] private BlueprintVisualizer blueprintVisualizer; // NEW

    [Header("UI (Опционально)")]
    [Tooltip("Панель с подсказками или кнопкой выхода")]
    [SerializeField] private GameObject editModeUIPanel;

    [Header("Outline")]
    [Tooltip("Материал с шейдером Custom/FurnitureOutline")]
    [SerializeField] private Material outlineMaterial;

    private bool isEditMode = false;
    private Vector3 defaultCamPos;
    private Quaternion defaultCamRot;
    private Coroutine camCoroutine;
    private BlueprintModeVisual blueprintModeVisual;

    private KitchenFurniture currentSelectedObject;

    private void Awake()
    {
        blueprintModeVisual = gameObject.GetComponent<BlueprintModeVisual>();
        if (blueprintModeVisual == null)
        {
            blueprintModeVisual = gameObject.AddComponent<BlueprintModeVisual>();
        }
    }

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        defaultCamPos = targetCamera.transform.position;
        defaultCamRot = targetCamera.transform.rotation;

        if (editModeUIPanel != null)
            editModeUIPanel.SetActive(false);
    }

    private void Update()
    {
        if (!isEditMode) return;

        HandleInput();
        HandleDragging();
    }

    public void ToggleEditMode()
    {
        SetEditMode(!isEditMode);
    }

    public void SetEditMode(bool enable)
    {
        isEditMode = enable;

        if (blueprintModeVisual != null)
        {
            blueprintModeVisual.SetBlueprintMode(isEditMode);
        }

        if (editModeUIPanel != null)
            editModeUIPanel.SetActive(isEditMode);

        // Если выходим из режима с объектом в руках — ставим его на место
        if (!isEditMode && currentSelectedObject != null)
        {
            DeselectObject(cancel: true);
        }

        // включаем / выключаем эффект чертежа
        if (blueprintVisualizer != null)
        {
            if (isEditMode) blueprintVisualizer.Enable(targetCamera);
            else blueprintVisualizer.Disable();
        }

        // NEW: белый контур у всей мебели
        SetFurnitureOutlines(isEditMode);

        if (camCoroutine != null) StopCoroutine(camCoroutine);

        Vector3 targetPos = isEditMode ? editCamPosition : defaultCamPos;
        Quaternion targetRot = isEditMode ? Quaternion.Euler(editCamRotation) : defaultCamRot;

        camCoroutine = StartCoroutine(MoveCameraSmoothly(targetPos, targetRot));
    }

    private void HandleInput()
    {
<<<<<<< HEAD
        if (Input.GetMouseButtonDown(0))
=======
        if (Mouse.current == null)
        {
            return;
        }

        // Клик ЛКМ: поднять или поставить объект
        if (Mouse.current.leftButton.wasPressedThisFrame)
>>>>>>> d0296a0cfc15054bfe5e9091e6ac43d506d091c2
        {
            if (currentSelectedObject == null)
                TrySelectObject();
            else
                DeselectObject(cancel: false);
        }

<<<<<<< HEADgit 
        if (Input.GetMouseButtonDown(1) && currentSelectedObject != null)
=======
        // Клик ПКМ: отменить перемещение
        if (Mouse.current.rightButton.wasPressedThisFrame && currentSelectedObject != null)
>>>>>>> d0296a0cfc15054bfe5e9091e6ac43d506d091c2
        {
            DeselectObject(cancel: true);
        }

<<<<<<< HEAD
        if (Input.GetKeyDown(KeyCode.R) && currentSelectedObject != null)
=======
        // Клавиша 'R': повернуть объект на 90 градусов
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && currentSelectedObject != null)
>>>>>>> d0296a0cfc15054bfe5e9091e6ac43d506d091c2
        {
            currentSelectedObject.Rotate(90f);
        }
    }

    private void TrySelectObject()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Ray ray = targetCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 200f, furnitureLayer))
        {
            KitchenFurniture furniture = hit.collider.GetComponentInParent<KitchenFurniture>();
            if (furniture != null)
            {
                currentSelectedObject = furniture;
                currentSelectedObject.SaveInitialState();
                currentSelectedObject.SetSelected(true);

                // NEW: возвращаем выбранному объекту родные материалы
                if (blueprintVisualizer != null)
                    blueprintVisualizer.SetExcluded(currentSelectedObject.gameObject, true);
            }
        }
    }

    private void HandleDragging()
    {
        if (currentSelectedObject == null) return;

        if (Mouse.current == null)
        {
            return;
        }

        Ray ray = targetCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 200f, floorLayer))
        {
            Vector3 targetPos = hit.point;

            if (gridSize > 0)
            {
                targetPos.x = Mathf.Round(targetPos.x / gridSize) * gridSize;
                targetPos.z = Mathf.Round(targetPos.z / gridSize) * gridSize;
            }

            targetPos.y = currentSelectedObject.transform.position.y;

            currentSelectedObject.transform.position = targetPos;
        }
    }

    private void DeselectObject(bool cancel)
    {
        if (currentSelectedObject == null) return;

        if (cancel)
            currentSelectedObject.RestoreInitialState();

        currentSelectedObject.SetSelected(false);

        // NEW: поставили объект — он снова становится "чертежом"
        if (blueprintVisualizer != null)
            blueprintVisualizer.SetExcluded(currentSelectedObject.gameObject, false);

        currentSelectedObject = null;
    }

    private IEnumerator MoveCameraSmoothly(Vector3 targetPos, Quaternion targetRot)
    {
        while (Vector3.Distance(targetCamera.transform.position, targetPos) > 0.05f ||
               Quaternion.Angle(targetCamera.transform.rotation, targetRot) > 0.5f)
        {
            targetCamera.transform.position = Vector3.Lerp(targetCamera.transform.position, targetPos, Time.deltaTime * camTransitionSpeed);
            targetCamera.transform.rotation = Quaternion.Lerp(targetCamera.transform.rotation, targetRot, Time.deltaTime * camTransitionSpeed);
            yield return null;
        }

        targetCamera.transform.position = targetPos;
        targetCamera.transform.rotation = targetRot;
    }

    private void SetFurnitureOutlines(bool visible)
    {
        if (outlineMaterial == null) return;

#if UNITY_2023_1_OR_NEWER
        KitchenFurniture[] allFurniture = FindObjectsByType<KitchenFurniture>(FindObjectsSortMode.None);
#else
    KitchenFurniture[] allFurniture = FindObjectsOfType<KitchenFurniture>();
#endif

        foreach (KitchenFurniture furniture in allFurniture)
            furniture.SetOutline(visible, outlineMaterial);
    }
}