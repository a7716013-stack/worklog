# Worklog v3.3.6 — Phase 4W.1
## Research Hardening & Real Data Readiness

請以目前 Worklog GitHub 專案為基礎，完成 v3.3.6 Phase 4W.1 的實際程式開發、測試、文件及本機驗收。

本次不是單純產生規劃文件，必須實際實作可執行的研究引擎、資料契約、API、UI 與自動化測試。

## 0. Baseline Audit

Repository：a7716013-stack/worklog

已知基礎版本：v3.3.5

已知 main SHA：
70128f70394236f44545eaf3ed3ca4ed2c45ec0e

Phase 4W Implementation SHA：
5fb700fed721068abbfff421695dc66c513a8c3b

開始前：

1. 執行 git status、git branch、git log、git remote -v。
2. 確認最新 main、Release、PR、CI。
3. 不得覆蓋使用者尚未提交的修改。
4. 若最新版本與已知基準不同，先建立差異報告。
5. 建立 feature/phase4w1-research-hardening-336。
6. 閱讀 docs/phase4w 全部文件及相關 Domain、Application、API、Web、Tests。
7. 建立 Existing Component Reuse Matrix。
8. 優先延伸既有類別，不得建立重複的評分、回測、ETL 或研究引擎。

## 1. Preserve Existing Behavior

完整保留：

- Legacy Radar 70分及既有 Top10 選擇政策。
- Legacy Swing 75分及七種波段策略。
- Candidate-v1 六構面及19項特徵。
- 原始公式、FormulaDigest、ParameterSet、WeightSet 版本。
- 既有推薦追蹤及不可變評分快照。
- Strategy Signal、Paper Order 相容性。
- 一般本機訪客與研究管理員的權限隔離。
- Phase 4W 已保存的全部研究證據。
- 原始93筆校準失敗紀錄。
- 原始126日合成 OOS 紀錄。

不得修改歷史證據以製造成功結果。

## 2. OOS Zero-Trade Root Cause Analysis

優先分析 Phase 4W IndependentOOS：

- 126 observations
- NetReturn = 0
- Turnover = 0
- Commission = 0
- Tax = 0
- Slippage = 0
- CandidatePrimary = DENIED_NOT_PROMOTED

追查實際程式碼及原始證據，確認零交易根因。

建立 Signal-to-Fill Funnel：

Universe → Data Eligibility → Feature Calculation → Complete Score → Threshold → Strategy Signal → Allocation → Order → Fill。

每個交易日及每個候選模型保存：

- InputCount
- PassedCount
- RejectedCount
- PrimaryRejectionReason
- AdditionalRejectionReasons
- ModelIdentity
- DatasetIdentity
- EvidenceDigest

每一層必須具備數量守恆，避免重複計算拒絕數。

若原始 OOS 未保存足夠的診斷證據，明確記錄無法判定的部分，不得補造歷史資料。

允許唯讀分析原始證據及隔離的開發診斷，不得將已消耗 OOS 重新用於模型選擇。

新增 Score Distribution、Threshold Pass Rate、Signal Count、Order Count、Fill Count、No-Trade Days、Rejected Order Diagnostics。

新增研究狀態：

COMPLETED_VALID
COMPLETED_NO_TRADES
INSUFFICIENT_TRADES
INSUFFICIENT_COVERAGE
BLOCKED_BY_DATA
FAILED_EXECUTION

零交易不得視為有效研究。

最低有效交易樣本及覆蓋率必須事前登錄，禁止依 OOS 結果調整。

## 3. Robust Weight Optimization

延伸既有 WeightSet、WeightSearch、MultiObjective、Pareto、WalkForward 架構。

新增：

- Weight Perturbation
- Fold Stability
- Block Bootstrap Stability
- Boundary Sensitivity
- Rank Stability
- Regime Robustness
- Weight Concentration
- Effective Component Count
- Worst Fold Performance

保留原始權重：

Trend 25
Momentum 15
VolumePrice 15
Institutional 20
RelativeStrength 15
RiskQuality 10

保留 Phase 4W 合成候選：

5 / 5 / 5 / 35 / 35 / 15

不得直接將合成候選提升為正式模型。

所有權重合計必須為100。

建立版本化 Robust Objective，支援開發研究品質、Fold 離散程度、集中度及換手成本懲罰。

所有搜尋空間、種子、目標函數、限制及超參數必須事前登錄。

所有參數校準只允許使用相應 Train 資料。

不得使用 OOS 選擇模型、門檻或權重。

## 4. Portfolio Rebalance Engine V2

重用現有 Portfolio Backtest 與 Ledger。

支援：

- Equal Weight
- Score Weighted
- Rank Weighted
- Inverse Volatility
- Risk Budget

建立 TargetWeight、ActualWeight、TargetShares、ActualShares、RebalanceDelta、ResidualCash。

支援保留持股的精確權重調整，不限於股票成員增減。

支援交易單位、零股政策、部分成交、未成交、委託到期、成交量限制、價格限制、停牌、交割及可用資金政策。

所有交易成本及現金流必須可重播。

不得使用未來資料或訊號產生前不可取得的價格。

日線資料不足以證明成交時，採明確的保守成交政策或阻擋，不得假設全部成交。

保留原有回測政策版本及相容性。

## 5. Daily Portfolio Risk

新增每日市值風險監控：

- Market Exposure
- Position Concentration
- Sector Exposure
- Cash Ratio
- Portfolio Volatility
- Drawdown
- Liquidity Risk
- Historical VaR
- Expected Shortfall

風險統計資料不足時回傳 null 及原因。

風險限制須區分：

- Order-time limit
- Target allocation limit
- Mark-to-market breach
- Risk reduction signal
- Actual execution

不得保證風險超標時一定可以立即成交。

新增版本化 RiskPolicy。

所有風險參數皆為可配置研究設定，不得自行套用至正式模型。

## 6. Cost Stress Test

建立相同訊號、相同資料、相同期間下的交易成本情境研究。

至少支援：

- 0.5x
- 1.0x
- 1.5x
- 2.0x
- 3.0x

成本項目包含手續費、最低手續費、交易稅、滑價、流動性及交易單位影響。

各成本情境重新執行成交及帳務，不得只修改最終報酬。

保存 GrossReturn、NetReturn、Commission、Tax、Slippage、Turnover、MDD、Sharpe、Sortino、TradeCount。

## 7. Corporate Action Archive Adapter

建立公司行動資料契約及核准資料介面。

支援：

- Cash Dividend
- Stock Dividend
- Stock Split
- Capital Reduction
- Suspension
- Delisting
- Instrument Identity Change

保存公告日、生效日、基準日、發放日、PublishedAt、AvailableAt、RevisionId、RawDigest、PermissionDigest。

建立持股股數、成本基礎、應收股利及現金入帳測試。

不得重複計算還原價格及股利現金流。

沒有獨立核准來源時，僅實作合成測試與阻擋式 Adapter。

不得使用推測資料補齊真實歷史紀錄。

## 8. Real Data Readiness

檢查 TWSE、TPEx、FinMind 及既有資料快取。

分別建立：

ACQUIRE
STORE
RESEARCH
REDISTRIBUTE

四種權利狀態。

既有 Legacy 快取不得自動視為合格 PIT 歷史研究資料。

檢查原 Pilot 執行窗口及到期狀態。

原窗口截止 2026-12-08T00:00:00Z。

不得自行延長或產生核准紀錄。

建立新的 Review-only Pilot Proposal，包含精確 endpoint、schema、股票池、日期、欄位、儲存限制、請求上限、保留政策、執行環境、來源 SHA、獨立審查人及執行同意。

規劃 Technical Pilot、Small Research Dataset、Standard Research Dataset、Extended Research Dataset。

100–300檔、4–5年歷史資料僅為容量規劃。

若權利、環境、範圍、資料集或執行同意未核准，保持 BLOCKED。

不得下載真實市場資料、購買資料或啟用 Production ETL，除非另有明確獨立核准。

## 9. Champion–Challenger Research

建立公平比較框架：

- Legacy Radar
- Legacy Swing
- Candidate-v1
- Research Candidate

分別執行 Score-only Comparison 及 End-to-End Comparison。

統一資料集、股票池、日期、初始資金、成本、成交限制、Benchmark、風險政策。

若模型資料覆蓋率不同，須揭露各自覆蓋率及共同合格樣本。

不得把不同樣本上的績效直接比較。

真實資料不足時僅允許明確標示的合成研究。

## 10. Model Promotion Gate V2

建立12項接管就緒檢查：

1. Formula Integrity
2. Provider Rights
3. Historical PIT Dataset
4. Full Component Coverage
5. Real Baseline
6. Weight and Parameter Stability
7. Valid Trade Samples
8. Portfolio Accounting and Corporate Actions
9. Champion–Challenger Comparison
10. Independent OOS
11. Shadow and Product Acceptance
12. Independent Promotion Approval and Rollback

所有 Gate 必須由證據判定。

不得使用前端布林值或手動勾選直接通過。

新增研究結果不代表模型已核准。

維持：

CandidatePrimary = DENIED_NOT_PROMOTED
Phase5 = LOCKED

## 11. RESTful API

延伸 /api/v1/research/model-runs。

新增或重用：

/{id}/execution-funnel
/{id}/score-distribution
/{id}/rejections
/{id}/weight-stability
/{id}/boundary-sensitivity
/{id}/rebalance
/{id}/risk-exposure
/{id}/cost-stress
/{id}/corporate-actions
/{id}/champion-challenger
/{id}/promotion-readiness

保留管理員唯讀授權、分頁、no-store、ReadPolicy、ProblemDetails、證據雜湊驗證。

GET 不得執行研究、下載資料、修改證據或產生核准。

不公開本機檔案路徑、Token、Secrets。

## 12. Research Center UI

延伸現有 /StockAnalysis/ModelResearch。

保留原八個研究分頁。

新增研究強化區域：

- 交易診斷
- 分數分布
- 權重穩定性
- 資金配置及再平衡
- 每日風險監控
- 成本壓力測試
- 公司行動及資料就緒
- Champion–Challenger
- Promotion Readiness

所有圖表使用實際 API 證據。

沒有資料時顯示 null、N/A 或 BLOCKED 及原因。

不得生成虛構績效、排名、成交紀錄或通過率。

維持響應式設計及手機操作。

JavaScript 僅負責呈現，不得重複實作核心研究公式。

## 13. Tests and Regression

保留並執行全部既有回歸測試。

新增 Phase4W1 Core、API Contract、Browser、Replay、Accounting、Governance Tests。

重點測試：

- Funnel conservation
- Rejection reason accuracy
- No-trade rejection
- Missing evidence
- Deterministic weight search
- Boundary sensitivity
- Train-only calibration
- OOS single-use enforcement
- Portfolio rebalance
- Partial fill
- Insufficient cash
- Trading unit
- Corporate action accounting
- No dividend double counting
- Daily exposure breach
- Cost stress
- Data permission fail-closed
- Champion–Challenger comparable universe
- CandidatePrimary denied
- Unauthorized API access
- Browser actual HTTP
- Immutable evidence verification

不得刪除、跳過或弱化既有測試來達成 PASS。

## 14. Documentation

在 docs/phase4w1 建立：

1. Specification-Phase4W1.md
2. ReuseMatrix-Phase4W1.md
3. GapMatrix-Phase4W1.md
4. ZeroTradeRootCause-Phase4W1.md
5. ExecutionFunnel-Phase4W1.json
6. ScoreDistribution-Phase4W1.json
7. RejectionDiagnostics-Phase4W1.json
8. TradeSamplePolicy-Phase4W1.json
9. WeightStability-Phase4W1.json
10. BoundarySensitivity-Phase4W1.json
11. RobustObjective-Phase4W1.json
12. PortfolioRebalance-Phase4W1.md
13. PortfolioAccounting-Phase4W1.json
14. RiskPolicy-Phase4W1.json
15. RiskExposure-Phase4W1.json
16. CostStress-Phase4W1.json
17. CorporateActionContract-Phase4W1.md
18. CorporateActionVerification-Phase4W1.json
19. DataAuthority-Phase4W1.json
20. PilotProposal-Phase4W1.json
21. DatasetReadiness-Phase4W1.json
22. ChampionChallenger-Phase4W1.json
23. OosGovernance-Phase4W1.json
24. PromotionReadiness-Phase4W1.json
25. APIContractChange-Phase4W1.md
26. LocalGuestAcceptance-Phase4W1.json
27. RegressionReport-Phase4W1.json
28. SourceManifest-Phase4W1.json
29. RollbackPlan-Phase4W1.md
30. engineering-Phase4W1.json
31. implementation-Phase4W1.md

文件必須由實際程式及研究證據支持，不得以文件存在代表功能完成。

## 15. Local Delivery

更新 README、CHANGELOG、版本資訊及本機啟動器。

建議：

Start-WorkJournal3360.ps1
http://localhost:5215
WorkJournal_LocalGuest_336
WorkJournal.LocalGuest.336

實作前檢查 Port 及命名是否衝突。

保留 Start-WorkJournal.ps1 統一入口。

保留一般本機訪客正常股票名稱與既有市場功能。

合成研究模式必須明確隔離，不能被誤認為真實市場研究。

禁止修改正式資料庫。

如確有資料庫 Migration 需求，先提出設計與相容性報告，等待核准。

## 16. Final Verification

完成後執行：

- Solution Build
- Existing Regression
- Phase4W1 Core Tests
- API/SQL Contract Tests
- Browser Tests
- Synthetic Research
- Deterministic Replay
- Evidence Digest Verification
- OOS Governance Verification
- Local Guest Isolation

輸出實際測試數量、通過、失敗、跳過、執行時間、來源 SHA 及證據摘要。

任何未完成項目必須列出原因、阻擋條件及下一步。

若真實資料未核准，交付狀態使用：

IMPLEMENTED_LOCAL_VERIFIED_EXTERNAL_GATES_BLOCKED

若工程測試未通過，則不得使用上述完成狀態。

## 17. Git and Release Boundary

完成本機實作與驗收後，整理 Commit Plan、Git Diff、PR Description、Release Notes、Rollback Plan。

不得自行 merge main、建立正式 Release、部署正式網站、啟用 Production ETL 或提升 CandidatePrimary。

需要上述操作時，先提交實際驗收結果供使用者確認。

不得進入 Phase5。

ML、DL、Bayes、LLM、RAG、Embedding 僅保留未來規劃。

## 18. Completion Report

最終回報：

1. 實際修改檔案。
2. 重用的既有元件。
3. OOS 零交易根因及證據。
4. 權重穩定性研究結果。
5. 再平衡及風險引擎驗證。
6. 公司行動資料介面完成情況。
7. 真實資料授權及 Pilot 狀態。
8. Champion–Challenger 比較結果。
9. 全部測試結果。
10. 本機網站啟動方式。
11. Git Branch、Commit SHA、未提交修改。
12. 未完成事項及外部阻擋。
13. Phase 4X 是否具備進入資格。

請按照 Sprint 1 至 Sprint 6 持續完成實際開發，不要只產生設計文件後停止。

若遇到外部授權阻擋，停止相關真實資料操作，但繼續完成不依賴外部授權的工程實作及合成驗證。

## Session decisions

The user explicitly authorized local implementation, Git upload and online deployment. This supersedes the original no-deploy default, but grants no market acquisition, ETL or promotion approval. AGENTS.md and prior user preference require localhost:5214, not suggested 5215.

Six engineering sprints: 1 baseline and historical funnel; 2 robust development diagnostics; 3 rebalancing/accounting/risk/actions; 4 rights/comparison/promotion; 5 API/UI/isolated local delivery; 6 regression/replay/docs/same-SHA release. Policies are registered before each new synthetic engineering execution; the original OOS was already observed, so none of this is a new independent holdout. The 20-cycle, 5-instrument, 90%-coverage minima remain fixed despite the observed insufficient sample.

