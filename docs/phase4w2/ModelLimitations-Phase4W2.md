# ModelLimitations — Phase 4W.2

Implementation identity: `37c7baf8f3d47761e16b45c07a3b86de7829b2af`. Generated 2026-12-13T14:20:31.396176+00:00.

ConservativeDailyOpen-v1 uses daily OHLCV and prior known liquidity. It is a conservative simulation, not validated intraday matching, an order-book queue or guaranteed broker execution. Suspension, price limits, partial fills and missing marks retain explicit failures/unknowns.

RiskBudget uses a diagonal covariance approximation (budget and individual volatility). It is not full covariance optimization, and cross-asset covariance risk has not been validated. These limits are typed in API reports, controlled freeze/model registry exports and UI. Synthetic engineering results do not establish real predictive performance. CandidatePrimary remains DENIED_NOT_PROMOTED and Phase5 remains LOCKED.
