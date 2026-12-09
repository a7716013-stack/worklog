# Existing component reuse

| Component | Reuse and extension |
|---|---|
| ResearchPortfolio / PortfolioResult / trade ledger | New versioned overload, retained-position resizing; original v1 method remains unchanged |
| PortfolioAnalytics | Shared return/risk-adjusted/cost metrics; its partial-sell observation definition stays explicitly labeled |
| WeightSet / WeightOptimizer / ModelWalkForward | Same constraints, weights, saved train-fitted transformations and development folds |
| MultiObjective / Pareto | Historical qualities remain descriptive; new objective/Pareto rejects insufficient trade folds |
| ModelResearchStore / IndependentOosService | Hash-verified reads only of original saved run and consumed OOS |
| MarketRadarScoreCalculator / SwingCalculator | Actual unchanged calculators, including seven strategy predicates |
| PilotScopeRules / ForwardCaptureStore | Existing scope, exact endpoint and independent-purpose permission checks; no new acquisition engine |
| API authorization, ReadPolicy, PageDto, ProblemDetails | Extended existing model-runs resource; GET reads stored evidence only |
| Existing ModelResearch view | Original eight tabs plus nine hardening sections; browser only renders API data |

New calculations are in Domain/Application, shared by controlled CLI and API read models. No new scoring formula, production trading engine or ETL was created. Existing unrelated Web calculations were not part of this migration.

