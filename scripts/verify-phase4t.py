from pathlib import Path
import subprocess,sys,json,datetime,os
r=Path(__file__).resolve().parents[1];action=sys.argv[1] if len(sys.argv)>1 else 'Api'
sha=sys.argv[2] if len(sys.argv)>2 else os.environ.get('EXPECTED_SHA','')
if len(sha)!=40 or any(c not in '0123456789abcdefABCDEF' for c in sha):raise SystemExit('Provide the exact source commit SHA as the second argument (or EXPECTED_SHA).')
projects=['MarketDataChecks','MarketRadarChecks','FinMindChecks','FinMindChecks/LegacySwing75Checks','PaperTradingChecks','StrategyCenterChecks','MarketRadarTrackingChecks','V2FoundationChecks','V2EvidenceChecks','V3ModelChecks','V3ResearchChecks','V3PitDatasetChecks','V3AuthorityChecks','V3RealDataChecks','V3ClosureChecks','V3ComponentDatasetChecks','V3AuthorityResolutionChecks']
def run(args,name):
 p=r/f'artifacts/phase4t-{name}.log'
 with p.open('w',encoding='utf-8') as log:res=subprocess.run(args,cwd=r,stdout=log,stderr=subprocess.STDOUT)
 print(name,res.returncode,flush=True)
 if res.returncode:print(p.read_text(encoding='utf-8')[-6000:]);raise SystemExit(res.returncode)
 print('\n'.join(p.read_text(encoding='utf-8').splitlines()[-3:]),flush=True)
 receipt=r/'artifacts'/f'phase4t-{name}.exit.json';receipt.write_text(json.dumps(dict(exitCode=res.returncode,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),sha=sha)),encoding='utf-8')
def build(p):run(['dotnet','build',p,'-c','Release','--artifacts-path','artifacts/phase4t-build','--disable-build-servers','-p:UseSharedCompilation=false','-p:SourceRevisionId='+sha],p.replace('/','-')+'-build')
if action=='Build':
 for p in ['WorkJournal.sln','tests/ApiContractChecks','tests/AuthCalendarChecks']+['tests/'+p for p in projects]:build(p)
if action=='Api':run(['dotnet','artifacts/phase4t-build/bin/ApiContractChecks/release/ApiContractChecks.dll','--sql'],'api')
if action=='Identity':run(['dotnet','artifacts/phase4t-build/bin/AuthCalendarChecks/release/AuthCalendarChecks.dll','--production'],'identity')
if action=='Regression':
 for p in projects:
  name=p.split('/')[-1];run(['dotnet',f'artifacts/phase4t-build/bin/{name}/release/{name}.dll'],name)
if action=='Publish':run(['dotnet','publish','src/WorkJournal.Api','-c','Release','-o','artifacts/preview322-phase4t','--artifacts-path','artifacts/phase4t-publish-build','--disable-build-servers','-p:UseSharedCompilation=false','-p:SourceRevisionId='+sha],'publish')
if action=='Start':
 out=(r/'artifacts/local-phase4t.log').open('w');err=(r/'artifacts/local-phase4t-error.log').open('w')
 p=subprocess.Popen(['powershell.exe','-NoProfile','-ExecutionPolicy','Bypass','-File',str(r/'Start-WorkJournal322Phase4T.ps1')],cwd=r,stdout=out,stderr=err,creationflags=subprocess.CREATE_NO_WINDOW)
 print('Local preview process:',p.pid)
