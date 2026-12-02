# 研究實際執行

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

本次執行與重播既有 ResearchStore／ResearchEngine；HistoricalDatasetBuilder 產生 57 個 PIT 快照，12 個永久識別，共 205 個明確的合成交易時段。每個 Train／Validation 分割 27 日，horizon=3，embargo=3，purge 跨界標籤；有效研究觀測 648，各分割 288 outcome pairs、24 可用日期、12 個標的，通過 TrendSample-v1。

PilotFeatureOutcomeFactory.Build 進行獨立 Feature/Outcome 與樣本資格計算；其 synthetic provenance digest 不是核准收據。ResearchEngine 另計算 IC、Rank IC、五分位、分布、穩定性、構面與特徵 correlation。Outcome 擾動不影響 feature trace 的測試已通過。保存並重播 request/report/metrics/observations/quantiles/correlations/manifest，GET 只驗證讀取，不再執行引擎。

資料與參數僅為合成測試，未校準或推薦成正式參數。研究輸出狀態 Completed，PromotionStatus 仍 RESEARCH_INSUFFICIENT。真實 Trend 路徑保留 PilotFeatureOutcomeFactory.Prepare → 現有 ComponentDatasetStore.Baseline／RealBaselineStore；需現行核准、範圍內來源權限及另外的 baseline 執行授權，這次未呼叫。OOS 仍須既有 frozen SelectionReceipt；不得用 OOS 回選。本次真實 Baseline、OOS 均 NOT_RUN。

可重現命令：`python scripts/prepare-phase4u.py`，再執行 `python scripts/verify-phase4u.py Core`。每次使用新的隔離資料夾，成功後更新本機讀取指標；不覆寫歷史 runs。
