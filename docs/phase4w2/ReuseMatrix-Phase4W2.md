# ReuseMatrix — Phase 4W.2

Implementation identity: `UNCOMMITTED_WORKING_TREE`. Generated 2026-12-13T14:09:34.203897+00:00.

Domain reuses ModelComponentCalibration, WeightOptimizer, MultiObjectiveEvaluation, ResearchPortfolio V2, CorporateActionValidation, RobustWeightResearch, ModelRegistry and all unchanged Legacy calculators. Application reuses component authorization, archive byte validation and immutable manifest patterns. The new ControlledResearchStore is an extension with its own request/report manifest, surfaced through the existing model-runs workspace. Historical ModelResearchStore and IndependentOosService remain read/replay compatible. API owns transport and authorization; Application owns orchestration; Domain owns formulas/accounting; Web only renders API values. No new formulas are implemented in JavaScript.
