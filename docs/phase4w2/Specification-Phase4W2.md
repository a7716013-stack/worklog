# Worklog v3.3.7 — Phase 4W.2
## Codex 完整自包含開發交付指令（合併修正版）

**使用方式：** 全選本 TXT 的文字貼入 Worklog Repository 的 Codex。這是一份單一、完整、自包含的指令：保留正文第 0～19 節，將更新後第 15 節完整 42 項納入，並附附錄 A（兩種 12 Gate）、B（原始 Walk-forward Protocol）、C（交付驗證）。

**來源：** 將先前 `Worklog_v3.3.7_Phase4W2_Git_Aligned_Development_Specification.md` 的完整第 0～19 節正文、前一份 P0 四項強化指令，以及原 38 項＋新增 4 項交付清單與 Gate／Protocol 附錄合併。此版本優先於先前分開的摘要和補充指令；**不需再貼其他檔案**。

**已知版本基準（規劃時查核）：** v3.3.6，最終 Release SHA `f61df8de457ca9a284d102647c0759f53436d2ca`；GitHub final 15／15 CI 已驗證；線上 19 項 Smoke 原始逐項收據尚未在可讀資料內取得。**本規格並不代表 v3.3.7 已經實作。**

---

## 0. Mission／本階段任務

**唯一可供 Codex 直接執行的完整正文：第 0～19 節與附錄 A～C 均在本檔，不需回找前一版。**


請基於 **已實作、已發布的 V3.3.6／Phase 4W.1**，完成真實研究所需的可信資料、PIT、執行證據、統計有效性及獨立 OOS 閉環。**不重做** 3.3.6 的零交易漏斗、合成研究穩健性、Target Rebalance、Daily Risk、Cost Stress、合成公司行動、Champion–Challenger 與 12 Promotion Gates。

交付至少包括：

1. 對真實資料權利的現況核對與受控 Operator 執行入口；權利未核准時必須阻擋。
2. Historical PIT 的來源、發布時點、修訂、歷史身分、股票池、交易日曆、Benchmark、Corporate Action、Execution Metadata 的可稽核鏈。
3. 在來源與資料集均合法核准時執行 Real Baseline／Train-only Calibration／Weight Research／回測與可比較樣本。
4. 在 **真正滿足獨立研究與樣本門檻**時，完成候選選擇、不可變凍結與新的單次獨立 Real OOS；不能因版本需求強迫執行。
5. 把研究引擎所有 Hard Gate 改成**明確證據映射**，沒有實作驗證者一律 BLOCKED，不得預設 PASS。
6. 依 `AGENTS.md`：API-first、Domain/Application 共用運算，管理員 API 唯讀，Model/Authority 的控制操作保留可信內部流程。
7. 所有開發即使外部核准缺席，仍完成可執行的 synthetic-negative／approved-fixture 工程測試、真實 HTTP／Browser、Replay／Digest／同 SHA CI 證據；但不能宣稱完成真實研究。

**不可用「減少架構複雜度」取代正確性、資產與時間語意、資料權利、可比性、稽核與重播。**

### 0.1 與後續版本的邊界

| 版本 | 定位 | 現況 |
|---|---|---|
| 3.3.5／4W | 六構面權重、Walk-forward、合成 OOS | 已發布 |
| 3.3.6／4W.1 | Zero-trade 診斷、穩健性、Portfolio V2、風險、Data Readiness | **已實作發布** |
| **3.3.7／4W.2** | 受控 Real Research、完整 PIT & OOS 證據 | **本文件設計；未實作** |
| 3.4.0／4X | Shadow／產品驗收／獨立接管審查 | 未開始 |
| 3.5.0／4Y | 策略中心與使用者交易／虛擬單深化 | 未開始 |
| 3.6.0／4Z | 營運監控與漂移治理 | 未開始 |
| 4.0.0／5 | ML／DL／Bayes／LLM／RAG／Embedding | LOCKED |

### 0.2 既定不可變基準

- Candidate-v1 FormulaDigest：`81C788B359568B2B058EC92EDFE2F30A3593D7C2A23B3BE8C126BA026D06CBFB`。
- 六構面固定基準：Trend25、Momentum15、VolumePrice15、Institutional20、RelativeStrength15、RiskQuality10；保留19特徵、缺值及歸一化語意。
- Legacy Radar 70 分、Top10，Legacy Swing 75 分與七種波段策略，舊 PaperOrder／會員隔離／不可變 Snapshot 皆保留。
- 原始 4W 126 日合成 OOS 為 **已消耗 holdout**；保留原始 Hash，不更名、不重跑進行選擇。
- Phase4W1 `TradeSamplePolicy`：`MinimumClosedCycles=20`、`MinimumInstruments=5`、`MinimumCoverage=0.9`，原研究 **11 個完整平倉週期／INSUFFICIENT_TRADES**；不事後降低舊研究條件。
- Phase4W1 的原始合成研究穩健性 `RobustObjective=null`，原因 `INSUFFICIENT_VALID_TRADE_FOLDS`；不得補值或宣稱已有最優實盤權重。
- 已發布 3.3.6 提供 12 Promotion Gates，但 **RealBaseline=NOT_RUN／RealOOS=NOT_RUN／CandidatePrimary=DENIED_NOT_PROMOTED／Phase5=LOCKED**。

---

## 1. Git Repository Audit（開始前強制）

Codex 第一階段須在有權限的 Worklog 本地工作目錄執行：

```powershell
git status --short
git branch -avv
git log --oneline -30
git remote -v
git fetch --prune
git rev-parse origin/main
git tag --list
```

### 1.1 Final Release CI／線上 Smoke 驗證（P0）

在開始任何 V3.3.7 工程修改之前，必須以**實際 GitHub Job 與原始部署收據**分別建立以下基準：

| 證據 | 既有可核對基準 | 必須產生的驗證 |
|---|---|---|
| Phase4W1 Implementation Commit | `a91814b171aad3df08c7822c6c6257381e3b88f3` | GitHub CI Run `48366069654`，15／15 PASS；核對 exact SHA |
| v3.3.6 Final Release Commit | `f61df8de457ca9a284d102647c0759f53436d2ca` | GitHub CI Run `48369029438`，**已查核 15／15 PASS** |
| Publish Version Workflow | `48369029830` | 來源／套件 SHA、發布版本、部署／回滾收據與 CI 連結 |
| Production Live Smoke | 前次交付提及 **19 項** | 必須取得 19 項逐項原始收據才能宣稱 19／19 PASS |

請尋找 `artifacts/release336-verification.json` 或相應可核實部署收據，按每項保存 `CheckName, Expected, Actual, Status, TargetUrl, CheckedAt, SourceSha, EvidenceDigest, LogReference`。**目前可讀 GitHub 規格未提供線上 19 項的逐項收據**；若原始證據未找到，保留 `ONLINE_SMOKE_RECEIPT_NOT_VERIFIED`，不得用 CI 15／15 取代，也不得自行修改 Production 取得證明。

此基準必須與現行 `main`／Release 的新進度再比對；現有 SHA 僅代表已查核歷史，非保證未來 HEAD 不變。

再檢查 GitHub Releases、PR、OpenAPI、`AGENTS.md`、`CHANGELOG.md`、`docs/phase4w/` 與 `docs/phase4w1/` 所有收據、實際工作目錄 dirty-tree。不能假定最新 main 永遠是 `f61df8de`。不可覆蓋未提交修改；遇到基準更新，先提交差異清單，不硬切回舊 SHA。注意歷史 PR #26／#27 仍 open，不能因名稱舊就自動合併。

若 `3.3.7` 已在開發分支出現，先差異審計，避免覆蓋已完成工作。此規格是基準指令而不是免審核 Merge 授權。

---

## 2. 依現有程式核對的 Reuse & Gap Matrix

| 已存在的程式／證據 | 3.3.6 真實狀態 | 3.3.7 必要擴充，不重做 |
|---|---|---|
| `HardeningResearchStore` | **只接受 Synthetic**；保存不可變導出研究 | 新受控 Real Research 編排，不能靠改 EvidenceClass 字串繞過 |
| `HardeningDataReadiness.Create` | 固定研究建議與 Review-only Proposal | 額外提供從現行 Grant／撤銷／Scope／環境計算的 live readiness，不能把靜態建議當授權 |
| `CorporateActionArchive`／`CorporateActionValidation` | 工程契約、七類動作；`Create/Require` 明確 Synthetic-only | 經獨立核准的 Archive Adapter，保留相同核算核心但嚴格區分可信真實輸入 |
| `PortfolioRebalanceV2` | 股數／成本／交割／風險／再平衡合成驗證 | 以已核准 Real Execution Metadata 調用同一計算；版本化交易政策與假設 |
| `HardeningComparison` | 合成共同樣本、Legacy 真公式 | 真實同一資料時點的 Radar、Swing、Candidate 分組公平比較 |
| `ModelResearchAuthorization` | 檢查六構面、Feature/Outcome；必須有獨立執行 metadata verifier | 加入企業行動／交易身分與來源批准鏈；不得由 JSON 注入 verifier |
| `ApprovedDatasetAdapter` | 需要 current rights、六構面 approval、PIT build | 補齊 archive 語意／published-at／revocation 與真實研究可用證明 |
| `ModelResearchStore` | RealApproved 需 operator 提供授權物件，Run immutable/replay | 成果與批准關聯、不中途洩漏 OOS；失敗證據持久可查 |
| `ModelWalkForward` | Train 校準、Inner/Outer validation，部分 Hard Gate `switch` 的 `_=>true` | **逐 Gate 具名證據**；未被驗證者不能預設 true |
| `ModelRegistry` | Model/Weight/Freeze 版本與結構 | 增強合格 Real 候選 selection criteria／獨立 review，不讓 synthetic 凍結升格 |
| `IndependentOosService` | key 包含 EvidenceClass、DatasetSnapshotId、期間；有一次性 reservation | 強化 **跨 dataset ID 但相同 raw lineage** 的不可重用，以及跨程序原子性、失敗態保留 |
| `HardeningResearchController` | `/api/v1/research/model-runs` 已有 `data-readiness`、`promotion-readiness`、`champion-challenger` 等 | 擴充相同 DTO／端點，不重複開新平行 API |
| `Phase4W1Commands` | 以 Synthetic 執行 Hardening & Replay | 新受控 Operator Workflow，不將 `--phase4w1` 直接改為任何資料都可執行 |

重要工程缺口：
1. **RealApproved 不等於可信來源**；必須具備不可自行偽造的核准及正確資料證據。
2. 真實公司行動資料尚不能安全進入已實作的 Synthetic-only Domain 校驗鏈。
3. 沒有獨立開盤、漲跌停、停牌、下市及交易單位 metadata receipt，不能把歷史日線「有價」推論成「必可成交」。
4. 某些 Research Hard Gate 未逐一驗證，現有 default-true 不可用於正式 Real Candidate Selection。
5. OOS 的身份不能只靠資料集顯示 ID，需綁定 RawLineage、Period、OriginalUniverse 与 holdout scope。
6. 11／20 的有效樣本不能透過修改既有最低樣本要求變成 PASS。

---

## 3. Track A — Independent Rights & Trusted Operator

### 3.1 權利四維矩陣

對每個 `Provider / Dataset / FieldSet / Instrument / Coverage / Purpose / Retention`，分別保存：
- `ACQUIRE`：新的資料擷取權。
- `STORE`：原始資料、修訂版本及保存期限的權利。
- `RESEARCH`：資料被用於歷史研究、特徵擬合與回測的權利。
- `REDISTRIBUTE`：對外提供原始資料或受限制衍生內容的權利；**內部研究不自動需要 Redistribute，但不得對外輸出資料**。

核對原始取得時的 Grant／合法來源、目前有效的保存和研究授權、撤銷清單、Reviewer 與操作者隔離、合法用途及允許的資料集。對 `ApprovedDatasetAdapter.RequireRights` 的既有 ACQUIRE／STORE／RESEARCH 檢查不能直接為了便利移除；若要讓合法存檔重用，只可透過獨立證據安全區分 original acquisition 與 current research entitlement。

### 3.2 Static Review vs Executable Grant

Phase4W1 `HardeningDataReadiness.Create` 是**規劃與評估摘要**，不是每次查詢都向權利來源重新驗證。新增 `CurrentRealResearchReadiness`（建議 Application service），使用受控 CurrentRights provider、Clock、Revocation、Source Authority、AuditStore 產生每次操作的 `RightsVerificationReceipt`，與研究 Run 身分綁定。

執行 gate 至少：
1. 權利有效且未撤銷；
2. operator/reviewer 不相同且審閱成立；
3. Scope、期間、欄位、標的與 endpoint 精確符合；
4. 孤立工作環境、資料保留及允許存取清單有效；
5. acquisition consent 僅在真有批准時成立；
6. 開始前及儲存結果前重新驗證；過程中撤銷須取消或封存為 `BLOCKED_REVOKED_DURING_EXECUTION`。

**review-only proposal 不能作為 grant**。

### 3.3 Pilot 狀態

V3.3.6 中新 proposal 採 TWSE、2330／2317、兩個精確請求、2026-11 月資料、預期環境 `IsolatedResearch-336-PROPOSED`，標示 `REVIEW_ONLY_NOT_EXECUTABLE`，其建議窗口至 **2026-12-10T00:00:00Z**，現在亦已過期。不可拿來執行；版本 3.3.7 僅可先**重新草擬**具體日期、URL、Schema、保留、上限、獨立審閱與同意的 Review-only Pilot Proposal。沒有新的獨立批准時：`0 unauthorized downloads`、`RealBaseline=NOT_RUN`、`RealOOS=NOT_RUN`。

---

## 4. Track B — Historical PIT Dataset + Source Lineage

### 4.1 Data Contract（新欄位優先擴充現有資料模型）

每筆歷史證據至少綁定：

```text
SourceIdentity:
 Provider, DatasetType, SourceUrl, SourceInstrumentKey,
 RawContentDigest, ArchiveId, SchemaVersion, RevisionId

Time:
 TradeDate, PublishedAt, AvailableAt, CapturedAt,
 DecisionCutoff, AsOfRevision

MarketIdentity:
 PermanentInstrumentId, Market, ProductType,
 UniverseSnapshotId, UniverseDefinitionVersion,
 TradingCalendarVersion, BenchmarkSnapshotId

Governance:
 CapturePlanId, OriginalAcquisitionEvidence,
 CurrentStoreResearchRightsDigest, DatasetApprovalId,
 IndependentReviewerReceipt, RetentionPolicy, CodeCommitSha
```

`TradeDate` 不等於 `PublishedAt`；`CapturedAt` 不能推導歷史 `AvailableAt`；後來更正的資料不能回填成當時就知道。每筆特徵、每個交易信號、每個 outcome 及回測執行時點都要有可驗證時間門檻，缺失回 `PIT_AVAILABLE_AT_UNVERIFIABLE`。

**資料是否存在**、**當時是否可取得**、**是否准許研究**為三種獨立條件，不得互相推導。

### 4.2 PIT Universe、交易日曆、Benchmark

- 歷史 Universe 每期包含當日真正有效與過去已下市、代號改名、轉板、停牌標的；禁止用現在的股票清單回推歷史。
- Benchmark 使用與策略相同的合法時間窗、調整基礎、已驗證的修訂、相容幣別與日曆；缺失不得自動補零。
- 保留 `OutcomeHorizon` 成熟日、TradingSession Index、Purge、Embargo、Feature Lookback 的確切日數。
- 資料源異常、價量倒序、缺日、重複、衝突或交易規則不明時資料隔離且附 `ReasonCode`。

### 4.3 至少 920 sessions 是形式門檻，不是完成門檻

現有 Protocol：Warmup250、Train252、Validation63、Step63、Embargo20、四個 Development Folds、OOS126。依現行 Partition 條件，**最少 920 個連續可識別交易 session** 才可能形成完整分區；仍須滿足實際 19 特徵的 lookback、至少 10 檔橫斷面、200 outcome pairs、20 有效日期、有效交易樣本及資料使用權。不可為了 2 年資料硬縮短註冊協定。

建議容量（非授權）：Technical Pilot → Small Dataset → Standard100 stocks × 4y → Extended300 stocks × 5y；每階段獨立批准且逐欄核對真實 PIT 覆蓋。V3.3.6 的 2 檔試行只足以驗證解析或權限流程，不能驗證六構面 RankIC 的橫斷面條件。

---

## 5. Track C — Execution Metadata & Corporate Actions

### 5.1 獨立 ExecutionMetadataReceipt

一筆真實 ResearchBar 的 `Open/High/Low/Close/Volume/Suspension/LimitUp/LimitDown/Delisted/TradingUnit/ProductType` 必須由已核准的 archive 與已驗證的時間政策導出，不是把現有 `CandidateBar` 缺少的 `Open` 從 User JSON 隨意填入。

推薦：

```text
ExecutionMetadataReceipt:
 DatasetSnapshotId
 RawArchiveLineageId
 SessionRange
 InstrumentCoverageDigest
 SourceContentDigests[]
 PriceBasisPolicyDigest
 MarketRulesVersion
 MetadataCoverage
 MissingFields / Reasons[]
 IndependentApprovalDigest
 CapturedAt
 Digest
```

不能從 OHLCV 推出盤中排隊次序。保留 `ConservativeDailyOpen-v1` 的假設與限制，不把模擬成交標為實際券商交易。

### 5.2 已有 CorporateActionArchive 的可信 Real 延伸

現在 `CorporateActionValidation.Create/Require` 僅認可 Synthetic；3.3.7 不能簡單改 `if (EvidenceClass == "RealApproved") pass`。必須在 Application 建立已受控審核的 `ApprovedCorporateActionAdapter`，對每個 Action 驗證來源、Announcement/Publication/Availability/Effective/Record/Payment 日期、修訂、欄位、原始雜湊、政策、Rights 和 Reviewer；轉成 Domain 允許的**可驗證不可變 input**。

同一會計核心處理：
- CashDividend：權利發生日及實際入帳日分離，股利不得重複記錄。
- StockDividend：股票應收、實際入股及成本攤分。
- StockSplit／CapitalReduction：股數、成本、應收／現金補償。
- Suspension／Delisting：成交阻擋及持倉估值 null 而不是強制平倉。
- IdentityChange：永久身分與新代碼映射。
- Fractional Entitlement／Cash-in-lieu：無獨立證據不猜數量或價格。

使用 Raw price + Corporate Action accounting 與 Adjusted Total-Return basis 時，禁止重複計算同一配息或分割。

### 5.3 V2 Portfolio 必須真正在 Real 研究中使用

`ModelWalkForward.Run` 舊研究路徑及 `IndependentOosService.Execute` 目前仍會呼叫基礎版 `ResearchPortfolio.Run(policy,costs,sessions,bars,signals)`；V3.3.6 新版 V2 路徑另接收 `HardeningProtocol`、CorporateActionArchive 與 Sector。V3.3.7 必須建立**同一版本化 PortfolioExecutionPolicy 下的共用研究執行入口**，讓 Real Development、Candidate Comparison 與 Independent OOS 使用同一套 V2 交易、風險、交割與成本語意。

不能讓 Development 用 V2、OOS 卻默默用 v1，或依 EvidenceClass 讓費用與成交政策出現未登記差異。原始 V3.3.5 OOS 應維持歷史重播相容，不就地更改原 Digest。

---

## 6. Track D — Evidence-driven Research Hard Gates（優先級 P0）

目前 `ModelWalkForward.Run` 對 `MultiObjectiveEvaluation.RequiredGates` 仍存在 `_ => true` 的 fallback。這是工程研究中已暴露的缺口，對 Real Candidate Selection 尤其不可接受。

新增 `ResearchGateEvidenceSet` 與完整 Gate evaluator：

```text
GateEvidence:
 GateCode
 EvidenceClass
 SourceRunId
 SourceDigest
 VerifierVersion
 VerifiedAt
 EffectiveUntil
 Status = PASS | FAIL | BLOCKED | NOT_RUN
 ReasonCodes[]
 SupportingReceipts[]
```

必要 gates：
1. ProviderRights
2. DatasetEligibility
3. PITIntegrity
4. ComponentCompleteness
5. SampleSufficiency
6. PartitionIsolation
7. ExecutionCostIntegrity
8. ReplayIntegrity
9. ExecutionMetadataEligibility
10. CorporateActionEligibility
11. TradeSampleValidity
12. ComparisonCohortIntegrity

**每個 Gate 都由具名 verifier 實際執行**。Unknown code 直接拒絕；No Evidence = BLOCKED；Synthetic PASS 只證明 Engineering，不可提升 Real Promotion。Hard Gate 不能用 Soft Score 抵銷。

新 Gate 版本與結果不可改寫 3.3.5／3.3.6 的既有研究報告。若需修正舊報告的解讀，應新增 `PostHocAuditReceipt`，保留原 Byte Hash、差異與原因。

---

## 7. Track E — Real Baseline / Champion–Challenger

**當且僅當** Rights、PIT Dataset、Execution Metadata、Corporate Action／Price Basis、Operator 與研究協定全部已通過，方可執行 Real Baseline。

基準至少分四組：
- `LegacyRadar`：原始 70／Top10。
- `LegacySwing`：原始 75／七種波段策略（不能和 Radar 分數視為同一量尺）。
- `CandidateV1`：原始 25／15／15／20／15／10。
- `ResearchCandidate`：新版本、已註冊權重與參數。

兩個實驗獨立：
1. **Score-only**：同日期／標的／outcome、同合格樣本比較 IC、RankIC、排序、分布、coverage；不能把 70 分直接等同不同模型的 70 分。必要時按共同百分位或事前登記的固定選擇數比較。
2. **End-to-End**：同初始資金、同交易單位、成本、流動性、Risk、Settlement、Benchmark、時間範圍及 V2 Portfolio Policy，公平比較各自原生策略門檻，拆分 Score、Decision、Allocation 與 Execution 差異。

保存 Native coverage 與 Common eligible coverage、缺失數、樣本是否具有統計可比性。若股票池／標的／期間不同，不能宣稱某模型優於另一模型。

即使觀測到 Candidate 優於 Legacy，也只能形成**研究候選證據**，不得自動接管正式評分。

---

## 8. Track F — Real Calibration、Robust Optimization、Trade Validity

### 8.1 Train-only 與 PIT 反洩漏

- 六構面與 19 特徵原始公式不變；Normalizer、新權重或策略只可在新 Research Version 使用。
- 每 Fold 的 InnerFit 與 FinalFit 使用相應 Train；Validation 不參與擬合；OOS 不允許被資料流程提供給 Development 優化程式。
- 按真實 label-maturity 終點執行 Purge；Embargo、Model Selection、Benchmark 與產業分類都有明確 AsOf。
- 所有 Feature/Outcome rows 記錄 `AvailableAt <= DecisionAt`；晚於決策的資料拒絕。
- 不完整構面 = null，零波動、分位數退化、樣本不足時保留原因；不補平均、不重分配權重、不調降樣本要求。

### 8.2 Weight / Threshold / Risk Research

- 重用 4W 六種既有搜尋法及 4W1 perturbation、fold、block bootstrap、boundary sensitivity、rank/regime robustness。
- WeightSet Sum100、5–35、Step5，除非另立獨立版本並預註冊新的研究假設；不能原地動 Candidate-v1。
- RobustObjective 的 λ、搜索預算、成本倍數、bootstrap block、候選集合與 Minimum Trade Sample 必須事前登録。
- 所有 attempts、failed candidates、missing metrics、共同樣本差異均保存，不能只留 winner。
- 多重搜尋造成的 selection bias 要顯示比較次數、效果大小與不確定性。不能只用最高 Sharpe 宣稱有效性。

### 8.3 有效交易樣本門檻

繼承 `ClosedPositionCycles-v1`：**最少20完整平倉週期、5標的、Coverage>=90%**；原已觀測 11 個週期仍為 `INSUFFICIENT_TRADES`。

- Fill 數量、Completed Order、Closed Position Cycle、獨立交易 Episode 必須區分；部分成交不算一個完整平倉週期。
- 各 Fold／共同樣本／Candidate 的有效樣本分別檢查，不能把全部時段合併掩蓋某個 Fold 0 trade。
- 由授權且足夠的資料擴增來驗證，**不是事後修改 Legacy 或 TradeSamplePolicy 使狀態變 PASS**。
- 當研究結果為無交易、績效差或不穩定，依證據記錄；不能強制變好。

### 8.4 P0 程式強制最低樣本下限（不能只保留 Default 值）

已核對 V3.3.6 `TradeSamplePolicy` 的預設是 `MinimumClosedCycles=20, MinimumInstruments=5, MinimumCoverage=.90m`，但 `HardeningProtocol.Validate()` 現有通用檢查僅要求 cycles／instruments 大於零、coverage >0 且 <=1；因此可以接受低於本階段研究資格最低要求的輸入。

新增**版本化** `TradeSamplePolicyFloor(Version="Phase4W2Floor-v1", ClosedCycles=20, Instruments=5, Coverage=.90)`，由單一共用 `RequirePolicyFloor(policy, context)` 驗證 **所有新研究有效性入口**：Domain／Application／CLI／反序列化後的 Executor／`ResearchValidity.Classify` 的 eligibility branch／Candidate Selection／Model Freeze／Independent OOS／Promotion。不得只在 UI、CLI 或 JSON 層驗證。

- `19/5/0.90`、`20/4/0.90`、`20/5/0.899`、`1/1/0.1`：**拒絕** `TRADE_SAMPLE_POLICY_BELOW_FLOOR`；不得自動 clamp 或調高後偷偷執行。
- `20/5/0.90`：**政策合法**，但須另外檢查實際 Fold/Portfolio 是否達標；不代表整個 Run 有效。
- 比最低基準更嚴格的設定僅在研究開始前註冊時准許。已註冊的原有研究仍使用原 Protocol，不得事後放寬。
- 必須保留舊版本不可變報告的**唯讀歷史 replay 相容性**；Synthetic Preview 如有特別演示需求，需與能產生合格研究／OOS／Promotion 的入口隔離，不得取得有效資格。
- 實測「正常物件建構、JSON 反序列化、CLI、Application、Domain、OOS、Promotion」均無旁路；V3.3.6 的 11 個 ClosedCycles 仍保持 `INSUFFICIENT_TRADES`。


---

## 9. Track G — True Independent OOS（不可重複使用）

### 9.1 物理與邏輯隔離

Development Operator 不應持有 OOS Outcomes/Price Distribution 的查詢權。先產生 Holdout Reservation/封存清單，再對 Development 暴露 **僅 Train／Validation 所需的資料**；只有 Model Selected + Freeze + Independent Reviewer + OOS execution consent 全部通過，才解封指定 RealApproved holdout。

只有在使用者與資料授權允許且存在完整合法資料時，執行一次真正的 OOS。舊 126 天 synthetic holdout 被消耗，不得當新的獨立實驗。

### 9.2 Holdout Identity

現有 Service 的 key 包含 `EvidenceClass + DatasetSnapshotId + Period`。新版至少改為**附加一個跨 DatasetSnapshot 的不可變 global lineage index**，綁定：

```text
EvidenceClass
Provider / Original Raw Archive Lineage Digest
DataFamily & Canonical Instrument Universe
Historical Window + Outcome Horizon
Holdout Start / End
ResearchFamily / Goal
ReservationProtocolVersion
```

必須阻止同份 raw archive 更名／重新打包成不同 DatasetSnapshotId、變動權重／模型、並行執行，以及失敗後重新取得「未使用」OOS 資格。

#### P0 重疊 Holdout 與資訊污染時窗防重用

Registry 的判斷不可只使用完全相同的 `(DatasetSnapshotId, Start, End)`。必須在**可信任的 CanonicalRawLineage / Source Content Fingerprint** 基礎上，建立**跨 DatasetId、ResearchFamily、ModelVersion、WeightSet 與封裝名稱共用的已揭露 Holdout 時間區間索引**；這些欄位只供稽核，不得成為解除占用的識別隔離維度。

- 同原始資料但換名、拆分／合併、不同 ArchiveId、不同 DatasetId、不同 ResearchFamily，若保留資料區間**任何交易 Session 交集**均拒絕 `HOLDOUT_OVERLAP`。
- 當 OutcomeHorizon、LabelEnd、Purge、Embargo 導致兩組研究的**資訊可見／污染時窗**重疊時，亦應依已註冊規則拒絕或標記需要獨立審查，不能把純相鄰日期直接視為獨立。
- 判斷範例：[1,126] vs [1,126]、[2,127]、[126,250] 全部拒絕；[127,252] 須進一步驗證 ContaminationWindow；真正無交集且能證明未受污染的時段才可另行註冊。
- 不同 RawArchive 的內容若無法證明是否同一實質來源，拒絕 `LINEAGE_UNVERIFIABLE`；但無關、可完整證明獨立的來源不應一律錯誤封鎖。
- 在同一**跨程序原子**事務／互斥鎖內完成 lineage alias 校驗、區間相交檢索、必要權限查核及不可變 Reservation 寫入；單一 `(DatasetId,Start,End)` unique index 或只用 in-memory lock 不充分。並行 Race 只能有一個 Reservation 成功。
- 實際讀取、揭露、失敗、取消、崩潰後保留已消耗／疑似洩漏的不可變收據；不得依命令列參數清除歷史 Holdout 占用。只有獨立審計證明確實未讀取任何 holdout 資訊，才可依另行核准的行政流程處理。
使用跨程序 atomic reservation（可用已驗證的 SQL 約束／transaction 或可稽核的原子檔案協定，不得只依賴 in-memory lock）。

### 9.3 Freeze 與 Execution 一致

`ModelFreezeReceipt` 必須明確綁定：
`FormulaDigest、ParameterChecksum、WeightSetChecksum、StrategyPolicyDigest、RebalancePolicyDigest、RiskPolicyDigest、CostPolicyDigest、CorporateActionPolicyDigest、DatasetApprovalIds、UniverseSnapshotId、BenchmarkSnapshotId、CodeCommitSha、DevelopmentDigest、OosPeriod、SelectedAt、IndependentReviewReceipt`。

Independent OOS 重用與 Development **完全一致的經濟執行引擎**，不默默回退 `ResearchPortfolio-v1`。在執行前後重驗撤銷及權利；資料完整性或經濟驗證失敗時保留 Failure Receipt、不可隱藏重試。

即使結果為 Real OOS 完成：
- `RealOOS=COMPLETED_REVIEW_REQUIRED` 或不足時適當狀態；
- `CandidatePrimary=DENIED_NOT_PROMOTED`；
- `Phase5=LOCKED`；
- V3.4.0／Phase4X 的 Shadow/Product/Independent Promotion 仍須另行驗收。

---

## 10. Immutable Store、Replay、資料安全

共用 `ModelResearchStore`、`HistoricalDatasetStore`、`CandidateGovernance`、`IndependentOosService` 的現有檔案證據技術，不另造完全平行的第二套真相。

研究 Run 至少綁定：
`RunId, EvidenceClass, CodeCommitSha, WorkingTreeDigest, DatasetSnapshotId, RawLineageDigest, DatasetApprovalIds, CurrentRightsDigest, FormulaDigest, ParameterChecksum, WeightSetChecksum, ResearchProtocolDigest, PortfolioExecutionPolicyDigest, RiskPolicyDigest, BenchmarkDigest, UniverseDigest, ReviewReceipt, InputDigest, OutputDigest, Timestamp`。

- 原始 `request`／`report`／`manifest` append-only immutable。
- `failure.json` 不只記 ExceptionType；須有穩定 reason code／stage／審計身分／是否可重試。
- Real raw archive 依權限保管與保存期限；public API 只輸出符合資料權利的摘要，不能洩漏本機檔案路徑、Token、Credential。
- Replay 比較包括 canonical rows、Outcomes、Gate Evidence、Portfolio Ledger、權重與統計報表；每個 digest 對應 exact implementation SHA。
- 無可存取的合法資料，就不產出「真實結果為 0」；應為 `NOT_RUN` 或 `BLOCKED`。

---

## 11. REST API（API First，避免重複）

本次續用 `/api/v1/research/model-runs`；原有 `ModelResearchController` 與 `HardeningResearchController` 已有以下端點：
`/overview`、`/{id}/diagnostics`、`/{id}/folds`、`/{id}/weights`、`/{id}/oos`、`/{id}/execution-funnel`、`/{id}/data-readiness`、`/{id}/champion-challenger`、`/{id}/promotion-readiness` 等。

優先**版本化擴充現有 DTO**，只有原端點無法提供此資訊時新增：

| Method | 路徑草案 | 用途 |
|---|---|---|
| GET | `/{id}/source-lineage` | 來源與 PIT 綁定的摘要、缺失代碼 |
| GET | `/{id}/rights-evaluation` | 現行用途、審查與到期摘要（不含機密） |
| GET | `/{id}/real-baseline` | LegacyRadar/Swing/Candidate 分開的真實基準 |
| GET | `/{id}/trade-sample-validity` | TradeSamplePolicy、有效樣本、Fold-level blockers |
| GET | `/{id}/holdout-governance` | OOS 範圍、凍結、單次使用與審查狀態 |

原本的 `data-readiness`、`champion-challenger`、`promotion-readiness` 必須能夠展示新的受控證據；避免建立第二個相似用途端點。

- 全部 `ApiAuthorityAdmin` + `ReadPolicy`、`no-store`、Paginated `PageDto`、有界 filter、穩定 `ProblemDetails`。
- 無授權 `401/403`；資料不存在 `404`；權限有但研究尚未就緒應回已定義 `BLOCKED/NOT_RUN/503 DATA_NOT_READY`，不可讓未知原因變成 200 PASS。
- **GET 絕不下載資料、觸發研究執行、寫入、核准或切換模型**。
- 研究執行使用 isolated controlled operator CLI/internal workflow，絕不提供任意 public POST 讓人提交 `EvidenceClass=RealApproved` 運算。
### 11.1 研究模型限制的公開摘要（P0）

凡涉及 Phase4W1/V2 研究結果的 API DTO／可匯出報表，必須有與計算政策一致的版本化 limitation 字段（不破壞既有契約；可新增 optional typed DTO），例如：

```text
ExecutionModel=ConservativeDailyOpen-v1
Evidence=DailyOHLCVSimulation
IntradayOrderBookValidated=false
BrokerFillValidated=false
GuaranteedExecution=false
RiskBudgetModel=DiagonalCovarianceApproximation
FullCovarianceValidated=false
CrossAssetCovarianceOptimization=false
```

只能宣稱日線保守模擬與**對角共變異數近似**，不可因升版聲稱已證明盤中排隊、真實券商成交或完整共變異數最佳化；如另有新研究模型須另立獨立版本與證據。

- 同步更新 OpenAPI、`docs/api-v1.md`、API Contract、Auth/CSRF/Owner Tests。
- 新核算層應放 `WorkJournal.Domain`／`WorkJournal.Application`，不可新增 JavaScript 或 MVC Controller 權威計算。

---

## 12. Research Center UI／本機隔離

沿用 `/StockAnalysis/ModelResearch` 原八分頁與 Phase4W1 新增九個研究強化區域；建議把「Real Research Readiness」作子區塊，而不是增加 8 個全新頂層分頁。

實際畫面至少包含：
- 每個 Provider／用途的 Rights／Reviewer／Expiry／Blockers；
- Historical PIT coverage、Universe/Benchmark/Corporate Actions/Execution metadata；
- Real Baseline vs Synthetic Engineering 明確證據標示；
- Feature 19、六構面 Coverage、Fold 稳定度及 Trade Sample；
- OOS Holdout 單次使用、Freeze／Reviewer、Result／NOT_RUN；
- 12 Promotion Gates，均為唯讀 evidence projection。
- UI、下載與 Model Registry 共同顯示 `ConservativeDailyOpen-v1`「日線 OHLCV 模擬，沒有盤中撮合／實際券商成交證據」與 `DiagonalCovarianceApproximation`「非完整共變異數最佳化」；不得被成功圖表覆蓋。

無資料顯示 null／`NOT_RUN`／`BLOCKED` 和原因，不畫假成功圖；一般訪客不能取得管理員資料。

**本機固定：**
- `Start-WorkJournal.ps1`，`http://localhost:5214`（`AGENTS.md` 強制）。
- 新版專用啟動器建議 `Start-WorkJournal3370.ps1`。
- 隔離 DB `WorkJournal_LocalGuest_337`、Cookie `WorkJournal.LocalGuest.337`。
- SyntheticMarketData 必須顯式啟用，外部 HTTP 被阻擋且不可冒稱 RealApproved。
- 不搬移 336 個人資料或任何正式資料庫。若必須 Migration，另立相容性與 rollback 審核，不自動執行。

---

## 13. Tests & Acceptance Matrix（至少 54 類）

每項測試都要有名稱、實際輸入、預期／實際狀態、Source SHA、Execution Time、Evidence Digest；不因新增測試數而忽略結果。

### A. Repository / Golden / Compatibility（1–6）
1. 使用真實 3.3.6 main SHA 建立 Audit；dirty working tree 不被覆蓋。
2. Legacy Radar 70／Top10 Golden 不變。
3. Legacy Swing 75／七策略 Golden 不變。
4. Candidate-v1 19 特徵、六權重與 FormulaDigest 不變。
5. 原 Phase4W 126 日 OOS、93 blocked calibrations 和 4W1 衍生證據位元組雜湊完全一致。
6. 336 Local Guest DB／Cookie、PaperOrder、StrategySignal、Identity/Owner 隔離不變。

### B. Rights / Pilot / Trusted Operator（7–16）
7. `RealApproved` 字串或 JSON 旗標不能繞過 operator authorization。
8. 無 Grant、過期 Grant、已撤銷 Grant 皆阻擋。
9. Operator=Reviewer 阻擋。
10. 欄位、資料集、URL、期間、股票池任一超出授權阻擋。
11. 新取得沒有 ACQUIRE 阻擋；已合法封存重用不能靠取消 ACQUIRE 檢查偷渡。
12. STORE／RESEARCH 未核准、過期或保留期不符阻擋。
13. 沒有 REDISTRIBUTE 時仍可依合法內部研究權執行，但 raw public API 禁止輸出。
14. Pilot review-only、舊窗口、沒有 ExecutionConsent 均不能執行。
15. Operation 前及提交前重新驗權；途中權利被撤銷，必須封存阻擋。
16. 受控工作環境／Secrets／Audit Receipt，不得對一般訪客暴露。

### C. PIT / Data Lineage / Corporate Action（17–30）
17. `TradeDate`、`CapturedAt` 不能冒充 `AvailableAt`。
18. 事後 revision 不得進入舊 DecisionCutoff。
19. 相同 Source key 重複、缺檔、Hash／Schema 改動會拒絕。
20. 未知 Historical Universe 與 current-only survivorship bias 阻擋。
21. 下市／轉板／改名／停復牌在歷史時點正確。
22. Trading Calendar 缺失、Session 順序錯誤拒絕。
23. Benchmark 使用錯誤日期／價格基礎／發布時間拒絕。
24. 缺開盤、停牌、漲跌停、交易單位中繼資料阻擋 Real execution。
25. CorporateAction Raw Digest／Revision／Permission／Reviewer 驗證及 tamper 偵測。
26. 宣告與實際 Effective／Record／Payment 日期錯序拒絕。
27. 股利應收、收款只計一次；Raw vs Adjusted 不雙算。
28. 分割／減資／股票股利與成本總額可對帳。
29. 未授權 fractional／cash-in-lieu 不允許猜價格。
30. Source → Archive → Dataset → Feature → Outcome → ResearchRun 全鏈能重播。

### D. Research / Leakage / Fairness（31–41）
31. 920 session 以下或 Fold 不足保持 INSUFFICIENT，不縮短既有 Protocol。
32. 19 Feature 與六構面缺值保留 null／Reason；不補值、不重配權重。
33. Train/Inner Validation/Outer Validation/OOS 時間與 LabelEnd purge、embargo 正確。
34. 改 Outer Validation 不影響 Train fitted params。
35. 改密封的 OOS raw outcome／distribution 不影響 Development 選擇。
36. 完全相同輸入、Code、Seed、政策與時間能 deterministic replay。
37. 全部 Weight Attempts 保存，非法權重、越界、總和不100拒絕。
38. 同共同合格樣本的 Legacy Radar、Swing、Candidate 分組比較。
39. Native vs Common Coverage 差異揭露；不可比樣本不產出勝者結論。
40. 多重檢定／Boundary／Bootstrap／Regime 不確定性具版本與輸入證據。
41. 所有必需 Hard Gate 各有 verifier；未知 Gate 不可 fallback true。

### E. Portfolio / Sample / Independent OOS（42–50）
42. Real Development、Comparison、OOS 使用同一凍結的 V2 PortfolioExecutionPolicy。
43. Commission、Tax、Slippage、Lot/Odd Lot、Settlement 與 Ledger 計算可重播。
44. Partial Fill／Suspension／Delisting／Daily Open 不確定性不假造成交。
45. 低於 20 ClosedCycles／5 instruments／0.9 coverage 仍不足，不能降低門檻。
46. Zero Trades 不能為 `COMPLETED_VALID`。
47. 無 SelectionReceipt／FreezeReceipt／Reviewer／execution consent 拒絕 OOS。
48. 同 RawLineage 換 DatasetSnapshotId、權重或模型，不能重複使用 OOS。
49. 併發執行只允許一個 immutable reservation；失敗後保留 consumed／failed audit。
50. OOS 結果不允許重新調整同一 holdout，仍不改 CandidatePrimary。

### F. API / CI / Release（51–54）
51. GET 唯讀且不產生任何研究、批准、下載或寫入。
52. Unauthorized/anonymous、CSRF、Local Guest、跨使用者隔離、RateLimit、no-store 全部有效。
53. OpenAPI、`docs/api-v1.md`、實際 HTTP/桌面/手機 Browser、SourceManifest 同源。
54. Build、所有 Golden、4W、4W1、4W2 Tests、Replay 同 SHA CI 皆須 PASS，未實測不能聲稱 PASS。

### G. P0 強化驗收（55–75）
55. Implementation Commit `a91814b` 及其 15 個 GitHub CI Jobs 與 SHA 一致。
56. Final Release Commit `f61df8d` 及其 15 個 GitHub CI Jobs 與 SHA 一致。
57. 線上 19 項 Smoke 各自有原始同源收據；無收據正確回報 `ONLINE_SMOKE_RECEIPT_NOT_VERIFIED`。
58. `MinimumClosedCycles=19`、其他正常時，全部新有效性入口拒絕。
59. `MinimumInstruments=4`、其他正常時，全部新有效性入口拒絕。
60. `MinimumCoverage=.899`、其他正常時，全部新有效性入口拒絕。
61. `20/5/.9` 僅通過 Policy Floor，實際交易樣本 11 次仍不通過。
62. 透過 JSON／CLI／Domain／Application／Selection／Freeze／OOS／Promotion 不得繞過 Policy Floor。
63. 舊版 Run 的唯讀 deterministic replay 不因新 floor 而改寫內容。
64. 同原始資料 `[1,126]` vs `[2,127]` 的 Holdout 重疊阻擋。
65. 同原始資料 `[1,126]` vs `[126,250]` 端點重疊阻擋。
66. `[1,126]` vs `[127,252]` 依 OutcomeHorizon／Embargo 計算污染並作保守阻擋或獨立審核。
67. 同 RawLineage 不同 DatasetSnapshotId 仍不得重複消耗。
68. 同 RawLineage 不同 ResearchFamily／Weight／ModelVersion 仍不得重複消耗。
69. 同 RawContent 不同 ArchiveId／拆分／合併封裝仍不得重複消耗。
70. Lineage 無法驗證時正確 `LINEAGE_UNVERIFIABLE`。
71. 跨程序併發對重疊區間僅一個 Reservation 成功；crash／failure 消耗證據不遺失。
72. 確實無交集且可證明無資訊污染的研究範圍可受控預留，不得過度阻擋所有新資料。
73. API 型別化 DTO／報表正確標示 ConservativeDailyOpen-v1 日線假設、不稱已實證盤中撮合。
74. API 型別化 DTO／報表正確標示 RiskBudget 對角共變異數近似、不稱完整共變異數最佳化。
75. Research Center UI、Model Registry／匯出證據的模型限制、版本與研究實際政策一致。

上述 55–75 為**新增必測類別**，不是聲稱已有 PASS；不能以「測試檔存在」代替實際執行。

**外部核准缺席的情況**：用 Synthetic + 負向測試驗證所有不可越權分支，絕不使用假的 Real Approved 資料冒充真實研究通過。

---

## 14. Sprint／PR 研發順序

| Sprint | 實際交付 | 可在未核准資料下完成？ | Gate |
|---|---|---|---|
| 0 — Repository Baseline | Current SHA、diff、Gap、Reuse、4W1 readiness | 是 | Audit 完整 |
| 1 — Hard Gate Integrity | `EvidenceVerifier` 全枚舉、default deny、與現有研究相容 | 是 | Unknown/Missing Gate 不得 PASS |
| 2 — Trusted Rights & Adapter | CurrentRights、Pilot review-only、Execution Metadata、Real Corporate Action Adapter | 是：契約/合成/拒絕測試；**不能真實擷取** | 權利檢查 fail-closed |
| 3 — Real Research Pipeline | Approved PIT Dataset、Real Baseline、Train-only Fit／比較 | 工程入口可以；Real 必須等真實核准 | Real Data Gate |
| 4 — Robust Model & Trade Validity | 構面、權重、Fold、交易樣本、Research Candidate Review | 工程可以；真實結果依實際資料 | Sample/Research Gate |
| 5 — Independent OOS | Holdout global lineage lock、Freeze、一票獨立核准、單次執行 | 工程與拒絕測試可以；Real OOS 需全部核准 | Holdout/Review Gate |
| 6 — API/UI/Regression | 安全唯讀 API、UI、Local Guest、CI、Docs、Rollback | 是 | Exact-source CI |

四項不可跳過的 Sprint 驗收安排：
- Sprint 0：Final Release SHA 的 15／15 CI；19 項線上 Smoke 如沒有逐項收據，必須標 `NOT_VERIFIED`，不能推斷 PASS。
- Sprint 1：`TradeSamplePolicyFloor` 需在所有新有效性入口強制保護，不能只留預設數值；Hard Gate 未驗證不得 PASS。
- Sprint 5：跨 Family／Dataset／封裝／日期**重疊**與污染時間窗的全域原子防重用是 P0，不得只有 exact-match。
- Sprint 6：日線成交與對角共變異數近似必須同步揭露至 API、UI、Model Registry、證據報告與 Release Notes。

特別要求：
- Sprint 1、2、5 的工程負向測試不必等待外部授權，可先做完。
- Sprint 3、4、5 的**真實研究**不得因檔案存在就算完成；必須綁定 independent rights / approved PIT dataset / real-run digest。
- 單一 Sprint 的 CI 通過不能替代真實研究的授權與有效樣本 Gate。
- 未授權不推送 Git、不 merge、不發 release、不進 production。

---

## 15. docs/phase4w2 完整 42 項交付（原 38 項 + P0 強化 4 項）

**不得以「請參考前一版清單」等語句取代以下項目。** 請在 `docs/phase4w2/` 下逐項交付，不得只建立空白檔案冒充實作或測試通過。前 38 項為原始 Phase4W2 完整清單，39–42 為本次四項強化新增文件。名稱、順序與數量全部保留。

### 15.1 原始 38 項完整清單

 1. `Specification-Phase4W2.md`
 2. `BaselineAudit-Phase4W2.md`
 3. `GapMatrix-Phase4W2.md`
 4. `ReuseMatrix-Phase4W2.md`
 5. `Phase4W1Prerequisite-Phase4W2.json`
 6. `HardGateEvidence-Phase4W2.json`
 7. `RightsMatrix-Phase4W2.json`
 8. `PilotProposal-Phase4W2.json`（Review-only；不得作為執行許可）
 9. `OperatorAuthorizationContract-Phase4W2.md`
10. `HistoricalPitContract-Phase4W2.md`
11. `ExecutionMetadataContract-Phase4W2.md`
12. `CorporateActionAdapter-Phase4W2.md`
13. `CorporateActionVerification-Phase4W2.json`
14. `HistoricalPitCoverage-Phase4W2.json`
15. `DatasetEligibility-Phase4W2.json`
16. `SourceLineageManifest-Phase4W2.json`
17. `RealBaselineProtocol-Phase4W2.md`
18. `RealBaselineResults-Phase4W2.json`
19. `RealCalibration-Phase4W2.json`
20. `RealWeightResearch-Phase4W2.json`
21. `StatisticalValidity-Phase4W2.json`
22. `PortfolioExecutionPolicy-Phase4W2.json`
23. `RealPortfolioBacktest-Phase4W2.json`
24. `TradeSampleValidation-Phase4W2.json`
25. `ChampionChallenger-Phase4W2.json`
26. `CandidateSelection-Phase4W2.json`
27. `ModelFreeze-Phase4W2.json`
28. `HoldoutLineageRegistry-Phase4W2.json`
29. `IndependentOosGovernance-Phase4W2.json`
30. `IndependentOosResults-Phase4W2.json`
31. `PromotionReadiness-Phase4W2.json`
32. `APIContractChange-Phase4W2.md`
33. `RegressionReport-Phase4W2.json`
34. `SourceManifest-Phase4W2.json`
35. `LocalGuestAcceptance-Phase4W2.json`
36. `RollbackPlan-Phase4W2.md`
37. `engineering-Phase4W2.json`
38. `implementation-Phase4W2.md`

### 15.2 強化新增 4 項

39. `FinalReleaseVerification-Phase4W2.json`
40. `TradeSamplePolicyFloor-Phase4W2.json`
41. `HoldoutOverlapVerification-Phase4W2.json`
42. `ModelLimitations-Phase4W2.md`

### 15.3 實際文件與證據驗收

所有適用的研究證據須保存 `EvidenceClass, RunId, CodeCommitSha, SourceStatus, InputDigest, OutputDigest, Status, ReasonCodes, VerifiedAt, SupportingEvidence`。每項文件的格式依其合約使用 md/json。需要外部授權而尚未執行的結果，必須明確 `BLOCKED/NOT_RUN` 與具體阻擋原因，不可憑空填入 Real IC／RankIC／Sharpe／交易數；無資料仍須交付可解析且可信的阻擋／就緒證據。

完成前以程式**逐一核對上述 42 個明確檔名**是否存在、可解析、Digest/身份一致、標記與實際狀態一致；缺失則列 `MISSING_DELIVERABLE` 與所屬 Sprint，不可宣稱全面交付。README、CHANGELOG、`docs/api-v1.md`、OpenAPI 同步更新，但**不取代**上述 42 項。

---

## 16. 禁止事項與治理邊界

未取得分別適用的資料、環境、審核、執行與 Git 授權，不得：
- 以低於 20／5／0.90 的輸入繞過 Phase4W2 有效性門檻、用其他 Domain/CLI/OOS/Promotion 通道取得資格；
- 利用改名 DatasetId、ResearchFamily、ArchiveId 或移動日期取得重疊 Holdout；
- 宣稱 ConservativeDailyOpen-v1 已驗證盤中撮合，或宣稱 RiskBudget diagonal approximation 已是 full covariance；
- 執行未核准真實市場下載、啟用 Production ETL、延長已到期 Pilot、購買或對外散布資料；
- 接受一般使用者可偽造的 RealApproved、Reviewer、AuthorityReceipt 或 ExecutionMetadataVerifier；
- 覆寫原始 Phase4W／4W1 的 OOS、Calibration、Fee/Accounting、Golden Evidence；
- 用 Current Universe 回填 Historical Universe，推測 PublishedAt 或 AvailableAt；
- 將不合格的 11 ClosedCycles 當成已達 20／5／90%；
- 為得通過而變更 19 特徵、六構面原權重、Legacy 70／Top10／Swing75／七策略；
- 由 3.3.7 啟用 CandidatePrimary、改正式推薦政策、送真實券商委託；
- 用 Frontend 勾選使 Gate PASS，公開可繞過核准的 POST，或讓 GET 觸發研究；
- 未經授權修改正式 DB、做不可回復的 Migration、上傳、Merge、Tag、Release 或部署；
- 在 Phase5 尚 LOCKED 時實作 ML／DL／Bayes／LLM／RAG／Embedding。

---

## 17. 完成狀態必須精確

| 狀態 | 意義 |
|---|---|
| `DESIGN_ONLY` | 只有規格，無實作 |
| `ENGINEERING_PREPARED_EXTERNAL_GATES_BLOCKED` | 可執行工程、測試、CLI、API、UI 已驗證，但外部權利欠缺 |
| `REAL_DATASET_APPROVED_RESEARCH_NOT_RUN` | 已核准且完整建置真實資料集，研究尚未實跑 |
| `REAL_DEVELOPMENT_COMPLETED_OOS_NOT_RUN` | 真實開發研究有實測證據，但獨立 OOS 尚未具備資格 |
| `REAL_OOS_COMPLETED_REVIEW_REQUIRED` | 真實獨立 OOS 完成，等待審查；不代表模型已核准 |
| `RESEARCH_INSUFFICIENT` | 交易數／Coverage／Fold／統計有效性不足 |
| `RESEARCH_REJECTED` | 真實研究證據不支持候選 |
| `FAILED_VERIFICATION` | 核心測試、Digest／Replay 或 Gate 失敗，不得宣稱完成 |

沒有獨立批准的情況：
```text
RealBaseline       = NOT_RUN
RealCalibration    = NOT_RUN
RealWeightResearch = NOT_RUN
RealPortfolio      = NOT_RUN
RealOOS            = NOT_RUN
CandidateSelection = INSUFFICIENT / NOT_RUN
Promotion          = NOT_ELIGIBLE
CandidatePrimary   = DENIED_NOT_PROMOTED
Phase5             = LOCKED
```

不可因 v3.3.7 名稱或工程 PASS 把上述狀態改成成功。

`ONLINE_SMOKE_RECEIPT_NOT_VERIFIED` 是線上 19 項原始收據未被找到時的**核查狀態**，與本機測試 PASS 和 GitHub CI PASS 明確分開；未取得實際部署證據時不得填線上 19/19 成功。

---

## 18. Codex 可以直接執行的完整任務

> **Repository：** `a7716013-stack/worklog`  
> **目標：** `v3.3.7 Phase 4W.2`；分支建議 `feature/phase4w2-controlled-real-research-337`  
> **已查核 main：** `f61df8de457ca9a284d102647c0759f53436d2ca`；Codex 開始前重新檢查最新 SHA、dirty-tree、Releases、open PR、CI。  
> **前版已實作：** `3.3.6 Phase 4W.1`，實作 SHA `a91814b171aad3df08c7822c6c6257381e3b88f3`。請仔細閱讀 `docs/phase4w1`；**不得把它當成未實作而重做**。
>
> **第一階段：** 完成 Repository Audit／Gap Matrix／Reuse Matrix。確認 `AGENTS.md`、`WorkJournal.Domain`、`WorkJournal.Application`、`WorkJournal.Api`、`WorkJournal.Web`、`WorkJournal.Evidence.Cli`、Phase4W1 Regression、SourceManifest、12 Promotion Gates、現有 Research CLI。
>
> **四項強制 P0：**
> (1) v3.3.6 final SHA `f61df8d` CI 15／15 及線上 19 項逐項收據核查；若無收據，線上 `NOT_VERIFIED`。
> (2) `TradeSamplePolicyFloor` 20／5／0.90 在所有新有效性入口強制拒絕降低，舊 Run 唯讀重播相容。
> (3) 跨 DatasetId／ResearchFamily／封裝變更／Holdout 日期交集與 label/embargo 污染的全域原子防重複。
> (4) `ConservativeDailyOpen-v1` 日線模擬與 `DiagonalCovarianceApproximation` 的明確版本化限制揭露。
>
> 這些要求不取代以下舊任務；均須實際修改、測試並保存證據。
>
> **優先修正：** `ModelWalkForward` 的預設成功 Hard Gate 路徑，改成全枚舉證據 verifier／unknown deny；補強 Model Research Authorization 的受控 real workflow。`HardeningResearchStore` 與 `CorporateActionValidation` 當前 Synthetic-only，須另外建立可信的 RealApproved 進入路徑，不允許改字串或停用檢查。
>
> **資料與治理：** 延續現有 `ApprovedDatasetAdapter`／`ComponentDatasetGate`／Authority／Pilot，設計 current rights／revocation、歷史來源、PublishedAt／AvailableAt／Revision、Historical Universe、Benchmark、Execution Metadata、Corporate Actions 的可查核完整鏈。新 Pilot 僅 Review-only；沒有獨立批准時不能真實下載、保存或執行研究。
>
> **研究：** 只有核准資料存在且足以滿足研究協定，才實際執行 Real Baseline（Radar／Swing／Candidate 分組）、Train-only 校準、內外 Fold、權重與風險研究、共同樣本比較及 TradeSample Validity；保留完整搜索失敗和不確定性；11/20 不降低門檻。Development／Comparison／OOS 必須使用一致的 V2 PortfolioExecutionPolicy。
>
> **OOS：** 先封存新 Real holdout，獨立選擇／Freeze／Reviewer／ExecutionConsent 後方可解封；建立跨不同 DatasetSnapshotId 的 raw-lineage global reservation，防止併發與重複驗證。已消耗的原 126 日 synthetic OOS 不可重用。完成 Real OOS 仍不自動 promotion。
>
> **API/UI：** 延伸 `/api/v1/research/model-runs` 既有唯讀路徑，不建立平行 API；更新 OpenAPI、`docs/api-v1.md`、DTO、Auth Tests 與 `/StockAnalysis/ModelResearch` 子區塊；Web 與 JS 不做權威模型計算。本機日常 URL 固定 `http://localhost:5214`，新 337 Guest DB/Cookie 必須隔離。
>
> **測試：** 保留 Legacy Golden、Phase4W、Phase4W1 所有回歸與證據；新增本文件 54 類測試，尤其是 unknown Hard Gate、rights revocation、PIT Late Availability、RealCorporateAction、V2 econ parity、同 raw lineage OOS reuse、atomic reservation、Replay。執行 Solution Build、Domain、API/SQL、Local Guest、Browser、Exact-source CI，輸出實際 PASS/FAIL/SKIP、SHA、時間、Digest。
>
> **報告：** `docs/phase4w2` 交付本文件第 15 章完整 42 份規格與證據；不存在的真實結果 `NOT_RUN/BLOCKED`，不能寫假 PASS。完成後回報 Git Diff、檔案、Reuse、實際驗證、阻擋、Rollback 與 3.4.0 入場資格。
>
> **權限限制：** 不接受假的 Grant 或 Reviewer，不自行 git push／Merge／Release／Deploy／Production Migration／模型切換。真實資料權利未核准時，停止相關取用，但**繼續完成可獨立驗證的工程與負向測試**，不可只產文件後停止。

---

## 19. 最終交付要求

最後由 Codex 提供：
1. 實際 baseline/latest SHA、branch、dirty working tree、PR／CI／Release。
2. 已重用、修改、增加的檔案與 Domain／Application／API／Web 分層。
3. Phase4W1 既有證據是否保存，OOS 原始 Hash、11/20 trade 及 null RobustObjective 仍正確表示。
4. 四類真實資料授權、Pilot、Reviewer、ExecutionConsent、Revocation 的逐項狀態。
5. PIT Universe、Benchmark、Corporate Action、Execution Metadata 的覆蓋率／來源雜湊。
6. Real Baseline、Calibration、WeightResearch、PortfolioBacktest、TradeSample、Comparison 的實際執行或 NOT_RUN。
7. Model Selection/Freeze、Holdout global reservation／RealOOS 實際結果或阻擋。
8. 12 Promotion Gate 的證據，CandidatePrimary/Phase5 不變。
9. 測試命令、實際結果／失敗／Skip、GitHub same SHA CI、瀏覽器 HTTP 與回滾證據。分開查核 Implementation SHA CI 15／15、Final SHA CI 15／15 與線上 19 項 Smoke 逐項收據；若線上收據不可得，回報 NOT_VERIFIED。
10. `http://localhost:5214` 本機入口、337 DB/Cookie、Legacy 相容與普通使用者隔離。
11. 進入 `v3.4.0 Phase 4X` 的實際資格；無合格真實研究時保留未滿足條件。
12. 全部新研究入口對 TradeSamplePolicyFloor 的拒絕結果與 11／20 原研究不升格證明。
13. Global Holdout Registry 對跨 Dataset／Family、重疊日期、ContaminationWindow 與並行 Reservation 的實測報告。
14. API／UI／匯出結果對日線成交、對角共變異數近似的限制揭露及版本一致性。
15. 第 15 節 42 份文件逐一檢查清單與缺漏／阻擋原因。

**完成標準是正確、有效、可重播、可審核，而不是簡化程式碼或讓版號看起來往前。**

---

## 附錄 A：完整 Gate 清單（兩種 Gate 不可混用）
### A.1 研究 Hard Gate（12 項）
1. ProviderRights：當次 Provider/Scope/用途/Grant/撤銷均有效；缺權利 BLOCKED。
2. DatasetEligibility：Dataset 審查、版本、身份、PIT 與合法來源符合研究範圍。
3. PITIntegrity：PublishedAt、AvailableAt、修訂、Universe、Calendar、Outcome 不洩漏。
4. ComponentCompleteness：19 特徵、六構面可用且 missing/null 不補造。
5. SampleSufficiency：CrossSection、OutcomePairs、ValidDates、Train/Validation 條件達註冊門檻。
6. PartitionIsolation：Train/InnerFit/InnerValidation/OuterValidation/OOS、Purge/Embargo 完整隔離。
7. ExecutionCostIntegrity：Commission、Tax、Slippage、交易單位、Settlement 等政策一致可重播。
8. ReplayIntegrity：原始來源、權重/參數、政策、Ledger 與結果 Digest 能 deterministic replay。
9. ExecutionMetadataEligibility：Open、Suspension、PriceLimit、Delisting、ProductType 等經獨立核可。
10. CorporateActionEligibility：Dividends/Splits/Reduction/Identity/價格基礎不重複且有權利證據。
11. TradeSampleValidity：版本化 20 完整平倉週期／5 標的／90% Coverage 下限強制保護。
12. ComparisonCohortIntegrity：Legacy／Candidate 共同比較樣本、Benchmark、時點、成本、風險可比。

強制：上列為 3.3.7 要實作/驗證的研究 Gate，不能因名稱在文件中就自動標為已通過；Unknown Gate、未執行、未有 Receipt 一律不得 PASS。新舊 Gate Schema 要維持歷史 replay 相容，必要時增加不可變 PostHocAuditReceipt。

### A.2 模型接管 Promotion Gate（12 項）
以下括號為 v3.3.6 的已保存基準狀態，不是 v3.3.7 新實測結果：
1. FormulaIntegrity（REVIEW_REQUIRED）：Candidate-v1 FormulaDigest、Golden、same-SHA 原始公式完整性。
2. ProviderRights（BLOCKED）：當次 ACQUIRE／STORE／RESEARCH／REDISTRIBUTE 權利的適用性、Reviewer、Scope 及到期。
3. HistoricalPITDataset（BLOCKED）：當時可得之原始歷史資料、修訂、Universe、Calendar、Benchmark 及合法 Snapshot。
4. FullComponentCoverage（NOT_RUN）：六構面與 19 特徵真實研究的覆蓋／缺值、各 Fold 可用性。
5. RealBaseline（NOT_RUN）：同範圍下的 Radar／Swing／Candidate 真實基準證據。
6. WeightAndParameterStability（REVIEW_REQUIRED）：Train-only 校準、Boundary、Fold、Bootstrap、Regime、研究不確定性。
7. ValidTradeSamples（BLOCKED）：各 Fold、共同樣本的實際有效交易；原證據 11／20 => INSUFFICIENT_TRADES。
8. PortfolioAccountingAndCorporateActions（BLOCKED）：真實經濟事件、應收權益、交割、費稅、Cash/Position/P&L 守恆與真實 archive。
9. ChampionChallenger（SYNTHETIC_ONLY）：相同資料與執行條件下 Legacy／Candidate 真實公平比較。
10. IndependentOOS（NOT_RUN）：獨立選擇凍結、Holdout 單次使用、防重疊、正式 Real OOS 收據。
11. ShadowAndProductAcceptance（NOT_RUN）：獨立 Shadow、產品安全、訪客／管理員隔離與產品驗收。
12. IndependentPromotionApprovalAndRollback（BLOCKED）：獨立核准、回滾驗證、正式切換權限。

Promotion Gate 是產品治理層，不等於研究 Hard Gate 的同名碼。每一項保留 GateCode、Status、Reason、EvidenceDigest、VerifierVersion、ReviewedAt；不得由前端打勾改成 PASS。3.3.7 工程完成不代表全部 12 Gate PASS。未經獨立核准：CandidatePrimary=DENIED_NOT_PROMOTED，Phase5=LOCKED；Shadow/Product/Promotion 原則上由 3.4.0／Phase4X 審核。

## 附錄 B：原始研究期間與 Walk-forward 參數
來源：v3.3.6 Git `src/WorkJournal.Domain/Research/ModelWalkForward.cs` 的 `ModelResearchProtocol`，以及 v3.3.5 `docs/phase4w/WalkForwardProtocol-Phase4W.md`。

Protocol Version：WalkForward-252-63-20-v1（既有 4W 證據）。
Warmup：250 個交易 Session。
Train：252 個交易 Session。
Outer Validation：63 個交易 Session。
RollingStep：63 個交易 Session。
Horizon／OutcomeHorizon：20 個交易 Session。
Embargo：20 個交易 Session。
MinimumFolds：4。
IndependentOOS：126 個交易 Session。
InnerValidation：63 個交易 Session。
MinimumCrossSection：10 個標的／有效日期。
MinimumPairs：200 筆有效 Outcome 配對。
MinimumDates：20 個有效日期。

已完成的 Phase4W 合成研究：960 個 synthetic weekday sessions、12 個 synthetic instruments，四個 development folds、126-session independent holdout；該範例不是 RealApproved 研究證據。

形式最少歷史長度（目前 `Partition()` 的固定預設協定）：
250 Warmup + 252 Train + 20 Gap + 63 Validation + 3×63 RollingStep + 20 Final Gap + 126 OOS = 920 個不同且按日期遞增的交易 Session。
這是能形成四折分區和保留區間的形式下限，不代表至少 920 天就必然滿足每檔特徵 Lookback、合法 PIT 來源、label maturity、Benchmark、產業／公司行動覆蓋、完整評分或各 Fold 的交易樣本下限；缺少條件時仍為 INSUFFICIENT／NOT_RUN，不得自動縮短既有版本協定。

ModelWalkForward.Partition() 目前原始下限（需保留）：Warmup>=250、Train>=252、Validation>=63、RollingStep>=63、Horizon>=1、Embargo>=0、MinimumFolds>=4、IndependentOos>=126、InnerValidation>=20 且 InnerValidation+Embargo+Horizon < Train、MinimumCrossSection>=10、MinimumPairs>=200、MinimumDates>=20。
實際 4W 註冊值以既有 JSON/manifest 為準；不能把「程式最低可接受」誤解成「已註冊研究可事後降低」。

每 Fold 使用 InnerFit -> InnerValidation 研究/挑選；FinalFit 只以相應 Train 擬合；Outer Validation 做未參與擬合的評估；OOS 必須在獨立 Selection/Freeze/Reviewer/ExecutionConsent 完成前保持密封。對跨分區成熟的 LabelEnd 需 Purge，Embargo 不得縮減以取得較好結果。

TradeSamplePolicy（與研究 Protocol 分開；適用 Phase4W2 新合格研究入口）：ClosedPositionCycles-v1，MinimumClosedCycles 20、MinimumInstruments 5、MinimumCoverage 0.90；新版程式要強制政策下限，20/5/0.90 只代表政策合法，不代表實際研究已符合樣本要求。原已完成 11 cycles => INSUFFICIENT_TRADES，不得覆寫。

模型假設與限制（附錄亦必留）：
- Execution Fill：ConservativeDailyOpen-v1，Daily OHLCV Simulation Only；無盤中委託簿／佇列／實際券商成交證明。
- RiskBudget：DiagonalCovarianceApproximation；非 full covariance / cross-asset covariance optimization。
- 研究成果：IC/RankIC、Sharpe 等為描述性統計，不能僅憑合成結果或未校正多重搜尋的數字宣稱具備市場預測有效性。
- 沒有批准的真實資料：RealBaseline、RealCalibration、RealWeightResearch、RealPortfolio、RealOOS 均 NOT_RUN，CandidatePrimary=DENIED_NOT_PROMOTED，Phase5=LOCKED。

## 附錄 C：交付驗收與文件缺漏的顯性阻擋
Codex 不得再寫「詳見上一版清單」、「參考原文件」、「原 Gate 清單同前」、「原 Protocol 同前」來替代上述內容。本文件自包含所有必要交付物名稱、Gate、研究期間參數、4 個補強 P0 要求。完成前要對 42 個交付文件做逐項檢查；有意義的 blocked/NOT_RUN 證據可以交付，但不得假裝真實研究已執行。若驗收門檻或附錄資訊與 GitHub 現有版本化 Protocol 有差異，保留原已註冊規則並產出差異分析，不得悄悄改數值。

---

## 最後執行命令

Codex：以本檔所有章節及附錄為完整需求，**從 Sprint 0 Repository Audit 開始持續實際實作**。保留原始 3.3.6 Golden、不可變 OOS、已核准資料流程、20／5／0.90 下限與所有權限邊界。真實資料權利未核准時，停止相關取得與真實研究，但可繼續完成負向測試、API、UI、PIT 契約、樣本下限、Holdout 交集鎖、工程重播與文件交付。全部新完成狀態僅依真正執行證據決定；**不自行 merge/push/release/deploy

## Delivery authorization
The user explicitly authorized local implementation, Git upload and production deployment. No data acquisition, research grant, production ETL or model promotion is authorized by that release instruction.
