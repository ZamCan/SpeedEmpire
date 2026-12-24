using UnityEngine;

public class RuntimeRaceGate : MonoBehaviour
{
    private RaceManager race;
    private CarController player;
    private int checkpointIndex;

    public void Initialize(RaceManager manager, CarController car, int index)
    {
        race = manager;
        player = car;
        checkpointIndex = index;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (race == null || player == null || other.GetComponentInParent<CarController>() != player)
            return;
        if (Vector3.Dot(player.transform.forward, transform.forward) <= 0.2f)
            return;
        if (checkpointIndex < 0)
            race.OnLapCrossFinishLine();
        else
            race.OnCheckpointPassed(checkpointIndex);
    }
}
