# 實際計分與快照

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

`src/WorkJournal.Application/Scoring/CandidateScoringExecutor.cs` 呼叫既有 V3CandidateCalculator，後者使用 FullEvidenceScoreCalculator；沒有複製或修改公式。透過 UnifiedStockScoringService 新 overload 對外供應內部運算路徑。

完整合成資料每檔計算 19 特徵、六構面、100 可用權重；缺少法人資料維持 80 可用權重及 null 總分，未正規化回 100。未定參數回 MODEL_DEFINITION_GAP；參數 checksum、公式、歷史 universe、calendar、snapshot 身分不合時拒絕。

`ScoringRunStore` 保存 input 與 snapshot，寫入新暫存資料夾後原子發布，既有 run ID 不可覆寫。Replay 從輸入重算並驗證 OutputDigest。RealApproved 重執行必須再提供經 Current 核准轉接器建立的來源；Synthetic 不能改標為 RealApproved。

本次合成執行：`artifacts/phase4u-execution-20261130174006`。報告使用每個 run 的 InputDigest、OutputDigest、基準 SHA 與工作樹摘要；以檔案 manifest 識別未提交本機內容。所有數值來自實際公式，不是固定回傳值。
