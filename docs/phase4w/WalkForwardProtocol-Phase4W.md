# Walk-forward protocol

960 synthetic weekday sessions, 12 instruments; 250-session warmup, 252 Train, 63 Validation, 63 rolling step, four development folds, 126 independent holdout. Outcome horizon20; inner validation63 and embargo20. Labels crossing a partition boundary are purged. Each component has independent Train5/95 quantile parameters; constant/degenerate sets remain blocked. No Validation/OOS fitting. Raw Candidate-v1 19-feature formulas and 25/15/15/20/15/10 baseline remain immutable.

{
  "Version": "WalkForward-252-63-20-v1",
  "RegisteredAt": "2017-12-31T18:00:00+00:00",
  "Warmup": 250,
  "Train": 252,
  "Validation": 63,
  "RollingStep": 63,
  "Horizon": 20,
  "Embargo": 20,
  "MinimumFolds": 4,
  "IndependentOos": 126,
  "InnerValidation": 63,
  "MinimumCrossSection": 10,
  "MinimumPairs": 200,
  "MinimumDates": 20
}

ICIR is unannualized daily Pearson mean/population SD. Sharpe/Sortino use252, default riskfree0. Insufficient samples or zero denominators retain null/reasons. Benchmark comparisons align dates. Statistical outputs are descriptive and do not establish multiple-search-adjusted significance.
