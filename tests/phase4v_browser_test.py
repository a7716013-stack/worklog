from pathlib import Path
import sys,json,datetime,hashlib
sys.path.insert(0,str(Path.home()/'.cache/phase4p-browser'))
from playwright.sync_api import sync_playwright
r=Path(__file__).resolve().parents[1];base='http://localhost:5214';checks=[]
def check(ok,label):
 assert ok,label
 checks.append(label);print('PASS:',label,flush=True)
def hashes():return {str(p):hashlib.sha256(p.read_bytes()).hexdigest() for p in (r/'artifacts/phase4v-runtime').rglob('*.json')}
before=hashes()
with sync_playwright() as pw:
 browser=pw.chromium.launch(channel='msedge',headless=True)
 ctx=browser.new_context(viewport={'width':1440,'height':1000});page=ctx.new_page();errors=[]
 page.on('pageerror',lambda e:errors.append(str(e)))
 check(ctx.request.get(base+'/api/v1/system/health').json()['version']=='3.3.4','version 3.3.4')
 check(ctx.request.get(base+'/api/v1/research/component-runs/overview').status==401,'anonymous research denied')
 check(ctx.request.post(base+'/Account/LocalResearchGuest').status==400,'research entry requires CSRF')
 page.goto(base+'/Account/Login');page.get_by_role('button',name='開啟本機合成研究預覽').click();page.wait_for_url('**/StockAnalysis/ScoringExecution')
 check(any(c['name']=='WorkJournal.LocalGuest.334' and c['httpOnly'] for c in ctx.cookies()),'isolated 334 HttpOnly cookie')
 page.goto(base+'/StockAnalysis/ComponentResearch');panel=page.locator('[data-component-research]')
 check(panel.get_by_role('tab').count()==6,'six actual research tabs')
 for tab,minimum in [('overview',24),('features',19),('calibrations',38),('sensitivity',62),('candidates',62),('governance',6)]:
  panel.locator('[data-research-tab="'+tab+'"]').click()
  page.wait_for_function('(n)=>document.querySelectorAll("[data-research-content] tbody tr").length>=n',arg=minimum,timeout=120000)
  check(panel.locator('tbody tr').count()>=minimum,'actual API renders '+tab)
  if tab=='sensitivity':
   panel.get_by_role('heading',name='Component Spearman matrix · F1 Validation').wait_for(timeout=120000)
   check(panel.locator('svg polyline').count()==1,'sensitivity curve rendered')
   check(panel.locator('table').count()==3,'feature and component correlation matrices rendered')
  if tab=='candidates':check('INSUFFICIENT' in panel.inner_text(),'synthetic candidates cannot select')
  if tab=='governance':check('DENIED_NOT_PROMOTED' in panel.inner_text() and 'LOCKED' in panel.inner_text(),'primary and Phase5 remain gated')
 page.screenshot(path=str(r/'artifacts/phase4v-workspace-desktop.png'),full_page=True)
 page.set_viewport_size({'width':390,'height':844});panel.locator('[data-research-tab="features"]').click()
 page.wait_for_function('document.querySelectorAll("[data-research-content] tbody tr").length===19',timeout=120000)
 check(page.evaluate('document.documentElement.scrollWidth<=window.innerWidth+1'),'mobile width fits')
 page.screenshot(path=str(r/'artifacts/phase4v-workspace-mobile.png'),full_page=True)
 guest=browser.new_context();g=guest.new_page();g.goto(base+'/Account/Login');g.get_by_role('button',name='以本機訪客使用（免 Google 登入）').click();g.wait_for_url('**/StockAnalysis/Swing')
 check(guest.request.get(base+'/api/v1/research/component-runs/overview').status==403,'ordinary guest cannot access research')
 check(g.locator('[data-component-research]').count()==0,'ordinary guest does not see research workspace')
 check(not errors,'no browser script errors: '+str(errors));browser.close()
check(before==hashes(),'browser GET leaves research evidence unchanged')
(r/'artifacts/phase4v-browser.json').write_text(json.dumps(dict(version='3.3.4',at=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='PASS',count=len(checks),checks=checks,evidenceClass='Actual local HTTP; no mocked Phase4V response'),ensure_ascii=False,indent=2),encoding='utf-8')
