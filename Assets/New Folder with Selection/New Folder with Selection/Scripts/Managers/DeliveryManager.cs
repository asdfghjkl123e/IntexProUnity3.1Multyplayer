using System;
using System.Collections.Generic;
using UnityEngine;

public class DeliveryManager : MonoBehaviour
{
    public static DeliveryManager Instance { get; private set; }

    public event EventHandler OnRecipeSpawned;
    public event EventHandler OnRecipeCompleted;
    public event EventHandler OnDeliverySuccess;
    public event EventHandler OnDeliveryFailed;

    [SerializeField] private RecipeListSO recipeListSO;

    private const float NoAvailableRecipeRetryTime = 0.25f;

    private readonly List<RecipeSO> waitingRecipeSOList = new List<RecipeSO>();
    private float spawnRecipeTime;
    [SerializeField] private float spawnRecipeTimerMax = 1.5f;
    [SerializeField] private int waitingRecipesMax = 5;

    private int succesfulRecipesAmount;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (KitchenGameManager.Instance != null)
        {
            KitchenGameManager.Instance.OnRoundStarted += KitchenGameManager_OnRoundStarted;
        }

        if (CounterUnlockManager.Instance != null)
        {
            CounterUnlockManager.Instance.OnUnlocksChanged += CounterUnlockManager_OnUnlocksChanged;
        }
    }

    private void Update()
    {
        if (KitchenGameManager.Instance == null || !KitchenGameManager.Instance.IsGamePlaying())
        {
            return;
        }

        spawnRecipeTime -= Time.deltaTime;

        if (spawnRecipeTime > 0f)
        {
            return;
        }

        if (waitingRecipeSOList.Count >= waitingRecipesMax || recipeListSO == null)
        {
            spawnRecipeTime = spawnRecipeTimerMax;
            return;
        }

        List<RecipeSO> availableRecipes = GetCurrentRecipePool();
        if (availableRecipes.Count == 0)
        {
            // No impossible recipe is ever inserted into the waiting list. Retry
            // quickly so a newly unlocked station can produce an order without
            // waiting for another long spawn cycle.
            spawnRecipeTime = NoAvailableRecipeRetryTime;
            return;
        }

        RecipeSO waitingRecipeSO = availableRecipes[
            UnityEngine.Random.Range(0, availableRecipes.Count)];
        if (CounterUnlockManager.Instance != null &&
            !CounterUnlockManager.Instance.IsRecipeAvailable(waitingRecipeSO))
        {
            // Keep the invariant even if the unlock state changes during this frame.
            spawnRecipeTime = NoAvailableRecipeRetryTime;
            return;
        }

        waitingRecipeSOList.Add(waitingRecipeSO);
        spawnRecipeTime = spawnRecipeTimerMax;
        OnRecipeSpawned?.Invoke(this, EventArgs.Empty);
    }

    public void DeliveryRecipe(PLateKitchenObject plateKitchenObject)
    {
        if (plateKitchenObject == null)
        {
            OnDeliveryFailed?.Invoke(this, EventArgs.Empty);
            return;
        }

        for (int i = 0; i < waitingRecipeSOList.Count; i++)
        {
            RecipeSO waitingRecipeSO = waitingRecipeSOList[i];

            if (waitingRecipeSO.kitchenObjectSOList.Count == plateKitchenObject.GetKitchenObjectSOList().Count)
            {
                bool plateContentsMathesRecipe = true;
                foreach (KitchenObjectSO recipeKitchenObjectSO in waitingRecipeSO.kitchenObjectSOList)
                {
                    bool ingredientFound = false;
                    foreach (KitchenObjectSO plateKitchenObjectSO in plateKitchenObject.GetKitchenObjectSOList())
                    {
                        if (plateKitchenObjectSO == recipeKitchenObjectSO)
                        {
                            ingredientFound = true;
                            break;
                        }
                    }
                    if (!ingredientFound)
                    {
                        plateContentsMathesRecipe = false;
                        break;
                    }
                }

                if (plateContentsMathesRecipe)
                {
                    waitingRecipeSOList.RemoveAt(i);
                    OnRecipeCompleted?.Invoke(this, EventArgs.Empty);
                    OnDeliverySuccess?.Invoke(this, EventArgs.Empty);
                    succesfulRecipesAmount++;
                    return;
                }
            }
        }

        OnDeliveryFailed?.Invoke(this, EventArgs.Empty);
    }

    public List<RecipeSO> GetWaitingRecipeSOList()
    {
        return waitingRecipeSOList;
    }

    public int GetSuccessfulRecipeAmount()
    {
        return succesfulRecipesAmount;
    }

    private List<RecipeSO> GetCurrentRecipePool()
    {
        // In the progression scene there is no safe fallback to the complete
        // recipe list: without the unlock service an impossible order could leak
        // into the waiting list. Return an empty pool until the capability graph
        // is ready, then select only from the filtered ScriptableObject recipes.
        if (CounterUnlockManager.Instance == null)
        {
            return new List<RecipeSO>();
        }

        return CounterUnlockManager.Instance.GetAvailableRecipes(recipeListSO);
    }

    private void KitchenGameManager_OnRoundStarted(object sender, EventArgs e)
    {
        // Pick up the newly unlocked recipe pool immediately in the new round.
        spawnRecipeTime = 0f;
    }

    private void CounterUnlockManager_OnUnlocksChanged(object sender, EventArgs e)
    {
        spawnRecipeTime = 0f;
    }

    private void OnDestroy()
    {
        if (KitchenGameManager.Instance != null)
        {
            KitchenGameManager.Instance.OnRoundStarted -= KitchenGameManager_OnRoundStarted;
        }

        if (CounterUnlockManager.Instance != null)
        {
            CounterUnlockManager.Instance.OnUnlocksChanged -= CounterUnlockManager_OnUnlocksChanged;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
