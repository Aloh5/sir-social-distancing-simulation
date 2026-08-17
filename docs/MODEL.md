# Model description

## Agent states

Each agent is in exactly one state:

- **Susceptible (S):** able to become infected.
- **Infected (I):** able to infect a susceptible closest neighbor.
- **Recovered (R):** no longer infected and cannot be infected again during the run.

An infected agent recovers after a fixed recovery time. In the current prefab,
that time is 10 seconds.

## Movement and behavioral distance

Agents perform a random walk on a square domain. Positions wrap at the boundaries.
If the closest agent found in the local spatial-grid neighborhood is at distance
`d <= D`, the agent turns away from that neighbor. `D` is the time-varying
behavioral distance.

The code updates `D` using

```text
dD/dt = -Lambda1 * (D - D0) + Lambda2 * (I / N),
```

where:

- `D0` is the behavioral distance at the beginning of the run;
- `I` is the current infected count;
- `N` is the population;
- `Lambda1` controls relaxation toward the starting distance; and
- `Lambda2` controls response to the infected fraction.

The science-fair experiment varied `Lambda1` and `Lambda2`, so different CSV files
can correctly contain different parameter values.

## Transmission rule

At each infection-check interval, a susceptible agent considers its closest person
in the searched spatial-grid neighborhood. Transmission is attempted only if that
closest person is infected. If their separation is `d`, the per-check probability is

```text
p(d) = clamp(beta * (2 / (1 + d))^v, 0, 1),
```

where `beta` is the infection coefficient and `v` is the infection-distance
exponent. This is a discrete-time stochastic rule, not the `beta*S*I/N` term in the
classical well-mixed SIR equations.

## Recorded variables

The CSV contains:

| Column | Meaning |
|---|---|
| `Time` | Elapsed simulated seconds |
| `S` | Susceptible count |
| `I` | Infected count |
| `R` | Recovered count |
| `Distance` | Current behavioral distance `D` |
| `Lambda1` | Relaxation parameter for that run |
| `Lambda2` | Response parameter for that run |
| `PeakInfected` | Largest infected count observed so far |

## Interpretation limits

- Results are stochastic unless a fixed seed is enabled.
- One run does not estimate uncertainty; repeated seeds are needed for distributions
  or error bars.
- Motion and infection checks run in Unity's frame/coroutine timing, so performance
  and time-step choices can affect results.
- The spatial search inspects the current and adjacent grid cells. It does not use
  a fully connected or well-mixed population.
- Positions wrap at the boundary, but the neighbor search does not wrap grid-cell
  adjacency across opposite edges.
- Parameters are simulation parameters and should not be interpreted as calibrated
  properties of a real disease without separate empirical validation.
