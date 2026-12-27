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

    [Header("UI (Опционально)")]
    [Tooltip("Панель с подсказками или кнопкой выхода")]
    [SerializeField] private GameObject editModeUIPanel;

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

        // Запоминаем исходное положение камеры
        defaultCamPos = targetCamera.transform.position;
        defaultCamRot = targetCamera.transform.rotation;

        if (editModeUIPanel != null)
            editModeUIPanel.SetActive(false);

        if (KitchenGameManager.Instance != null)
        {
            KitchenGameManager.Instance.OnRoundEnded += KitchenGameManager_OnRoundEnded;
        }
    }

    private void Update()
    {
        if (!isEditMode) return;

        HandleInput();
        HandleDragging();
    }

    /// <summary>
    /// Этот метод нужно повесить на OnClick кнопки в Canvas
    /// </summary>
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

        // Анимация перемещения камеры
        if (camCoroutine != null) StopCoroutine(camCoroutine);

        Vector3 targetPos = isEditMode ? editCamPosition : defaultCamPos;
        Quaternion targetRot = isEditMode ? Quaternion.Euler(editCamRotation) : defaultCamRot;

        camCoroutine = StartCoroutine(MoveCameraSmoothly(targetPos, targetRot));
    }

    private void HandleInput()
    {
        if (Mouse.current == null)
        {
            return;
        }

        // Клик ЛКМ: поднять или поставить объект
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (currentSelectedObject == null)
            {
                TrySelectObject();
            }
            else
            {
                DeselectObject(cancel: false); // Размещаем на новом месте
            }
        }

        // Клик ПКМ: отменить перемещение
        if (Mouse.current.rightButton.wasPressedThisFrame && currentSelectedObject != null)
        {
            DeselectObject(cancel: true);
        }

        // Клавиша 'R': повернуть объект на 90 градусов
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && currentSelectedObject != null)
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

            // Привязка к сетке (Snapping)
            if (gridSize > 0)
            {
                targetPos.x = Mathf.Round(targetPos.x / gridSize) * gridSize;
                targetPos.z = Mathf.Round(targetPos.z / gridSize) * gridSize;
            }

            // Фиксируем высоту Y (чтобы тумбочка не проваливалась под пол)
            targetPos.y = currentSelectedObject.transform.position.y;

            currentSelectedObject.transform.position = targetPos;
        }
    }

    private void DeselectObject(bool cancel)
    {
        if (currentSelectedObject == null) return;

        if (cancel)
        {
            currentSelectedObject.RestoreInitialState();
        }

        currentSelectedObject.SetSelected(false);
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

    private void KitchenGameManager_OnRoundEnded(object sender, System.EventArgs e)
    {
        if (!isEditMode)
        {
            return;
        }

        SetEditMode(false);
        if (camCoroutine != null)
        {
            StopCoroutine(camCoroutine);
            camCoroutine = null;
        }

        // The shop freezes time. Finish returning the camera before the freeze
        // so the next round starts from the normal gameplay view.
        if (targetCamera != null)
        {
            targetCamera.transform.position = defaultCamPos;
            targetCamera.transform.rotation = defaultCamRot;
        }
    }

    private void OnDestroy()
    {
        if (KitchenGameManager.Instance != null)
        {
            KitchenGameManager.Instance.OnRoundEnded -= KitchenGameManager_OnRoundEnded;
        }
    }
}