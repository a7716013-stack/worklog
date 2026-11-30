# Recommendation acceptance

Reuse MarketRadarRecommendationService/UnifiedStockScoringService. Category uses original 70 threshold; daily selection still deduplicates symbols, orders category/score/available weight/symbol and takes at most ten. Batch creation, personal tracking and owner-scoped snapshot queries are unchanged. Only new snapshots serialize optional comparison metadata; no historical backfill or rewrite occurs.

UI displays model versions, component breakdown/status/reasons, research status and unavailable comparison differences/ranks. Coverage is explicitly unknown, separate from available weight. Stock/date identity is added to new comparison rows; decision cutoff and historical universe remain null when unknown, so no cross-model rank is manufactured. Snapshot capture records its existing updated cutoff without claiming a historically approved Candidate dataset. CandidateScore/ScoreDifference/CandidateRank/RankDifference remain null.

Acceptance evidence: Phase4S parity/ranking/snapshot tests are retained and rerun; Phase4T tests assert nullable compatibility; local browser checks cover radar, persisted snapshot reread and cross-owner denial. Detailed observed outcomes and evidence class are in RegressionReport-Phase4T.json. No real recommendation ranking changes or Candidate buy signal.
