"""Release staging for 3.3.6. Original Phase4W/OOS archives are copied unchanged, never refreshed."""
from pathlib import Path
import json,hashlib,sys,os,shutil,subprocess,zipfile,datetime
sys.stdout.reconfigure(encoding='utf-8',errors='replace');os.environ['PYTHONIOENCODING']='utf-8';os.environ['DOTNET_CLI_UI_LANGUAGE']='en'
r=Path(__file__).resolve().parents[1];action=sys.argv[1];baseline='70128f70394236f44545eaf3ed3ca4ed2c45ec0e'
base=r/'artifacts/release335-source-70128f7/a7716013-stack-worklog-70128f7'
def hashfile(p):return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def validate(folder,names):
 manifest=json.loads((folder/'manifest.json').read_text(encoding='utf-8-sig'))
 assert set(manifest)==set(names)
 assert all(hashfile(folder/name)==manifest[name] for name in names)
if action=='Diff':
 paths=[]
 for directory in ['src','tests','docs','scripts','.github']:
  for p in (r/directory).rglob('*'):
   if not p.is_file() or any(x in p.parts for x in ['bin','obj','artifacts','node_modules','App_Data','__pycache__']):continue
   if p.suffix in ['.log','.pyc','.user','.suo'] or p.name.startswith(('.env','.dev.vars')):continue
   if directory=='docs' and 'phase4w1' not in p.parts and p.name not in ['api-v1.md','openapi-v1.json']:continue
   paths.append(p)
 paths.extend(r/name for name in ['Start-WorkJournal.ps1','Start-WorkJournal3360.ps1','README.md','CHANGELOG.md'])
 changes=[]
 for p in sorted(set(paths)):
  relative=p.relative_to(r).as_posix();old=base/relative
  try:content=p.read_text(encoding='utf-8');previous=old.read_text(encoding='utf-8') if old.exists() else None
  except UnicodeError:continue
  if previous is not None and content.lstrip('\ufeff')==previous.lstrip('\ufeff'):continue
  blob=content.encode('utf-8')
  changes.append(dict(path=relative,bytes=len(blob),sha256=hashfile(p),gitSha=hashlib.sha1(('blob '+str(len(blob))+'\0').encode()+blob).hexdigest()))
 (r/'artifacts/phase4w1-changed.json').write_text(json.dumps(changes,ensure_ascii=False,indent=2),encoding='utf-8');print(json.dumps(changes))
elif action=='Content':
 item=json.loads((r/'artifacts/phase4w1-changed.json').read_text())[int(sys.argv[2])]
 content=(r/item['path']).read_text(encoding='utf-8')
 offset=int(sys.argv[3]) if len(sys.argv)>3 else 0;length=int(sys.argv[4]) if len(sys.argv)>4 else len(content)
 print(json.dumps(dict(path=item['path'],totalCharacters=len(content),offset=offset,content=content[offset:offset+length]),ensure_ascii=True))
elif action=='Exact':
 sha=sys.argv[2];destination=r/('artifacts/release336-source-'+sha[:7])
 if not destination.exists():
  with zipfile.ZipFile(r/'artifacts/release336-source.zip') as archive:
   for name in archive.namelist():
    target=(destination/name).resolve();assert target.is_relative_to(destination.resolve())
   archive.extractall(destination)
 source=next(destination.iterdir());env=dict(os.environ,EXPECTED_SHA=sha,PHASE4W1_CLI=str(r/'artifacts/release336-cli/WorkJournal.Evidence.Cli.dll'))
 subprocess.run(['dotnet','build',str(source/'src/WorkJournal.Evidence.Cli'),'-c','Release','-o',str(r/'artifacts/release336-cli'),'-p:SourceRevisionId='+sha],cwd=r,env=env,check=True)
 for step in ['Research','Replay']:subprocess.run([sys.executable,'scripts/verify-phase4w1.py',step],cwd=r,env=env,check=True)
 subprocess.run(['dotnet','publish',str(source/'src/WorkJournal.Api'),'-c','Release','-o',str(r/'artifacts/release336-package'),'-p:SourceRevisionId='+sha],cwd=r,env=env,check=True)
 (r/'artifacts/release336-source-sha.txt').write_text(sha,encoding='utf-8')
elif action=='Package':
 sha=sys.argv[2];package=r/'artifacts/release336-package';runtime=r/(r/'artifacts/phase4w1-current-root.txt').read_text().strip()
 assert (r/'artifacts/release336-source-sha.txt').read_text().strip()==sha
 for folder in runtime.iterdir():
  if folder.name.startswith('.'):continue
  validate(folder,['registration.json','report.json']);report=json.loads((folder/'report.json').read_text());assert report['CodeCommitSha']==sha and report['EvidenceClass']=='Synthetic'
 original=r/(r/'artifacts/phase4w-current-root.txt').read_text().strip();audit=json.loads((r/'artifacts/phase4w1-baseline-audit.json').read_text())
 assert all(hashfile(r/p).lower()==h.lower() for p,h in audit['sourceFiles'].items())
 for src,dest in [(runtime,'phase4w1'),(original,'phase4w'),(Path(str(original)+'-oos'),'phase4w-oos'),(r/'artifacts/phase4v-runtime','phase4v')]:
  shutil.copytree(src,package/'Research'/dest,dirs_exist_ok=True,ignore=shutil.ignore_patterns('.pending-*'))
 print('Bundled same-SHA Phase4W1; preserved original Phase4W/OOS and Phase4V evidence')
elif action=='PrepareDeploy':
 source=(r/'artifacts/deploy-phase4w.ps1').read_text(encoding='utf-8-sig').replace('335','336').replace('3.3.5','3.3.6')
 start=source.index("$research=Join-Path");end=source.index('Compress-Archive',start)
 source=source[:start]+'''$research=Join-Path $package 'Research/phase4w1'
foreach($folder in (Get-ChildItem $research -Directory)) {
 $manifest=Get-Content (Join-Path $folder.FullName 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
 foreach($file in @('registration.json','report.json')) {
  if((Get-FileHash (Join-Path $folder.FullName $file) -Algorithm SHA256).Hash -ne $manifest.$file){throw 'Hardening manifest mismatch'}
 }
 $report=Get-Content (Join-Path $folder.FullName 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
 if($report.CodeCommitSha -ne $SourceSha){throw 'Hardening SHA mismatch'}
}
$audit=Get-Content artifacts/phase4w1-baseline-audit.json -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($entry in $audit.sourceFiles.PSObject.Properties) {
 if((Get-FileHash -LiteralPath (Join-Path $root $entry.Name) -Algorithm SHA256).Hash -ne $entry.Value){throw 'Historical evidence changed'}
}
'''+source[end:]
 (r/'artifacts/deploy-phase4w1.ps1').write_text(source,encoding='utf-8-sig')
elif action=='PreviewExact':
 # Execute only after stopping the confirmed local host; no process management or production mutations here.
 package=r/'artifacts/release336-package';target=r/'artifacts/preview336';shutil.copytree(package,target,dirs_exist_ok=True)
 print('Exact release package copied to isolated local preview336')
else:raise SystemExit('Unknown action')
