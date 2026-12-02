(() => {
    'use strict';
    const fmt = x => x == null ? '—' : typeof x === 'number' ? x.toLocaleString('zh-TW', {maximumFractionDigits: 4}) : String(x);
    const pct = x => x == null ? '未知' : fmt(x * 100) + '%';
    const node = (tag, value) => { const el=document.createElement(tag); el.textContent=value; return el; };
    const get = async path => { const r=await fetch(path,{credentials:'same-origin',cache:'no-store'}); if(!r.ok)throw new Error(`讀取失敗（${r.status}）`); return r.json(); };
    for(const panel of document.querySelectorAll('[data-scoring-execution]')) {
        const button=panel.querySelector('[data-load-execution]'), output=panel.querySelector('[data-execution-result]');
        button.addEventListener('click', async () => {
            button.disabled=true; output.replaceChildren(node('p','正在讀取已保存的結果…'));
            try {
                const snapshots=await get('/api/v1/scoring/execution/snapshots?pageSize=10');
                output.replaceChildren();
                if(!snapshots.items.length){output.append(node('p','尚無已完成的合成計分快照。'));return;}
                const run=snapshots.items.find(s=>s.legacyModel===panel.querySelector('[data-execution-model]').value);
                if(!run){output.append(node('p','此模型尚無完成的比較快照。'));return;}
                output.append(node('p',`v${run.version} · ${run.dataMode} · 合成驗證，不是真實研究績效。`));
                output.append(node('p',`可比較股票 ${run.ranking.comparableCount}/${run.ranking.universeCount}；Top10 重疊 ${pct(run.ranking.top10Overlap)}；Spearman ${fmt(run.ranking.spearman)}`));
                const table=node('table',''); table.className='table'; table.style.minWidth='1100px';
                const head=node('tr',''); for(const h of ['合成永久識別','Legacy','Candidate','差分','排名（舊／新）','權重','資料／PIT／特徵覆蓋','研究狀態'])head.append(node('th',h));
                const thead=node('thead','');thead.append(head);table.append(thead); const body=node('tbody',''); table.append(body);
                const wrap=node('div','');wrap.className='table-responsive';wrap.append(table);output.append(node('p','表格可左右滑動，逐檔構面與特徵詳列於下方。'),wrap);
                const detail=node('div','');output.append(detail);
                let page=1;
                const load=async()=>{
                    const rows=await get(`/api/v1/scoring/execution/comparisons/${run.runId}?page=${page}&pageSize=20`);
                    for(const r of rows.items){
                        const tr=node('tr',''), c=r.scores.candidate, l=r.scores.legacy;
                        for(const value of [r.instrumentId,fmt(l.totalScore),fmt(c.totalScore),fmt(r.scores.difference),`${fmt(r.legacyRank)}／${fmt(r.candidateRank)}（${fmt(r.rankDifference)}）`,`${c.availableWeight}/100`,`${pct(r.coverage.dataCoverage)}／${pct(r.coverage.pitEligibility)}／${pct(r.coverage.featureCompleteness)}`,c.researchStatus])tr.append(node('td',value));
                        body.append(tr);
                        const details=node('details','');details.append(node('summary',`查看 ${r.instrumentId} 六構面與 19 項特徵`));
                        details.append(node('p',`${l.modelVersion} → ${c.modelVersion}；交易日 ${r.scores.comparison.tradeDate}；截止 ${c.dataCutoff}`));
                        details.append(node('p',`缺漏原因：${[...r.exclusions,...c.blockingReasons].join('；')||'無'}；FormulaDigest ${c.formulaDigest}`));
                        const components=node('ul','');for(const v of c.componentScores)components.append(node('li',`${v.code}：${fmt(v.points)}／${v.weight}（${v.status}）`)); details.append(components);
                        const features=node('ul','');for(const v of c.featureTrace)features.append(node('li',`${v.code}：原值 ${fmt(v.rawValue)}；正規化 ${fmt(v.normalizedValue)}`));details.append(features);detail.append(details);
                    }
                    more.hidden=rows.page*rows.pageSize>=rows.totalCount;page++;
                };
                const more=node('button','載入更多股票');more.type='button';more.className='btn btn-light';more.hidden=true;output.append(more);
                more.addEventListener('click',async()=>{more.disabled=true;try{await load();}catch(e){output.append(node('p',e.message));}finally{more.disabled=false;}});
                await load();
                const research=await get('/api/v1/scoring/execution/research?pageSize=10');
                output.append(node('h3','Train／Validation 研究執行'));
                for(const r of research.items){
                    output.append(node('p',`${r.dataMode} · ${r.status} · ${r.observationCount} 筆觀測；${r.correlationCount} 組相關性；${r.promotionStatus}`));
                    for(const m of r.trendMetrics)output.append(node('p',`${m.partition===0?'Train':'Validation'}：IC ${fmt(m.meanIc)}；Rank IC ${fmt(m.meanRankIc)}；穩定性標準差 ${fmt(m.stdDevRankIc)}；覆蓋 ${pct(m.coverage)}；${m.quantiles.length} 組分位；已排除跨界標籤 ${m.purgedCount} 筆。`));
                }
                output.append(node('p','真實 Baseline：NOT_RUN；OOS：NOT_RUN；CandidatePrimary：未啟用。'));
            } catch(e) { output.replaceChildren(node('p',e.message)); }
            finally {button.disabled=false;}
        });
    }
})();
