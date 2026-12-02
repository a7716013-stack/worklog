# Phase 4U 架構與來源稽核

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

已閱讀原始規格，保留 R/S/T 堆疊；未 reset、覆寫既有工作或合併 PR。GitHub 唯讀核對 PR #27 仍為 open、unmerged，head `69eb9ae978282ba543b481bbeb704052011058a1`，較規格列出的 aaf1f9b 多出固定 5214 啟動入口修正。詳細遠端狀態見 engineering 報告。

本機 git 執行檔不在 PATH，無法聲稱已完成 `git status`／`git log`；直接讀取 `.git/HEAD` 與 refs，為舊 main `8a57a763370c2f2447e5373f3bc6f8265ada8505`。採逐檔雜湊、基準遠端 tree 和本機來源 manifest 記錄；沒有重設或假造本機 commit。未建立分支、推送、Release 或部署。

| 稽核模組 | 結果 |
| --- | --- |
| UnifiedStockScoringService | 新增合格資料 overload；原 Legacy 呼叫與規則保留 |
| VersionedScore / ShadowComparisonRow / DecisionModelMetadata | 重用既有型別與 nullable／相容性語意 |
| CandidateFeatureCatalog / V3CandidateCalculator / FullEvidenceScoreCalculator | 公式未修改；19 項與六構面由既有引擎計算 |
| CandidateGovernance | 未修改／未啟用升級 |
| ComponentDatasetStore / ComponentDatasetGate | 重用 Current/Replay；核准撤銷或證據改變阻擋新執行 |
| HistoricalDatasetBuilder | 合成資料與核准資料均經相同歷史建置器 |
| PilotFeatureOutcomeFactory / ResearchOutcomeCalculator / ResearchEngine / ResearchStore | 重用 Feature/Outcome 分離、樣本資格、分割、purge、研究及不可覆寫存檔；新增唯讀完整性檢查 |
| RealAcquisitionWorker / ForwardCaptureStore | 盤點權限與一次性取得邊界；未呼叫取得方法 |
| MarketRadarRecommendationService | 70 分／Top10／每日批次／owner／舊快照未改寫；另列研究快照 |
| SwingCalculator / SwingBacktester | 75 分／七策略／風險與執行規則保留 |
| ModelAcceptanceProjection | 保留 Phase4T 歷史投影；新增實際執行查詢避免改寫歷史證據 |
| LocalGuestHost | 新增精確 333 資料庫與 Cookie、明確啟用的本機研究訪客入口 |

新增公式呼叫與排名在 Application/Scoring，既有公式仍在 Domain；新 API Controller 僅驗證與委派讀取。Web 新增呈現與隔離登入，不放計分公式。Api 對 Web hosting/persistence 的既有過渡依賴、MarketRadarRecommendationService 的資料庫保存與 provider 協調仍存在，未宣稱完全移出 Web。
