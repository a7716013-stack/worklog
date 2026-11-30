# Phase 4T Architecture Audit — delivery 3.3.2

Specification: Worklog v3.3.2 Phase 4T, desktop 股票 folder. Delivery corrected to 3.3.2 on 2026-11-30; original audit context is retained. Historical Phase 4L/M artifacts are preserved. Audit: 2026-11-29.

Re-read GitHub: main 4105024fbfce15c98e4dc1ab0526ab88984fe8b3; PR #25 open at e6692f1b184787f72e861c578c25e43adb24e1c7; PR #26 open at 6e80ca4ee68c845b08cc904aa10a28984f530fc4, stacked on #25. Phase 4S CI 45535384483 succeeded. Use #26 as parent without merging either PR. Local .git predates these deliveries: never stage all/reset the workspace; upload the Phase 4T delta on the verified Phase 4S tree.

Domain owns CandidateFeatureCatalog, V3CandidateCalculator, FullEvidenceScoreCalculator, CandidateGovernance, VersionedScore, SwingCalculator and SwingBacktester. Application UnifiedStockScoringService wraps unchanged Legacy calculators and blocks CandidatePrimary. ComponentDatasetStore/Gate remain authoritative for approval/replay. Phase 4R already supplies PilotScopeRules, CapturePermission, PilotTrust, IsolatedEnvironmentReceipt, AcquisitionRunConsent, RealAcquisitionWorker and ForwardCaptureStore. No duplicate systems or real acquisition are needed.

MarketRadarRecommendationService preserves 70/Top10/daily batch/ranking and optional score metadata in immutable snapshots. Swing uses scoring API, seven strategies and 75 threshold. Strategy/Paper execution remains unchanged. LocalGuestHost/Bootstrap enforce Development, loopback, dedicated DB/cookie, CSRF and synthetic providers. Web still owns EF/provider/UI orchestration; this increment does not claim complete extraction.

Missing: catalog-derived coverage requirements, six-component workspace, acceptance gates, fully identified blocked comparison, research protocol and Phase 4T evidence. This is code/metadata inspection, not production acceptance. Final binding and digests: engineering-Phase4T.json.
