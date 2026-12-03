from pathlib import Path
import subprocess,sys,json,datetime,os
r=Path(__file__).resolve().parents[1]
action=sys.argv[1] if len(sys.argv)>1 else 'Core'
sha='69eb9ae978282ba543b481bbeb704052011058a1' # Baseline only; local changes bound separately.
projects=['MarketDataChecks','MarketRadarChecks','FinMindChecks','FinMindChecks/LegacySwing75Checks','PaperTradingChecks','StrategyCenterChecks','MarketRadarTrackingChecks','V2FoundationChecks','V2EvidenceChecks','V3ModelChecks','V3ResearchChecks','V3PitDatasetChecks','V3AuthorityChecks','V3RealDataChecks','V3ClosureChecks','V3ComponentDatasetChecks','V3AuthorityResolutionChecks']
def run(args,name):
    path=r/f'artifacts/phase4u-{name}.log'
    with path.open('w',encoding='utf-8') as log:res=subprocess.run(args,cwd=r,stdout=log,stderr=subprocess.STDOUT)
    print(name,res.returncode,flush=True)
    print('\n'.join(path.read_text(encoding='utf-8',errors='replace').splitlines()[-(70 if res.returncode else 5):]),flush=True)
    (r/f'artifacts/phase4u-{name}.exit.json').write_text(json.dumps(dict(exitCode=res.returncode,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),baseSha=sha,sourceManifest='phase4u-source-manifest.json')),encoding='utf-8')
    if res.returncode:raise SystemExit(res.returncode)
def build(project):run(['dotnet','build',project,'-c','Release','--artifacts-path','artifacts/phase4u-build','--disable-build-servers','-p:UseSharedCompilation=false','-p:SourceRevisionId='+sha],project.replace('/','-')+'-build')
if action=='Core':
    build('tests/Phase4UChecks')
    manifest=json.loads((r/'artifacts/phase4u-source-manifest.json').read_text(encoding='utf-8'))
    target='artifacts/phase4u-execution' if not (r/'artifacts/phase4u-execution').exists() else 'artifacts/phase4u-execution-'+datetime.datetime.now().strftime('%Y%m%d%H%M%S')
    run(['dotnet','artifacts/phase4u-build/bin/Phase4UChecks/release/Phase4UChecks.dll',target,manifest['workingTreeDigest']],'core')
    (r/'artifacts/phase4u-execution-current.json').write_text(json.dumps(dict(root=target)),encoding='utf-8')
if action=='Build':
    for p in ['WorkJournal.sln','tests/ApiContractChecks','tests/AuthCalendarChecks']+['tests/'+p for p in projects]:build(p)
if action=='ApiBuild':build('tests/ApiContractChecks')
if action=='Api':run(['dotnet','artifacts/phase4u-build/bin/ApiContractChecks/release/ApiContractChecks.dll','--sql'],'api')
if action=='Identity':run(['dotnet','artifacts/phase4u-build/bin/AuthCalendarChecks/release/AuthCalendarChecks.dll','--production'],'identity')
if action=='Regression':
    for p in projects:
        name=p.split('/')[-1];run(['dotnet',f'artifacts/phase4u-build/bin/{name}/release/{name}.dll'],name)
if action=='Publish':run(['dotnet','publish','src/WorkJournal.Api','-c','Release','-o','artifacts/preview333-guest-live','--artifacts-path','artifacts/phase4u-publish-build','--disable-build-servers','-p:UseSharedCompilation=false','-p:SourceRevisionId='+sha],'publish')
if action=='Start':
    out=(r/'artifacts/local-phase4u.log').open('w');err=(r/'artifacts/local-phase4u-error.log').open('w')
    p=subprocess.Popen(['powershell.exe','-NoProfile','-ExecutionPolicy','Bypass','-File',str(r/'Start-WorkJournal3330.ps1')],cwd=r,stdout=out,stderr=err,creationflags=subprocess.CREATE_NO_WINDOW)
    print('Local preview process:',p.pid)
