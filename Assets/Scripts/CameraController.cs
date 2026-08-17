using UnityEngine;

/// <summary>Keeps the orthographic camera centered over the simulation area.</summary>
public sealed class CameraController : MonoBehaviour
{
    [SerializeField] private Manager manager;
    [SerializeField] private Camera cam;

    private void Start()
    {
        if (cam == null)
        {
            cam = Camera.main;
        }

        if (manager == null || cam == null)
        {
            Debug.LogError("CameraController requires both a Manager and a Camera.", this);
            enabled = false;
            return;
        }

        if (!cam.orthographic)
        {
            Debug.LogError("CameraController requires an orthographic camera.", cam);
            enabled = false;
            return;
        }

        PositionCamera();
    }

    private void LateUpdate()
    {
        PositionCamera();
    }

    private void PositionCamera()
    {
        float halfBounds = manager.Bounds / 2f;
        cam.transform.position = new Vector3(halfBounds, 40f, halfBounds);
        cam.orthographicSize = halfBounds + 10f;
    }
}
