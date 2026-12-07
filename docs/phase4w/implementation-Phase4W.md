# Worklog v3.3.5 — Phase 4W

Baseline39f7df71f77ff2818484c386245fc7046f157264. Numerical weight search, portfolio accounting, nested walk-forward, multiobjective/Pareto, regime/threshold research and frozen single-use OOS now run in Domain/Application. API and eight-tab Web workspace read immutable evidence. The full original specification is preserved separately.

Actual synthetic execution: 196 evaluated candidates across4folds; 60 threshold experiments; 8520 observations from original19-feature calculations. Core95, API/SQL816 and actual browser evidence are recorded in RegressionReport. Exact current run identity is in JSON manifests. Zero SHA explicitly means precommit working-tree evidence; release packaging reruns from the final CI-tested source SHA.

Real research remains NOT_RUN, candidate selection INSUFFICIENT, promotion NOT_ELIGIBLE, CandidatePrimary denied and Phase5 locked. Current real adapter needs independently approved execution metadata and corporate-action archive support; no market downloads or approval creation occurred. Accounting and rebalance limitations are explicit in PortfolioAccountingVerification.

Start: .\Start-WorkJournal.ps1 at http://localhost:5214. Explicit synthetic tests: .\Start-WorkJournal3350.ps1 -SyntheticMarketData. Verification: python scripts/verify-phase4w.py Core / Regression / Api / Replay / OOS; python tests/phase4w_browser_test.py. No production DB migration.
