# 3.3.3 本機訪客行情修正

訪客登入原先同時強制使用 LocalGuestFixtures、GuestRanking、GuestTracking，並以 GuestNetworkFilter 阻擋行情連線，導致真實股票被合成名稱與報價取代。

一般本機訪客現在使用既有行情服務及持久快取。只有已驗證的本機訪客環境，且明確設定 LocalGuest:SyntheticMarketData=true 時，才使用合成行情及禁止外部連線。一般模式遇到來源失敗時，沿用缺值／錯誤處理，不退回假資料。獨立資料庫、Cookie、loopback、Development、CSRF、管理員授權與停用背景排程的限制保留。

日常入口仍為 Start-WorkJournal.ps1 與 http://localhost:5214；新版套件位於 artifacts/preview333-guest-live。需要重跑原本合成行情瀏覽器測試時，以 Start-WorkJournal3330.ps1 -SyntheticMarketData 啟動；測試完成後恢復日常入口。研究預覽資料仍明確標示 Synthetic，沒有開啟真實研究或模型升級。

API 影響：無新增端點、DTO 或 OpenAPI 變更。既有股票搜尋、股票明細、排名與追蹤呼叫共用行情服務；本次修正服務註冊與來源選擇，不變更公式或在畫面新增運算。/api/v1 研究端點維持原授權。

驗證：FinMindChecks 通過，新增一般訪客與正常使用者名稱／報價一致、來源失敗不回退合成資料、明確合成模式不連線，以及未驗證環境不能啟用合成來源的測試。實際瀏覽器訪客登入驗證台積電與聯發科名稱、台積電行情明細、無錯誤合成標示、HttpOnly 隔離 Cookie、CSRF 及管理員研究拒絕存取；證據在 artifacts/guest-live-browser.json 與 guest-live-stock.png。API/SQL 結果見 artifacts/guest-api-checks.log。

本次為本機修正，尚未建立新 Git 提交或部署正式網站。套件標示的提交碼為 3.3.3 基底，修正尚屬本機工作目錄變更；不將先前 CI 證據當作本次變更的 CI。
