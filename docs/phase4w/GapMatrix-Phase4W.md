# Phase 4W initial gaps

| Capability | Existing | Required extension |
| --- | --- | --- |
| Calibration | Train-only fits and persisted attempts | Complete blocked-record diagnostics |
| Weights | Immutable v1 weights | Versioned constrained search, complete attempt ledger |
| Backtest | Legacy single-instrument Swing | Research portfolio execution, costs and accounting |
| Walk-forward | Partition validation and label purge | Nested train search, independent holdout orchestration |
| Governance | Hypothesis/comparison/freeze | Weight, strategy, cost and selection bindings; OOS single use |
| Workspace | Component read API and tabs | Model read API and eight model research tabs |
| Data | Current rights and component approvals | Reaudit; no implicit acquisition permission |

Status: implementation and local acceptance complete for the synthetic research path. Real acquisition, execution metadata and promotion remain externally gated; accounting/rebalance limitations are recorded explicitly.
