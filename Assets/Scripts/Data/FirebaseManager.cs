using UnityEngine;
using Firebase;
using Firebase.Database;
using System;
using System.Threading.Tasks;

public class FirebaseManager : MonoBehaviour
{
    private DatabaseReference databaseRef;
    private bool initialized = false;

    public event Action OnInitialized;

    public void Initialize()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                databaseRef = FirebaseDatabase.DefaultInstance.RootReference;
                initialized = true;
                Debug.Log("[FirebaseManager] Firebase initialized successfully");
                OnInitialized?.Invoke();
            }
            else
            {
                Debug.LogError("[FirebaseManager] Could not resolve all Firebase dependencies: " + dependencyStatus);
            }
        });
    }

    public void SavePlayerData(PlayerData playerData)
    {
        if (!initialized) return;

        string json = JsonUtility.ToJson(playerData);
        databaseRef.Child("players").Child(playerData.playerID).SetRawJsonValueAsync(json).ContinueWith(task => {
            if (task.IsCompleted)
                Debug.Log("[FirebaseManager] Player data saved to cloud");
            else
                Debug.LogError("[FirebaseManager] Failed to save player data");
        });
    }

    public Task<DataSnapshot> GetPlayerData(string playerID)
    {
        if (!initialized) return null;
        return databaseRef.Child("players").Child(playerID).GetValueAsync();
    }

    public void SaveRaceResult(string playerID, RaceData raceData)
    {
        if (!initialized) return;

        string json = JsonUtility.ToJson(raceData);
        databaseRef.Child("races").Child(playerID).Push().SetRawJsonValueAsync(json);
    }

    public bool IsInitialized() => initialized;
}
