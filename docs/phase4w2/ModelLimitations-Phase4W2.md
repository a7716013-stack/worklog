# ModelLimitations — Phase 4W.2

Implementation identity: `UNCOMMITTED_WORKING_TREE`. Generated 2026-12-13T14:09:34.203897+00:00.

ConservativeDailyOpen-v1 uses daily OHLCV and prior known liquidity. It is a conservative simulation, not validated intraday matching, an order-book queue or guaranteed broker execution. Suspension, price limits, partial fills and missing marks retain explicit failures/unknowns.

RiskBudget uses a diagonal covariance approximation (budget and individual volatility). It is not full covariance optimization, and cross-asset covariance risk has not been validated. These limits are typed in API reports, controlled freeze/model registry exports and UI. Synthetic engineering results do not establish real predictive performance. CandidatePrimary remains DENIED_NOT_PROMOTED and Phase5 remains LOCKED.
