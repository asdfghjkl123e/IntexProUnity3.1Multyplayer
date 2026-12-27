using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime progression scaffold for kitchen stations.
/// It discovers the counters already placed in Game.unity, keeps the first-round
/// loadout small, and exposes purchases/events for the future save system.
/// </summary>
public sealed class CounterUnlockManager : MonoBehaviour
{
    public static CounterUnlockManager Instance { get; private set; }

    public event EventHandler OnUnlocksChanged;
    public event EventHandler<CounterUnlockedEventArgs> OnCounterUnlocked;

    private readonly List<CounterStationRecord> stations = new List<CounterStationRecord>();

    private sealed class CounterStationRecord
    {
        public BaseCounter counter;
        public CounterStationKind kind;
        public KitchenObjectSO ingredient;
        public string stationId;
        public string displayName;
        public int price;
        public bool unlocked;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        BuildStationCatalog();
        ApplyFirstRoundLoadout();
    }

    public IReadOnlyList<CounterPurchaseOption> GetAvailablePurchases()
    {
        List<CounterPurchaseOption> result = new List<CounterPurchaseOption>();

        foreach (CounterStationRecord station in stations)
        {
            if (station.unlocked || station.kind == CounterStationKind.Plates || station.kind == CounterStationKind.Delivery)
            {
                continue;
            }

            result.Add(new CounterPurchaseOption(
                station.stationId,
                station.displayName,
                station.price,
                station.kind));
        }

        return result;
    }

    public bool TryPurchase(string stationId)
    {
        if (string.IsNullOrEmpty(stationId) ||
            KitchenGameManager.Instance == null ||
            !KitchenGameManager.Instance.IsRoundShop())
        {
            return false;
        }

        CounterStationRecord station = FindStation(stationId);
        if (station == null || station.unlocked || KitchenEconomyManager.Instance == null)
        {
            return false;
        }

        if (!KitchenEconomyManager.Instance.TrySpend(station.price))
        {
            return false;
        }

        station.unlocked = true;
        station.counter.gameObject.SetActive(true);

        CounterPurchaseOption purchase = new CounterPurchaseOption(
            station.stationId,
            station.displayName,
            station.price,
            station.kind);

        OnCounterUnlocked?.Invoke(this, new CounterUnlockedEventArgs(purchase));
        OnUnlocksChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool HasUnlocked(CounterStationKind kind)
    {
        foreach (CounterStationRecord station in stations)
        {
            if (station.unlocked && station.kind == kind)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsRecipeAvailable(RecipeSO recipeSO)
    {
        if (recipeSO == null ||
            !HasUnlocked(CounterStationKind.Plates) ||
            !HasUnlocked(CounterStationKind.Delivery) ||
            !HasUnlocked(CounterStationKind.Clear))
        {
            return false;
        }

        BuildProductionCatalog(
            out HashSet<KitchenObjectSO> rawIngredients,
            out List<CuttingRecipeSO> cuttingRecipes,
            out List<FryingRecipeSO> fryingRecipes,
            out List<BurningRecipeSO> burningRecipes);

        if (recipeSO.kitchenObjectSOList == null || recipeSO.kitchenObjectSOList.Count == 0)
        {
            return false;
        }

        foreach (KitchenObjectSO ingredient in recipeSO.kitchenObjectSOList)
        {
            if (!CanProduceIngredient(
                    ingredient,
                    rawIngredients,
                    cuttingRecipes,
                    fryingRecipes,
                    burningRecipes,
                    new HashSet<KitchenObjectSO>()))
            {
                return false;
            }
        }

        return true;
    }

    public List<RecipeSO> GetAvailableRecipes(RecipeListSO recipeListSO)
    {
        List<RecipeSO> result = new List<RecipeSO>();
        if (recipeListSO == null || recipeListSO.recipeSOList == null)
        {
            return result;
        }

        foreach (RecipeSO recipeSO in recipeListSO.recipeSOList)
        {
            if (IsRecipeAvailable(recipeSO))
            {
                result.Add(recipeSO);
            }
        }

        return result;
    }

    private void BuildStationCatalog()
    {
        stations.Clear();

        BaseCounter[] counters = FindObjectsByType<BaseCounter>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        Array.Sort(counters, CompareCounters);

        foreach (BaseCounter counter in counters)
        {
            if (counter == null)
            {
                continue;
            }

            CounterStationKind kind;
            KitchenObjectSO ingredient = null;
            if (!TryGetStationKind(counter, out kind, out ingredient))
            {
                continue;
            }

            Vector3 position = counter.transform.position;
            string ingredientKey = ingredient == null ? string.Empty : GetIngredientName(ingredient);
            string stationId = string.Format(
                "{0}:{1}:{2:0.###}:{3:0.###}",
                kind,
                ingredientKey,
                position.x,
                position.z);

            stations.Add(new CounterStationRecord
            {
                counter = counter,
                kind = kind,
                ingredient = ingredient,
                stationId = stationId,
                displayName = BuildDisplayName(counter, kind, ingredient),
                price = GetDefaultPrice(kind),
                unlocked = false,
            });
        }
    }

    private void ApplyFirstRoundLoadout()
    {
        foreach (CounterStationRecord station in stations)
        {
            station.unlocked = false;
            station.counter.gameObject.SetActive(false);
        }

        UnlockFirstStation(CounterStationKind.Plates);
        UnlockFirstStation(CounterStationKind.Delivery);
        UnlockFirstStation(CounterStationKind.Clear);
        UnlockFirstStation(CounterStationKind.Trash);
        UnlockFirstIngredientContainer("Tomato");
        UnlockFirstIngredientContainer("Cabbage");

        foreach (CounterStationRecord station in stations)
        {
            station.counter.gameObject.SetActive(station.unlocked);
        }
    }

    private void UnlockFirstStation(CounterStationKind kind)
    {
        foreach (CounterStationRecord station in stations)
        {
            if (station.kind == kind)
            {
                station.unlocked = true;
                return;
            }
        }
    }

    private void UnlockFirstIngredientContainer(string ingredientName)
    {
        foreach (CounterStationRecord station in stations)
        {
            if (station.kind == CounterStationKind.IngredientContainer &&
                string.Equals(GetIngredientName(station.ingredient), ingredientName, StringComparison.OrdinalIgnoreCase))
            {
                station.unlocked = true;
                return;
            }
        }
    }

    private void BuildProductionCatalog(
        out HashSet<KitchenObjectSO> rawIngredients,
        out List<CuttingRecipeSO> cuttingRecipes,
        out List<FryingRecipeSO> fryingRecipes,
        out List<BurningRecipeSO> burningRecipes)
    {
        rawIngredients = new HashSet<KitchenObjectSO>();
        cuttingRecipes = new List<CuttingRecipeSO>();
        fryingRecipes = new List<FryingRecipeSO>();
        burningRecipes = new List<BurningRecipeSO>();

        foreach (CounterStationRecord station in stations)
        {
            if (!station.unlocked)
            {
                continue;
            }

            if (station.kind == CounterStationKind.IngredientContainer && station.ingredient != null)
            {
                rawIngredients.Add(station.ingredient);
            }
            else if (station.kind == CounterStationKind.Cutting)
            {
                CuttingCounter cuttingCounter = station.counter as CuttingCounter;
                if (cuttingCounter != null && cuttingCounter.GetCuttingRecipeSOArray() != null)
                {
                    cuttingRecipes.AddRange(cuttingCounter.GetCuttingRecipeSOArray());
                }
            }
            else if (station.kind == CounterStationKind.Stove)
            {
                StowCounter stoveCounter = station.counter as StowCounter;
                if (stoveCounter != null)
                {
                    if (stoveCounter.GetFryingRecipeSOArray() != null)
                    {
                        fryingRecipes.AddRange(stoveCounter.GetFryingRecipeSOArray());
                    }
                    if (stoveCounter.GetBurningRecipeSOArray() != null)
                    {
                        burningRecipes.AddRange(stoveCounter.GetBurningRecipeSOArray());
                    }
                }
            }
        }
    }

    private bool CanProduceIngredient(
        KitchenObjectSO target,
        HashSet<KitchenObjectSO> rawIngredients,
        List<CuttingRecipeSO> cuttingRecipes,
        List<FryingRecipeSO> fryingRecipes,
        List<BurningRecipeSO> burningRecipes,
        HashSet<KitchenObjectSO> visiting)
    {
        if (target == null)
        {
            return false;
        }

        if (rawIngredients.Contains(target))
        {
            return true;
        }

        if (!visiting.Add(target))
        {
            return false;
        }

        foreach (CuttingRecipeSO recipe in cuttingRecipes)
        {
            if (recipe != null && recipe.output == target && CanProduceIngredient(
                    recipe.input,
                    rawIngredients,
                    cuttingRecipes,
                    fryingRecipes,
                    burningRecipes,
                    visiting))
            {
                visiting.Remove(target);
                return true;
            }
        }

        foreach (FryingRecipeSO recipe in fryingRecipes)
        {
            if (recipe != null && recipe.output == target && CanProduceIngredient(
                    recipe.input,
                    rawIngredients,
                    cuttingRecipes,
                    fryingRecipes,
                    burningRecipes,
                    visiting))
            {
                visiting.Remove(target);
                return true;
            }
        }

        foreach (BurningRecipeSO recipe in burningRecipes)
        {
            if (recipe != null && recipe.output == target && CanProduceIngredient(
                    recipe.input,
                    rawIngredients,
                    cuttingRecipes,
                    fryingRecipes,
                    burningRecipes,
                    visiting))
            {
                visiting.Remove(target);
                return true;
            }
        }

        visiting.Remove(target);
        return false;
    }

    private CounterStationRecord FindStation(string stationId)
    {
        foreach (CounterStationRecord station in stations)
        {
            if (station.stationId == stationId)
            {
                return station;
            }
        }

        return null;
    }

    private static bool TryGetStationKind(
        BaseCounter counter,
        out CounterStationKind kind,
        out KitchenObjectSO ingredient)
    {
        ingredient = null;

        if (counter is PlatesCounter)
        {
            kind = CounterStationKind.Plates;
            return true;
        }
        if (counter is DeliveryCounter)
        {
            kind = CounterStationKind.Delivery;
            return true;
        }
        if (counter is ContainerCounter)
        {
            kind = CounterStationKind.IngredientContainer;
            ingredient = ((ContainerCounter)counter).GetKitchenObjectSO();
            return true;
        }
        if (counter is CuttingCounter)
        {
            kind = CounterStationKind.Cutting;
            return true;
        }
        if (counter is StowCounter)
        {
            kind = CounterStationKind.Stove;
            return true;
        }
        if (counter is TrashCounter)
        {
            kind = CounterStationKind.Trash;
            return true;
        }
        if (counter is ClearCounter)
        {
            kind = CounterStationKind.Clear;
            return true;
        }

        kind = CounterStationKind.Clear;
        return false;
    }

    private static int CompareCounters(BaseCounter left, BaseCounter right)
    {
        int nameComparison = string.Compare(left.name, right.name, StringComparison.Ordinal);
        if (nameComparison != 0)
        {
            return nameComparison;
        }

        int xComparison = left.transform.position.x.CompareTo(right.transform.position.x);
        if (xComparison != 0)
        {
            return xComparison;
        }

        return left.transform.position.z.CompareTo(right.transform.position.z);
    }

    private static int GetDefaultPrice(CounterStationKind kind)
    {
        switch (kind)
        {
            case CounterStationKind.Clear:
                return 50;
            case CounterStationKind.IngredientContainer:
                return 100;
            case CounterStationKind.Cutting:
                return 150;
            case CounterStationKind.Stove:
                return 200;
            case CounterStationKind.Trash:
                return 75;
            default:
                return 0;
        }
    }

    private static string BuildDisplayName(
        BaseCounter counter,
        CounterStationKind kind,
        KitchenObjectSO ingredient)
    {
        if (kind == CounterStationKind.IngredientContainer && ingredient != null)
        {
            return "Container: " + GetIngredientName(ingredient);
        }

        switch (kind)
        {
            case CounterStationKind.Clear:
                return "Empty counter: " + counter.name;
            case CounterStationKind.Cutting:
                return "Cutting counter: " + counter.name;
            case CounterStationKind.Stove:
                return "Stove counter: " + counter.name;
            case CounterStationKind.Trash:
                return "Trash counter: " + counter.name;
            case CounterStationKind.Plates:
                return "Plate counter";
            case CounterStationKind.Delivery:
                return "Delivery counter";
            default:
                return counter.name;
        }
    }

    private static string GetIngredientName(KitchenObjectSO ingredient)
    {
        if (ingredient == null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrEmpty(ingredient.objectName))
        {
            return ingredient.objectName;
        }

        return ingredient.name;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}

public sealed class CounterPurchaseOption
{
    public readonly string stationId;
    public readonly string displayName;
    public readonly int price;
    public readonly CounterStationKind kind;

    public CounterPurchaseOption(
        string stationId,
        string displayName,
        int price,
        CounterStationKind kind)
    {
        this.stationId = stationId;
        this.displayName = displayName;
        this.price = price;
        this.kind = kind;
    }
}

public sealed class CounterUnlockedEventArgs : EventArgs
{
    public readonly CounterPurchaseOption purchase;

    public CounterUnlockedEventArgs(CounterPurchaseOption purchase)
    {
        this.purchase = purchase;
    }
}
