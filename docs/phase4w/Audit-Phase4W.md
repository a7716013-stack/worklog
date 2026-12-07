# Phase 4W baseline audit

Remote main, v3.3.4 tag and latest release resolve to 39f7df71f77ff2818484c386245fc7046f157264. Main CI 47161753747 and release workflow 47161753981 succeeded. Older open PRs 26/27 remain untouched. Git CLI is unavailable; historical local .git is not the deployed source identity. All files in the verified release archive match the working directory after UTF-8 BOM/newline normalization. No existing file differences were overwritten.

The 24 Phase 4V delivery documents and persisted research were inspected. The actual report contains 1,178 calibrations and 93 blocked records, involving Institutional.Persistence and Risk.Drawdown. Full model coverage is blocked by strict completeness after constant/degenerate train normalization. Missing values must remain missing; the original calibration evidence remains immutable.

Existing ComponentResearchEngine, NumericalCalibration, ResearchMath, CandidateGovernance and immutable stores supply raw feature extraction, fitting, metrics, governance and evidence verification. SwingBacktester is a single-instrument fractional-share model; it cannot supply multi-instrument cash, lot, liquidity and exposure accounting without changing Legacy behavior. A separate research portfolio engine will reuse shared math and preserve SwingBacktester.

Implementation is in progress. This audit is not a completion or market-validation receipt. Real research requires current rights and dataset authorization; publishing code does not authorize acquisition or promotion.
