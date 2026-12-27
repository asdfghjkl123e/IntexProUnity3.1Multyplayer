using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class KitchenGameManager : MonoBehaviour
{
    public static KitchenGameManager Instance { get; private set; }

    public event EventHandler OnStateChanged;
    public event EventHandler OnGamePaused;
    public event EventHandler OnGameUnpaused;
    public event EventHandler<RoundEventArgs> OnRoundStarted;
    public event EventHandler<RoundEventArgs> OnRoundEnded;

    private enum State
    {
        WaitingToStart,
        CountdownToStart,
        GamePlaying,
        RoundShop,
        GameOver,
    }

    private State state;
    private float waitingToStartTimer = 1f;
    private float countdownToStartTimer = 3f;
    [SerializeField] private float gamePlayingTimerMax = 30f;
    private float gamePlayingTimer;
    private bool isGamePaused;
    private int roundNumber = 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        state = State.WaitingToStart;
        gamePlayingTimer = gamePlayingTimerMax;

        // The scaffold is runtime-created so Game.unity does not need manual
        // wiring for the economy, counter progression, or shop panel.
        EnsureRuntimeSystem<KitchenEconomyManager>();
        EnsureRuntimeSystem<CounterUnlockManager>();
        EnsureRuntimeSystem<CounterShopUI>();
    }

    private void Start()
    {
        if (GameInput.Instance != null)
        {
            GameInput.Instance.OnPauseAction += GameInput_OnPauseAction;
        }

        Time.timeScale = 1f;
    }

    private void Update()
    {
        switch (state)
        {
            case State.WaitingToStart:
                waitingToStartTimer -= Time.deltaTime;
                if (waitingToStartTimer < 0f)
                {
                    state = State.CountdownToStart;
                    OnStateChanged?.Invoke(this, EventArgs.Empty);
                }
                break;

            case State.CountdownToStart:
                countdownToStartTimer -= Time.deltaTime;
                if (countdownToStartTimer < 0f)
                {
                    state = State.GamePlaying;
                    OnStateChanged?.Invoke(this, EventArgs.Empty);
                    OnRoundStarted?.Invoke(this, new RoundEventArgs(roundNumber));
                }
                break;

            case State.GamePlaying:
                gamePlayingTimer -= Time.deltaTime;
                if (gamePlayingTimer < 0f)
                {
                    EnterRoundShop();
                }
                break;

            case State.RoundShop:
            case State.GameOver:
                break;
        }
    }

    public void TogglePauseGame()
    {
        if (state == State.RoundShop)
        {
            return;
        }

        isGamePaused = !isGamePaused;
        if (isGamePaused)
        {
            Time.timeScale = 0f;
            OnGamePaused?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Time.timeScale = 1f;
            OnGameUnpaused?.Invoke(this, EventArgs.Empty);
        }
    }

    public void StartNextRound()
    {
        if (state != State.RoundShop)
        {
            return;
        }

        roundNumber++;
        countdownToStartTimer = 3f;
        gamePlayingTimer = gamePlayingTimerMax;
        isGamePaused = false;
        Time.timeScale = 1f;
        state = State.CountdownToStart;
        OnStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool IsGamePlaying()
    {
        return state == State.GamePlaying;
    }

    public bool IsCounterToStartActive()
    {
        return state == State.CountdownToStart;
    }

    public bool IsRoundShop()
    {
        return state == State.RoundShop;
    }

    public bool IsGameOver()
    {
        return state == State.GameOver;
    }

    public int GetRoundNumber()
    {
        return roundNumber;
    }

    public float GetCountToStartTimer()
    {
        return countdownToStartTimer;
    }

    public float GetGamePlayingTimerNormalized()
    {
        if (gamePlayingTimerMax <= 0f)
        {
            return 1f;
        }

        return 1f - (gamePlayingTimer / gamePlayingTimerMax);
    }

    public void ReloadScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void EnterRoundShop()
    {
        state = State.RoundShop;
        isGamePaused = false;
        Time.timeScale = 0f;

        RoundEventArgs eventArgs = new RoundEventArgs(roundNumber);
        OnRoundEnded?.Invoke(this, eventArgs);
        OnStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void GameInput_OnPauseAction(object sender, EventArgs e)
    {
        TogglePauseGame();
    }

    private T EnsureRuntimeSystem<T>() where T : Component
    {
        T system = GetComponent<T>();
        if (system == null)
        {
            system = gameObject.AddComponent<T>();
        }

        return system;
    }

    private void OnDestroy()
    {
        if (GameInput.Instance != null)
        {
            GameInput.Instance.OnPauseAction -= GameInput_OnPauseAction;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}

public sealed class RoundEventArgs : EventArgs
{
    public readonly int roundNumber;

    public RoundEventArgs(int roundNumber)
    {
        this.roundNumber = roundNumber;
    }
}
