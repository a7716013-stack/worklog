# Phase 4W reuse decisions

| Existing module | Reuse |
| --- | --- |
| CandidateFeatureCatalog / V3CandidateCalculator | Locked 19-feature raw formulas and original v1 normalization |
| ComponentResearchEngine | Feature extraction and strict within-component aggregation |
| NumericalCalibration / ResearchMath | Existing quantile conventions; ModelComponentCalibration implements separately versioned six-component Train fitting |
| ResearchMath / ResearchMetrics | Canonical digests, ranks, correlations, distribution and IC |
| CandidateGovernance | Hypothesis, comparison and pre-OOS freeze validation |
| ComponentResearchStore / ComponentResearchAuthorization | Source evidence verification and current rights |
| HistoricalDatasetStore | Immutable serialization primitives |
| SwingCalculator / SwingBacktester | Preserve Legacy; shared Domain calculations available to research |
| ApiAuthorityAdmin / PageDto | Existing read-only administrator boundary and pagination |

No new ETL, provider approval system, production migration or trading write path was introduced.
