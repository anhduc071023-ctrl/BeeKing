using UnityEngine;

public sealed class JungleWingBeat : MonoBehaviour
{
    public Transform left, right;
    public float degrees = 18f, frequency = 5f;
    Quaternion leftRest, rightRest;
    float phase;
    void Awake()
    {
        leftRest = left.localRotation;
        rightRest = right.localRotation;
        phase = Random.value * Mathf.PI * 2f;
    }
    void LateUpdate()
    {
        float angle = degrees * Mathf.Sin(Time.time * frequency * 2f * Mathf.PI + phase);
        left.localRotation = Quaternion.AngleAxis(angle, Vector3.forward) * leftRest;
        right.localRotation = Quaternion.AngleAxis(-angle, Vector3.forward) * rightRest;
    }
}
