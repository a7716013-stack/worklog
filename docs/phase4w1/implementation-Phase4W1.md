# Worklog v3.3.6 — Phase 4W.1

IMPLEMENTED_LOCAL_VERIFIED_EXTERNAL_GATES_BLOCKED. Baseline: 70128f70394236f44545eaf3ed3ca4ed2c45ec0e. Execution source: a91814b171aad3df08c7822c6c6257381e3b88f3. New derived digest: 7AA7DB227D58ADE6193B82A6D8EE43D57A45EDDB5BC29F933BC106AA08B49426.

Implemented read-only historical zero-trade reconstruction; fold/bootstrap/weight perturbation robustness with trade sufficiency; retained-position rebalancing; daily accounting/risk; rerun cost scenarios; seven-type synthetic corporate-action contracts with blocking real adapter; actual unchanged Legacy calculators versus Candidate models; independent rights/Pilot readiness; twelve promotion gates; administrator API and nine extra UI sections. Original eight tabs,19 features,93 blocked calibrations and126-day consumed OOS remain preserved.

Historical root cause: all260 target allocations cannot afford the registered1000-share unit. Old SCORE_REBALANCE does not apply its Threshold field. New development result has 11 completed cycles and remains INSUFFICIENT_TRADES; robust trading objective is unavailable when folds fail sample minima. Synthetic studies do not authorize promotion.

Core checks: 77; API/SQL checks: 883; actual new browser checks: 40. All stage timestamps, durations, failures, log digests and source identity are in RegressionReport; no completion is claimed until all required receipts pass.

Run `.\Start-WorkJournal.ps1` at http://localhost:5214. Research-only synthetic preview: `.\Start-WorkJournal3360.ps1 -SyntheticMarketData`. Ordinary daily startup keeps normal stock names and information. Isolated336 DB/cookie; no production migration. Verification: `python scripts/verify-phase4w1.py Validate`, BrowserLegacy, Guest; `python tests/phase4w1_browser_test.py`.

Code: Domain/Research contains HardeningContracts, ExecutionFunnel, RobustWeightResearch, PortfolioRebalanceV2, DailyPortfolioRisk, CostStressResearch and CorporateActionArchive. Application/Research coordinates hardening store, comparisons and data readiness. API exposes typed immutable reads; Web contains display-only changes. Release uses the existing guarded Azure workflow and exact-source GitHub CI. External rights, real dataset, real OOS and independent promotion remain blocked. Phase5 remains locked.


## Git and release receipts

Implementation commit: a91814b171aad3df08c7822c6c6257381e3b88f3. [PR #31](https://github.com/a7716013-stack/worklog/pull/31). [Same-SHA CI](https://github.com/a7716013-stack/worklog/actions/runs/48366069654) passed15/15 jobs; exact-source research replay matched.

Commit plan: implementation and initial local evidence, followed by a documentation commit recording the exact implementation SHA/CI. The final commit is independently CI-tested and rebuilt before deployment. Its receipt is artifacts/release336-verification.json; this document does not fabricate a self-referential final SHA. Release notes are CHANGELOG3.3.6. Rollback is the verified3.3.5 package; no DB migration or model promotion.

The local git executable is unavailable. Git upload uses repository Git-data APIs, with a baseline archive and byte-verified blobs. Source content matches are checked against the final downloaded commit; local Git index cleanliness is not asserted.
