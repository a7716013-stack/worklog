# Worklog v3.3.5 — Phase 4W Development Specification

## 1. 專案任務

請在現有 Worklog ASP.NET MVC 專案上開發：

Version：3.3.5

Phase：4W

Title：Model Weight Optimization & Independent Validation

GitHub Repository：
https://github.com/a7716013-stack/worklog

基準版本：v3.3.4 Phase 4V

已知基準 Commit：
39f7df71f77ff2818484c386245fc7046f157264

開始前先檢查最新 main、Git status、Tag、Release、未合併 PR、CI 及現有工作目錄。若已有更新版本或未提交修改，不得直接覆蓋，應先分析差異。

本階段目標為六構面權重最佳化、完整模型研究、投資組合回測、模型穩定性分析、候選選擇及獨立 OOS 驗證工程。

不得只產出規劃文件，必須完成實際程式、數值運算、研究執行、API、UI、測試及可重播證據。

## 2. 閱讀現有專案

完整檢查現有：

- Domain / Application / API / Web / Evidence CLI 架構。
- Phase 4S、4T、4U、4V 相關程式與文件。
- CandidateFeatureCatalog。
- V3CandidateCalculator。
- FullEvidenceScoreCalculator。
- UnifiedStockScoringService。
- ComponentResearchStore。
- CandidateGovernance。
- ComponentDatasetGate。
- ComponentDatasetStore。
- SwingCalculator、SwingBacktester。
- MarketRadarRecommendationService。
- 現有歷史研究、PIT、ETL、資料授權及研究執行服務。
- docs/phase4v 全部24份交付文件。
- 現有研究 API、OpenAPI、測試及啟動腳本。

以實際程式碼為準，優先重用既有服務，不重複建立相同功能。

## 3. 必須保留的既有功能

保留 Candidate-v1 原始公式及 FormulaDigest。

保留六構面權重：

Trend 25
Momentum 15
VolumePrice 15
Institutional 20
RelativeStrength 15
RiskQuality 10

保留19項特徵定義。

保留 Legacy 正式評分、推薦追蹤70分、Top 10 選擇規則、波段分析75分及七種波段策略。

保留既有推薦快照、虛擬單、會員隔離及歷史紀錄。

不得重新計算或覆

# Worklog v3.3.5 — Phase 4W
## Model Weight Optimization & Independent Validation

### 0. Mission

延續 Worklog v3.3.4 Phase 4V。

完成六構面權重最佳化、校準失敗診斷、完整模型回測、多目標評估、Walk-forward、市場環境分析、推薦與波段門檻研究、候選模型選擇及 Independent OOS 執行能力。

本階段必須交付實際可運算、可測試、可保存、可重播的完整模型研究系統。

不得僅新增靜態報告、Mock UI、固定結果或永遠回傳 BLOCKED 的占位程式。

真實研究未取得資格時，仍須完成可執行的工程及合成測試，但不得宣稱真實研究完成。

### 1. Repository Baseline

Repository：

https://github.com/a7716013-stack/worklog

已知基準：

- Release：v3.3.4
- Phase：4V
- Main SHA：39f7df71f77ff2818484c386245fc7046f157264
- PR：#29
- CI：47161753747
- 目標版本：3.3.5
- 目標階段：Phase 4W

建議分支：

feature/phase4w-model-optimization-335

開始前重新確認 main、Release、PR、CI、AGENTS.md、git status、git log。

若基準已更新，記錄差異並使用實際正確基準。

不得覆蓋使用者未提交修改。

不得重複合併已包含於 main 的舊 PR。

### 2. Architecture Audit

完整檢查現有：

- CandidateFeatureCatalog
- V3CandidateCalculator
- CandidateMath
- FullEvidenceScoreCalculator
- CandidateGovernance
- ApprovedDatasetAdapter
- CandidateScoringExecutor
- UnifiedStockScoringService
- ComponentDatasetGate
- ComponentDatasetStore
- HistoricalDatasetBuilder
- ResearchEngine
- ResearchMath
- ResearchStore
- ScoringRunStore
- Phase4V Calibration Engine
- Phase4V Component Research Engine
- Phase4V Sensitivity Analysis
- Phase4V Correlation Analysis
- Phase4V Ablation Research
- SwingBacktester
- SwingCalculator
- MarketRadarRecommendationService
- Strategy Signal
- Paper Order
- Research Workspace
- Local Guest
- RESTful API

上述名稱若與實際程式不同，以 Repository 內容為準。

先完成 Audit、GapMatrix、ReuseMatrix。

避免重複建立既有 ETL、資料集、研究引擎、回測引擎及權限架構。

### 3. Immutable Baseline

保留 V3EvidenceCandidate-v1。

FormulaDigest：

81C788B359568B2B058EC92EDFE2F30A3593D7C2A23B3BE8C126BA026D06CBFB

原始六構面權重：

- Trend：25
- Momentum：15
- VolumePrice：15
- Institutional：20
- RelativeStrength：15
- RiskQuality：10

維持19項既有特徵及原始公式。

不得修改 Candidate-v1 缺值處理、原始權重、參數、公式 Digest。

保留 Legacy Radar、Legacy Swing、70分資格門檻、Top10、75分優先研究、七種波段策略及既有虛擬單行為。

新模型僅供研究。

### 4. Calibration Diagnostics

讀取 Phase4V 實際校準證據。

已知：

- 1,178次校準
- 1,085次 FITTED
- 93次 BLOCKED
- 62組研究嘗試
- 38組消融研究
- 2個開發 Fold

重新驗證實際紀錄，不直接信任摘要數字。

分析所有 BLOCKED 紀錄。

分類：

- ConstantDistribution
- ZeroVariance
- InsufficientSamples
- InsufficientUniqueValues
- DegenerateQuantiles
- MissingFeature
- InvalidRange
- PitViolation
- UnapprovedDataset
- InvalidParameters

沿用既有 Reason Code，必要時擴充。

保存 FeatureCode、FoldId、Method、SampleCount、UniqueCount、BlockingReason、InputDigest。

找出候選模型完整 Coverage 為0的實際原因。

不得透過任意填值、缺失權重重新分配或降低樣本門檻修復 Coverage。

所有修正須使用獨立研究版本。

### 5. Data Activation

重新確認 TWSE、TPEx、FinMind 及既有歷史資料權利。

逐項驗證 ACQUIRE、STORE、RESEARCH、REDISTRIBUTE。

沿用既有 authority、PilotTrust、CapturePermission、PilotScope、IsolatedEnvironmentReceipt、AcquisitionRunConsent。

原候選 Pilot 窗口：

2026-12-01T00:00:00Z 至 2026-12-08T00:00:00Z。

重新確認有效期。

若過期，提出新的 review-only scope，不得自行延長或建立核准。

審查 Legacy 歷史資料重用資格。

保留歷史身份、交易日曆、股票池、基準、公司行動、價格基礎、資料公布時間及修訂證據。

禁止以目前股票池回填歷史股票池。

初始容量規劃可採100至300檔股票、4至5年歷史資料。

實際資料範圍依研究分區、回看期、Outcome Horizon、有效樣本及獨立核准決定。

不得將容量規劃視為下載許可。

### 6. Weight Optimization Engine

建立版本化 WeightSet、WeightSetChecksum、WeightConstraints、WeightSearchRequest、WeightSearchResult。

支援：

1. Fixed Baseline
2. Preset Comparison
3. Constrained Grid Search
4. Coordinate Search
5. Seeded Random Search
6. Local Sensitivity

研究限制初始建議：

- 六構面權重總和100
- 單構面權重5至35
- Grid Step 5
- 禁止負權重
- 搜尋預算事前登記
- 固定亂數種子
- 相同輸入可重播

初始研究權重：

Baseline：25/15/15/20/15/10

Trend：30/15/15/15/15/10

Momentum：20/25/20/15/15/5

Institutional：20/10/15/30/15/10

Risk：20/10/10/15/15/30

Balanced：20/15/15/20/15/15

以上僅為研究假設。

禁止修改 Candidate-v1 原始權重。

若研究特徵內部權重，必須使用獨立聚合版本，明確記錄公式變更。

所有候選必須保存，不得只保存最佳結果。

完整模型比較須使用共同合格股票池及決策時間，另行呈現各候選 Coverage 差異。

### 7. Multi-objective Evaluation

建立 Hard Gate 與 Soft Score。

Hard Gate 包含：

- Provider Rights
- Dataset Eligibility
- PIT Integrity
- Component Completeness
- Sample Sufficiency
- Partition Isolation
- Execution Cost Integrity
- Replay Integrity

不符合必要條件時不得以綜合分數抵銷。

初始 Soft Score 研究權重：

- Predictive Ability：25
- Profitability：20
- Risk Control：20
- Stability：15
- Coverage：10
- Trading Efficiency：10

此為研究品質評估權重，不是股票評分權重。

事前登記各指標的正規化方式、方向、門檻、缺值政策及比較方法。

不得使用 OOS 分布擬合評估標準。

支援 Pareto Comparison，呈現報酬、風險、Coverage、換手率之間的取捨。

保存全部指標及不確定性，不得僅保存總分。

### 8. Portfolio Backtest Engine

優先重用既有 SwingBacktester 及相關數學元件。

建立獨立研究投資組合回測。

支援：

- SCORE_TOP_N
- SCORE_THRESHOLD
- SCORE_REBALANCE
- SCORE_SWING_FILTER

初始研究參數：

- InitialCapital：1,000,000 TWD
- TopN：5、10、20
- HoldingPeriod：5、10、20、60交易日
- Rebalance：Weekly、Biweekly、Monthly
- PositionSizing：EqualWeight
- MaxPositionWeight：20%
- MaxGrossExposure：100%
- NoLeverage
- NoShortSelling

參數須事前登記及版本化。

不得將研究交易寫入真實交易或正式虛擬單。

所有訊號以決策時點可取得的資料產生。

收盤後訊號不得假設同日收盤成交。

處理：

- 停牌
- 漲跌停
- 無成交量
- 部分成交
- 現金不足
- 股數限制
- 公司行動
- 下市
- 無法退出部位
- 未完成交易

禁止以不存在的價格強制成交。

### 9. Execution Cost Model

建立版本化 ExecutionCostPolicy。

支援：

- BuyCommission
- SellCommission
- MinimumCommission
- SellTransactionTax
- Slippage
- LiquidityLimit
- ParticipationRate
- LotSize
- PriceTick
- PartialFill

費率依歷史日期、商品類型及適用政策決定。

研究假設費率須明確標示，不得宣稱為已確認的真實券商費率。

交易成本不得重複扣除。

所有模型比較使用一致執行政策。

保存 GrossReturn、NetReturn、TotalCommission、TotalTax、TotalSlippage、Turnover。

### 10. Portfolio Accounting

建立可驗證的投資組合會計。

保存：

- Cash
- Positions
- AverageCost
- MarketValue
- RealizedPnL
- UnrealizedPnL
- Fees
- Tax
- Equity
- Exposure
- DailyReturn
- Drawdown

確保資產與現金一致。

禁止負現金及超過部位限制，除非另有明確研究協定。

處理公司行動及價格調整，避免股利重複計算。

交易紀錄與淨值曲線須可完整重播。

### 11. Performance Analytics

實作或重用：

- TotalReturn
- CAGR
- MaximumDrawdown
- SharpeRatio
- SortinoRatio
- CalmarRatio
- WinRate
- ProfitFactor
- Expectancy
- Turnover
- Alpha
- Beta
- InformationRatio
- IC
- RankIC
- ICIR
- QuantileSpread
- Coverage
- Stability

明確記錄報酬頻率、年化方式、無風險利率、標準差政策、基準及分母。

常數分布、樣本不足、分母為零時回傳 null 與原因。

禁止 NaN、Infinity 或任意補零。

基準報酬須與策略採一致期間及合理的價格／總報酬基礎。

### 12. Walk-forward Research

建立完整 Walk-forward Protocol。

初始研究建議：

- Warm-up：至少250交易日
- Train：252交易日
- Validation：63交易日
- RollingStep：63交易日
- OutcomeHorizon：20交易日
- DevelopmentFolds：目標至少4組
- IndependentOOS：目標至少126交易日

依實際資料範圍計算可行分區。

若資料不足，回傳 INSUFFICIENT，不得縮短必要回看期冒充完整研究。

每個 Fold 獨立擬合參數與權重。

Train 內若需要選擇參數，使用獨立內部分區及 purge。

Validation 不得參與該 Fold 的 Fit。

Purge 必須依實際 Outcome 時間範圍排除跨界樣本。

Embargo 必須事前登記並驗證。

OOS 不得參與特徵選擇、權重搜尋、正規化擬合、門檻選擇及候選排序。

### 13. Market Regime Analysis

建立版本化 MarketRegimeClassifier。

趨勢維度：

- Bull
- Bear
- Sideways
- Unknown

波動維度：

- HighVolatility
- LowVolatility
- Unknown

僅使用決策時點可取得的歷史市場基準資料。

分類門檻在 Train 擬合或事前登記。

禁止以未來市場高低點反向標記當時市場環境。

輸出各環境：

- SampleCount
- Coverage
- IC
- RankIC
- NetReturn
- Drawdown
- Sharpe
- Turnover
- Stability

本階段不啟用正式動態權重切換。

### 14. Threshold Research

保留 Legacy Radar 70分資格門檻、Top10、既有補充分類。

保留 Legacy Swing 75分優先研究及七種策略。

針對新模型研究：

- Fixed Threshold：50、55、60、65、70、75、80
- Percentile Threshold：Top5%、Top10%、Top20%
- TopN：5、10、20
- Hybrid Threshold
- Risk Filter

研究分數分布、入選比例、Coverage、未來報酬、風險及換手率。

禁止直接假設新模型70分等於 Legacy 70分。

禁止為了湊足推薦數量降低研究門檻。

門檻只能在開發階段選擇。

選擇後必須與模型一併凍結。

### 15. Model Registry and Candidate Governance

沿用 CandidateGovernance。

保留現有 FormulaLifecycle、ResearchLifecycle、DatasetLifecycle、PromotionLifecycle。

建立完整研究模型識別。

每個候選至少綁定：

- ModelVersion
- FormulaDigest
- ParameterSetId
- ParameterChecksum
- WeightSetId
- WeightSetChecksum
- DatasetSnapshotId
- DatasetApprovalId
- UniverseSnapshotId
- BenchmarkSnapshotId
- ResearchProtocolDigest
- StrategyPolicyDigest
- ExecutionCostPolicyDigest
- CodeCommitSha

沿用 CandidateHypothesis、CandidateComparison、CandidateFreezeReceipt。

候選假設必須早於研究執行。

不得預先指定 Candidate-v2 或 Candidate-v3 為勝出模型。

治理決策：

- KEEP_V1
- REJECTED
- INSUFFICIENT
- SELECT_CANDIDATE

合成研究只能驗證流程，不得取得真實候選選擇資格。

### 16. Independent OOS

建立受控 IndependentOosService。

執行前驗證：

- 真實研究資料資格
- 獨立 OOS 分區
- 已完成 Development Research
- 有效 CandidateSelectionReceipt
- 有效 CandidateFreezeReceipt
- 公式、參數、權重、策略及成本政策一致
- OOS 未參與候選選擇
- 執行授權

OOS 執行後保存不可變結果。

不得以 OOS 結果重新調整原候選並重跑同一 OOS，宣稱獨立驗證。

若失敗，保存失敗證據並建立新的研究計畫。

合成 OOS 不得視為真實 OOS。

真實 OOS 未執行時保持 NOT_RUN。

即使真實 OOS 通過，本階段也不得自行啟用 CandidatePrimary。

### 17. Persistence and Replay

優先重用既有 ResearchStore、ScoringRunStore、Phase4V 研究儲存。

新增或擴充：

- CalibrationDiagnosticsRun
- WeightOptimizationRun
- WeightSet
- PortfolioBacktestRun
- TradeLedger
- EquitySnapshot
- WalkForwardRun
- MarketRegimeReport
- ThresholdResearchRun
- ModelComparison
- ModelSelectionReceipt
- ModelFreezeReceipt
- IndependentOosRun

所有研究輸入、輸出、設定及結果須具有 manifest、Checksum、Digest。

禁止覆寫歷史研究紀錄。

真實與合成研究必須隔離。

相同輸入、程式版本、參數及亂數種子須可重播。

未經核准不新增正式資料庫 Migration。

### 18. Research Workspace

擴充現有研究工作台。

建議頁面：

/StockAnalysis/ModelResearch

包含八個分頁：

1. 研究總覽
2. 權重最佳化
3. 完整模型回測
4. Walk-forward
5. 市場環境分析
6. 推薦與波段門檻研究
7. 模型比較
8. Independent OOS

顯示：

- Calibration Diagnostics
- Weight Distribution
- Search History
- Pareto Comparison
- Equity Curve
- Drawdown Curve
- Trade Ledger
- Performance Metrics
- Fold Stability
- Regime Performance
- Threshold Distribution
- Candidate Selection
- Freeze Receipt
- OOS Status
- Blocking Reasons
- EvidenceClass

所有數值必須來自已保存的實際研究結果。

不得在 JavaScript 重新實作正式研究公式。

無資料時顯示 null、NOT_RUN 或實際阻擋原因。

### 19. RESTful API

建議基礎路徑：

/api/v1/research/model-runs

提供唯讀：

- GET /overview
- GET /
- GET /{id}/diagnostics
- GET /{id}/weights
- GET /{id}/backtests
- GET /{id}/equity
- GET /{id}/trades
- GET /{id}/folds
- GET /{id}/regimes
- GET /{id}/thresholds
- GET /{id}/comparison
- GET /{id}/selection
- GET /{id}/oos

檢查既有路徑，避免契約衝突。

沿用 Administrator、ApiAuthorityAdmin、Rate Limiting、no-store、PageQuery、PageDto、safe ProblemDetails。

GET 不得觸發研究執行、下載、寫入、核准、模型切換。

重新產生並驗證 OpenAPI。

### 20. Local Guest Acceptance

版本統一3.3.5。

建議啟動器：

Start-WorkJournal3350.ps1

建議隔離資料庫：

WorkJournal_LocalGuest_335

建議 Cookie：

WorkJournal.LocalGuest.335

保留根目錄 Start-WorkJournal.ps1。

Port 優先沿用5214，檢查衝突後決定。

保留 Phase4V 一般本機訪客與明確指定的 SyntheticMarketData 模式。

一般訪客不得取得研究管理權限。

合成研究模式禁止外部 HTTP。

保留 Development、loopback、exact database allowlist、CSRF、owner isolation。

不得搬移正式資料或舊訪客資料。

### 21. Regression and Acceptance Tests

保留所有 Phase4V 既有測試。

已知基準：

- Phase4V Core：82
- API/SQL：783
- Candidate Golden：107
- Identity：127
- Browser：90
- CI：15/15

重新確認實際基準。

新增測試至少覆蓋：

1. 93次校準阻擋證據解析。
2. WeightSet 合計100。
3. 權重上下限。
4. 非法負權重拒絕。
5. Grid Search 正確性。
6. Coordinate Search 可重播。
7. 固定 Seed 搜尋一致性。
8. 搜尋預算限制。
9. 全部候選保存。
10. 缺值不重分配。
11. Candidate-v1 公式不變。
12. 共同股票池比較。
13. Hard Gate 阻擋。
14. Multi-objective Evaluation。
15. Pareto Comparison。
16. 下一交易時點成交。
17. 停牌與無成交處理。
18. 漲跌停處理。
19. 手續費計算。
20. 交易稅計算。
21. 滑價計算。
22. 部分成交。
23. 部位上限。
24. 現金不足。
25. Portfolio Accounting。
26. Equity Curve。
27. Drawdown。
28. CAGR、Sharpe、Sortino。
29. Profit Factor。
30. Benchmark 比較。
31. Walk-forward Fold 隔離。
32. Purge 與 Embargo。
33. Validation 擾動不影響 Train。
34. OOS 擾動不影響候選選擇。
35. 市場環境分類無未來資料。
36. 門檻選擇與凍結。
37. Model Registry。
38. CandidateSelectionReceipt。
39. FreezeReceipt。
40. Independent OOS Gate。
41. 合成與真實證據隔離。
42. 未核准真實資料阻擋。
43. 不可變研究重播。
44. Digest 及 Checksum 驗證。
45. Legacy Radar 回歸。
46. Legacy Swing 回歸。
47. 七種波段策略回歸。
48. Strategy Signal 與 Paper Order 相容性。
49. API 權限及唯讀。
50. 實際 HTTP 研究頁面。
51. Local Guest 安全隔離。
52. CandidatePrimary 仍被拒絕。
53. Phase5 仍 LOCKED。

測試數量以實際執行結果為準。

不得預先宣稱通過。

新增 Phase4W 核心測試至同 SHA CI Gate。

### 22. Delivery Documents

建立 docs/phase4w/。

至少包含：

- Audit-Phase4W.md
- GapMatrix-Phase4W.md
- ReuseMatrix-Phase4W.md
- Specification-Phase4W.md
- CalibrationDiagnostics-Phase4W.json
- DataActivation-Phase4W.json
- WeightOptimization-Phase4W.json
- WeightSearchProtocol-Phase4W.md
- WeightSetManifest-Phase4W.json
- MultiObjectiveEvaluation-Phase4W.json
- PortfolioBacktestArchitecture-Phase4W.md
- ExecutionCostPolicy-Phase4W.json
- PortfolioBacktestResults-Phase4W.json
- PortfolioAccountingVerification-Phase4W.json
- WalkForwardProtocol-Phase4W.md
- WalkForwardResults-Phase4W.json
- MarketRegimeAnalysis-Phase4W.json
- ThresholdResearch-Phase4W.json
- ModelComparison-Phase4W.json
- ModelRegistry-Phase4W.json
- CandidateSelection-Phase4W.json
- ModelFreeze-Phase4W.json
- IndependentOOS-Phase4W.json
- PromotionReadiness-Phase4W.json
- APIContractChange-Phase4W.md
- LocalGuestAcceptance-Phase4W.json
- RegressionReport-Phase4W.json
- SourceManifest-Phase4W.json
- RollbackPlan-Phase4W.md
- implementation-Phase4W.md
- engineering-Phase4W.json

明確區分實際工程、合成研究、真實研究、設計準備及外部阻擋。

不得將合成數值呈現為真實市場結果。

### 23. Prohibited Actions

未取得獨立授權，不得：

- 下載未核准真實資料。
- 購買外部資料。
- 自行建立授權或核准。
- 延長過期 Pilot。
- 修改正式資料庫。
- 啟用正式 ETL。
- 修改 Candidate-v1。
- 修改 Legacy 正式評分。
- 修改正式推薦門檻。
- 修改正式波段策略。
- 將研究交易寫入正式虛擬單。
- 以 OOS 重新選擇候選。
- 將合成研究視為真實績效。
- 啟用 CandidatePrimary。
- 自動切換正式模型。
- 移除 Legacy。
- 解鎖 Phase5。
- 未經授權合併 PR、發布 Release 或部署。

ML、DL、Bayes、LLM、RAG、Embedding 維持未來規劃。

### 24. Final Acceptance

工程完成條件：

- 校準失敗診斷可執行。
- 權重最佳化可實際運算。
- 搜尋過程完整保存。
- 多目標模型評估可執行。
- Portfolio Backtest 可實際運算。
- 交易成本及投資組合會計可驗證。
- Walk-forward 可執行。
- 市場環境分析可執行。
- 推薦與波段門檻研究可執行。
- 模型選擇及 Freeze 流程可驗證。
- Independent OOS 具備完整受控執行路徑。
- 所有研究可保存及重播。
- 研究工作台使用實際 API。
- Legacy 及 Phase4V 功能維持相容。
- 本機隔離驗收及 CI 通過。

若真實資料未取得核准：

RealBaseline = NOT_RUN

RealWeightOptimization = NOT_RUN

RealPortfolioBacktest = NOT_RUN

CandidateSelection = INSUFFICIENT 或 NOT_RUN

RealOOS = NOT_RUN

Promotion = NOT_ELIGIBLE

CandidatePrimary = DENIED_NOT_PROMOTED

Phase5 = LOCKED

工程狀態可記錄 COMPLETE_WITH_EXTERNAL_GATES_BLOCKED，但不得宣稱模型已取得真實市場驗證。

### 25. Final Delivery

完成後提供：

1. 實際基準版本及 Commit。
2. 變更檔案及架構說明。
3. 校準失敗診斷結果。
4. 權重搜尋及實際候選數。
5. 完整回測結果。
6. 交易成本與會計驗證。
7. Walk-forward 結果。
8. 模型比較與選擇結果。
9. OOS 執行狀態。
10. 真實與合成證據分類。
11. 測試命令及實際測試結果。
12. 本機啟動方式。
13. 未完成事項及阻擋原因。
14. 回滾方式。
15. Phase4X Promotion Readiness。

Git 上傳、合併、Release 及正式部署依使用者另外授權執行。