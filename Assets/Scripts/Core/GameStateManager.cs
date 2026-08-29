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
        Loading
    }

    private GameState currentState = GameState.MainMenu;
    private GameState previousState = GameState.MainMenu;

    public event Action<GameState> OnStateChanged;

    private bool isPaused = false;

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
        if (newState == GameState.Paused)
            Time.timeScale = 0f;
        else
            Time.timeScale = 1f;

        OnStateChanged?.Invoke(currentState);
    }

    public GameState GetCurrentState() => currentState;
    public GameState GetPreviousState() => previousState;

    public void PauseGame()
    {
        isPaused = true;
        ChangeState(GameState.Paused);
        Debug.Log("[GameStateManager] Game paused");
    }

    public void ResumeGame()
    {
        isPaused = false;
        ChangeState(previousState);
        Debug.Log("[GameStateManager] Game resumed");
    }

    public bool IsPaused() => isPaused;
}
