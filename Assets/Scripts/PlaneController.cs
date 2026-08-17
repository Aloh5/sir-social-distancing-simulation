using UnityEngine;

/// <summary>Sizes and centers the floor plane beneath the simulation.</summary>
public sealed class PlaneController : MonoBehaviour
{
    [SerializeField] private Manager manager;

    private void Start()
    {
        if (manager == null)
        {
            Debug.LogError("PlaneController requires a Manager reference.", this);
            enabled = false;
            return;
        }

        float bounds = manager.Bounds;
        transform.localScale = new Vector3(bounds / 10f, 1f, bounds / 10f);
        transform.position = new Vector3(bounds / 2f, -0.5f, bounds / 2f);
    }
}
