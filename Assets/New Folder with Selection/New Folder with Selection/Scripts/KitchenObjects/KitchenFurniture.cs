using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KitchenFurniture : MonoBehaviour
{
    private Collider furnitureCollider;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private void Awake()
    {
        furnitureCollider = GetComponent<Collider>();
    }

    // Запоминаем позицию на случай отмены действия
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
        {
            furnitureCollider.enabled = !isSelected;
        }
    }

    public void Rotate(float angle)
    {
        transform.Rotate(Vector3.up, angle, Space.World);
    }
}