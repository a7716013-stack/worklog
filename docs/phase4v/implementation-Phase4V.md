# Worklog 3.3.4 — Phase 4V implementation

Implementation commit: `22ff0954fa6c09f20e989eed0173befd57536f02`. The original user specification is preserved in Specification-Phase4V.md. This version implements numerical research in Domain/Application, controlled CLI execution, immutable save/replay, and six API-backed administrator tabs at `/StockAnalysis/ComponentResearch` and the existing Validation page. The original Candidate-v1 digest, weights and Legacy scoring remain unchanged.

Actual synthetic execution: 19 features, six independent components, two development folds, 62 attempts, 1178 calibration results, full 19×19 and 6×6 correlation matrices, 38 fold/feature ablations. Constant or degenerate training distributions retain explicit BLOCKED/PARTIAL results; incomplete candidates are not presented as complete models. Real Baseline/OOS remain NOT_RUN, selection INSUFFICIENT, CandidatePrimary denied and Phase5 locked.

Validation: Phase 4V 82, API/SQL 783, Candidate golden 107, identity 127, Phase 4U 52, prior browser 62, new actual browser 20. RegressionReport records executed suites. Real OAuth was not exercised. APIContractChange describes contracts and compatibility. Exact source and dirty-tree metadata are distinguished in SourceManifest. Deployment requires the final same-SHA CI result, recorded separately after completion.

Commands from repository root:

```powershell
dotnet build src/WorkJournal.Evidence.Cli -c Release
dotnet run --project src/WorkJournal.Evidence.Cli -c Release -- --phase4v-fixture <new-store> 22ff0954fa6c09f20e989eed0173befd57536f02 <source-tree-digest>
dotnet run --project src/WorkJournal.Evidence.Cli -c Release -- --phase4v-replay <store> 38a3f41e-efab-d934-650b-e9a588f37d32
dotnet run --project tests/Phase4VChecks -c Release
python scripts/verify-phase4v.py Regression
python scripts/verify-phase4v.py Publish
.\Start-WorkJournal.ps1
```

The local URL remains http://localhost:5214 with isolated 334 SQL database/cookie. Ordinary guests see normal market names and data. Explicit `Start-WorkJournal3340.ps1 -SyntheticMarketData` blocks outbound HTTP for acceptance tests. Administrator research guests read only labelled synthetic results; ordinary guests cannot acquire their role. No production data or previous guest data is migrated.

External work remains conditional on independent real-data rights and archive/component approvals; deployment authorization is not data acquisition or promotion authorization. No production ETL or trading rule changes are made. The 100-stock/3-year scope is a capacity plan, not an executed research result.
