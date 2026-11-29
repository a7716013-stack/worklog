"use strict";
(async()=>{
 const root=document.getElementById("model-research-workspace");if(!root)return;root.style.overflowWrap="anywhere";
 const add=(tag,text,parent=root)=>{const e=document.createElement(tag);e.textContent=text;parent.append(e);return e;};
 const clear=()=>root.replaceChildren();
 window.addEventListener("pageshow",e=>{if(e.persisted){clear();add("p","請重新載入以確認研究存取權限。");}});
 try {
  const response=await fetch("/api/v1/scoring/research",{credentials:"same-origin",cache:"no-store"});clear();
  if(!response.ok){add("p",({401:"登入已失效，請重新登入。",403:"此研究工作台限管理者存取。",429:"請稍後再試。"})[response.status]||"研究證據暫時無法驗證，維持阻擋。");return;}
  const value=await response.json();add("h2","六構面研究工作台");add("p",value.evidenceClass);
  add("p",`Baseline ${value.baseline} · OOS ${value.oos} · ${value.promotion} · ${value.candidatePrimary}`);
  for(const component of value.research){
   const section=add("details","");add("summary",`${component.component} (${component.weight}) · ${component.researchStatus}`,section);
   add("p",`公式 ${component.formulaStatus} · 資料 ${component.datasetStatus} · 覆蓋率 ${component.coverage??"未知"} · 可用權重 ${component.availableWeight}/${component.weight}`,section);
   add("p",`參數 ${component.parameterStatus} · Baseline ${component.baselineStatus} · OOS ${component.oosStatus} · ${component.promotionStatus}`,section);
   add("p",component.blockingReasons.join("；"),section);
   for(const f of value.coverage.filter(x=>x.component===component.component)){
    const feature=add("details","",section);add("summary",f.feature+" · "+f.datasetStatus,feature);
    add("p",`${f.requiredDataset} · ${f.requiredLookback} · ${f.requiredFields.join(", ")}`,feature);
    add("p",[f.historicalInstrumentIdentity,f.tradingCalendar,f.benchmark,f.historicalUniverse,f.sourcePermission,f.priceBasis,f.revision,f.availability,"PIT "+f.pitStatus,"核准 "+(f.approvedDatasetReference??"無")].join("；"),feature);
   }
  }
  add("h3","模型切換驗收");const list=add("ul","");for(const gate of value.acceptance)add("li",`${gate.code}: ${gate.status} · ${gate.blockingReasons.join("；")}`,list);
  add("p",`候選取得窗口 ${value.activation.windowStatus} · ${value.activation.status} · 未授權真實下載`);
  add("p","資料覆蓋率與可用權重不同；工程驗證不代表真實研究通過。Legacy 為預設與回滾模式。");
 }catch{clear();add("p","研究證據讀取失敗，維持阻擋。");}
})();
