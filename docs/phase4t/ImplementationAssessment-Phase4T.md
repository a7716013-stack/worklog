# Phase 4T 規格實作程度核對 — 3.3.2

核對日期：2026-11-30（Asia/Taipei）。規格來源：桌面「Worklog v3.3.2 — Phase 4T」。
本次將交付版號由誤標的 3.2.2 更正為 3.3.2；舊 Phase 4L/M 與來源證據版本不變。

## 結論與判讀方式

本階段的工程交付已具備：資料需求矩陣、研究協定、唯讀研究工作台、模型驗收阻擋投影、產品相容呈現與本機隔離訪客功能。這不等於資料啟用、真實研究或正式模型切換已完成。

以下「已實作」指本階段要求的程式／契約／文件存在且可檢查；「設計完成」不代表已執行；「部分完成」指程式目前只支援受阻擋狀態，未串接未來已核准資料的完整執行路徑；「外部阻塞」不能由修改版號或設定解除。不用單一百分比混合工程、研究與正式環境驗收。

## 逐節核對

| 規格節次 | 程度 | 程式／文件證據與限制 |
|---|---|---|
| 0 開發基準 | 已核對 | PR #27 疊於 #26、#26 疊於 #25；未自行合併。3.3.2 程式提交 fb522f993fd12e78e4ca8c6d3aed4c97f8237970；後續文件提交另由 PR head 識別。 |
| 1 Architecture Audit | 已完成本階段稽核 | Audit、Gap Matrix 與本報告；沿用 Domain 公式、Application 評分、既有 Authority/PIT/研究治理。仍有 Api 對 Web persistence/provider 的過渡依賴，不能宣稱全部抽離完成。 |
| 2 Track A Data Coverage | 已實作需求與阻塞投影 | ModelAcceptanceProjection.Requirements 從 CandidateFeatureCatalog 產生 19 特徵身分及 lookback，補列欄位、資料集、歷史身分、日曆、benchmark、universe、權利、price basis、revision、availability、PIT、核准參照與原因。Coverage=null，AvailableWeight=0，兩者分開。尚無實際資料覆蓋率計算。 |
| 3 Data Source Activation | 準備完成；真實啟用外部阻塞 | Window 保留 10 檔／3 個月／30 請求／90 嘗試；過期產生新候選身分並清空權利參照。重用 Phase4R scope/rights/environment/consent。四項目的仍未核准。本次不下載真實市場資料。 |
| 4 Forward PIT Collection | 設計與操作手冊完成 | ForwardPITDesign 列出必留欄位與既有取得、封存、revision、quality、Authority/PIT 流程。未新建 collector，也未執行收集；PublishedAt UNKNOWN 不以 RetrievedAt 取代。 |
| 5 Track B Research Workspace | 已實作唯讀受阻擋工作台；完整研究執行部分完成 | ResearchValidation 的 model-research-workspace.js 呈現六構面八項狀態與原因。資料源是已發布證據的投影；目前不是 live dataset 工作台。父證據已核准／改變時 fail closed，需另行整合，不能自動轉為可研究。 |
| 6 Research Protocol | 協定設計完成；實驗未執行 | ModelResearchProtocol 定義 IC／Rank IC／ICIR、quantile、stability、correlation、coverage、turnover、walk-forward、purge/embargo、OOS，以及獨立策略成本／績效規則。實際日期、資料範圍、參數、成本與獨立審查仍須綁定；TrendSample-v1 保留。 |
| 7 Candidate Governance | 凍結與阻擋已實作 | Candidate-v1 權重及 FormulaDigest 未改。CandidateGovernance/ComponentDatasetStore 保持權威；v2 只有未來規劃。無新核准來源。 |
| 8 Shadow Comparison | 契約與缺資料行為已實作；真實比較未完成 | ShadowComparisonRow 有規定身分／版本／score/rank／cutoff／snapshot 欄位；未知項為 null，缺核准資料則 BLOCKED_BY_DATA。Compare 現階段一律回傳 blocked Candidate；尚未串接合格資料的評分／同股票池排名路徑。 |
| 9 Recommendation Tracking | 本階段相容整合已實作 | MarketRadarRecommendationService 與 _UnifiedScore 顯示版本、六構面、缺值、可用權重、未知覆蓋率及研究狀態。Legacy 70／Top10／daily batch／owner isolation 保留，新快照可存 optional comparison，舊快照不回填。 |
| 10 Swing Analysis | Legacy 與研究預覽阻擋整合已實作 | Domain SwingCalculator／SwingBacktester、75 門檻、七策略、圖表與警告沿用；Score／Strategy／Risk 維持不同欄位與責任。Candidate 不驅動買進條件；未提供可執行的真實 Candidate 研究預覽。 |
| 11 Strategy / Paper | 按規格完成契約準備 | DecisionModelMetadata 僅 optional envelope 及序列化驗證；尚未接入 StrategySignal／PaperOrder 寫入鏈。這符合本階段「只做契約與相容性準備」。不改訊號、成交或交易行為，無 migration。 |
| 12 Model Acceptance Gate | 八項唯讀 Gate 與拒絕路徑已實作；切換未完成 | 只有 FormulaIntegrity 可驗證，其餘 gate blocked。CandidatePrimary 無條件拒絕；尚無正式核准後的 enable 路徑。Legacy 為預設／回滾，原 Production ETL 八 gates 保留。 |
| 13 RESTful API | 已實作 | GET /api/v1/scoring/research 統一提供 coverage/research/acceptance 等投影，並沿用 readiness/swing/backtest，避免無用途端點。Administrator、ReadPolicy、no-store、401/403/429/503、POST 405、query flags 無法繞過均有契約／安全檢查。 |
| 14 Track D Local Guest | 已實作；新版重新驗證 | Start-WorkJournal3320.ps1、localhost:5214、獨立 WorkJournal_LocalGuest_332 DB 與 WorkJournal.LocalGuest.332 Cookie。Development／loopback／精確 DB allowlist、CSRF、fresh owner/reset、outbound block、synthetic labels。舊資料庫不搬移，正式訪客不開啟。 |
| 15 Regression | 工程測試有實作；結果以新版收據為準 | API/SQL、Identity、公式、Legacy、Strategy/Paper、owner、Guest、Browser 與 same-head CI。管理者工作台 browser render 是明示 mock，伺服器權限另由 API integration 驗證；不是完整真實管理者／正式環境 E2E。 |
| 16 交付文件 | 19 份要求文件均存在 | 下方清單；3.3.2 報告重新生成並綁定 source SHA、版本、生成時間、digest 與 blocker。舊收據另存 history/pre-3.3.2，不改標為新版成功。 |
| 17 禁止事項 | 保持 | 不下載、購買、登入外部帳號、批准、改公式、降門檻、跑真實 baseline/OOS、promotion、啟用 CandidatePrimary／ETL、修改正式 DB、真實交易、release/deploy 或解鎖 Phase5。Git 上傳依使用者明確授權。 |
| 18 最終交付 | 工程文件與 Git 交付；外部里程碑未達成 | 變更與驗證見 implementation、engineering、RegressionReport、CompletionVerification。API 版號值改為 3.3.2，無 DTO shape 變動；無資料庫 migration。 |

## 必交文件清單（19/19）

Audit-Phase4T.md、GapMatrix-Phase4T.md、DataCoverageMatrix-Phase4T.json、DataSourceActivation-Phase4T.json、ForwardPITDesign-Phase4T.md、ModelResearchProtocol-Phase4T.md、ComponentResearchStatus-Phase4T.json、CandidateGovernance-Phase4T.md、ShadowComparison-Phase4T.json、RecommendationAcceptance-Phase4T.md、SwingAcceptance-Phase4T.md、StrategyPaperCompatibility-Phase4T.md、ModelAcceptanceGate-Phase4T.json、LocalGuestAcceptance-Phase4T.json、APIContractChange-Phase4T.md、RegressionReport-Phase4T.json、RollbackPlan-Phase4T.md、implementation-Phase4T.md、engineering-Phase4T.json。

文件存在不等於實驗通過；每份報告的 evidence class、實際執行紀錄與 source SHA 才是完成程度依據。

## 具體後續順序

1. 獨立審核 ACQUIRE／STORE／RESEARCH／REDISTRIBUTE、未過期的 exact scope、隔離環境與單次執行同意；本階段不代替使用者核准。
2. 另行授權後受控取得、封存、replay／quality／Authority／PIT；取得六構面核准資料與足夠樣本。
3. 在既有治理下整合已核准資料的研究／Shadow 路徑；事先鎖定參數、日期、成本與假設，執行 Baseline 和獨立 OOS。
4. 完成實際管理者及正式產品／回滾驗收、獨立 promotion/enable 審查後，才評估模型切換。

目前：六構面核准資料集 0；Baseline/OOS NOT_RUN；Shadow BLOCKED_BY_DATA；Promotion NOT_PROMOTED；CandidatePrimary DENIED_NOT_PROMOTED；Phase5 LOCKED。
