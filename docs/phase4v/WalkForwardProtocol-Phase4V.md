# Walk-forward protocol

Two preregistered synthetic development folds use 24 train and 24 validation sessions, a three-session outcome horizon, minimum 10 instruments/date, 20 usable dates and 200 outcome pairs. Three label-boundary sessions are purged independently per fold, leaving 21 usable dates (252 pairs) when complete. The protocol includes the existing embargo validator and fixed 120-session feature lookback. These synthetic 3-day diagnostics do not satisfy a real 20-day research milestone.

Each fold learns its own frozen parameters from Train only, before Validation. OOS is excluded and cannot select candidates. Search budget 64 covers 62 attempts, including seven methods, lookback/risk/institutional horizon, fitted bounds/hump anchors and 19 independent ablations. All attempts and reasons persist. ICIR uses daily Pearson mean divided by population daily Pearson SD, unannualized; zero SD returns null. Standard error is descriptive and does not adjust serial dependence. Quantile ties stay together and may leave empty bins; minimum cross-section is 10. Turnover is a ranking proxy, not executed trading cost. Matrices use pooled common observations and may contain time-trend effects.

Exact registered protocol:

```json
{
  "Version": "phase4v-synthetic-3day-v1",
  "Folds": [
    {
      "Code": "F1",
      "Train": {
        "Start": "2024-07-01",
        "End": "2024-08-01"
      },
      "Validation": {
        "Start": "2024-08-07",
        "End": "2024-09-09"
      },
      "Oos": {
        "Start": "2024-09-23",
        "End": "2024-09-25"
      }
    },
    {
      "Code": "F2",
      "Train": {
        "Start": "2024-07-03",
        "End": "2024-08-05"
      },
      "Validation": {
        "Start": "2024-08-09",
        "End": "2024-09-11"
      },
      "Oos": {
        "Start": "2024-10-01",
        "End": "2024-10-07"
      }
    }
  ],
  "OutcomeHorizons": [
    3
  ],
  "Quantiles": 5,
  "EmbargoSessions": 3,
  "PurgeRule": "LabelEndWithinPartition-v1",
  "QuantileRule": "MidrankKeepTies-v1",
  "DistributionRule": "LinearOrderStatistic-v1",
  "AblationRule": "SubtractNoRedistribution-v1"
}
```
