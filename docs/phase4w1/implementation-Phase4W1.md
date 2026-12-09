# Worklog v3.3.6 — Phase 4W.1

IMPLEMENTED_LOCAL_VERIFIED_EXTERNAL_GATES_BLOCKED. Baseline: 70128f70394236f44545eaf3ed3ca4ed2c45ec0e. Execution source: 0000000000000000000000000000000000000000. New derived digest: A64BD66B9628E43B24738B2FF52FC7AC7D6D71FD711825CB933192C604B4AE75.

Implemented read-only historical zero-trade reconstruction; fold/bootstrap/weight perturbation robustness with trade sufficiency; retained-position rebalancing; daily accounting/risk; rerun cost scenarios; seven-type synthetic corporate-action contracts with blocking real adapter; actual unchanged Legacy calculators versus Candidate models; independent rights/Pilot readiness; twelve promotion gates; administrator API and nine extra UI sections. Original eight tabs,19 features,93 blocked calibrations and126-day consumed OOS remain preserved.

Historical root cause: all260 target allocations cannot afford the registered1000-share unit. Old SCORE_REBALANCE does not apply its Threshold field. New development result has 11 completed cycles and remains INSUFFICIENT_TRADES; robust trading objective is unavailable when folds fail sample minima. Synthetic studies do not authorize promotion.

Core checks: 77; API/SQL checks: 883; actual new browser checks: 40. All stage timestamps, durations, failures, log digests and source identity are in RegressionReport; no completion is claimed until all required receipts pass.

Run `.\Start-WorkJournal.ps1` at http://localhost:5214. Research-only synthetic preview: `.\Start-WorkJournal3360.ps1 -SyntheticMarketData`. Ordinary daily startup keeps normal stock names and information. Isolated336 DB/cookie; no production migration. Verification: `python scripts/verify-phase4w1.py Validate`, BrowserLegacy, Guest; `python tests/phase4w1_browser_test.py`.

Code: Domain/Research contains HardeningContracts, ExecutionFunnel, RobustWeightResearch, PortfolioRebalanceV2, DailyPortfolioRisk, CostStressResearch and CorporateActionArchive. Application/Research coordinates hardening store, comparisons and data readiness. API exposes typed immutable reads; Web contains display-only changes. Release uses the existing guarded Azure workflow and exact-source GitHub CI. External rights, real dataset, real OOS and independent promotion remain blocked. Phase5 remains locked.

