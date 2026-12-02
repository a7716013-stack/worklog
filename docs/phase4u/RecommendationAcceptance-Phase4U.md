# 推薦追蹤驗收

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

推薦追蹤頁增加 Administrator 合成研究預覽，使用 LegacyRadar-v1 與 Candidate-v1 的實際共同 PIT 資料；合成營收／事件另有 AvailableAt 與日期綁定，保存於計分 input。缺營收／事件時不補值、不假造完整 Legacy 分數。所有標的以合成永久 ID 呈現，不能對應或冒充真實追蹤清單。

畫面經唯讀 API 顯示 Legacy/Candidate 分數、六構面、19 特徵、available weight、資料/PIT/特徵覆蓋、差分、雙排名／排名差、model version、research status 與缺漏原因。保存研究快照可重播，未回寫 recommendation 歷史快照。

MarketRadarRecommendationService 原本 >=70、Top10、每日批次不覆寫、owner isolation 及既有 metadata 保存未改變。MarketRadarTrackingChecks 與 35 項前版瀏覽器流程重跑，新增真實 HTTP 瀏覽器驗證實際研究面板。正式 CandidatePrimary 不啟用。
