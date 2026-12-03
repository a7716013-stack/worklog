"""Run actual local checks; EXPECTED_SHA identifies the compiled source commit, not a dirty-tree substitute."""
from pathlib import Path
import subprocess,sys,json,os,datetime,hashlib
r=Path(__file__).resolve().parents[1]
action=sys.argv[1] if len(sys.argv)>1 else 'Regression'
sha=os.environ.get('EXPECTED_SHA','39d31f3337c56294f8c8fed002185a7716caada5')
projects=['MarketDataChecks','MarketRadarChecks','FinMindChecks','FinMindChecks/LegacySwing75Checks','PaperTradingChecks','StrategyCenterChecks','MarketRadarTrackingChecks','V2FoundationChecks','V2EvidenceChecks','V3ModelChecks','V3ResearchChecks','V3PitDatasetChecks','V3AuthorityChecks','V3RealDataChecks','V3ClosureChecks','V3ComponentDatasetChecks','V3AuthorityResolutionChecks','AuthCalendarChecks','Phase4UChecks']
def run(args,name):
 p=r/f'artifacts/phase4v-{name}.log'
 with p.open('w',encoding='utf-8') as f:result=subprocess.run(args,cwd=r,stdout=f,stderr=subprocess.STDOUT)
 print(name,result.returncode,flush=True)
 print('\n'.join(p.read_text(encoding='utf-8',errors='replace').splitlines()[-(40 if result.returncode else 3):]),flush=True)
 (r/f'artifacts/phase4v-{name}.exit.json').write_text(json.dumps(dict(exitCode=result.returncode,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),compiledSourceSha=sha,dirtyTreeEvidence='docs/phase4v/SourceManifest-Phase4V.json')),encoding='utf-8')
 if result.returncode:raise SystemExit(result.returncode)
def build(p):run(['dotnet','build',p,'-c','Release','--artifacts-path','artifacts/phase4v-regression-build','--disable-build-servers','-m:1','-p:UseSharedCompilation=false','-p:SourceRevisionId='+sha],p.replace('/','-')+'-build')
if action=='Regression':
 for p in (projects[projects.index(sys.argv[2]):] if len(sys.argv)>2 else projects):
  build('tests/'+p);name=p.split('/')[-1]
  extra=['--production'] if name=='AuthCalendarChecks' else []
  if name=='Phase4UChecks':extra=['artifacts/phase4v-legacy-execution-'+datetime.datetime.now().strftime('%Y%m%d%H%M%S'),hashlib.sha256(b'phase4v-regression-fixture').hexdigest()]
  run(['dotnet',f'artifacts/phase4v-regression-build/bin/{name}/release/{name}.dll']+extra,name)
elif action=='Publish':
 run(['dotnet','publish','src/WorkJournal.Api','-c','Release','-o','artifacts/preview334','--artifacts-path','artifacts/phase4v-publish-build','--disable-build-servers','-m:1','-p:UseSharedCompilation=false','-p:SourceRevisionId='+sha],'publish')
elif action=='CLI':build('src/WorkJournal.Evidence.Cli')
else:raise SystemExit('Regression | Publish | CLI')
