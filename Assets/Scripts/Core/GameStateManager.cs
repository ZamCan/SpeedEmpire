using UnityEngine;
using System;

public class GameStateManager : MonoBehaviour
{
    public enum GameState
    {
        MainMenu,
        InRace,
        Garage,
        Leaderboard,
        Settings,
        Paused,
        Loading,
        Results
    }

    private GameState currentState = GameState.MainMenu;
    private GameState previousState = GameState.MainMenu;

    public event Action<GameState> OnStateChanged;

    public void Initialize()
    {
        Debug.Log("[GameStateManager] Initialized");
        ChangeState(GameState.MainMenu);
    }

    public void ChangeState(GameState newState)
    {
        if (currentState == newState) return;

        previousState = currentState;
        currentState = newState;
        Debug.Log($"[GameStateManager] State changed: {previousState} -> {currentState}");

        // Adjust time scale based on state
        if (newState == GameState.Paused || newState == GameState.Results)
            Time.timeScale = 0f;
        else
            Time.timeScale = 1f;

        OnStateChanged?.Invoke(currentState);
    }

    public GameState GetCurrentState() => currentState;
    public GameState GetPreviousState() => previousState;

    public void PauseGame()
    {
        if (currentState == GameState.Paused) return;
        ChangeState(GameState.Paused);
        Debug.Log("[GameStateManager] Game paused");
    }

    public void ResumeGame()
    {
        if (currentState != GameState.Paused) return;
        ChangeState(previousState);
        Debug.Log("[GameStateManager] Game resumed");
    }

    public bool IsPaused() => currentState == GameState.Paused;
}
