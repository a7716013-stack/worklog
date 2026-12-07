from pathlib import Path
import subprocess,sys,json,hashlib,datetime,os,uuid,re
r=Path(__file__).resolve().parents[1]
action=sys.argv[1] if len(sys.argv)>1 else 'Core'
sha=os.environ.get('EXPECTED_SHA','0'*40)
def run(args,name):
 p=r/f'artifacts/phase4w-{name}.log'
 with p.open('w',encoding='utf-8') as f: result=subprocess.run(args,cwd=r,stdout=f,stderr=subprocess.STDOUT)
 print('\n'.join(p.read_text(encoding='utf-8',errors='replace').splitlines()[-20:]),flush=True)
 (r/f'artifacts/phase4w-{name}.exit.json').write_text(json.dumps(dict(exitCode=result.returncode,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),codeCommitSha=sha,sourceStatus='UNCOMMITTED_WORKING_TREE' if sha=='0'*40 else 'COMMIT')),encoding='utf-8')
 if result.returncode:raise SystemExit(result.returncode)
cli=['dotnet',os.environ.get('PHASE4W_CLI','src/WorkJournal.Evidence.Cli/bin/Release/net10.0/WorkJournal.Evidence.Cli.dll')]
if action=='Fixture':
 files=sorted(p for p in (r/'src').rglob('*.cs') if not any(x in p.parts for x in ['obj','bin']))
 digest=hashlib.sha256(''.join(p.relative_to(r).as_posix()+hashlib.sha256(p.read_bytes()).hexdigest() for p in files).encode()).hexdigest()
 root='artifacts/phase4w-runtime-'+datetime.datetime.now().strftime('%Y%m%d%H%M%S')
 run(cli+['--phase4w-fixture',root,sha,digest],'fixture')
 (r/'artifacts/phase4w-current-root.txt').write_text(root,encoding='utf-8')
elif action=='Refresh':
 old=(r/'artifacts/phase4w-current-root.txt').read_text(encoding='utf-8')
 folder=next(p for p in (r/old).iterdir() if not p.name.startswith('.'))
 source=(folder/'request.json').read_text(encoding='utf-8-sig')
 audit=json.loads((r/'artifacts/phase4w-baseline-audit.json').read_text())
 diagnostics=[dict(FeatureCode=x['FeatureCode'],FoldId=x['FoldId'],Method=x['Method'],SampleCount=x['SampleCount'],UniqueCount=x['UniqueCount'],BlockingReasons=x['BlockingReason'],InputDigest=x['InputDigest']) for x in audit['blocked']]
 source=re.sub(r'"RunId"\s*:\s*"[^"]+"','"RunId": "'+str(uuid.uuid4())+'"',source,count=1)
 source=re.sub(r'"CodeCommitSha"\s*:\s*"[^"]+"','"CodeCommitSha": "'+sha+'"',source,count=1)
 files=sorted(p for p in (r/'src').rglob('*.cs') if not any(x in p.parts for x in ['obj','bin']))
 tree=hashlib.sha256(''.join(p.relative_to(r).as_posix()+hashlib.sha256(p.read_bytes()).hexdigest() for p in files).encode()).hexdigest()
 source=re.sub(r'"WorkingTreeDigest"\s*:\s*"[^"]+"','"WorkingTreeDigest": "'+tree+'"',source,count=1)
 source=re.sub(r',?\s*"Diagnostics"\s*:\s*\[[\s\S]*?\]\s*(?=\n?\})','',source)
 source=source.rstrip()[:-1]+',"Diagnostics":'+json.dumps(diagnostics)+'}'
 request=r/'artifacts/phase4w-refreshed-request.json';request.write_text(source,encoding='utf-8')
 root='artifacts/phase4w-runtime-'+datetime.datetime.now().strftime('%Y%m%d%H%M%S')
 run(cli+['--phase4w-run',str(request),root],'refresh')
 (r/'artifacts/phase4w-current-root.txt').write_text(root,encoding='utf-8')
elif action=='BrowserLegacy':
 for phase in ['u','v']:
  path=r/f'tests/phase4{phase}_browser_test.py'
  source=path.read_text(encoding='utf-8-sig').replace("'3.3.3'","'3.3.5'").replace("'3.3.4'","'3.3.5'").replace('version 3.3.3','version 3.3.5').replace('version 3.3.4','version 3.3.5').replace('WorkJournal.LocalGuest.333','WorkJournal.LocalGuest.335').replace('WorkJournal.LocalGuest.334','WorkJournal.LocalGuest.335')
  source=source.replace('artifacts/phase4'+phase+'-browser.json','artifacts/phase4w-legacy-'+phase+'-browser.json').replace('artifacts/phase4u-legacy-browser.json','artifacts/phase4w-legacy-t-browser.json')
  exec(compile(source,str(path),'exec'),{'__file__':str(path),'__name__':'__main__'})
elif action=='Guest':
 path=r/'artifacts/guest-live-browser.py'
 source=path.read_text(encoding='utf-8-sig').replace('WorkJournal.LocalGuest.333','WorkJournal.LocalGuest.335').replace('guest-live-browser.json','guest-live335-browser.json').replace('guest-live-stock.png','guest-live335-stock.png')
 exec(compile(source,str(path),'exec'),{'__file__':str(path),'__name__':'__main__'})
elif action=='Core':
 run(['dotnet','build','tests/Phase4WChecks','-c','Release'],'core-build')
 run(['dotnet','tests/Phase4WChecks/bin/Release/net10.0/Phase4WChecks.dll'],'core')
elif action=='Api':
 run(['dotnet','tests/ApiContractChecks/bin/Release/net10.0/ApiContractChecks.dll','--sql'],'api')
elif action=='Publish':
 run(['dotnet','publish','src/WorkJournal.Api','-c','Release','-o','artifacts/preview335','-p:SourceRevisionId='+sha],'publish')
elif action=='Regression':
 projects=['MarketDataChecks','MarketRadarChecks','FinMindChecks','FinMindChecks/LegacySwing75Checks','PaperTradingChecks','StrategyCenterChecks','MarketRadarTrackingChecks','V2FoundationChecks','V2EvidenceChecks','V3ModelChecks','V3ResearchChecks','V3PitDatasetChecks','V3AuthorityChecks','V3RealDataChecks','V3ClosureChecks','V3ComponentDatasetChecks','V3AuthorityResolutionChecks','AuthCalendarChecks','Phase4UChecks','Phase4VChecks']
 for project in projects:
  name=project.split('/')[-1]
  run(['dotnet','build','tests/'+project,'-c','Release','-p:SourceRevisionId='+sha],name+'-build')
  extra=['--production'] if name=='AuthCalendarChecks' else []
  if name=='Phase4UChecks':extra=['artifacts/phase4w-legacy-execution-'+datetime.datetime.now().strftime('%Y%m%d%H%M%S'),hashlib.sha256(b'phase4w-regression').hexdigest()]
  run(['dotnet',f'tests/{project}/bin/Release/net10.0/{name}.dll']+extra,name)
elif action in ['Replay','OOS']:
 root=(r/'artifacts/phase4w-current-root.txt').read_text(encoding='utf-8')
 folder=next(p for p in (r/root).iterdir() if not p.name.startswith('.'))
 command=['--phase4w-replay',root,folder.name] if action=='Replay' else ['--phase4w-synthetic-oos',root,folder.name,root+'-oos']
 run(cli+command,action.lower())
else:raise SystemExit('Core | Fixture | Replay | OOS')
