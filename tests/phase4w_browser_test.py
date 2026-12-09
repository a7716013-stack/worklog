from pathlib import Path
import sys,json,datetime,hashlib
sys.path.insert(0,str(Path.home()/'.cache/phase4p-browser'))
from playwright.sync_api import sync_playwright
r=Path(__file__).resolve().parents[1];base='http://localhost:5214';checks=[]
def check(ok,label):
 assert ok,label
 checks.append(label);print('PASS:',label,flush=True)
root=r/(r/'artifacts/phase4w-current-root.txt').read_text().strip()
def hashes():return {str(p):hashlib.sha256(p.read_bytes()).hexdigest() for p in root.rglob('*.json')}
before=hashes()
with sync_playwright() as pw:
 browser=pw.chromium.launch(channel='msedge',headless=True)
 ctx=browser.new_context(viewport={'width':1440,'height':1000});page=ctx.new_page();errors=[]
 page.on('pageerror',lambda e:errors.append(str(e)))
 check(ctx.request.get(base+'/api/v1/system/health').json()['version']=='3.3.5','version 3.3.5')
 check(ctx.request.get(base+'/api/v1/research/model-runs/overview').status==401,'anonymous research denied')
 check(ctx.request.post(base+'/Account/LocalResearchGuest').status==400,'research entry requires CSRF')
 page.goto(base+'/Account/Login');page.get_by_role('button',name='開啟本機合成研究預覽').click();page.wait_for_url('**/StockAnalysis/ScoringExecution')
 check(any(c['name']=='WorkJournal.LocalGuest.335' and c['httpOnly'] for c in ctx.cookies()),'isolated 335 HttpOnly cookie')
 page.goto(base+'/StockAnalysis/ModelResearch');panel=page.locator('[data-model-research]')
 check(panel.get_by_role('tablist',name='模型研究工作台').get_by_role('tab').count()==8,'eight research tabs')
 for tab in ['overview','weights','backtests','folds','regimes','thresholds','comparison','oos']:
  panel.locator('[data-model-tab="'+tab+'"]').click()
  page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
  check(panel.locator('tbody tr').count()>0,'actual API renders '+tab)
  if tab=='overview':check(panel.locator('tbody tr').count()==94,'93 preserved calibration diagnostics')
  if tab=='weights':
   panel.get_by_role('button',name='下一頁').click()
   page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
   check(panel.locator('tbody tr').count()==25,'weight history pagination')
  if tab=='backtests':check(panel.locator('svg path').count()==2,'equity and drawdown rendered')
  if tab=='folds':check('ResearchComponentTrainQuantileLinear-v1' in panel.inner_text(),'fold training parameters visible')
  if tab=='comparison':check('Pareto' in panel.inner_text(),'Pareto and selection visible')
  if tab=='oos':check('DENIED_NOT_PROMOTED' in panel.inner_text(),'OOS does not promote')
 page.screenshot(path=str(r/'artifacts/phase4w-workspace-desktop.png'),full_page=True)
 page.set_viewport_size({'width':390,'height':844});panel.locator('[data-model-tab="weights"]').click()
 page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
 check(page.evaluate('document.documentElement.scrollWidth<=window.innerWidth+1'),'mobile width fits')
 page.screenshot(path=str(r/'artifacts/phase4w-workspace-mobile.png'),full_page=True)
 guest=browser.new_context();g=guest.new_page();g.goto(base+'/Account/Login');g.get_by_role('button',name='以本機訪客使用（免 Google 登入）').click();g.wait_for_url('**/StockAnalysis/Swing')
 check(guest.request.get(base+'/api/v1/research/model-runs/overview').status==403,'ordinary guest research forbidden')
 check(not errors,'no browser script errors: '+str(errors));browser.close()
check(before==hashes(),'browser GET leaves evidence unchanged')
(r/'artifacts/phase4w-browser.json').write_text(json.dumps(dict(version='3.3.5',at=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='PASS',count=len(checks),checks=checks,evidenceClass='Actual local HTTP; no mocked responses'),ensure_ascii=False,indent=2),encoding='utf-8')
