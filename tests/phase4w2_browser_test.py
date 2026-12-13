from pathlib import Path
import sys,json,datetime,hashlib
sys.path.insert(0,str(Path.home()/'.cache/phase4p-browser'))
from playwright.sync_api import sync_playwright
r=Path(__file__).resolve().parents[1];base='http://localhost:5214';checks=[]
def check(value,label):
 assert value,label
 checks.append(label);print('PASS:',label,flush=True)
with sync_playwright() as pw:
 browser=pw.chromium.launch(channel='msedge',headless=True)
 ctx=browser.new_context(viewport={'width':1440,'height':1000});page=ctx.new_page();errors=[]
 page.on('pageerror',lambda e:errors.append(str(e)))
 health=ctx.request.get(base+'/api/v1/system/health').json();check(health['version']=='3.3.7','version 3.3.7')
 page.goto(base+'/Account/Login');page.get_by_role('button',name='開啟本機合成研究預覽').click();page.wait_for_url('**/StockAnalysis/ScoringExecution')
 check(any(c['name']=='WorkJournal.LocalGuest.337' and c['httpOnly'] for c in ctx.cookies()),'isolated 337 HttpOnly cookie')
 page.goto(base+'/StockAnalysis/ModelResearch');panel=page.locator('[data-model-research]')
 page.wait_for_function('document.querySelector("[data-model-run]").value.length>0')
 panel.locator('[data-controlled-research] summary').click()
 run=panel.locator('[data-model-run]').input_value();prefix=base+'/api/v1/research/model-runs/'+run+'/'
 for tab in ['controlled-readiness','source-lineage','rights-evaluation','real-baseline','trade-sample-validity','holdout-governance']:
  panel.locator('[data-model-tab="'+tab+'"]').click()
  page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")',timeout=120000)
  response=ctx.request.get(prefix+tab+'?pageSize=1')
  check(response.status==200 and 'no-store' in response.headers.get('cache-control',''),'actual HTTP no-store '+tab)
  check('C:\\Users' not in panel.inner_text(),'no private paths '+tab)
  check('Synthetic' in panel.locator('[data-model-status]').inner_text(),'evidence status from API '+tab)
 check('11' in ctx.request.get(prefix+'trade-sample-validity').text(),'historical actual eleven cycles unchanged')
 check('NOT_RUN' in ctx.request.get(prefix+'real-baseline').text() or ctx.request.get(prefix+'real-baseline').json()['totalCount']==0,'no fabricated real result')
 panel.locator('[data-model-tab="controlled-readiness"]').click();page.wait_for_function('document.querySelector("[data-model-status]").textContent.startsWith("已讀取")')
 check('ConservativeDailyOpen-v1' in panel.inner_text() and 'DiagonalCovarianceApproximation' in panel.inner_text(),'actual execution and covariance limits visible')
 page.screenshot(path=str(r/'artifacts/phase4w2-desktop.png'),full_page=True)
 page.set_viewport_size({'width':390,'height':844});check(page.evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'mobile width fits')
 page.screenshot(path=str(r/'artifacts/phase4w2-mobile.png'),full_page=True)
 guest=browser.new_context();g=guest.new_page();g.goto(base+'/Account/Login');g.get_by_role('button',name='以本機訪客使用（免 Google 登入）').click();g.wait_for_url('**/StockAnalysis/Swing')
 for tab in ['controlled-readiness','rights-evaluation','source-lineage','holdout-governance']:
  check(guest.request.get(prefix+tab).status==403,'ordinary guest research denied '+tab)
 check(not errors,'no browser script errors');browser.close()
(r/'artifacts/phase4w2-browser.json').write_text(json.dumps(dict(version='3.3.7',at=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='PASS',count=len(checks),checks=checks,health=health,evidenceClass='Actual local HTTP; no mocked responses'),ensure_ascii=False,indent=2),encoding='utf-8')
