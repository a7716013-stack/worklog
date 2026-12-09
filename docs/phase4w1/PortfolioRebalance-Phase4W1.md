# Portfolio Rebalance v2

The existing ResearchPortfolio.Run overload and ledger implement five policies: equal, score-proportional, descending rank, inverse trailing volatility, and diagonal-covariance risk budget (`sqrt(budget)/volatility`). Risk budget is not a full covariance optimizer. Volatility requires 60 prior/current-close returns; a missing/zero estimate rejects allocation, never substitutes a guessed risk.

Signals are known at decision close; pending orders execute no earlier than the next session. Both retained holdings and membership changes produce target/actual weights and shares, deltas and residual settled cash. v2 explicitly applies Threshold to all strategies; this versioned change does not alter v1 SCORE_REBALANCE. Sector/position/exposure caps leave residual cash without hidden redistribution. Missing PIT sector data blocks allocation.

Default odd-lot unit is 1; whole-lot mode uses registered LotSize. The registered daily-open simulation is an assumption, not proof of executable quotes: tick/slippage/limit/suspension rules apply, with capacity bounded by prior known volume and realized daily volume. Partial orders persist up to three sessions; replacement targets cancel them, and final unexecuted orders remain unfinished. Sales are processed before purchases; T+2 proceeds stay unsettled and unavailable by default. No instantaneous risk-reduction fill is guaranteed.

Daily accounting separately exposes settled cash, unsettled sales, cash/stock entitlements and stock basis. Equity reconciles initial capital, realized PnL, held-position unrealized PnL and unpaid entitlement value. Raw prices only; inline dividends/splits and adjusted-price double counting are rejected. Unsupported fractional entitlements or overlapping unpaid stock-action transformations fail closed pending authoritative entitlement/cash-in-lieu evidence. All policies are research-only.

