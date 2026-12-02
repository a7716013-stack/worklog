# 合格資料轉接器

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

`ApprovedDatasetAdapter.Adapt` 接收六個現有構面核准 ID、完整 CandidateIdentity、FormulaDigest 與明確參數；不接收「approved=true」開關，也不會建立任何授權。使用 ComponentDatasetStore.Current/Replay 重新驗證原始封存、核准摘要、目前 authority 與撤銷狀態。

逐一重用 HistoricalDatasetBuilder，核對 receipt 的 DatasetSnapshotId/DatasetDigest，再比對完整 snapshot identity（永久股票識別在執行時、交易日、cutoff、Universe、Benchmark、VersionSet、ParameterSet、checksum、price basis）。六構面必須指向同一重建內容，不混合互不相容股票池。歷史 calendar、availability、revision 由原本 builder/gate 驗證，不用現今股票池回填，不以 RetrievedAt 冒充 PublishedAt。

來源權限重用 CapturePlan/CapturePermission/PilotTrust：逐來源／資料類別／instrument／日期綁定 ACQUIRE、STORE、RESEARCH 與獨立 reviewer、trusted digest、expiry、revocation。若屬 Pilot，額外呼叫 PilotScopeRules.Require，不能突破既有 price-only Pilot 範圍。已核准 Benchmark archive 的離線研究權限不代表新增下載 endpoint；未改 acquisition allowlist。REDISTRIBUTE 未默認授予，API 不輸出 raw archive。

回傳 ScoringDataset 的每次 Execute 都重新執行 Current 與權限檢查。Synthetic 是獨立且永久標示的入口。已測試拒絕未核准、公式不合、權限缺少／過期／撤銷／自審／範圍擴張；既有 authority/component suites 覆蓋撤銷、封存與正向模擬資料。未取得真實六構面 archive，因此未聲稱真實 Adapter 正向驗收完成。
