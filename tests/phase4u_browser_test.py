from pathlib import Path
import json,sys,datetime,hashlib
r=Path(__file__).resolve().parents[1]
# Preserve all prior acceptance checks; only the isolated delivery version/cookie/output filenames change.
# Its explicitly mocked historical workspace rendering remains a separate, labelled legacy test.
legacy=(r/'tests/phase4t_browser_test.py').read_text(encoding='utf-8-sig')
legacy=legacy.replace("'3.3.2'","'3.3.3'").replace('version 3.3.2','version 3.3.3').replace('WorkJournal.LocalGuest.332','WorkJournal.LocalGuest.333')
legacy=legacy.replace('artifacts/phase4t-browser.json','artifacts/phase4u-legacy-browser.json').replace('artifacts/phase4t-swing.png','artifacts/phase4u-legacy-swing.png').replace('artifacts/phase4t-radar.png','artifacts/phase4u-legacy-radar.png').replace('artifacts/phase4t-snapshot.png','artifacts/phase4u-legacy-snapshot.png').replace('artifacts/phase4t-workspace.png','artifacts/phase4u-legacy-workspace.png')
exec(compile(legacy,str(r/'tests/phase4t_browser_test.py'),'exec'))
from playwright.sync_api import sync_playwright
base='http://localhost:5214';checks=[]
def check(value,label):
    assert value,label
    checks.append(label)
    print('PASS:',label,flush=True)
pointer=json.loads((r/'artifacts/phase4u-execution-current.json').read_text(encoding='utf-8'))
execution=r/pointer['root']
def hashes():return {str(p.relative_to(execution)):hashlib.sha256(p.read_bytes()).hexdigest() for p in execution.rglob('*.json')}
before=hashes()
with sync_playwright() as pw:
    browser=pw.chromium.launch(channel='msedge',headless=True)
    ctx=browser.new_context(viewport={'width':1440,'height':1000});page=ctx.new_page();errors=[]
    page.on('pageerror',lambda e:errors.append(str(e)))
    check(ctx.request.post(base+'/Account/LocalResearchGuest').status==400,'research guest entry requires CSRF')
    check(ctx.request.get(base+'/api/v1/scoring/execution/snapshots').status==401,'anonymous execution API denied')
    page.goto(base+'/Account/Login');page.get_by_role('button',name='開啟本機合成研究預覽').click();page.wait_for_url('**/StockAnalysis/ScoringExecution')
    check(any(c['name']=='WorkJournal.LocalGuest.333' and c['httpOnly'] for c in ctx.cookies()),'research guest uses isolated 333 HttpOnly cookie')
    panel=page.locator('[data-scoring-execution]');panel.locator('[data-execution-model]').select_option('Swing');panel.get_by_role('button',name='讀取已完成的合成運算').click()
    panel.get_by_role('heading',name='Train／Validation 研究執行').wait_for(timeout=60000)
    check(panel.locator('tbody tr').count()==12,'real API renders twelve computed Swing comparisons')
    check('Completed' in panel.inner_text() and 'RESEARCH_INSUFFICIENT' in panel.inner_text(),'actual stored synthetic research completed without promotion')
    snaps=ctx.request.get(base+'/api/v1/scoring/execution/snapshots').json()['items']
    check(len(snaps)==2 and {s['legacyModel'] for s in snaps}=={'Swing','Radar'},'separate immutable Swing and recommendation runs')
    swing=next(s for s in snaps if s['legacyModel']=='Swing')
    rows=ctx.request.get(base+'/api/v1/scoring/execution/comparisons/'+swing['runId']).json()['items']
    check(all(len(x['scores']['candidate']['featureTrace'])==19 and x['scores']['candidate']['availableWeight']==100 for x in rows),'real API returns nineteen computed features and full weight')
    check(all(x['scores']['candidate']['totalScore'] is not None and x['legacyRank'] is not None and x['candidateRank'] is not None for x in rows),'actual scores and paired ranking values')
    check(all(x['coverage']['dataCoverage']==1 and x['coverage']['featureCompleteness']==1 for x in rows),'full synthetic data and feature coverage')
    panel.locator('details').first.locator('summary').click()
    check(panel.locator('details').first.locator('li').count()==25,'UI displays six components and nineteen feature values')
    query=f"?mode=Preview&runId={swing['runId']}&instrumentId={rows[0]['instrumentId']}"
    selected=ctx.request.get(base+'/api/v1/scoring/readiness'+query).json()
    check(selected['candidate']['totalScore']==rows[0]['scores']['candidate']['totalScore'],'readiness selects actual saved score')
    check(ctx.request.get(base+'/api/v1/scoring/readiness'+query.replace('Preview','CandidatePrimary')).status==409,'completed synthetic run cannot promote CandidatePrimary')
    check(ctx.request.get(base+'/api/v1/scoring/execution/snapshots?pageSize=201').status==400,'browser API validates page bounds')
    check('no-store' in ctx.request.get(base+'/api/v1/scoring/execution/snapshots').headers['cache-control'],'execution response no-store')
    research=ctx.request.get(base+'/api/v1/scoring/execution/research').json()['items'][0]
    check(research['observationCount']==648 and len(research['trendMetrics'])==2,'train-validation observations actually persisted')
    check(all(m['meanIc'] is not None and m['meanRankIc'] is not None and len(m['quantiles'])==5 for m in research['trendMetrics']),'nonmocked IC RankIC and quantile output')
    page.screenshot(path=str(r/'artifacts/phase4u-execution-desktop.png'),full_page=True)
    page.set_viewport_size({'width':390,'height':844})
    check(page.evaluate('document.documentElement.scrollWidth <= window.innerWidth+1'),'execution mobile layout fits viewport')
    check(panel.locator('table').evaluate('el => el.offsetWidth >= 1100'),'mobile comparison table keeps readable columns with horizontal scrolling')
    page.screenshot(path=str(r/'artifacts/phase4u-execution-mobile.png'),full_page=True)
    page.set_viewport_size({'width':1440,'height':1000})
    for route,model in [('Swing','Swing'),('RadarTracking','Radar')]:
        page.goto(base+'/StockAnalysis/'+route)
        panel=page.locator('[data-scoring-execution]');panel.locator('[data-execution-model]').select_option(model)
        panel.get_by_role('button',name='讀取已完成的合成運算').click()
        panel.get_by_role('heading',name='Train／Validation 研究執行').wait_for(timeout=60000)
        check(panel.locator('tbody tr').count()==12,route+' actual research preview integrated')
        panel.locator('details').first.locator('summary').click()
        check(('LegacySwing75-v1' if model=='Swing' else 'LegacyRadar-v1') in panel.inner_text(),route+' compares correct Legacy model')
    guest=browser.new_context();guestpage=guest.new_page();guestpage.goto(base+'/Account/Login');guestpage.get_by_role('button',name='以本機訪客使用（免 Google 登入）').click();guestpage.wait_for_url('**/StockAnalysis/Swing')
    check(guest.request.get(base+'/api/v1/scoring/execution/snapshots').status==403,'ordinary guest has no research administrator role')
    check(guestpage.locator('[data-scoring-execution]').count()==0,'ordinary guest UI does not expose administrator preview')
    page.get_by_role('button',name='重設為新訪客').click();page.wait_for_url('**/StockAnalysis/Swing')
    check(ctx.request.get(base+'/api/v1/scoring/execution/snapshots').status==403,'reset drops research role and creates fresh ordinary guest')
    check(not errors,'actual pages have no script errors: '+str(errors))
    browser.close()
check(before==hashes(),'all browser GET reads leave scoring and research archives unchanged')
(r/'artifacts/phase4u-browser.json').write_text(json.dumps(dict(version='3.3.3',at=datetime.datetime.now(datetime.timezone.utc).isoformat(),evidenceClass='Actual local HTTP and browser integration; no mocked Phase4U response',count=len(checks),checks=checks,status='PASS'),ensure_ascii=False,indent=2),encoding='utf-8')
print('Phase 4U browser',len(checks),'PASS')
