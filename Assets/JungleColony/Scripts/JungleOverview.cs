using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class JungleOverview : MonoBehaviour
{
    public float minimumHeight = 6.3f;
    public float halfWidth = 8.8f;
    Camera view;
    void Awake() { view = GetComponent<Camera>(); }
    void LateUpdate()
    {
        view.orthographicSize = Mathf.Max(minimumHeight, halfWidth / Mathf.Max(.1f, view.aspect));
    }
}
