(() => {
  'use strict';
  for (const panel of document.querySelectorAll('[data-component-research]')) {
    if(panel.dataset.bound) continue; panel.dataset.bound='true';
    const content=panel.querySelector('[data-research-content]'), status=panel.querySelector('[data-research-status]');
    const root='/api/v1/research/component-runs'; let generation=0;
    const fmt=v=>v===null||v===undefined?'—':typeof v==='number'?Number(v.toFixed(5)).toString():String(v);
    function node(tag,text,parent=content){const n=document.createElement(tag);if(text!==undefined)n.textContent=text;parent.append(n);return n;}
    function table(headers,rows){const wrap=node('div');wrap.className='table-responsive';const t=node('table',undefined,wrap);t.className='table';
      const tr=node('tr',undefined,node('thead',undefined,t));headers.forEach(h=>node('th',h,tr));const body=node('tbody',undefined,t);
      rows.forEach(row=>{const tr=node('tr',undefined,body);row.forEach(v=>node('td',fmt(v),tr));});}
    async function get(path){const r=await fetch(path,{credentials:'same-origin',cache:'no-store'});if(!r.ok)throw new Error(r.status===401?'請重新登入':r.status===403?'需要研究管理員權限':r.status===429?'讀取次數過多，請稍後再試':'研究資料暫不可用（'+r.status+'）');return r.json();}
    async function pages(path,max=20){const all=[];for(let p=1;p<=max;p++){const d=await get(path+'?page='+p+'&pageSize=200');all.push(...d.items);if(all.length>=d.totalCount)return all;}throw new Error('資料量超出此頁顯示範圍');}
    async function load(tab){const seq=++generation;content.replaceChildren();status.textContent='讀取已保存研究結果…';
      panel.querySelectorAll('[role=tab]').forEach(b=>b.setAttribute('aria-selected',String(b.dataset.researchTab===tab)));
      try {const overview=await get(root+'/overview');if(seq!==generation)return;
        const run=overview.runs[0];status.textContent=overview.status+' · '+(run?.evidenceClass||'無研究結果');
        if(!run){node('p',overview.blockingReasons.join(' · '));return;}const base=root+'/'+run.runId;
        if(tab==='overview'){const rows=await pages(base+'/components');if(seq!==generation)return;
          node('p','六構面固定權重 25 / 15 / 15 / 20 / 15 / 10。合成 3 日 horizon，不代表正式 20 日研究通過。');
          table(['構面','Fold','分區','狀態','有效配對','Coverage','IC','Rank IC','ICIR'],rows.map(x=>[x.metric.variable,x.metric.fold,x.metric.partition===0?'Train':'Validation',x.status,x.metric.outcomePairCount,x.metric.coverage,x.metric.meanIc,x.metric.meanRankIc,x.icIr]));
        } else if(tab==='features'){const rows=await pages(base+'/features');if(seq!==generation)return;
          table(['Feature','構面','Raw P05','Raw P50','Raw P95','Normalized P50','Missing rate'],rows.map(x=>[x.featureCode,x.component,x.rawDistribution.p05,x.rawDistribution.p50,x.rawDistribution.p95,x.normalizedDistribution.p50,x.rawDistribution.missingRate]));
          for(const f of rows){const d=node('details');node('summary',f.featureCode+' · IC / Rank IC / Quantile',d);node('pre',JSON.stringify(f.metrics.map(m=>({fold:m.metric.fold,partition:m.metric.partition,ic:m.metric.meanIc,rankIc:m.metric.meanRankIc,icIr:m.icIr,quantiles:m.metric.quantiles,reasons:m.reasons})),null,2),d).style.whiteSpace='pre-wrap';}
        } else if(tab==='calibrations'){const rows=await pages(base+'/calibrations');if(seq!==generation)return;
          node('p','Fit 僅用 Train；Validation/OOS 不重新擬合。歷史分位與 v1 橫斷面分位不同。');
          table(['特徵','方法','Train','參數集','樣本','排除','下界','上界','狀態'],rows.map(c=>[c.featureCode,c.parameters.policy.method,c.trainingWindow.start+' → '+c.trainingWindow.end,c.parameters.parameterSetId,c.sampleCount,c.excludedCount,c.parameters.lower,c.parameters.upper,c.parameters.status]));
          const details=node('details');node('summary','檢視第一組完整凍結參數與校驗碼',details);node('pre',JSON.stringify(rows[0],null,2),details).style.whiteSpace='pre-wrap';
        } else if(tab==='sensitivity'){const rows=await pages(base+'/sensitivity');if(seq!==generation)return;
          node('p','所有登記嘗試均保留；消融扣除原特徵貢獻，不重新分配權重。');
          const variable=rows.some(a=>a.metrics.some(m=>m.metric.variable==='FullResearch100'&&m.metric.partition===1&&m.metric.meanRankIc!=null))?'FullResearch100':'Trend.Slope';
          node('p','本表與曲線指標：'+variable+'。完整模型缺值時顯示單一特徵，不代表完整模型通過。');
          const points=rows.map(a=>({a,m:a.metrics.find(m=>m.metric.variable===variable&&m.metric.partition===1)}));
          table(['候選／消融','Fold','狀態','Coverage','IC','Rank IC','Saturation','原因'],points.map(({a,m})=>[a.variantId,a.fold,a.status,m?.metric.coverage,m?.metric.meanIc,m?.metric.meanRankIc,m?.saturation,a.reasons.join('; ')]));
          const curve=node('div');curve.setAttribute('aria-label','敏感度曲線');node('h3','Validation Rank IC 曲線',curve);
          const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');svg.setAttribute('viewBox','0 0 700 220');svg.style.width='100%';curve.append(svg);
          const valid=points.filter(x=>x.m?.metric.meanRankIc!=null);const line=document.createElementNS(svg.namespaceURI,'polyline');line.setAttribute('points',valid.map((x,i)=>`${20+i*660/Math.max(1,valid.length-1)},${110-x.m.metric.meanRankIc*90}`).join(' '));line.setAttribute('fill','none');line.setAttribute('stroke','#17614b');line.setAttribute('stroke-width','2');svg.append(line);
          const cells=await pages(base+'/correlations');if(seq!==generation)return;
          for(const kind of ['Feature','Component']){const selected=cells.filter(c=>c.fold==='F1'&&c.partition==='Validation'&&c.matrix===kind);const names=[...new Set(selected.map(c=>c.left))];node('h3',kind+' Spearman matrix · F1 Validation');table([''].concat(names),names.map(a=>[a,...names.map(b=>selected.find(c=>c.left===a&&c.right===b)?.spearman)]));}
          node('p','相關性採共同有效觀測的 pooled Pearson/Spearman；可能受時間趨勢影響，不自動刪除特徵。');
        } else if(tab==='candidates'){const rows=await pages(base+'/candidates');if(seq!==generation)return;
          table(['候選','決策','Baseline IC','Candidate IC','理由'],rows.map(c=>[c.candidate,c.decision,c.baselineEvidence.ic,c.candidateEvidence.ic,c.reviewRationale]));
        } else {node('h3','模型治理');table(['項目','狀態'],[['EvidenceClass',run.evidenceClass],['Candidate selection',run.selection],['Real Baseline','NOT_RUN'],['Independent OOS',run.oos],['CandidatePrimary','DENIED_NOT_PROMOTED'],['Phase5','LOCKED']]);node('p',overview.blockingReasons.join(' · '));}
      } catch(e){if(seq===generation){content.replaceChildren();status.textContent=e.message;}}
    }
    panel.querySelectorAll('[data-research-tab]').forEach(b=>b.addEventListener('click',()=>load(b.dataset.researchTab)));
  }
})();
