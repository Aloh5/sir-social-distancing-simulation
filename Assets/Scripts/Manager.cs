using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Creates the population, tracks S/I/R counts, updates the behavioral-distance
/// variable, and records one CSV row per simulated second.
/// </summary>
public sealed class Manager : MonoBehaviour
{
    [Header("Population")]
    [SerializeField] private GameObject personPrefab;

    [FormerlySerializedAs("n")]
    [SerializeField, Min(1)] private int populationSize = 500;

    [FormerlySerializedAs("num_inf")]
    [SerializeField, Min(0)] private int initialInfectedCount = 1;

    [FormerlySerializedAs("bounds")]
    [SerializeField, Min(1f)] private float simulationBounds = 100f;

    [FormerlySerializedAs("maxTimeForSim")]
    [SerializeField, Min(1f)] private float simulationDurationSeconds = 70f;

    [Header("Behavioral-distance equation")]
    [FormerlySerializedAs("Distance")]
    [SerializeField, Min(0f)] private float behavioralDistance = 1f;

    [FormerlySerializedAs("Lambda1")]
    [SerializeField, Min(0f)] private float lambda1 = 0.05f;

    [FormerlySerializedAs("Lambda2")]
    [SerializeField, Min(0f)] private float lambda2 = 1.5f;

    [Header("Reproducibility")]
    [Tooltip("Enable this to reproduce the same initial positions and random choices.")]
    [SerializeField] private bool useFixedRandomSeed;
    [SerializeField] private int randomSeed = 12345;

    private readonly List<Person> people = new List<Person>();

    private float baselineBehavioralDistance;
    private int elapsedSeconds;
    private int peakInfected;
    private string outputPath;
    private bool outputIsAvailable;

    public float Bounds => simulationBounds;
    public float BehavioralDistance => behavioralDistance;
    public int SusceptibleCount { get; private set; }
    public int InfectedCount { get; private set; }
    public int RecoveredCount { get; private set; }

    private void Start()
    {
        if (!ConfigurationIsValid())
        {
            enabled = false;
            return;
        }

        if (useFixedRandomSeed)
        {
            Random.InitState(randomSeed);
        }

        baselineBehavioralDistance = behavioralDistance;
        Person.InitializeSpatialGrid(simulationBounds);
        CreatePopulation();

        SusceptibleCount = populationSize - initialInfectedCount;
        InfectedCount = initialInfectedCount;
        RecoveredCount = 0;
        peakInfected = InfectedCount;

        PrepareCsvOutput();
        StartCoroutine(RecordOneRowPerSecond());
    }

    private void Update()
    {
        UpdateCompartmentCounts();
        peakInfected = Mathf.Max(peakInfected, InfectedCount);

        float distanceChange = CalculateBehavioralDistanceDerivative();
        behavioralDistance = Mathf.Max(0f, behavioralDistance + distanceChange * Time.deltaTime);
    }

    private bool ConfigurationIsValid()
    {
        if (personPrefab == null)
        {
            Debug.LogError("Manager requires a person prefab.", this);
            return false;
        }

        if (initialInfectedCount > populationSize)
        {
            Debug.LogError("Initial infected count cannot exceed the population size.", this);
            return false;
        }

        if (personPrefab.GetComponent<Person>() == null)
        {
            Debug.LogError("The person prefab must contain a Person component.", personPrefab);
            return false;
        }

        return true;
    }

    private void CreatePopulation()
    {
        for (int i = 0; i < populationSize; i++)
        {
            Vector3 position = new Vector3(
                Random.Range(0f, simulationBounds),
                0f,
                Random.Range(0f, simulationBounds));

            GameObject personObject = Instantiate(personPrefab, position, Quaternion.identity);
            Person person = personObject.GetComponent<Person>();
            person.Initialize(this, i < initialInfectedCount);
            people.Add(person);
        }
    }

    private void UpdateCompartmentCounts()
    {
        int infected = 0;
        int recovered = 0;

        foreach (Person person in people)
        {
            if (person.IsInfected)
            {
                infected++;
            }
            else if (person.IsRecovered)
            {
                recovered++;
            }
        }

        InfectedCount = infected;
        RecoveredCount = recovered;
        SusceptibleCount = populationSize - infected - recovered;
    }

    private float CalculateBehavioralDistanceDerivative()
    {
        float infectedFraction = (float)InfectedCount / populationSize;
        return -lambda1 * (behavioralDistance - baselineBehavioralDistance)
            + lambda2 * infectedFraction;
    }

    private void PrepareCsvOutput()
    {
        string timestamp = System.DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string lambda1Label = FormatForFileName(lambda1);
        string lambda2Label = FormatForFileName(lambda2);
        string fileName = $"sir-lambda1-{lambda1Label}-lambda2-{lambda2Label}-{timestamp}.csv";
        outputPath = Path.Combine(Application.persistentDataPath, fileName);

        try
        {
            File.WriteAllText(
                outputPath,
                "Time,S,I,R,Distance,Lambda1,Lambda2,PeakInfected\n");
            outputIsAvailable = true;
            Debug.Log($"SIR data will be saved to: {outputPath}", this);
        }
        catch (System.Exception exception)
        {
            outputIsAvailable = false;
            Debug.LogError($"Could not create the CSV output: {exception.Message}", this);
        }
    }

    private IEnumerator RecordOneRowPerSecond()
    {
        while (elapsedSeconds <= simulationDurationSeconds)
        {
            UpdateCompartmentCounts();
            peakInfected = Mathf.Max(peakInfected, InfectedCount);

            Debug.Log(
                $"#{elapsedSeconds} S: {SusceptibleCount} I: {InfectedCount} "
                + $"R: {RecoveredCount} Distance: {behavioralDistance}",
                this);

            AppendCsvRow();

            yield return new WaitForSeconds(1f);
            elapsedSeconds++;
        }

        StopSimulation();
    }

    private void AppendCsvRow()
    {
        if (!outputIsAvailable)
        {
            return;
        }

        string row = string.Format(
            CultureInfo.InvariantCulture,
            "{0},{1},{2},{3},{4},{5},{6},{7}\n",
            elapsedSeconds,
            SusceptibleCount,
            InfectedCount,
            RecoveredCount,
            behavioralDistance,
            lambda1,
            lambda2,
            peakInfected);

        try
        {
            File.AppendAllText(outputPath, row);
        }
        catch (System.Exception exception)
        {
            outputIsAvailable = false;
            Debug.LogError($"Could not append to the CSV output: {exception.Message}", this);
        }
    }

    private static string FormatForFileName(float value)
    {
        return value
            .ToString("0.#####", CultureInfo.InvariantCulture)
            .Replace("-", "neg")
            .Replace(".", "p");
    }

    private static void StopSimulation()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
