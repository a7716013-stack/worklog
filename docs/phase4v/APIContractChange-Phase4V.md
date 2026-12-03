# Phase 4V API contract

Additive administrator-only read routes under `/api/v1/research/component-runs`. Existing `/research/features`, `/calibrations` and `/candidates` are occupied by earlier governance contracts and remain unchanged.

| GET route | Response |
| --- | --- |
| `/overview` | ComponentWorkspaceSummary: version, evidence status, run identities and blockers |
| `/` | PageDto<ComponentRunSummary> |
| `/{id}/features` | PageDto<FeatureResearchSummary>: 19 codes, raw/normalized distributions, metrics |
| `/{id}/components` | PageDto<ResearchDiagnostic>: independent component diagnostics |
| `/{id}/calibrations` | PageDto<CalibrationResult>: actual train-fitted parameters and receipts |
| `/{id}/calibrations/{calibrationId}` | CalibrationResult |
| `/{id}/sensitivity` | PageDto<ResearchAttempt>: every registered attempt, including failures and ablations |
| `/{id}/correlations` | PageDto<CorrelationCell>: Pearson/Spearman, paired counts and dates |
| `/{id}/candidates` | PageDto<CandidateComparison>: baseline/candidate evidence and governance decision |

Page starts at 1; pageSize is 1–200. Existing session cookie and ApiAuthorityAdmin policy apply. Anonymous 401, ordinary member 403, malformed IDs/pages 400, missing runs 404, corrupt archives 503 DATA_NOT_READY, rate limits 429. Errors exclude disk paths. Responses use no-store. POST cannot start research (405). GET verifies byte hashes and returns persisted results without downloads, recalibration, approvals or file writes. The in-memory parse cache is used only after verifying the current bytes against the manifest.

Only synthetic engineering results are exposed. Real research approval does not confer redistribution rights. No raw provider archives, tokens or connection strings are returned. Domain records define decimal/null semantics and calibration/model identities; missing values are never zero-imputed. The six-tab browser consumes these routes, formats values and draws a nonauthoritative curve; it contains no scoring formulas.

Execute and replay through ComponentResearchStore and the CLI. Real execution requires an explicit current ComponentResearchAuthorization in the controlled Application workflow. A JSON EvidenceClass or approval string alone is insufficient. CLI synthetic examples are in implementation-Phase4V.md. The existing Api → Web hosting reference remains transitional; new math resides in Domain and orchestration in Application, neither depends on Web assembly.

OpenAPI is generated from controllers/DTOs by ApiDocument.Create. ApiContractChecks validates the served schema, backward compatibility, permissions, pagination, no writes and tamper rejection. Deployment retains the repository same-SHA CI and live version/SHA checks.
