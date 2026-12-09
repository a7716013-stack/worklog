from pathlib import Path
import subprocess,sys,json,hashlib,datetime,os,time
sys.stdout.reconfigure(encoding='utf-8',errors='replace')
os.environ['PYTHONIOENCODING']='utf-8'
os.environ['DOTNET_CLI_UI_LANGUAGE']='en'
r=Path(__file__).resolve().parents[1];action=sys.argv[1];sha=os.environ.get('EXPECTED_SHA','0'*40)
def run(command,name):
 start=time.monotonic();p=r/f'artifacts/phase4w1-{name}.log'
 with p.open('w',encoding='utf-8') as f:result=subprocess.run(command,cwd=r,stdout=f,stderr=subprocess.STDOUT)
 text=p.read_text(encoding='utf-8',errors='replace');print('\n'.join(text.splitlines()[-15:]),flush=True)
 (r/f'artifacts/phase4w1-{name}.exit.json').write_text(json.dumps(dict(exitCode=result.returncode,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),seconds=time.monotonic()-start,codeCommitSha=sha,sourceStatus='UNCOMMITTED_WORKING_TREE' if sha=='0'*40 else 'COMMIT',logSha256=hashlib.sha256(p.read_bytes()).hexdigest())),encoding='utf-8')
 if result.returncode:raise SystemExit(result.returncode)
cli=['dotnet',os.environ.get('PHASE4W1_CLI','src/WorkJournal.Evidence.Cli/bin/Release/net10.0/WorkJournal.Evidence.Cli.dll')]
if action=='Core':
 run(['dotnet','build','tests/Phase4W1Checks','-c','Release','-p:SourceRevisionId='+sha],'core-build')
 run(['dotnet','tests/Phase4W1Checks/bin/Release/net10.0/Phase4W1Checks.dll'],'core')
elif action=='Build':
 for project in ['WorkJournal.sln','src/WorkJournal.Evidence.Cli','tests/ApiContractChecks']:
  run(['dotnet','build',project,'-c','Release','-p:SourceRevisionId='+sha],'build-'+Path(project).stem)
elif action=='Api':run(['dotnet','tests/ApiContractChecks/bin/Release/net10.0/ApiContractChecks.dll','--sql'],'api')
elif action=='Publish':run(['dotnet','publish','src/WorkJournal.Api','-c','Release','-o','artifacts/preview336','-p:SourceRevisionId='+sha],'publish')
elif action=='Research':
 source=(r/'artifacts/phase4w-current-root.txt').read_text().strip();folder=next(p for p in (r/source).iterdir() if not p.name.startswith('.'))
 target='artifacts/phase4w1-runtime-'+datetime.datetime.now().strftime('%Y%m%d%H%M%S')
 run(cli+['--phase4w1-run',source,source+'-oos',target,folder.name,sha],'research')
 (r/'artifacts/phase4w1-current-root.txt').write_text(target,encoding='utf-8')
elif action=='Replay':
 source=(r/'artifacts/phase4w-current-root.txt').read_text().strip();target=(r/'artifacts/phase4w1-current-root.txt').read_text().strip()
 folder=next(p for p in (r/source).iterdir() if not p.name.startswith('.'))
 run(cli+['--phase4w1-replay',source,source+'-oos',target,folder.name],'replay')
elif action=='Regression':
 # Reuse the established suite without running Refresh or OOS, which would create new historical evidence.
 run([sys.executable,'scripts/verify-phase4w.py','Regression'],'regression')
 run([sys.executable,'scripts/verify-phase4w.py','Core'],'legacy-core')
 for name in ['HomeDashboardChecks','InvestmentInsightsChecks']:
  run(['dotnet','build','tests/'+name,'-c','Release','-p:SourceRevisionId='+sha],name+'-build')
  run(['dotnet',f'tests/{name}/bin/Release/net10.0/{name}.dll'],name)
elif action=='Validate':
 for stage in ['Build','Core','Api','Regression','Research','Replay','Publish']:
  run([sys.executable,'scripts/verify-phase4w1.py',stage],'stage-'+stage)
elif action=='BrowserLegacy':
 for phase in ['u','v','w']:
  path=r/f'tests/phase4{phase}_browser_test.py';s=path.read_text(encoding='utf-8-sig')
  for version in ['3.3.3','3.3.4','3.3.5']:s=s.replace(version,'3.3.6')
  for cookie in ['333','334','335']:s=s.replace('WorkJournal.LocalGuest.'+cookie,'WorkJournal.LocalGuest.336')
  s=s.replace('artifacts/phase4'+phase+'-browser.json','artifacts/phase4w1-legacy-'+phase+'-browser.json').replace('artifacts/phase4u-legacy-browser.json','artifacts/phase4w1-legacy-t-browser.json')
  exec(compile(s,str(path),'exec'),{'__file__':str(path),'__name__':'__main__'})
elif action=='Guest':
 path=r/'artifacts/guest-live-browser.py';s=path.read_text(encoding='utf-8-sig').replace('WorkJournal.LocalGuest.333','WorkJournal.LocalGuest.336').replace('guest-live-browser.json','guest-live336-browser.json').replace('guest-live-stock.png','guest-live336-stock.png')
 exec(compile(s,str(path),'exec'),{'__file__':str(path),'__name__':'__main__'})
else:raise SystemExit('Unknown action')
