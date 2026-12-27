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

    private readonly List<RecipeSO> waitingRecipeSOList = new List<RecipeSO>();
    private float spawnRecipeTime;
    private float spawnRecipeTimerMax = 4f;
    private int waitingRecipesMax = 5;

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

        if (spawnRecipeTime < 0f)
        {
            spawnRecipeTime = spawnRecipeTimerMax;
            if (waitingRecipeSOList.Count >= waitingRecipesMax || recipeListSO == null)
            {
                return;
            }

            List<RecipeSO> availableRecipes = GetCurrentRecipePool();
            if (availableRecipes.Count == 0)
            {
                // The first loadout intentionally has no cutting/stove station,
                // so it is valid for the first round to have no orders yet.
                return;
            }

            RecipeSO waitingRecipeSO = availableRecipes[
                UnityEngine.Random.Range(0, availableRecipes.Count)];
            waitingRecipeSOList.Add(waitingRecipeSO);
            OnRecipeSpawned?.Invoke(this, EventArgs.Empty);
        }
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
        if (CounterUnlockManager.Instance == null)
        {
            return recipeListSO == null || recipeListSO.recipeSOList == null
                ? new List<RecipeSO>()
                : new List<RecipeSO>(recipeListSO.recipeSOList);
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
