# Phase 4V architecture audit

Baseline: main 39d31f3337c56294f8c8fed002185a7716caada5, release 3.3.3, PR 28 merged. PR 26/27 commits are ancestors of this release; do not repeat merges or close old PRs. Git CLI is unavailable; local .git points at historical 8a57a76. Compare verified remote files without resetting the working directory. Preserve the uncommitted normal-market local guest correction.

CandidateFeatureCatalog defines 19 codes. V3CandidateCalculator, CandidateMath and FullEvidenceScoreCalculator implement locked v1 raw features, primitives, six fixed weights and missing semantics. CandidateGovernance supports hypothesis/comparison/freeze/calibration receipts; Calibrate validates metadata but does not numerically fit parameters.

ResearchEngine, ResearchOutcomeCalculator and ResearchMath implement PIT traces, boundary purge, embargo, Pearson/midrank correlations, quantiles and partial ablations. ResearchMetrics needs explicit ICIR, saturation, sample policies and risk diagnostics. ResearchStore and ScoringRunStore provide immutable manifests and replay. ComponentDatasetStore.Current revalidates individual approvals; ApprovedDatasetAdapter currently demands six receipts. Reuse existing gates for independent component research.

HistoricalDatasetBuilder, PilotFeatureOutcomeFactory, RealBaselineStore and Phase4U fixtures already provide historical identity, source/outcome separation and approval boundaries. UnifiedStockScoringService and existing research read contracts stay compatible. Extend Application/Domain, controlled CLI, safe read APIs and the existing research workspace. No formulas in Web JavaScript; no DB migration. Existing API-to-Web hosting dependency remains a documented transition.
