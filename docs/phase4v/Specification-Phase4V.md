# Worklog v3.3.4 — Phase 4V
## Component Research & Parameter Calibration

### 0. Mission

延續 Worklog v3.3.3 Phase 4U。

本階段完成六構面獨立研究、19項特徵有效性分析、實際參數校準、敏感度分析、特徵冗餘分析及候選模型研究能力。

不得僅新增靜態報告、Mock UI、固定參數或永遠回傳 BLOCKED 的占位程式。

必須交付可實際執行、測試、保存與重播的研究引擎。

### 1. Repository Baseline

Repository：
https://github.com/a7716013-stack/worklog

已知基準：

- 正式版本：v3.3.3
- Phase：4U
- Main SHA：39d31f3337c56294f8c8fed002185a7716caada5
- Release PR：#28
- Legacy Golden Master：46934391137
- 目標版本：3.3.4
- 目標階段：Phase 4V

建議分支：

feature/phase4v-component-calibration-334

開始前重新確認 GitHub main、Release、PR、CI、git status、git log、AGENTS.md。

確認 PR #26、#27 是否已包含於 main，不重複合併。

未經授權不得關閉舊 PR、reset 或覆蓋使用者修改。

若基準已有更新，記錄實際差異並使用正確基準。

### 2. Architecture Audit

完整檢查現有：

- CandidateFeatureCatalog
- V3CandidateCalculator
- CandidateMath
- FullEvidenceScoreCalculator
- CandidateGovernance
- CalibrationReceipt
- CandidateHypothesis
- CandidateComparison
- CandidateFreezeReceipt
- ComponentDatasetStore
- ComponentDatasetGate
- HistoricalDatasetBuilder
- PilotFeatureOutcomeFactory
- ResearchOutcomeCalculator
- ResearchEngine
- ResearchMath
- ResearchStore
- RealBaselineStore
- ApprovedDatasetAdapter
- CandidateScoringExecutor
- ScoringRunStore
- UnifiedStockScoringService
- Phase4U synthetic fixtures
- Research Workspace
- Scoring Execution API

先產生 Audit 與 GapMatrix。

現有 CandidateGovernance.Calibrate() 為治理驗證及收據建立能力，須確認並補上實際數值擬合流程。

不得重複建立現有研究、資料集、ETL、評分或權限架構。

### 3. Immutable Baseline

保留 V3EvidenceCandidate-v1。

FormulaDigest：

81C788B359568B2B058EC92EDFE2F30A3593D7C2A23B3BE8C126BA026D06CBFB

六構面：

- Trend：25
- Momentum：15
- VolumePrice：15
- Institutional：20
- RelativeStrength：15
- RiskQuality：10

維持19項既有特徵。

不得修改 Candidate-v1 公式、原始參數、缺值處理、聚合權重或 Legacy 門檻。

所有研究變更使用獨立 ParameterSet、Checksum、Hypothesis 及 Candidate identity。

公式或聚合規則變更必須具有獨立 FormulaVersion 與 Digest。

### 4. Track A — Data Activation

重新確認 TWSE、TPEx、FinMind 及既有封存資料的來源權利。

逐項檢查 ACQUIRE、STORE、RESEARCH、REDISTRIBUTE。

沿用既有 authority、PilotTrust、CapturePermission、PilotScope、IsolatedEnvironmentReceipt、AcquisitionRunConsent。

已知候選 Pilot 時間窗口：

2026-12-01T00:00:00Z 至 2026-12-08T00:00:00Z。

重新確認是否已過期及是否取得合法核准。

不得自動延長窗口或建立假核准。

建立各構面獨立研究資格，不要求六構面全部完成才執行單構面研究。

優先順序：

1. Trend
2. Momentum
3. VolumePrice
4. RiskQuality
5. Institutional
6. RelativeStrength

各構面必須依自身資料需求通過現有 DatasetGate。

完整百分模型仍須六構面核准及完整資料。

長期研究資料規模暫以100檔歷史股票、3年資料作容量規劃，不代表已核准下載範圍。

真實歷史股票池必須依有效日期及 known-at 資訊建立，不得使用現今成分股回填。

### 5. Track B — Feature Research

依 CandidateFeatureCatalog 的19項正式 feature code 實作獨立研究。

Trend：

- Trend.Alignment
- Trend.Position
- Trend.Slope
- Trend.Structure

Momentum：

- Momentum.RSI
- Momentum.MACD
- Momentum.ROC

VolumePrice：

- VolumePrice.RVOLLog
- VolumePrice.PVC
- VolumePrice.Breakout

Institutional：

- Institutional.Foreign
- Institutional.Trust
- Institutional.Dealer
- Institutional.Persistence

RelativeStrength：

- RelativeStrength.ExcessReturn

RiskQuality：

- Risk.Volatility
- Risk.Drawdown
- Risk.ATR
- Risk.Liquidity

沿用現有 FeatureTrace 及公式引擎。

不得在 Web JavaScript 重複實作公式。

每項特徵研究應保存：

- FeatureCode
- FormulaVersion
- RawValue
- NormalizedValue
- ParameterSetId
- DatasetSnapshotId
- InstrumentId
- TradeDate
- DataCutoff
- OutcomeHorizon
- AvailabilityStatus
- BlockingReasons

區分單構面、單特徵及完整模型研究。

不得將單構面結果重新分配成完整100分。

### 6. Research Metrics

重用或擴充 ResearchEngine、ResearchMath。

實作並驗證：

- Pearson IC
- Spearman Rank IC
- ICIR
- Quantile Analysis
- Quantile Spread
- Quantile Monotonicity
- Stability
- Coverage
- MissingRate
- Saturation
- Feature Correlation
- Component Correlation
- Turnover

ICIR 明確記錄標準差政策、有效日期數及是否年化。

常數分布、無效樣本及分母為零時回傳 null 與原因。

不得使用 NaN、Infinity 或任意零值替代。

分位數研究需定義同分、最小股票數、分位組大小、有效日期及報酬聚合方式。

風險構面另評估下行風險、回撤及流動性，不以報酬 IC 作唯一選擇標準。

所有研究保存樣本數、排除原因及不確定性。

### 7. Track C — Parameter Calibration Engine

實作真正的數值校準引擎。

優先重用現有正規化數學元件。

支援 CandidateGovernance 允許的七種方法：

1. Linear
2. InverseLinear
3. HistoricalPercentile
4. WinsorizedPercentile
5. Piecewise
6. Peak/Hump
7. ZScoreToCDF

區分 Fit 與 Transform。

Fit 只允許使用 Train partition。

Transform 使用已凍結的參數，不得在 Validation 或 OOS 重新擬合。

HistoricalPercentile 與既有 cross-sectional percentile 必須明確區分，不得改變 Candidate-v1 語義。

正規化方法、方向、邊界、分位數算法、插值、極端值、標準差政策、最小樣本及常數分布處理必須版本化。

建立可測試的 CalibrationRequest、CalibrationResult、FittedParameterSet、CalibrationReceipt。

類別名稱可依既有架構調整。

每次校準保存：

- CalibrationRunId
- FeatureCode
- MethodVersion
- TrainingWindow
- AsOf
- UniverseSnapshotId
- DatasetApprovalId
- DatasetSnapshotId
- ParameterSetId
- ParameterChecksum
- FormulaDigest
- InputDigest
- OutputDigest
- CodeCommitSha
- SampleCount
- ExcludedCount
- EvidenceClass

必須實際產生參數，不得僅保存使用者輸入的固定值。

### 8. Train-only and Walk-forward

建立明確 Train、Validation、Independent OOS 分區。

研究協定必須事前定義：

- Feature Lookback
- Outcome Horizon
- Train Window
- Validation Window
- Purge
- Embargo
- Minimum Cross Section
- Minimum Usable Dates
- Minimum Outcome Pairs
- Quantile Count
- Search Budget
- Candidate Selection Criteria

沿用 TrendSample-v1 及既有樣本限制。

每個 Fold 的校準只能使用自身 Train 資料。

Validation 不得影響該 Fold 的校準參數。

若使用 Train outcome 進行監督式參數搜尋，必須另行定義內部分割及 purge，不得使用外層 Validation 或 OOS 選擇擬合參數。

禁止未來資料洩漏、修訂時間洩漏及存活者偏差。

Outcome 擾動不得改變原始 FeatureTrace。

Phase4U 的3日 synthetic horizon 不代表正式20日研究已通過。

### 9. Track D — Sensitivity Analysis

建立事前登記的參數候選範圍。

研究：

- Lookback horizon
- Normalization bounds
- RSI piecewise anchors
- Percentile settings
- Winsorization thresholds
- Risk horizon
- Institutional horizon

所有候選參數須通過原公式及版本限制。

若涉及 Candidate-v1 鎖定公式變更，建立獨立研究版本。

限制參數搜尋數量，保存所有嘗試及失敗結果。

不得只保存最佳結果。

輸出參數敏感度曲線、穩定區間、有效樣本、Coverage、IC、RankIC、Saturation。

避免依單一尖峰結果選擇候選。

### 10. Correlation and Ablation

實作19×19 Feature Correlation Matrix。

實作6×6 Component Correlation Matrix。

支援 Pearson 與 Spearman。

保存每組特徵的共同樣本數、日期範圍及缺值排除原因。

高相關性僅作研究證據，不直接自動刪除特徵。

建立獨立 Ablation Candidate。

比較完整候選與移除特徵後的研究結果。

消融聚合方式必須明確版本化，不得利用缺值重分配修改 Candidate-v1。

### 11. Track E — Candidate Research

沿用 CandidateHypothesis、CandidateComparison、CandidateGovernance。

候選假設必須早於 Development Evaluation。

每個候選需記錄：

- ObservedProblem
- Evidence
- ProposedChange
- ExpectedEffect
- Risk
- DevelopmentScope
- SearchBudget
- EvaluationCriteria

比較 Candidate-v1 與獨立研究候選。

維持六構面總權重25/15/15/20/15/10。

本階段不進行六構面總權重最佳化。

候選版本可暫命名 V3EvidenceCandidate-v2-research，但不得預先認定為勝出模型。

使用現有治理決策：

- KEEP_V1
- REJECTED
- INSUFFICIENT
- SELECT_CANDIDATE

完整真實研究證據不足時，不得 SELECT_CANDIDATE 作正式研究結論。

合成資料只能驗證治理流程，不能取得正式模型選擇資格。

如需擴充 CandidateGovernance，必須驗證選擇結果、公式、參數、資料及研究識別完全一致。

不得將合成 FreezeReceipt 用於真實 OOS。

### 12. Persistence and Replay

優先重用 ResearchStore、ScoringRunStore 及既有不可變儲存。

新增或擴充：

- CalibrationRun
- FittedParameterSet
- FeatureResearchRun
- ComponentResearchRun
- SensitivityRun
- CorrelationReport
- AblationRun
- CandidateComparison

每次研究保存完整輸入、參數、結果、來源版本、EvidenceClass 與 manifest。

相同輸入應可重播得到相同結果。

不得覆寫歷史 run。

真實資料重播須遵守現行權利與既有治理規則。

未經核准不新增正式資料庫 Migration。

### 13. Track F — Research Workspace

擴充現有研究工作台。

新增或整合六個分頁：

1. 研究總覽
2. 特徵研究
3. 參數校準
4. 敏感度與冗餘分析
5. 候選模型比較
6. 模型治理

呈現：

- 六構面研究進度
- 19項特徵資料需求
- RawValue Distribution
- Normalized Distribution
- IC / Rank IC
- Quantile Analysis
- ParameterSet
- Calibration Window
- Correlation Matrix
- Sensitivity Curve
- Ablation Results
- Candidate Comparison
- Blocking Reasons
- EvidenceClass

所有數值必須來自實際 API 與保存的研究結果。

無資料時保留 null 或明確狀態。

不得以 Mock 數值呈現為真實研究。

### 14. RESTful API

優先擴充 Phase4U 既有研究 API。

視架構需要新增唯讀：

GET /api/v1/research/components

GET /api/v1/research/features

GET /api/v1/research/calibrations

GET /api/v1/research/calibrations/{id}

GET /api/v1/research/sensitivity/{runId}

GET /api/v1/research/candidates

GET /api/v1/research/candidates/{id}

沿用 Administrator、ApiAuthorityAdmin、Rate Limiting、no-store、PageQuery/PageDto 及 safe ProblemDetails。

GET 不得觸發下載、校準、研究重算、資料寫入、核准或模型切換。

實際執行使用受控 Application Service 與 CLI。

重新產生並驗證 OpenAPI。

### 15. Local Guest

版本統一為3.3.4。

建議版本啟動器：

Start-WorkJournal3340.ps1

建議隔離資料庫：

WorkJournal_LocalGuest_334

建議 Cookie：

WorkJournal.LocalGuest.334

本機 Port 優先沿用現有啟動慣例，檢查5214、5215是否衝突後決定。

保留根目錄 Start-WorkJournal.ps1。

沿用 Development、loopback、exact database allowlist、CSRF、owner isolation、outbound HTTP block。

普通訪客不得取得研究管理員權限。

本機合成研究訪客只能讀取明確標示的 synthetic evidence。

不得搬移正式資料或舊訪客資料。

### 16. Regression Tests

保留 Phase4U 所有測試。

基準：

- Phase4U Core：52
- API/SQL：754
- Candidate Golden：107
- Identity：127
- Browser：62
- CI：15/15

新增測試至少覆蓋：

1. 七種正規化方法實際擬合。
2. Fit/Transform 一致性。
3. 固定參數重播。
4. 無效上下界拒絕。
5. 常數分布處理。
6. 極端值及缺值處理。
7. 樣本不足阻擋。
8. Train-only 資料隔離。
9. Validation 擾動不改變 Train 參數。
10. OOS 擾動不改變候選選擇。
11. Purge/Embargo。
12. 各 Fold 參數隔離。
13. 19項特徵研究。
14. 六構面獨立研究。
15. 單構面不得冒充完整100分。
16. IC/RankIC/ICIR 數值驗證。
17. 分位數排序及同分處理。
18. 19×19相關性矩陣。
19. 6×6相關性矩陣。
20. 參數敏感度。
21. 消融研究。
22. 研究搜尋預算。
23. 所有候選結果保存。
24. 不可變研究快照。
25. Checksum 與 Digest 驗證。
26. 真實與合成研究隔離。
27. 候選假設早於研究。
28. 合成候選不得取得正式選擇資格。
29. 未凍結候選不得執行 OOS。
30. Candidate-v1 公式不變。
31. Legacy Radar/Swing 行為不變。
32. API 權限及唯讀行為。
33. Local Guest 安全隔離。
34. 實際 HTTP 研究頁面驗證。
35. OpenAPI 相容性。
36. CandidatePrimary 仍被拒絕。

測試數量以實際執行結果為準，不預先宣稱通過。

新增 Phase4V 核心研究測試至同 SHA CI gate。

### 17. Delivery Documents

建立 docs/phase4v/。

至少包含：

- Audit-Phase4V.md
- GapMatrix-Phase4V.md
- Specification-Phase4V.md
- DataActivation-Phase4V.json
- FeatureCatalogAudit-Phase4V.json
- ComponentResearch-Phase4V.json
- FeatureResearch-Phase4V.json
- CalibrationArchitecture-Phase4V.md
- CalibrationResults-Phase4V.json
- ParameterSetManifest-Phase4V.json
- WalkForwardProtocol-Phase4V.md
- SensitivityAnalysis-Phase4V.json
- CorrelationMatrix-Phase4V.json
- AblationStudy-Phase4V.json
- CandidateHypotheses-Phase4V.json
- CandidateComparison-Phase4V.json
- ModelGovernance-Phase4V.json
- APIContractChange-Phase4V.md
- LocalGuestAcceptance-Phase4V.json
- RegressionReport-Phase4V.json
- SourceManifest-Phase4V.json
- RollbackPlan-Phase4V.md
- implementation-Phase4V.md
- engineering-Phase4V.json

區分實際執行、合成測試、真實研究、設計準備及外部阻擋。

本機未提交工作樹摘要與實際 Git commit SHA 必須分開記錄。

不得使用基準 SHA 冒充本次修改的 commit。

### 18. Prohibited Actions

未取得獨立授權，不得：

- 下載真實市場資料。
- 購買外部資料。
- 建立假授權或假核准。
- 修改正式資料庫。
- 啟用正式 ETL。
- 修改 Candidate-v1。
- 自動調整六構面總權重。
- 將合成結果視為真實績效。
- 使用 OOS 回選模型。
- 啟用 CandidatePrimary。
- 修改正式推薦與交易規則。
- 解鎖 Phase5。
- 合併 PR、發布 Release 或部署。

ML、DL、Bayes、LLM、RAG、Embedding 維持未來規劃。

### 19. Final Acceptance

工程完成條件：

- 七種正規化方法具有實際執行能力。
- 校準參數確實由 Train 資料產生。
- 六構面及19項特徵可獨立研究。
- 研究指標可實際計算。
- 敏感度、相關性及消融研究可執行。
- Candidate 比較及治理流程可驗證。
- 所有研究結果可保存及重播。
- 研究工作台使用真實 API 結果。
- 既有 Legacy 與 Phase4U 功能維持相容。
- 本機隔離驗收及 CI 通過。
- 所有外部阻擋如實記錄。

若真實資料仍未取得核准：

RealBaseline = NOT_RUN

RealOOS = NOT_RUN

CandidateSelection = INSUFFICIENT 或 NOT_RUN

CandidatePrimary = DENIED_NOT_PROMOTED

Phase5 = LOCKED

不得因外部資料未核准而省略可先完成的研究工程與合成測試。

完成後提供變更檔案、架構說明、實際執行指令、測試結果、研究結果、未完成事項、阻擋原因、本機啟動方式及 Git 差異。

Git 上傳、合併、Release 與正式部署依使用者另外授權執行。