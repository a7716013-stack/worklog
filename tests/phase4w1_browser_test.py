from pathlib import Path
import sys,json,datetime,hashlib
sys.path.insert(0,str(Path.home()/'.cache/phase4p-browser'))
from playwright.sync_api import sync_playwright
r=Path(__file__).resolve().parents[1];base='http://localhost:5214';checks=[]
def check(value,label):
 assert value,label
 checks.append(label);print('PASS:',label,flush=True)
roots=[r/(r/'artifacts/phase4w-current-root.txt').read_text().strip(),r/(r/'artifacts/phase4w1-current-root.txt').read_text().strip()]
roots.append(Path(str(roots[0])+'-oos'))
def hashes():return {str(p):hashlib.sha256(p.read_bytes()).hexdigest() for root in roots for p in root.rglob('*.json')}
before=hashes()
with sync_playwright() as pw:
 browser=pw.chromium.launch(channel='msedge',headless=True)
 ctx=browser.new_context(viewport={'width':1440,'height':1000});page=ctx.new_page();errors=[]
 page.on('pageerror',lambda e:errors.append(str(e)))
 health=ctx.request.get(base+'/api/v1/system/health').json();check(health['version']=='3.3.6','version 3.3.6')
 check(ctx.request.get(base+'/api/v1/research/model-runs/overview').status==401,'anonymous research denied')
 page.goto(base+'/Account/Login');page.get_by_role('button',name='開啟本機合成研究預覽').click();page.wait_for_url('**/StockAnalysis/ScoringExecution')
 check(any(c['name']=='WorkJournal.LocalGuest.336' and c['httpOnly'] for c in ctx.cookies()),'isolated 336 HttpOnly cookie')
 page.goto(base+'/StockAnalysis/ModelResearch');panel=page.locator('[data-model-research]')
 check(panel.get_by_role('tablist',name='模型研究工作台').get_by_role('tab').count()==8,'original eight tabs preserved')
 check(panel.get_by_role('tablist',name='研究強化').get_by_role('tab').count()==9,'nine hardening sections')
 page.wait_for_function('document.querySelector("[data-model-run]").value.length>0')
 run_id=panel.locator('[data-model-run]').input_value();prefix=base+'/api/v1/research/model-runs/'+run_id+'/'
 for tab in ['execution-funnel','score-distribution','weight-stability','rebalance','risk-exposure','cost-stress','corporate-actions','champion-challenger','promotion-readiness']:
  panel.locator('[data-model-tab="'+tab+'"]').click()
  page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
  check(panel.locator('tbody tr').count()>0,'actual API renders '+tab)
  check('DENIED_NOT_PROMOTED' in panel.inner_text(),'no promotion '+tab)
  response=ctx.request.get(prefix+tab+'?pageSize=1')
  check(response.status==200 and response.json()['pageSize']==1 and 'no-store' in response.headers.get('cache-control',''),'bounded no-store HTTP '+tab)
  if tab=='corporate-actions':
   panel.get_by_text('唯讀 Pilot 提案（未核准執行）',exact=True).click()
   check('REVIEW_ONLY_NOT_EXECUTABLE' in panel.inner_text() and 'EXPIRED' in panel.inner_text(),'expired original Pilot and unapproved new proposal')
  if tab=='execution-funnel':
   panel.get_by_role('button',name='查看拒絕原因').click();page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
   check('BELOW_MINIMUM_TRADING_UNIT' in panel.inner_text(),'historical zero-trade rejection visible')
  if tab=='weight-stability':
   panel.get_by_role('button',name='查看邊界擾動').click();page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
   check(panel.locator('tbody tr').count()>0,'actual boundary perturbations visible')
 page.screenshot(path=str(r/'artifacts/phase4w1-desktop.png'),full_page=True)
 page.set_viewport_size({'width':390,'height':844});panel.locator('[data-model-tab="risk-exposure"]').click()
 page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
 check(page.evaluate('document.documentElement.scrollWidth<=window.innerWidth+1'),'mobile width fits')
 page.screenshot(path=str(r/'artifacts/phase4w1-mobile.png'),full_page=True)
 guest=browser.new_context();g=guest.new_page();g.goto(base+'/Account/Login');g.get_by_role('button',name='以本機訪客使用（免 Google 登入）').click();g.wait_for_url('**/StockAnalysis/Swing')
 check(guest.request.get(prefix+'risk-exposure').status==403,'ordinary guest hardening forbidden')
 check(ctx.request.post(prefix+'rebalance',data='{}').status==405,'no public research execution')
 check(not errors,'no browser script errors');browser.close()
check(before==hashes(),'all browser GETs preserve old OOS and new evidence')
(r/'artifacts/phase4w1-browser.json').write_text(json.dumps(dict(version='3.3.6',at=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='PASS',count=len(checks),checks=checks,health=health,evidenceClass='Actual local HTTP; no mocked responses'),ensure_ascii=False,indent=2),encoding='utf-8')
