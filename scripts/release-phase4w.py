from pathlib import Path
import json,hashlib,sys,os,shutil,subprocess,zipfile
r=Path(__file__).resolve().parents[1];action=sys.argv[1];base=r/'artifacts/release334-source/a7716013-stack-worklog-39f7df7'
if action=='Diff':
 paths=[]
 for folder in ['src','tests','docs','scripts','.github']:
  for p in (r/folder).rglob('*'):
   if not p.is_file() or any(x in p.parts for x in ['bin','obj','artifacts','node_modules','App_Data','__pycache__']):continue
   if p.suffix in ['.log','.pyc','.user','.suo'] or p.name.startswith(('.env','.dev.vars')):continue
   if folder=='docs' and 'phase4w' not in p.parts and p.name not in ['api-v1.md','openapi-v1.json']:continue
   paths.append(p)
 paths.extend(r/n for n in ['Start-WorkJournal.ps1','Start-WorkJournal3350.ps1','CHANGELOG.md'])
 changes=[]
 for p in sorted(set(paths)):
  rel=p.relative_to(r).as_posix();old=base/rel
  try:content=p.read_text(encoding='utf-8');previous=old.read_text(encoding='utf-8') if old.exists() else None
  except UnicodeError:continue
  if previous is not None and content.lstrip('\ufeff')==previous.lstrip('\ufeff'):continue
  blob=content.encode('utf-8')
  changes.append(dict(path=rel,bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest(),gitSha=hashlib.sha1(('blob '+str(len(blob))+'\0').encode()+blob).hexdigest()))
 (r/'artifacts/phase4w-changed.json').write_text(json.dumps(changes,ensure_ascii=False,indent=2),encoding='utf-8')
 print(json.dumps(changes,ensure_ascii=False))
elif action=='Content':
 paths=json.loads((r/'artifacts/phase4w-changed.json').read_text())
 item=paths[int(sys.argv[2])];content=(r/item['path']).read_text(encoding='utf-8')
 print(json.dumps(dict(path=item['path'],content=content),ensure_ascii=True))
elif action=='CompactDocs':
 for p in (r/'docs/phase4w').glob('*.json'):
  if p.stat().st_size>100000:p.write_text(json.dumps(json.loads(p.read_text(encoding='utf-8')),ensure_ascii=False,separators=(',',':'))+'\n',encoding='utf-8')
elif action=='PrepareDeploy':
 source=(r/'artifacts/deploy-phase4v.ps1').read_text(encoding='utf-8-sig').replace('334','335').replace('3.3.4','3.3.5')
 start=source.index("$research=Join-Path")
 end=source.index('Compress-Archive',start)
 source=source[:start]+'''$research=Join-Path $package 'Research/phase4w'
foreach($folder in (Get-ChildItem $research -Directory)) {
 $manifest=Get-Content (Join-Path $folder.FullName 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
 foreach($file in @('request.json','report.json')) {
  if((Get-FileHash (Join-Path $folder.FullName $file) -Algorithm SHA256).Hash -ne $manifest.$file){throw 'Research manifest mismatch'}
 }
 $report=Get-Content (Join-Path $folder.FullName 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
 if($report.CodeCommitSha -ne $SourceSha){throw 'Research SHA mismatch'}
}
'''+source[end:]
 (r/'artifacts/deploy-phase4w.ps1').write_text(source,encoding='utf-8-sig')
elif action=='Exact':
 sha=sys.argv[2];archive=r/'artifacts/release335-source.zip';destination=r/('artifacts/release335-source-'+sha[:7])
 if not destination.exists():
  with zipfile.ZipFile(archive) as z:z.extractall(destination)
 source=next(destination.iterdir())
 env=dict(os.environ,EXPECTED_SHA=sha,PHASE4W_CLI=str(r/'artifacts/release335-cli/WorkJournal.Evidence.Cli.dll'))
 subprocess.run(['dotnet','build',str(source/'src/WorkJournal.Evidence.Cli'),'-c','Release','-o',str(r/'artifacts/release335-cli'),'-p:SourceRevisionId='+sha],cwd=r,env=env,check=True)
 for step in ['Refresh','Replay','OOS']:subprocess.run([sys.executable,'scripts/verify-phase4w.py',step],cwd=r,env=env,check=True)
 subprocess.run(['dotnet','publish',str(source/'src/WorkJournal.Api'),'-c','Release','-o',str(r/'artifacts/release335-package'),'-p:SourceRevisionId='+sha],cwd=r,env=env,check=True)
 (r/'artifacts/release335-source-sha.txt').write_text(sha,encoding='utf-8')
elif action=='Package':
 sha=sys.argv[2];package=r/'artifacts/release335-package';runtime=r/(r/'artifacts/phase4w-current-root.txt').read_text().strip()
 for p in runtime.glob('*/report.json'):
  report=json.loads(p.read_text());assert report['CodeCommitSha']==sha and report['EvidenceClass']=='Synthetic'
  manifest=json.loads((p.parent/'manifest.json').read_text())
  assert all(hashlib.sha256((p.parent/f).read_bytes()).hexdigest().upper()==h for f,h in manifest.items())
 shutil.copytree(runtime,package/'Research/phase4w',dirs_exist_ok=True)
 shutil.copytree(Path(str(runtime)+'-oos'),package/'Research/phase4w-oos',dirs_exist_ok=True)
 shutil.copytree(r/'artifacts/phase4v-runtime',package/'Research/phase4v',dirs_exist_ok=True)
 print('Bundled same-SHA model research and separately versioned historical Phase4V evidence')
else:raise SystemExit('Unknown action')
