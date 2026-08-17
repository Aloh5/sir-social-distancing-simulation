using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Controls one moving agent and its susceptible, infected, or recovered state.
/// </summary>
public sealed class Person : MonoBehaviour
{
    private const float GridCellSize = 5f;

    [Header("Movement")]
    [FormerlySerializedAs("influence")]
    [SerializeField, Range(0f, 1f)] private float avoidanceInfluence = 1f;

    [FormerlySerializedAs("rotSpeed")]
    [SerializeField, Min(0f)] private float rotationSpeed = 3f;

    [FormerlySerializedAs("walkSpeed")]
    [SerializeField, Min(0f)] private float walkingSpeed = 3f;

    [Header("Infection")]
    [FormerlySerializedAs("infectionCheckInterval")]
    [SerializeField, Min(0.01f)] private float infectionCheckIntervalSeconds = 0.25f;

    [FormerlySerializedAs("powerFactor")]
    [SerializeField, Min(0f)] private float infectionDistanceExponent = 3f;

    [FormerlySerializedAs("beta")]
    [SerializeField, Min(0f)] private float infectionCoefficient;

    [FormerlySerializedAs("recoveryTime")]
    [SerializeField, Min(0f)] private float recoveryTimeSeconds = 10f;

    [Header("Appearance")]
    [SerializeField] private Material infectedMaterial;
    [SerializeField] private Material recoveredMaterial;
    [SerializeField] private Material susceptibleMaterial;

    [SerializeField] private bool isInfected;

    [SerializeField] private bool isRecovered;

    [SerializeField] private Manager manager;

    private static List<Person>[,] spatialGrid;
    private static int gridCellCount;
    private static float gridAreaSize;

    private Renderer cachedRenderer;
    private Vector3 walkingDirection;
    private Vector2Int currentGridPosition;
    private float directionChangeTimer;
    private float infectionCheckTimer;
    private float closestPersonDistance = float.PositiveInfinity;
    private bool isRegistered;

    public bool IsInfected => isInfected;
    public bool IsRecovered => isRecovered;

    public static void InitializeSpatialGrid(float areaSize)
    {
        gridAreaSize = areaSize;
        gridCellCount = Mathf.CeilToInt(areaSize / GridCellSize);
        spatialGrid = new List<Person>[gridCellCount, gridCellCount];

        for (int x = 0; x < gridCellCount; x++)
        {
            for (int z = 0; z < gridCellCount; z++)
            {
                spatialGrid[x, z] = new List<Person>();
            }
        }
    }

    public void Initialize(Manager simulationManager, bool initiallyInfected)
    {
        manager = simulationManager;
        isInfected = initiallyInfected;
        isRecovered = false;
    }

    private void Awake()
    {
        cachedRenderer = GetComponent<Renderer>();
    }

    private void Start()
    {
        if (manager == null)
        {
            manager = FindObjectOfType<Manager>();
        }

        if (manager == null)
        {
            Debug.LogError("Person could not find the simulation Manager.", this);
            enabled = false;
            return;
        }

        if (spatialGrid == null || !Mathf.Approximately(gridAreaSize, manager.Bounds))
        {
            InitializeSpatialGrid(manager.Bounds);
        }

        RegisterInGrid();
        ChooseRandomWalkingDirection();
        directionChangeTimer = Random.Range(1f, 5f);
        ApplyStateMaterial();

        if (isInfected)
        {
            Invoke(nameof(RecoverFromInfection), recoveryTimeSeconds);
        }
    }

    private void OnDestroy()
    {
        UnregisterFromGrid();
    }

    private void Update()
    {
        List<Person> nearbyPeople = GetNearbyPeople();
        Person closestPerson = FindClosestPerson(nearbyPeople, out Vector3 avoidanceDirection);

        infectionCheckTimer -= Time.deltaTime;
        if (infectionCheckTimer <= 0f)
        {
            TryToBecomeInfected(closestPerson);
            infectionCheckTimer = infectionCheckIntervalSeconds;
        }

        directionChangeTimer -= Time.deltaTime;
        if (directionChangeTimer <= 0f)
        {
            ChooseRandomWalkingDirection();
            directionChangeTimer = Random.Range(1f, 5f);
        }

        Vector3 desiredDirection = walkingDirection;
        if (closestPersonDistance <= manager.BehavioralDistance)
        {
            desiredDirection = avoidanceDirection * avoidanceInfluence
                + walkingDirection * (1f - avoidanceInfluence);
        }

        Move(desiredDirection);
    }

    public float CalculateInfectionProbability()
    {
        float distanceFactor = 2f / (1f + closestPersonDistance);
        float probability = infectionCoefficient
            * Mathf.Pow(distanceFactor, infectionDistanceExponent);
        return Mathf.Clamp01(probability);
    }

    private Person FindClosestPerson(List<Person> nearbyPeople, out Vector3 avoidanceDirection)
    {
        Person closestPerson = null;
        closestPersonDistance = float.PositiveInfinity;
        avoidanceDirection = Vector3.zero;

        foreach (Person otherPerson in nearbyPeople)
        {
            if (otherPerson == this)
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, otherPerson.transform.position);
            if (distance < closestPersonDistance)
            {
                closestPersonDistance = distance;
                closestPerson = otherPerson;
                avoidanceDirection = transform.position - otherPerson.transform.position;
            }
        }

        return closestPerson;
    }

    private void TryToBecomeInfected(Person closestPerson)
    {
        if (closestPerson == null || isInfected || isRecovered || !closestPerson.IsInfected)
        {
            return;
        }

        if (Random.value < CalculateInfectionProbability())
        {
            isInfected = true;
            ApplyStateMaterial();
            Invoke(nameof(RecoverFromInfection), recoveryTimeSeconds);
        }
    }

    private void RecoverFromInfection()
    {
        isInfected = false;
        isRecovered = true;
        ApplyStateMaterial();
    }

    private void Move(Vector3 desiredDirection)
    {
        Vector3 horizontalDirection = new Vector3(desiredDirection.x, 0f, desiredDirection.z);
        if (horizontalDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        horizontalDirection.Normalize();
        Quaternion targetRotation = Quaternion.LookRotation(horizontalDirection, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime);

        Vector3 newPosition = transform.position
            + horizontalDirection * walkingSpeed * Time.deltaTime;
        newPosition = new Vector3(
            Wrap(newPosition.x, manager.Bounds),
            newPosition.y,
            Wrap(newPosition.z, manager.Bounds));

        Vector2Int newGridPosition = GetGridPosition(newPosition);
        if (newGridPosition != currentGridPosition)
        {
            UnregisterFromGrid();
            transform.position = newPosition;
            RegisterInGrid();
        }
        else
        {
            transform.position = newPosition;
        }
    }

    private void ChooseRandomWalkingDirection()
    {
        walkingDirection = new Vector3(
            Random.Range(-1f, 1f),
            0f,
            Random.Range(-1f, 1f)).normalized;
    }

    private void ApplyStateMaterial()
    {
        if (cachedRenderer == null)
        {
            return;
        }

        if (isInfected)
        {
            cachedRenderer.sharedMaterial = infectedMaterial;
        }
        else if (isRecovered)
        {
            cachedRenderer.sharedMaterial = recoveredMaterial;
        }
        else
        {
            cachedRenderer.sharedMaterial = susceptibleMaterial;
        }
    }

    private void RegisterInGrid()
    {
        Vector2Int gridPosition = GetGridPosition(transform.position);
        if (!IsValidGridPosition(gridPosition))
        {
            return;
        }

        spatialGrid[gridPosition.x, gridPosition.y].Add(this);
        currentGridPosition = gridPosition;
        isRegistered = true;
    }

    private void UnregisterFromGrid()
    {
        if (!isRegistered || spatialGrid == null || !IsValidGridPosition(currentGridPosition))
        {
            return;
        }

        spatialGrid[currentGridPosition.x, currentGridPosition.y].Remove(this);
        isRegistered = false;
    }

    private List<Person> GetNearbyPeople()
    {
        List<Person> nearbyPeople = new List<Person>();

        for (int x = Mathf.Max(0, currentGridPosition.x - 1);
             x <= Mathf.Min(gridCellCount - 1, currentGridPosition.x + 1);
             x++)
        {
            for (int z = Mathf.Max(0, currentGridPosition.y - 1);
                 z <= Mathf.Min(gridCellCount - 1, currentGridPosition.y + 1);
                 z++)
            {
                nearbyPeople.AddRange(spatialGrid[x, z]);
            }
        }

        return nearbyPeople;
    }

    private static Vector2Int GetGridPosition(Vector3 position)
    {
        int gridX = Mathf.FloorToInt(position.x / GridCellSize);
        int gridZ = Mathf.FloorToInt(position.z / GridCellSize);
        return new Vector2Int(gridX, gridZ);
    }

    private static bool IsValidGridPosition(Vector2Int position)
    {
        return position.x >= 0
            && position.x < gridCellCount
            && position.y >= 0
            && position.y < gridCellCount;
    }

    private static float Wrap(float value, float maximum)
    {
        return value - maximum * Mathf.Floor(value / maximum);
    }

    private void OnDrawGizmosSelected()
    {
        if (manager == null)
        {
            return;
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, manager.BehavioralDistance);
    }
}
