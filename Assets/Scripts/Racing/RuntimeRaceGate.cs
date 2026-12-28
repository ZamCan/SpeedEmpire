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
        if (race == null || player == null) return;
        if (other.GetComponentInParent<CarController>() == player)
        {
            if (Vector3.Dot(player.transform.forward, transform.forward) <= 0.2f) return;
            Rigidbody body = other.attachedRigidbody;
            if (body != null && Vector3.Dot(body.velocity, transform.forward) <= 0f) return;
            if (checkpointIndex < 0) race.OnLapCrossFinishLine();
            else race.OnCheckpointPassed(checkpointIndex);
            return;
        }
        RivalDriver rival = other.GetComponentInParent<RivalDriver>();
        if (rival != null && Vector3.Dot(rival.transform.forward, transform.forward) > 0.2f)
            race.OnRivalGatePassed(rival, checkpointIndex);
    }
}
