# 3.3.7 — Phase 4W.2（2026-12-13）

Identity、Google Authentication 與 EF Core 套件更新至 10.0.16，修補 Identity 已公告漏洞；PKCS 同步至相容版本。最新 API 契約與登入隔離回歸共 924 項通過。

加入受控研究流程、獨立簽章與當次權利重驗、歷史 Universe／Benchmark／執行資料來源、12 項證據 Gate、樣本政策下限及跨程序單次 Holdout。開發、比較與 OOS 使用共用 V2 會計，保存不可變結果並驗證重播。六個唯讀 API 與研究中心資訊區揭露真實研究阻擋及模型限制。本機固定 5214，337 資料庫／Cookie 隔離，一般訪客正常行情。合成正向驗證不代表真實研究或模型升級；舊版原始證據保持不變。交付與實測收據見 docs/phase4w2。

# 3.3.6 — Phase 4W.1（2026-12-09）

新增唯讀歷史零交易診斷、權重／區塊抽樣穩定性、五種資金配置、保留持股再平衡、交割與應收款對帳、每日風險、重跑成本情境、七類公司行動合成驗證、既有 Legacy 計算器公平比較、四種資料權利與唯讀 Pilot 提案，以及十二項模型接管門檻。管理員唯讀 API 驅動九個新增研究區域，保留原八分頁與歷史證據。本機固定 5214，336 資料庫／Cookie 隔離。零交易及交易樣本不足不再視為有效研究；真實資料、OOS、模型升級與 Phase5 維持阻擋。完整驗證與限制見 docs/phase4w1。

# 3.3.5 — Phase 4W（2026-12-07）

新增模型權重搜尋、投資組合回測與成本會計、四折 Walk-forward、Train 參數擬合、多目標與 Pareto 評估、門檻及市場環境研究，以及凍結後單次 OOS 演練。管理員八頁籤工作台使用唯讀 API；運算位於 Domain/Application。保存 93 筆既有校準阻擋診斷，Candidate-v1 與正式 Legacy 規則維持原樣。本機固定 localhost:5214，335 資料庫與 Cookie 隔離，一般訪客正常顯示股票資訊。真實研究與 OOS 尚未執行、CandidatePrimary 未升級、Phase5 維持鎖定。實際證據與限制見 docs/phase4w。

# 3.3.3 — Phase 4U（2026-12-03）

新增共用 Candidate 計分、Swing/Radar 比較、排名與研究結果唯讀 API，以及管理員研究畫面。合成資料驗證涵蓋 19 特徵與六構面；正式網站保留既有登入及研究權限，本機合成資料與訪客入口不隨部署啟用。真實 Baseline/OOS 尚未執行，CandidatePrimary 未升級。部署改用 API 主程式並綁定同 SHA CI。實作及限制見 docs/phase4u。

# 3.3.2 — Phase 4T（2026-11-30，版號更正）

實作 v3.3.2 Phase 4T 規格：19 特徵資料需求、六構面研究投影、八項模型驗收、候選窗口過期重提、唯讀研究 API/工作台與 nullable Shadow 比較身分。Legacy 排序、Swing 七策略、Strategy/Paper 行為保持；專屬本機訪客資料庫與 cookie。無真實下載、研究、模型啟用或線上部署。詳 docs/phase4t。

# 3.2.7 — Phase 4R

首批候選 Pilot 改為 10 檔／3 個月／30 項唯一請求／最多 90 次嘗試，僅供審查、未核准、不得取得。新增權利判定與替代來源相容性、隔離環境和 Capture 驗收清單、三項就緒狀態與安全唯讀 API。補強獨立審查者大小寫比對。真實取得 0、Baseline/OOS NOT_RUN；僅本機與 Git，不部署網站。詳 docs/phase4r。

# 3.2.6 — Phase 4Q

TWSE 分項權利證據與精確 Pilot 審查草案；既有擷取流程新增隔離環境及每次執行授權綁定；管理頁新增歷史證據與七項 PIT 覆蓋率。真實取得仍 BLOCKED、正式排程 Disabled、Baseline NOT_RUN。詳 docs/phase4q。

# 3.2.5 — Phase 4P

受控取得模式、獨立權利與精確範圍核准、歷史市場 context、Feature/Outcome factory 與研究資料中心。沿用原 ETL／PIT／Authority；真實取得仍受外部核准阻擋，正式排程 Disabled、Baseline NOT_RUN。詳 docs/phase4p。

# 3.2.4 — Phase 4O

擴充provider分項權利、有限歷史pilot、向前PIT不可變擷取/版本歷程、品質隔離/跨來源比對及管理資料營運。實際新增真實資料0（scope/rights未核准），正式排程Disabled、研究NOT_RUN。詳docs/phase4o。

# 3.2.3 — Phase 4N（2026-11-17）

正式驗收工具、八項部署證據、43項歷史審查封包、Baseline readiness決策與管理營運頁。正式排程維持Disabled，真實研究NOT_RUN。詳docs/phase4n。

# 3.2.2 — Phase 4M（2026-11-14）

歷史證據審查工作台、獨立 reviewer 與撤銷稽核、ETL production readiness/備份還原、Trend 準備度與 operations API/UI。正式排程關閉、真實研究 NOT_RUN。詳 docs/phase4m。

## 3.2.2 — 2026-11-13

- 持久化排程、租約、取消、額度/斷路器與原批次恢復。
- 證據工作流程與唯讀監控 API；研究公式及核准邊界不變。
- 登出後立即拒絕舊 Cookie；正式排程維持關閉。

## 3.2.1 — 2026-11-12

- 共用 provider/ETL/quality/quarantine/lineage/replay，六個唯讀 API 與研究監控 UI。
- Swing/Paper feature policies、JSON 401/403、owner isolation、no-store 與登入失效提示。
- Pkcs 升至9.0.21；公式與歷史研究核准邊界不變，baseline NOT_RUN。

## 3.1.4 — 2026-11-07

- Phase 4J：歷史來源能力、取得計畫／紀錄與獨立構面 Dataset Build Report。
- 共用 Application 服務，API Phase D 四個唯讀資源及 readiness 相容擴充。
- 固定來源、SSRF/DNS 防護、大小／逾時／配額／重試限制與來源版本撤銷影響。
- Formula、Legacy、Paper Trading 不變；真實 baseline NOT_RUN，Phase5 LOCKED。

## 3.1.3 — 2026-11-06

- Phase 4I：官方來源適用性與 reviewer receipts、20 項 evidence requirement、七道 PIT/readiness 與明確 facts/observations/samples 計數。
- API Phase C 五個唯讀端點與 ResearchValidation 頁擴充。
- 受控 Trend 樣本檢查，不足時 INSUFFICIENT_SAMPLE/null 且不建立 baseline 紀錄。
- Candidate-v1 公式及權重不變；0 eligible/approved、baseline NOT_RUN、Phase5 LOCKED。

## 3.1.2 — 2026-11-06

- 20 項 scoped claims 重新取得官方來源並記錄 review；27 次取得嘗試、20 次成功，歷史發布／修訂證明仍不足。
- 共用 EvidenceValidationWorkflow 串接既有 authority、七道 PIT gates、組件核准、baseline、特徵診斷及假說收據。
- 新增 eligibility summary、run provenance、逐筆 PIT 與 dataset coverage 四個唯讀 API，以及研究驗證頁。
- 24 個歷史研究檔案移至 Domain/Application，保留 Candidate-v1、19 特徵、權重及 digest。
- 未以現在抓取時間代替 AvailableAt；無真實核准時維持 NOT_RUN／UNRESOLVED／NOT_PROMOTED／LOCKED。
- 詳見 [3.1.2 實作報告](docs/implementation-3.1.2.md)。

## 3.1.1 — 2026-11-05

- API 規劃與建置優先；Candidate-v1、研究計算與排行評分抽離至共用模組。
- Phase 4G 公式摘要／計算身分、Feature/Evidence/Full 診斷、治理契約與受控 CLI、正式研究 API。
- 市場分析採背景工作、重複請求合併、部分結果、進度與逾時處理；資料快取改為每鍵鎖。
- 保留模型與舊評分公式；真實歷史 authority 仍阻擋，baseline NOT_RUN、Phase5 LOCKED。
- 詳見 [3.1.1 實作報告](docs/implementation-3.1.1.md)。

## 3.1.0

正式 `/api/v1` 唯讀 API、OpenAPI 與 same-SHA CI；本機啟動 `Start-WorkJournal3100.ps1`（5202）。
實作：[docs/implementation-3.1.0.md](docs/implementation-3.1.0.md)，契約：[docs/api-v1.md](docs/api-v1.md)。
研究仍 20 raw / 0 eligible，V3Threshold UNRESOLVED、Phase5 LOCKED。

# 更新紀錄

## 3.0.11 — 2026-11-02（Phase 4F-2 證據處理與 Trend 核准）

- 新增證據取得 ledger、未找到證據紀錄、時間／修訂解析、逐筆觀測資格與覆蓋報告。
- 凍結 Trend 依賴、縮減範圍決策、核准憑證與首次里程碑；保留撤銷與歷史重播。
- 新增同 SHA authority-resolution CI，驗證隔離模擬核准及 baseline 成功／拒絕路徑；既有公式不變。
- 真實流程已執行：20 筆 raw、0 筆合格觀測、0 個核准資料集；依 State A 停止，真實研究未執行。
- 本版未建立獨立 HTTP API。詳見 [實作報告](docs/implementation-3.0.11.md)。


## 3.0.10 — 2026-11-01（Phase 4F-1 分項資料集關卡）

- 新增依賴清單、交易日曆／歷史識別、逐筆價量 lineage、availability／revision／price-basis 核准與不可覆寫重播。
- 新增明確 component CLI、失敗封存、Code SHA baseline identity；supersede 必須有已核准替代案件。
- 53 項 component、120 項 closure 檢查通過，新增同 SHA CI。Legacy／Candidate 公式不變。
- 20 筆真實資料完成來源追溯，但缺少歷史權威證據，核准命令拒絕；尚無真實 approved dataset 或 baseline。
- 詳見 [實作報告](docs/implementation-3.0.10.md)。


## 3.0.9 — 2026-11-01（Phase 4F 逐項證據結案）

- 新增六類 AuthorityClosureCase、逐項主張支持程度、不可覆寫修訂與分項研究入口。
- baseline 執行前重新驗證結案版本；無關 Institutional authority supersede 不再阻擋 Trend。
- 新增 118 項 closure 檢查及同 SHA CI；既有真實資料契約 42 項通過。
- 六份官方回應完成審查，案件均部分支持；真實資料集與 baseline 里程碑仍未達成。
- 原始 Phase 4F 文件第 8 節中斷，未提供要求不宣稱完成。詳見 [實作報告](docs/implementation-3.0.9.md)。


## 3.0.8 — 2026-10-31（Phase 4E 證據擷取與分項核准工具）

- 新增受控官方證據擷取、原始位元組封存、不可覆寫 manifest、摘要重播與具明確範圍的審核回條。
- 新增五領域獨立狀態、保守可得時間規則、歷史股票池覆蓋率、分項／完整資料集核准及鎖定 Candidate-v1 的基準研究入口。
- 新增離線 v3-real-data-contract CI，保留既有公式、權重與正式評分。
- 實際擷取兩次，封存六份官方查詢頁；一筆失效網址回應保留。審核未能證明歷史公布時間、修訂及完整歷史範圍，核准資料集仍為 0；未執行真實 baseline／IC／RankIC／quantile／ablation／OOS。
- **Phase 4E 尚未達成退出條件**；本版交付工具與實際擷取／阻擋證據。詳見 [實作報告](docs/implementation-3.0.8.md)。

## 3.0.7 — 2026-10-30（Phase 4D 歷史資料授權）

- 新增六狀態資料授權、五類可得時間證據、逐筆來源／政策綁定及明確資料集 review。
- 新增不可覆寫審核歷史與證據封存，阻擋未核准／已取代來源進入新真實研究，保留舊封存重播。
- 新增 58 項授權檢查與 v3-authority CI；既有計算器及數學公式保留。
- 真實 21 筆樣本仍為 BLOCKED_BY_AUTHORITY_OR_DATA；未執行真實 baseline／IC／OOS，未自動 promotion。詳見 [實作報告](docs/implementation-3.0.7.md)。

## 3.0.6 — 2026-10-30（Phase 4B 歷史資料與驗證邊界）

- 新增官方歷史來源封存、凍結 availability policy、歷史身分／股票池／基準／修訂 PIT 篩選。
- 新增不可覆寫資料集、重播、研究轉接、候選登錄及完整證據狀態／統計報告。
- 新增 45 項資料集檢查及相同 SHA 的 v3-pit-dataset CI；既有 Candidate、Research 數學及 Legacy 公式保留。
- 官方真實樣本已擷取；歷史公布時間／修訂、股票池及基準證明仍缺，真實 baseline／OOS／promotion 阻擋。詳見 [實作報告](docs/implementation-3.0.6.md)。

## 3.0.5 — 2026-10-30（Phase 4 研究基礎設施）

- 新增 ResearchRun、獨立 future outcomes、每日 IC／RankIC、分位數、分布、相關性與消融研究。
- 新增 chronological／walk-forward protocol、purge／embargo、OOS 選擇鎖定、JSON 持久化與完整重播。
- 保留既有 Candidate／Legacy；新增 v3-research CI，不自動 promotion 或進入交易。
- 真實 PIT 歷史資料與研究仍不足，詳見 [實作報告](docs/implementation-3.0.5.md)及 [缺口報告](docs/phase4-gap-3.0.5.json)。

## 3.0.4 — 2026-10-29（Candidate 實作）

- 依 Evidence Model Definition v1 新增六項候選計算器、共用正規化、參數契約與特徵定義。
- 加入歷史股票池／基準／發布時間檢查、確定性重播、研究追蹤與離線 CLI。
- 未指定的參數維持缺口；候選模型尚未通過 Research／OOS，不取代既有評分。
- 依使用者後續上版指示進行 GitHub CI 與部署；Candidate 狀態及研究缺口保留。詳見 [實作報告](docs/implementation-3.0.4.md)。

## 3.0.3 — 2026-10-29（Phase 3 部分實作）

- 新增 FullEvidence100 固定加總、結果契約、缺值處理及唯讀 PIT 準備服務。
- 六項正規化保持 UNRESOLVED；Phase 3 為部分實作，沒有正式 score persistence。
- 64 項新測試通過；既有評分與 Golden 值不變。
- 詳見 [實作報告](docs/implementation-3.0.3.md)。

## 2.0.2 - 2026-10-28

- Add V2 identity, immutable snapshots, provenance, historical universe/benchmark, versioned parameters and decision traces.
- Enforce explicit PIT cutoff and preserve all Legacy Golden behavior.
- Add 45 foundation checks, additive migrations and same-SHA CI coverage.
- See [implementation report](docs/implementation-2.0.2.md).

## 2.0.1 — 2026-10-28

- Phase 1：增加 LegacyRadar100 精確分項／94 分樣本與 LegacySwing100 精確分項／60 分樣本。
- 使用真正的 SwingBacktester 與獨立計分替身驗證 LegacySwing75 的 74／75 邊界，不修改 production calculator。
- SQL executable checks 支援 WORKJOURNAL_TEST_SQL 連線設定，仍強制每次 GUID 資料庫；清除前核對名稱與實際連線目標。
- 新增 build、legacy-fast、legacy-sql 與同 SHA 的 legacy-golden-master CI 關卡；瀏覽器測試與外部 probe 不納入關卡。
- 不切換 FullEvidence100，不指定 V2 門檻；沒有資料庫結構變更。
- 本機與同 SHA 的 GitHub CI 全部通過；[實作報告](docs/implementation-2.0.1.md)與 [CI 證據](docs/legacy-golden-master-2.0.1.json)納入專案版本控制。

## 1.5.3 — 2026-10-24

- 新增獨立 MarketData 資料層，整合 TWSE、TPEx 官方行情及法人資料，以 FinMind 為備援與完整歷史來源。
- 波段、Radar 與策略資料查詢共用持久快取；月份與全市場每日報表重用，合併並行請求，保存查詢預算與額度冷卻狀態。
- 波段畫面顯示實際來源，區分資料異常與額度問題；上櫃月報不將取整張數當成精確股數，近期量價由日報補齊，缺漏資料不產生完整回測績效。
- 本機開發環境停用自動掃描以便驗證；線上維持原排程設定，啟用資料層與全站預算保護。正式快取置於網站發佈目錄外，不隨套件覆蓋。
- 加入跨程序檔案鎖保護重啟交接；發佈排除本機快取與開發設定。無資料庫 Migration。
- 自動排程使用背景預算，為互動查詢保留官方 80 次、FinMind 50 次，避免啟動後掃描耗盡所有可用查詢。
- 新增資料來源／快取／冷卻測試；既有 FinMind、技術指標、ETF 與波段測試通過。

## 1.5.2 — 2026-10-15

- 同版更新：虛擬投資組合新增「即時更新」按鈕，手動略過行情快取，提供載入狀態與失敗提示；不執行委託。新增手動刷新測試及按鈕瀏覽器驗證通過。

- 虛擬投資組合於台股開盤期間每 15 秒查詢證交所 MIS 最近成交資訊，更新持倉市值、未實現損益及總資產。
- 支援上市／上櫃批次報價、來源快取、報價時間與延遲提示；無今日成交或來源不可用時標示日行情參考，不用買賣掛價冒充成交價。
- 僅更新估值，虛擬委託仍使用已完成日行情，既有成交、現金及日資產曲線規則不變。
- 8 項盤中檢查、59 項虛擬交易回歸及手機瀏覽器更新測試通過；無資料庫 Migration。

## 1.5.1 — 2026-10-14

- 2026-10-15 同版更新：進入虛擬交易頁面重新查詢持股最新已完成日行情，更新估值；返回快取頁面時重新載入。報價失敗顯示估值不完整，保留帳務；59 項虛擬交易檢查通過。

- 新增策略研究中心，整合 Radar Benchmark、趨勢突破、法人動能、量價突破及波段候選。
- 共用上市／上櫃普通股 Universe、版本化掃描設定、批次續跑與資料不足狀態。
- 保存每日訊號與不可變快照，以 Episode 去重，提供訊號收盤／次日開盤雙基準績效及 MFE／MAE。
- 整合策略、個股研究與虛擬單來源，自選清單放入虛擬投資組合側欄。
- 新策略 41 項檢查、七組既有回歸及手機／桌面瀏覽器驗證通過。
- 全市場資料準備受 API 預算與主機運行時間限制；事件覆蓋與未成熟績效不補假值。詳見 [1.5.1 實作說明](docs/strategy-center-151.md)。

## 1.4.2 — 2026-10-12

- 同版更新：首頁右側新增道瓊、S&P 500、費半、那斯達克綜合、羅素2000、日經225、香港恆生；報價時間、漲跌幅、5分鐘更新及手機版排列。

- 首頁及股票分析新增今日市場：加權／櫃買指數、漲跌家數、一般股票成交金額、上市／上櫃範圍。
- 市場熱度列出四項權重與資料覆蓋；產業漲跌採有效一般股票等權平均，展開可進入個股。
- 虛擬交易整理為「我的虛擬投資組合」，包含總資產、完整交易績效與 Cash／Position／Order／Trade／P/L 五分頁。
- 新增依帳號與重設批次隔離的每日資產曲線、區間切換及最大回撤；不回填未觀測歷史。
- 新增 MarketPulseDays、PortfolioDailyValues 資料表；保留既有交易、個股 Radar 與同步規則。
- 虛擬帳戶預設起始資金調整為30,000,000元；升級時只同步尚無成交、持倉與歷史資產紀錄的個人帳戶，保留委託。
- 本版發布至 GitHub 與既有正式網站。詳見 [1.4.2 說明](docs/releases/1.4.2.md)。

## 1.4.1 — 2026-10-12

- 股票代號／名稱搜尋整合為個股研究頁；上市、上櫃及 ETF 共用入口。
- 總覽依價格、量能、法人、基本面、Radar、事件及趨勢七個問題排列；另有 K 線、技術、籌碼、基本面、事件、策略、績效分頁。
- 原生 SVG 股價／K 線＋成交量，MA5／20／60、20 日均量、1／3／6／12 月區間與點選／鍵盤日期檢視。
- 自選與波段獨立：新增 StockFavoriteItems；migration 複製原波段名單，原名單保留。自選最多 100 檔，波段維持 20 檔。
- 個股、波段、虛擬交易、雷達及績效頁保留互通；個人狀態、追蹤及交易資料依登入者隔離。
- 詳見 [1.4.1 說明](docs/releases/1.4.1.md)。本版發布至 GitHub 與既有正式網站。

## 1.3.2 — 2026-10-08

- 虛擬交易持倉、委託與波段分析清單可加入個人績效模型驗證；沿用雷達 V1 快照與追蹤機制。
- 虛擬交易、績效模型標的、推薦追蹤與快照新增「加入波段分析」，依登入帳號儲存並維持 20 檔上限、重複去重。
- 績效模型列出符合目前篩選條件的不重複標的。
- 無資料庫 migration；既有計分、成交與行事曆同步不變。

## 1.3.1 — 2026-10-08

- 新增工作＋投資首頁：今日摘要、行程、Radar TOP 5、產業分布及個人投資入口。
- Bootstrap 三組導覽、股票代號搜尋、帳戶選單與桌面／平板／手機版樣式。
- 市場與行程獨立載入，沿用既有市場快取及推薦快照；個人摘要隔離、錯誤降級、Razor 編碼。
- HomeDashboardChecks 58 項與首頁瀏覽器檢查通過；既有登入、行事曆、交易、雷達、ETF、CRUD 回歸通過。
- 版本 1.3.1；核心計算、成交、同步、CRUD 與資料庫 schema 不變。詳見 [1.3.1 說明](docs/releases/1.3.1.md)。

## 1.2.4 — 2026-10-07

- 新增每日前 10 名不可改寫推薦快照與個人績效追蹤；交易日 13:30 起確認當日兩市場收盤資料，未齊備時延後重試。
- 計算有效交易日 1／3／5／10／20D 報酬、MFE／MAE；分開顯示推薦日收盤、發布後次日開盤與個人加入後次日開盤績效。
- 新增推薦歷史 SQL 篩選／分頁、績效統計、分數分桶、六因子與法人趨勢驗證；未成熟資料維持空值，小樣本顯示警示。
- 保存產業、外資／投信連續買賣及事件研究資訊；新增上市注意／處置來源與產業篩選，原 V1 評分公式不變。
- 從推薦表單建立虛擬單可保存來源關聯與比較既有已實現損益；重設虛擬帳戶保留推薦歷史，不自動下單。
- 新增六張雷達資料表；既有 PaperTradingService、成交計算及交易資料表欄位不變。詳見 [1.2.4 說明](docs/releases/1.2.4.md)。

## 1.2.3 — 2026-10-06

- 新增市場熱門排行，納入上市、上櫃與 ETF；提供當日最大漲幅、最大跌幅、最大交易量各前 20 名。
- 獨立提供候選池的 5／20 日均量、量比、量增及異常放量篩選，計算不包含當日。
- 今日推薦追蹤使用六項 100 分權重（20／20／20／15／10／15），展開可查得分原因；資料不足不偽造完整總分。
- 整合官方重大資訊、既有個股分析、帳號自選與虛擬單表單；不自動下單，不新增資料庫 Migration。
- 整批行情與候選歷史快取、有限併發、交易日隔離、個別來源失敗降級及行動版介面。

## 1.2.2 — 2026-10-04

- 股票追蹤清單改存 SQL Server，依登入帳號隔離；同一帳號換裝置可查看相同清單。
- 虛擬交易的資金、委託、成交與持倉依登入帳號儲存；取消、成交檢查與重設僅影響自己的帳戶。
- 新增個人資料授權、CSRF 保護、每帳號交易鎖與追蹤上限檢查。
- 保留舊共用虛擬交易資料而不自動指派擁有者；瀏覽器舊追蹤清單可手動匯入目前登入帳號。
- 新增 AddPersonalStockData Migration 與跨帳號資料隔離測試。

## 1.2.1 — 2026-10-04

- 新增按鈕觸發的工作日誌與 Google 主要行事曆雙向同步，包含新增、修改與刪除。
- 保存事件對應與上次同步內容；以固定事件 ID 防止重試重複新增，ETag 與 rowversion 保護並行更新。
- 雙邊衝突可選擇保留本機或 Google 版本，工時、專案、進度等欄位留在 Worklog。
- 新增 AddCalendarBidirectionalSync Migration，保留既有資料；月曆避免重複顯示已配對事件。
- 跨日、重複及不符合單日日誌格式的 Google 事件保留顯示但略過轉換；同步不在背景即時執行。
- 102 項模擬 Google／SQL 整合檢查及桌面、手機瀏覽器測試通過；真實帳號同步由使用者驗收。

## 1.1.7 — 2026-10-02

- 加入 Identity、獨立 Google 登入與 Calendar offline consent、伺服器加密 Token 與自動更新。
- 日誌依登入者隔離；舊資料保留未指派，新增保留資料的 AddIdentityAndGoogleCalendar Migration。
- 現有月曆合併本地日誌與 Google Primary 事件，支援事件 CRUD、全天／跨日與非阻斷錯誤處理。
- 補齊 OAuth、跨帳號存取、Token、安全 Migration 及瀏覽器測試與 Google Cloud 設定文件。
- 修正 Google v3 userinfo 的 email_verified / sub 欄位對應，避免誤判已驗證帳號。
- 保留股票／ETF／波段／模擬交易業務邏輯；Google 真實帳號授權仍須由使用者完成。

## 1.1.6 — 2026-09-23

- 新增 SQL Server 虛擬交易帳戶、委託、成交與持倉；初始資金預設 100 萬元。
- 支援以最新收盤價模擬的市價單、等待後續交易日日行情的限價單、取消委託及二次確認重設。
- 顯示含費用平均成本、已實現／未實現損益、現金、總資產與完整交易紀錄；行情失敗保留帳務並標示估值不完整。
- SQL 交易鎖與表單請求識別碼防止重複成交、超扣現金及超賣；所有修改操作保留 CSRF 保護。
- 個股與波段分析新增帶股票代號的虛擬單入口；保留上方工作日誌／股票分析兩個直接切換按鈕。
- 新增 AddPaperTrading Migration、SQL 整合測試及 Playwright 瀏覽器測試；不改動既有日誌資料表與波段評分／回測。


## 1.1.5 — 2026-09-16

- 股票分析新增個股／波段介面切換。
- 新增代號／名稱搜尋、明確加入與移除追蹤、瀏覽器儲存及追蹤清單評分排序。
- 波段雷達整合均線、RSI、MACD、量價、外資與投信資料，統一為 100 分制並列出風險扣分。
- 新增近 90 交易日 K 線、均線、RSI、MACD、成交量圖表及策略條件明細。
- 新增近 5 年策略模擬：次日開盤成交、交易成本、勝率、平均報酬及每日資產最大回撤；無還原價格的明顯跳動停止回測。
- 缺少資料不補零；本版無資料庫結構變更，追蹤清單保存在目前瀏覽器。


## 1.1.4 — 2026-09-15

- 依商品分類切換個股基本面與 ETF 專用分析。
- ETF 新增淨值、同日折溢價、基金規模與配息／配股紀錄。
- 串接富邦官方持股明細，其他發行商未支援時明確提示。
- 標示資料日期、處理配息修訂與部分來源失效。
- 通過 006208、0050、2330 切換、資料解析及手機版測試；無資料庫結構變更。

## 1.1.3 — 2026-09-15

- 接入本益比、股價淨值比、殖利率、月營收及營收年增／月增率。
- 新增 MA5/20/60、Wilder RSI14、MACD(12,26,9)、訊號線與柱狀值。
- 分析隨股票搜尋更新，標示資料日期、期間與計算方式。
- 處理 ETF 不適用、資料不足及部分 API 失敗；本版無資料庫結構變更。
- 通過公式、資料映射、股票切換與手機版面測試。

## 1.1.2 — 2026-09-15

- 串接 FinMind 台股基本資料與最新可用日行情。
- 帶入名稱、收盤價、漲跌幅、開高低價、成交量及交易日期。
- 新增行情快取、台股代號驗證及 API 失敗處理。
- 支援伺服器端選填 FinMind Token，未將憑證寫入程式碼。
- 通過行情映射、快取、API 錯誤及實際台股／ETF 資料測試；本版無資料庫結構變更。

## 1.1.1 — 2026-09-15

- 共用導覽列新增「網站切換」選單，可切換工作日誌與股票分析。
- 新增股票分析 MVC 架構、股票代號搜尋及輸入驗證。
- 行情、基本分析與技術分析使用空白占位資料，尚未串接外部 API。
- 支援桌面、手機與鍵盤操作，保留既有日誌 CRUD 與月曆功能。
- 本版沒有新增資料庫結構；部署前需具備 1.0.2 的月曆 Migration。

## 1.0.2 — 2026-09-14

- 日誌增加同一天的開始時間、結束時間與六種顏色選項。
- 總覽底部增加月曆，顯示當月全部符合篩選條件的日誌，支援切換月份及點擊查看。
- 新增起訖時間驗證；舊紀錄保留並顯示未設定時間。
- 新增資料庫 Migration 與月曆整合測試。

升級既有資料庫時，先執行 `dotnet ef database update --project src/WorkJournal.Web`，再啟動新版網站。
本次版本提交不會自動更新 Azure 網站或雲端資料庫。

驗證：Release 編譯、CRUD 整合測試、月曆月份／顏色／時間驗證及 Edge 手機版面測試通過。
