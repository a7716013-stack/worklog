(() => {
  'use strict';
  const root = document.querySelector('[data-model-research]'); if (!root) return;
  const status = root.querySelector('[data-model-status]'), content = root.querySelector('[data-model-content]'), select = root.querySelector('[data-model-run]');
  const base = '/api/v1/research/model-runs'; let current = 'overview', sequence = 0;
  const node = (tag, text) => { const n = document.createElement(tag); if (text !== undefined) n.textContent = text; return n; };
  const format = v => v === null || v === undefined ? 'null' : typeof v === 'object' ? JSON.stringify(v) : String(v);
  async function get(path) { const r = await fetch(base + path, { credentials: 'same-origin', cache: 'no-store' }); if (!r.ok) throw new Error('研究資料暫時無法讀取（' + r.status + '）'); return r.json(); }
  function table(data) {
    const rows = Array.isArray(data) ? data : [data]; if (!rows.length) return node('p', 'NOT_RUN / N/A：尚無保存資料；不代表檢查通過。');
    const wrapper = node('div'); wrapper.style.overflowX = 'auto'; const t = node('table'); t.className = 'table table-sm';
    const keys = Object.keys(rows[0]), head = node('tr'); keys.forEach(k => head.append(node('th', k))); const thead = node('thead'); thead.append(head); t.append(thead);
    const body = node('tbody'); rows.forEach(row => { const tr = node('tr'); keys.forEach(k => { const td = node('td', format(row[k])); td.style.maxWidth = '32rem'; td.style.overflowWrap = 'anywhere'; tr.append(td); }); body.append(tr); }); t.append(body); wrapper.append(t); return wrapper;
  }
  function chart(rows, key, title) {
    const box = node('div'); box.append(node('h4', title)); const valid = rows.filter(r => typeof r[key] === 'number');
    if (valid.length < 2) { box.append(node('p', '有效資料不足，保留空值。')); return box; }
    const ns = 'http://www.w3.org/2000/svg', svg = document.createElementNS(ns, 'svg'); svg.setAttribute('viewBox', '0 0 600 180'); svg.setAttribute('role', 'img'); svg.setAttribute('aria-label', title); svg.style.width = '100%';
    const min = Math.min(...valid.map(r => r[key])), max = Math.max(...valid.map(r => r[key]));
    // Display scaling only. Missing values break the path; no return/score formulas run in the browser.
    let path = '', previous = false; rows.forEach((r, i) => { if (typeof r[key] !== 'number') { previous = false; return; } const x = 10 + i / Math.max(1, rows.length - 1) * 580, y = max === min ? 90 : 170 - (r[key] - min) / (max - min) * 160; path += (previous ? 'L' : 'M') + x + ',' + y; previous = true; });
    const p = document.createElementNS(ns, 'path'); p.setAttribute('d', path); p.setAttribute('fill', 'none'); p.setAttribute('stroke', '#176b87'); p.setAttribute('stroke-width', '2'); svg.append(p); box.append(svg, node('p', '範圍：' + min + ' ～ ' + max)); return box;
  }
  async function load(tab, page = 1) {
    current = tab; const ticket = ++sequence; status.textContent = '正在讀取…'; content.replaceChildren();
    root.querySelectorAll('[data-model-tab]').forEach(b => b.setAttribute('aria-selected', String(b.dataset.modelTab === tab)));
    try {
      if (tab === 'overview') { const data = await get('/overview'); if (ticket !== sequence) return; content.append(table({ version: data.version, status: data.status, blockingReasons: data.blockingReasons })); if (select.value) { const diagnostics = await get('/' + select.value + '/diagnostics?pageSize=200'); if (ticket !== sequence) return; content.append(node('h3', '校準阻擋診斷'), table(diagnostics.items)); } }
      else {
        if (!select.value) { status.textContent = 'NOT_RUN：尚無已保存研究。'; return; }
        const data = await get('/' + select.value + '/' + tab + '?page=' + page + '&pageSize=25'); if (ticket !== sequence) return;
        content.append(table(data.items || data));
        if (['execution-funnel','score-distribution','weight-stability','rebalance','risk-exposure','cost-stress','corporate-actions','champion-challenger','promotion-readiness'].includes(tab)) {
          const summary = await get('/' + select.value + '/hardening'); if (ticket !== sequence) return;
          content.prepend(table(summary));
          if (tab === 'execution-funnel' || tab === 'weight-stability') {
            const detail = tab === 'execution-funnel' ? 'rejections' : 'boundary-sensitivity';
            const button = node('button', tab === 'execution-funnel' ? '查看拒絕原因' : '查看邊界擾動'); button.type = 'button'; button.className = 'btn btn-light';
            button.addEventListener('click', () => load(detail)); content.append(button);
          }
          if (tab === 'corporate-actions') {
            const readiness = await get('/' + select.value + '/data-readiness'); if (ticket !== sequence) return;
            content.append(node('h3', '資料權利與 Pilot'), table({ checkedAt: readiness.checkedAt, originalPilotExpiry: readiness.originalPilotExpiry, originalPilotStatus: readiness.originalPilotStatus, legacyCacheStatus: readiness.legacyCacheStatus }), table(readiness.rights), table(readiness.tiers));
            const proposal = node('details'); proposal.append(node('summary', '唯讀 Pilot 提案（未核准執行）'), table(readiness.proposal)); content.append(proposal);
            const gates = await get('/' + select.value + '/promotion-readiness?pageSize=200'); if (ticket !== sequence) return;
            content.append(node('p', '獨立公司行動來源尚未核准；空的合成封存不是零公司行動的市場證據。'), table(gates.items.filter(g => ['ProviderRights','HistoricalPITDataset','PortfolioAccountingAndCorporateActions'].includes(g.name))));
          }
        }
        if (tab === 'comparison') {
          const selection = await get('/' + select.value + '/selection'); if (ticket !== sequence) return;
          content.append(node('h3', 'Pareto 候選與選擇紀錄'), table(selection));
        }
        if (data.totalCount > data.pageSize) { const nav = node('div'); [['上一頁', page - 1], ['下一頁', page + 1]].forEach(([label, target]) => { const b = node('button', label); b.type = 'button'; b.className = 'btn btn-light'; b.disabled = target < 1 || (target - 1) * data.pageSize >= data.totalCount; b.addEventListener('click', () => load(tab, target)); nav.append(b); }); content.append(nav); }
        if (tab === 'backtests' && data.items?.length) {
          const candidate = data.items[0].id, query = '?pageSize=200&candidateId=' + encodeURIComponent(candidate);
          const [equity, trades] = await Promise.all([get('/' + select.value + '/equity' + query), get('/' + select.value + '/trades' + query)]); if (ticket !== sequence) return;
          content.append(node('h3', candidate), chart(equity.items, 'equity', '淨值曲線'), chart(equity.items, 'drawdown', '回撤曲線'), node('h4', '交易紀錄'), table(trades.items));
        }
      }
      if (select.value) {
        const readiness = await get('/' + select.value + '/controlled-readiness'); if (ticket !== sequence) return;
        status.textContent = '已讀取保存結果。EvidenceClass：' + readiness.evidenceClass + '；Real OOS：' + readiness.realOos + '。日 OHLCV 模擬；未驗證券商成交。';
      } else status.textContent = '尚無已保存研究。';
    } catch (e) { if (ticket === sequence) status.textContent = e.message; }
  }
  root.querySelectorAll('[data-model-tab]').forEach(b => b.addEventListener('click', () => load(b.dataset.modelTab)));
  select.addEventListener('change', () => load(current));
  get('/overview').then(data => { data.runs.forEach(r => { const o = node('option', r.runId + ' · ' + r.evidenceClass); o.value = r.runId; select.append(o); }); load('overview'); }).catch(e => { status.textContent = e.message; });
})();
