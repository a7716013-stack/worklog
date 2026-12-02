# 本機回退

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

停止目前 5214 的已確認 WorkJournal 333 預覽程序後，執行 Start-WorkJournal3320.ps1 即可在相同網址回到先前本機 332 版本。333、332 資料庫與 Cookie 分離；不要搬移舊資料或刪除不可覆寫研究證據。可把穩定入口的代理檔名改回 332，但不需重設整個工作樹。

關閉 Scoring:ResearchEnabled 或 LocalGuest:ResearchPreview 即不提供研究快照與本機研究登入。既有普通訪客、Legacy 推薦、波段與 Paper/Strategy 不依賴新研究服務。沒有新 EF migration，也沒有正式部署，因此沒有正式網站回退動作。
