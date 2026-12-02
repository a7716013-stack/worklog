# API 變更與相容性

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

新增 Administrator 唯讀 `/api/v1/scoring/execution/{readiness,snapshots,research}`、`comparisons/{runId}`、`rankings/{runId}`。List 使用 PageQuery/PageDto；readiness 原路徑增加可選 runId/instrumentId 讀取實際已完成的 Shadow/Preview 分數，無參數時維持舊契約。

使用既有身份、ApiAuthorityAdmin、ReadPolicy、no-store 與 safe ProblemDetails。未知 run=404、錯誤參數=400、損壞存檔=503 DATA_NOT_READY。GET 無下載、研究重算、核准或寫入；實際檔案前後 hash 驗證未變。資料只包括明確 Synthetic 本機研究快照，不公開 raw bytes、private storage path、credentials 或其他使用者推薦資料。

OpenAPI 由實際 Controller/DTO 重生；既有相容性測試、754 項 API/SQL checks 包含 4U 實際 controller、分頁、完整19特徵、tamper、rate limit 與唯讀行為。詳 docs/api-v1.md。UI 只格式化 API 結果，未新增瀏覽器公式。
