# Phase 4U 本機交付

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

已在本機完成 3.3.3 的合成資料實算、Shadow/Preview 比較、Radar/Swing 各自共同股票池排名、Feature/Outcome 研究、不可覆寫快照、API 與頁面整合。基準與未提交工作樹分開記錄，未上傳 Git，未部署正式網站。

開啟 http://localhost:5214/Account/Login，選「開啟本機合成研究預覽」，再按「讀取已完成的合成運算」。普通訪客入口仍保持原權限。日常啟動用根目錄 Start-WorkJournal.ps1。

驗證：核心 52、API/SQL 754、Identity 127、Candidate golden 107、前版瀏覽器 35、本次真實 HTTP 瀏覽器 27；另外保留並重跑 17 個既有回歸專案。詳細執行時間與 log receipts 見 RegressionReport。

本機工程完成不代表真實研究完成。尚無真實六構面核准資料、現行來源權限、正式校準與獨立 baseline 同意；真實 Baseline/OOS NOT_RUN，CandidatePrimary DENIED_NOT_PROMOTED，Phase5 LOCKED。Git 推送、分支、Release、正式部署仍未執行。

主要修改為 Application/Scoring（Adapter、Executor、Store、Fixture）、ResearchStore 唯讀完整性方法、Api execution reader/controller 與 readiness 選取、Web 本機研究登入／三頁預覽、啟動器、測試與 OpenAPI。完整逐檔清單、雜湊、未完成外部條件與回退方式均在此目錄。
