using UnityEngine;

public class SelectedCounterVisual : MonoBehaviour
{
    [SerializeField] private BaseCounter baseCounter;

    [SerializeField] private GameObject[] visualGameObjectArray;

    private void Start()
    {
        if (Player.Instance == null)
        {
            Debug.LogError("SelectedCounterVisual requires an active Player in the scene.");
            return;
        }

        Player.Instance.OnSelectedCounterChanged += Player_OnSelectedCounterChanged;
        Hide();
    }

    private void OnDestroy()
    {
        if (Player.Instance != null)
        {
            Player.Instance.OnSelectedCounterChanged -= Player_OnSelectedCounterChanged;
        }
    }

    private void Player_OnSelectedCounterChanged(object sender, Player.OnSelectedCounterChangedEventArgs e)
    {
        if(e.selectedCounter == baseCounter)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    private void Show()
    {
        foreach (GameObject visualGameObject in visualGameObjectArray)
        {
            if (visualGameObject != null)
            {
                visualGameObject.SetActive(true);
            }
        }
    }
    private void Hide()
    {
        foreach (GameObject visualGameObject in visualGameObjectArray)
        {
            if (visualGameObject != null)
            {
                visualGameObject.SetActive(false);
            }
        }
    }
}
