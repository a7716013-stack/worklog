# Original OOS zero-trade diagnosis

The original saved result contains 126 daily equity observations, not completed trades. Across 26 rebalance sessions, 260 selected-stock allocations all reject as BELOW_MINIMUM_TRADING_UNIT. Capital 1,000,000 / TopN 10 gives 100,000 per target; selected prices require more cash for the registered 1,000-share lot. The saved order/fill ledger is empty, so turnover, fees, tax, slippage and net return are zero.

The v1 SCORE_REBALANCE implementation does **not** apply its Threshold field unless percentile filtering is configured. The 292 complete observations scoring at least 70 are a hypothetical score-distribution statistic, not actual selected orders. There are 1512 saved score rows; range 0.6668001467855443331606233735–93.39419468270922647637345876.

This is a read-only reconstruction. Original unrecorded order IDs and upstream membership/eligibility decisions are unknowable; they are not fabricated. Instrument, order-attempt and fill counts are separate units. Original report/OOS files retain their exact hashes. New allocation experiments use the last development fold selected by date, never the consumed OOS. Original evidence status is preserved; the new trade-sample policy labels zero fills COMPLETED_NO_TRADES.

Original OOS digest: `79E552DBA8E91E312F4F0E0919FBC79F692A83B51CDBC8C4F0EC35C41DD2C84C`. Derived funnel digest: `88AE0F6588B84291118003E92771ABC01BEAF8AE1E97BFF7225FBB58EA920C1C`.

