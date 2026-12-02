# Phase 4U 實作程度

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

| 規格範圍 | 本次狀態 | 證據／限制 |
| --- | --- | --- |
| 來源與架構稽核 | 完成 | Audit；Git CLI 缺少以直接 refs 與逐檔摘要補充，未聲稱 git status 成功 |
| Candidate-v1 公式 | 完成合成驗證 | 既有 107 golden checks；本次 19 特徵實算 |
| 舊資料／來源盤點 | 完成 metadata 與既有證據盤點 | 未讀取正式 DB／私有 owner rows；來源權限仍未知 |
| 合格資料 Adapter | 已實作 | Current、完整身分、歷史 builder、獨立來源權限與過期／撤銷；沒有可執行真實六構面資料集 |
| Candidate 執行 | 完成 | 完整／缺漏／future／參數／公式／未核准拒絕合成測試 |
| Shadow／Preview | 完成合成路徑 | 同 input scope 的 Swing 和 Radar 比較；未升級 Primary |
| Ranking | 完成 | 共同可比較交集、同分穩定序、Top10、Spearman、缺漏與分布、重播 |
| 推薦追蹤與波段 | 完成受控合成預覽 | 在頁面另列永久識別的合成研究股票池；不冒充使用者真實追蹤標的。既有 recommendation 快照維持 Legacy 決策與相容 metadata |
| 研究執行 | 完成合成執行 | 648 觀測、Train/Validation、TrendSample-v1、IC、RankIC、quantile、stability、correlation、重播 |
| 真實 Baseline／OOS | 外部條件阻擋／NOT_RUN | 需合格核准資料、校準、獨立權限與個別執行同意；既有受控 Baseline 路徑仍保留 |
| API／持久化 | 完成 | 唯讀 admin API、分頁、safe errors、no-store、limiter；不可覆寫計分與研究存檔，無 EF migration |
| 本機 3.3.3 | 完成隔離驗證 | 固定 5214／333 DB／333 cookie；實際瀏覽器登入與預覽 |
| Git／正式網站 | 本次未執行 | 依規格需另行授權；沒有推送、部署或正式資料遷移 |

真實六構面核准成功後仍須用該真實 archive 執行 Adapter 正向驗收；目前不得將合成路徑及模擬權限測試標示為真實核准成功。
