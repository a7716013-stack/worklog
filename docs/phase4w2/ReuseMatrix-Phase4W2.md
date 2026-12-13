# ReuseMatrix — Phase 4W.2

Implementation identity: `37c7baf8f3d47761e16b45c07a3b86de7829b2af`. Generated 2026-12-13T14:20:31.396176+00:00.

Domain reuses ModelComponentCalibration, WeightOptimizer, MultiObjectiveEvaluation, ResearchPortfolio V2, CorporateActionValidation, RobustWeightResearch, ModelRegistry and all unchanged Legacy calculators. Application reuses component authorization, archive byte validation and immutable manifest patterns. The new ControlledResearchStore is an extension with its own request/report manifest, surfaced through the existing model-runs workspace. Historical ModelResearchStore and IndependentOosService remain read/replay compatible. API owns transport and authorization; Application owns orchestration; Domain owns formulas/accounting; Web only renders API values. No new formulas are implemented in JavaScript.
