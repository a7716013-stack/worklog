# 波段分析驗收

版本 3.3.3 · Phase 4U · 2026-11-30T09:51:59.058512+00:00

基準 SHA `69eb9ae978282ba543b481bbeb704052011058a1`；本機未提交來源摘要 `cc4ee4ff4f5c16fed56bc62c682b7324961135ed2e92aba12dc8fc8c815cfbca`。SHA 僅代表基準，並非本次修改的 Git commit。

波段頁提供 Administrator 合成研究預覽；LegacySwing75-v1 與 Candidate-v1 使用同一 cutoff/calendar/universe 的價格與法人資料，透過既有 SwingCalculator 計算，沒有把 75 門檻套用 Candidate。研究比較保存獨立不可覆寫 run。

原本一般訪客 Swing API、七策略、>=75 門檻、SwingBacktester、next-open fill、fees/tax、風險與執行分離均保留。研究預覽不修改 signal、position size、stop、order 或 Paper/Strategy 決策。FinMind/LegacySwing75/StrategyCenter/PaperTrading 回歸及實際瀏覽器驗證通過。
