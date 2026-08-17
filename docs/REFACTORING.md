# Refactoring and provenance notes

The source was `SIR Simulation Final.zip`. The original archive was not modified.
This repository copy was assembled from its Unity `Assets`, `Packages`, and
`ProjectSettings` folders.

## Included

- The fully configured `SIRa.unity` scene, renamed `SIRSimulation.unity` while
  retaining its Unity metadata identifier.
- The person prefab, three state materials, and four C# scripts.
- Unity package and project settings required to open the project.
- One CSV found in the archive, labeled as historical sample data.

## Excluded

- Generated or machine-specific folders: `Library`, `Temp`, `Logs`, `obj`, `.vs`,
  `.vscode`, `UserSettings`, and `__MACOSX`.
- Compiled builds and duplicate `.unitypackage` exports.
- Two incomplete or older scenes that were not the fully wired simulation scene.
- Unity cloud project and organization identifiers from the public copy.

## Code changes

- Grouped inspector fields and replaced public mutable state with focused properties.
- Preserved existing prefab and scene values with Unity's `FormerlySerializedAs`
  migration attributes.
- Initialized the shared spatial grid once per simulation instead of rebuilding the
  static grid in every agent's `Start` method.
- Kept the original closest-neighbor transmission rule and behavioral-distance
  equation.
- Clamped the infection expression to a valid probability. Values above one already
  produced certain infection in the original random comparison, so this makes the
  meaning explicit without changing that outcome.
- Avoided allocating a new renderer material every frame.
- Replaced repeated peak-history scans with a running maximum.
- Guarded the editor-only stop command so non-editor builds can compile.
- Moved generated CSV files out of `Assets` and gave each parameter run a unique,
  descriptive filename.
- Added optional fixed seeding for reproducible comparisons.
- Added validation and clearer error messages for missing references or impossible
  population settings.

## Verification boundary

The repository structure, asset references, serialized values, and code were checked
statically. A successful Unity import and play-mode run should still be confirmed in
Unity `2022.3.33f1` before the repository is described as reproduced.
