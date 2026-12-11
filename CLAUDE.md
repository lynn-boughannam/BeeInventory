# BeeSample

Read and follow [AI_GUIDELINES.md](AI_GUIDELINES.md) before any change. Architecture: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). UI: [docs/LOOK_AND_FEEL.md](docs/LOOK_AND_FEEL.md).

Building a feature, screen or module: follow [docs/FEATURE_STANDARD.md](docs/FEATURE_STANDARD.md) exactly (or run `/new-feature`).

Database changes: EF Core migrations only, one per PR, in the owning module — see [docs/DEVELOPMENT_WORKFLOW.md](docs/DEVELOPMENT_WORKFLOW.md). Never touch shared databases.
