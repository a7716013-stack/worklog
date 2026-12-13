"""Exact-source release staging. Historical 335/336 evidence is copied byte-for-byte, never regenerated."""
from pathlib import Path
import json,hashlib,sys,os,shutil,subprocess,zipfile
sys.stdout.reconfigure(encoding='utf-8',errors='replace');os.environ['PYTHONIOENCODING']='utf-8';os.environ['PYTHONUTF8']='1';os.environ['DOTNET_CLI_UI_LANGUAGE']='en'
r=Path(__file__).resolve().parents[1];action=sys.argv[1];baseline='f61df8de457ca9a284d102647c0759f53436d2ca'
base=r/'artifacts/release336-source-f61df8d/a7716013-stack-worklog-f61df8d'
def hashfile(p):return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def files():
 for directory in ['src','tests','docs','scripts','.github']:
  for p in (r/directory).rglob('*'):
   if directory=='docs' and 'phase4w2' not in p.parts and p.name not in ['api-v1.md','openapi-v1.json']:continue
   if p.is_file() and not any(x in p.parts for x in ['bin','obj','artifacts','node_modules','App_Data','__pycache__']) and p.suffix not in ['.log','.pyc','.user','.suo'] and not p.name.startswith(('.env','.dev.vars')):yield p
 for name in ['Start-WorkJournal.ps1','Start-WorkJournal3370.ps1','README.md','CHANGELOG.md']:yield r/name
if action=='Diff':
 changes=[]
 for p in sorted(set(files())):
  relative=p.relative_to(r).as_posix();old=base/relative
  try:content=p.read_text(encoding='utf-8');previous=old.read_text(encoding='utf-8') if old.exists() else None
  except UnicodeError:continue
  if previous is not None and content.lstrip('\ufeff')==previous.lstrip('\ufeff'):continue
  blob=content.encode('utf-8');changes.append(dict(path=relative,bytes=len(blob),sha256=hashfile(p),gitSha=hashlib.sha1(('blob '+str(len(blob))+'\0').encode()+blob).hexdigest()))
 (r/'artifacts/phase4w2-changed.json').write_text(json.dumps(changes,ensure_ascii=False,indent=2),encoding='utf-8');print(json.dumps(changes))
elif action=='Content':
 items=json.loads((r/'artifacts/phase4w2-changed.json').read_text(encoding='utf-8'));indexes=[int(x) for x in sys.argv[2].split(',')]
 print(json.dumps([dict(**items[i],content=(r/items[i]['path']).read_text(encoding='utf-8')) for i in indexes],ensure_ascii=True))
elif action=='Exact':
 sha=sys.argv[2];destination=r/('artifacts/release337-source-'+sha[:7])
 if not destination.exists():
  with zipfile.ZipFile(r/'artifacts/release337-source.zip') as archive:
   for name in archive.namelist():assert (destination/name).resolve().is_relative_to(destination.resolve())
   archive.extractall(destination)
 source=next(destination.iterdir());env=dict(os.environ,EXPECTED_SHA=sha)
 for p in ['src/WorkJournal.Evidence.Cli','tests/Phase4W2Checks']:
  subprocess.run(['dotnet','build',str(source/p),'-c','Release','-p:SourceRevisionId='+sha],cwd=r,env=env,check=True)
 with (r/'artifacts/phase4w2-exact-integration.log').open('w',encoding='utf-8') as log:
  completed=subprocess.run(['dotnet',str(source/'tests/Phase4W2Checks/bin/Release/net10.0/Phase4W2Checks.dll'),'--integration'],cwd=r,env=env,stdout=log,stderr=subprocess.STDOUT)
 assert completed.returncode==0,'Exact integration failed; inspect log'
 subprocess.run(['dotnet','publish',str(source/'src/WorkJournal.Api'),'-c','Release','-o',str(r/'artifacts/release337-package'),'-p:SourceRevisionId='+sha],cwd=r,env=env,check=True)
 (r/'artifacts/release337-source-sha.txt').write_text(sha,encoding='utf-8');print('Exact source built, integration/replay passed and package published: '+sha)
elif action=='Package':
 sha=sys.argv[2];package=r/'artifacts/release337-package';assert (r/'artifacts/release337-source-sha.txt').read_text().strip()==sha
 audit=json.loads((r/'artifacts/phase4w2-baseline-audit.json').read_text(encoding='utf-8'))
 assert all(hashfile(r/p).lower()==h.lower() for group in ['sourceFiles','documents'] for p,h in audit[group].items())
 original=r/(r/'artifacts/phase4w-current-root.txt').read_text().strip();hardening=r/(r/'artifacts/phase4w1-current-root.txt').read_text().strip()
 for src,dest in [(hardening,'phase4w1'),(original,'phase4w'),(Path(str(original)+'-oos'),'phase4w-oos'),(r/'artifacts/phase4v-runtime','phase4v')]:
  shutil.copytree(src,package/'Research'/dest,dirs_exist_ok=True,ignore=shutil.ignore_patterns('.pending-*'))
 print('Preserved historical evidence. No real/synthetic new dataset published as real research.')
elif action=='PreviewExact':
 shutil.copytree(r/'artifacts/release337-package',r/'artifacts/preview337',dirs_exist_ok=True);print('Exact package copied; caller must stop the confirmed local host first')
elif action=='OpenApi':
 source=r/'artifacts/api3100/openapi-v1.json';value=json.loads(source.read_text(encoding='utf-8'))
 assert '/api/v1/research/model-runs/{id}/controlled-readiness' in value['paths']
 shutil.copyfile(source,r/'docs/openapi-v1.json');print('Updated actual generated OpenAPI contract')
elif action=='PrepareDeploy':
 source=(r/'artifacts/deploy-phase4w1.ps1').read_text(encoding='utf-8-sig').replace('336','337').replace('3.3.6','3.3.7')
 source=source.replace("if($report.CodeCommitSha -ne $SourceSha){throw 'Hardening SHA mismatch'}","if($report.CodeCommitSha -ne 'f61df8de457ca9a284d102647c0759f53436d2ca'){throw 'Historical hardening identity changed'}")
 source=source.replace('artifacts/phase4w1-baseline-audit.json','artifacts/phase4w2-baseline-audit.json')
 (r/'artifacts/deploy-phase4w2.ps1').write_text(source,encoding='utf-8-sig')
 print('Prepared same-SHA deployment with preserved historical evidence and temporary access cleanup')
else:raise SystemExit('Unknown action')
