# Agent-Based SIR Simulation in Unity

This project is an agent-based susceptible-infected-recovered (SIR) simulation
created for an eighth-grade science fair. It explores how disease spread changes
when agents adjust a behavioral-distance variable in response to the infected
fraction of the population.

The project is a visual stochastic simulation, not the standard deterministic
SIR differential-equation model. It is intended for education and experimentation,
not for epidemiological forecasting or medical decision-making.

## What the simulation does

- Creates a population of moving agents in a square area.
- Assigns each agent one of three states: susceptible, infected, or recovered.
- Allows transmission when an agent's closest nearby neighbor is infected.
- Makes agents turn away from their closest neighbor when that neighbor is within
  the current behavioral distance.
- Updates behavioral distance using the infected fraction and two parameters,
  `Lambda1` and `Lambda2`.
- Records S, I, R, behavioral distance, parameter values, and peak infections to CSV.

The model equations and limitations are described in [docs/MODEL.md](docs/MODEL.md).

## Requirements

- [Unity Hub](https://unity.com/download)
- Unity Editor `2022.3.33f1` (the version recorded by the original project)

A newer Unity 2022.3 LTS editor may work, but it has not been verified.

## Run the project

1. Clone or download this repository.
2. In Unity Hub, select **Add project from disk** and choose the repository folder.
3. Open `Assets/Scenes/SIRSimulation.unity`.
4. Select the `Manager` object to review the population and model parameters.
5. Press **Play**.
6. Check the Unity Console for the exact path of the generated CSV file.

CSV filenames contain `Lambda1`, `Lambda2`, and a timestamp so that parameter runs
do not overwrite one another.

## Reproducible parameter runs

The original experiment varied `Lambda1` and `Lambda2` between runs. For a cleaner
comparison:

1. Enable **Use Fixed Random Seed** on the `Manager` component.
2. Keep the seed and all non-tested settings unchanged.
3. Change the intended parameter or parameters.
4. Run the simulation and retain the uniquely named CSV.
5. Repeat runs with multiple seeds if estimating variability rather than showing
   one stochastic realization.

The current main scene stores these baseline settings:

| Setting | Value |
|---|---:|
| Population | 1,000 |
| Initially infected | 1 |
| Area side length | 100 |
| Duration | 90 seconds |
| Initial behavioral distance | 1 |
| `Lambda1` | 0 |
| `Lambda2` | 1.5 |
| Infection coefficient | 0.3 |
| Infection-distance exponent | 2.5 |
| Infection check interval | 0.15 seconds |
| Recovery time | 10 seconds |

## Repository layout

```text
Assets/
  Materials/       Agent colors for S, I, and R states
  Scenes/          Main Unity scene
  Scripts/         Simulation code
  Person.prefab    Agent prefab
Packages/          Unity package declarations
ProjectSettings/   Unity project configuration
SampleData/        One historical CSV retained from the source archive
docs/              Model and refactoring documentation
```

Generated Unity folders such as `Library`, `Temp`, `Logs`, `obj`, and `.vs` are
intentionally excluded.

## Historical sample data

`SampleData/original-archive-run.csv` is one output found in the original ZIP. Its
rows record `Lambda1 = 0.05` and `Lambda2 = 1.5`. That difference from the current
scene is expected because the parameters were varied between experimental runs.
The sample is retained as historical output, not presented as a verified
reproduction from the cleaned project.

## License

No license has been selected yet. A public GitHub repository can be viewed without
a license, but other people do not automatically receive permission to reuse the
work. Add a license before inviting reuse or contributions.
