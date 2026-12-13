from pathlib import Path
import subprocess,sys,json,hashlib,datetime,os,time
sys.stdout.reconfigure(encoding='utf-8',errors='replace');os.environ['PYTHONIOENCODING']='utf-8';os.environ['DOTNET_CLI_UI_LANGUAGE']='en';os.environ['PYTHONUTF8']='1'
r=Path(__file__).resolve().parents[1];action=sys.argv[1];sha=os.environ.get('EXPECTED_SHA','0'*40)
(r/'artifacts').mkdir(exist_ok=True)
def run(command,name):
 start=time.monotonic();p=r/f'artifacts/phase4w2-{name}.log'
 with p.open('w',encoding='utf-8') as f:result=subprocess.run(command,cwd=r,stdout=f,stderr=subprocess.STDOUT)
 lines=p.read_text(encoding='utf-8',errors='replace').splitlines();print('\n'.join(lines[-20:]),flush=True)
 receipt=dict(exitCode=result.returncode,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),seconds=time.monotonic()-start,codeCommitSha=sha,sourceStatus='UNCOMMITTED_WORKING_TREE' if sha=='0'*40 else 'COMMIT',logSha256=hashlib.sha256(p.read_bytes()).hexdigest(),passed=sum((x.startswith('PASS ') or x.startswith('PASS:')) and '; FAIL ' not in x for x in lines))
 (r/f'artifacts/phase4w2-{name}.exit.json').write_text(json.dumps(receipt),encoding='utf-8')
 if result.returncode:raise SystemExit(result.returncode)
if action=='Core':
 run(['dotnet','build','tests/Phase4W2Checks','-c','Release','-p:SourceRevisionId='+sha],'core-build')
 run(['dotnet','tests/Phase4W2Checks/bin/Release/net10.0/Phase4W2Checks.dll'],'core')
elif action=='Build':
 for p in ['WorkJournal.sln','src/WorkJournal.Evidence.Cli','tests/ApiContractChecks']:run(['dotnet','build',p,'-c','Release','-p:SourceRevisionId='+sha],'build-'+Path(p).stem)
elif action=='Api':run(['dotnet','tests/ApiContractChecks/bin/Release/net10.0/ApiContractChecks.dll','--sql'],'api')
elif action=='Integration':run(['dotnet','tests/Phase4W2Checks/bin/Release/net10.0/Phase4W2Checks.dll','--integration'],'integration')
elif action=='Cli':
 run(['dotnet','build','src/WorkJournal.Evidence.Cli','-c','Release','-p:SourceRevisionId='+sha],'cli-build')
 results=[]
 for index,values in enumerate([(19,5,.9),(20,4,.9),(20,5,.899),(1,1,.1),(20,5,.9)]):
  p=r/f'artifacts/phase4w2-cli-policy-{index}.json';p.write_text(json.dumps(dict(Version='ClosedPositionCycles-v1',MinimumClosedCycles=values[0],MinimumInstruments=values[1],MinimumCoverage=values[2])),encoding='utf-8')
  start=time.monotonic();result=subprocess.run(['dotnet','src/WorkJournal.Evidence.Cli/bin/Release/net10.0/WorkJournal.Evidence.Cli.dll','--phase4w2-check-policy',str(p)],cwd=r,capture_output=True,text=True)
  expected=0 if index==4 else 1
  assert result.returncode==expected,(index,result.stdout,result.stderr)
  results.append(dict(input=list(values),expectedExit=expected,actualExit=result.returncode,seconds=time.monotonic()-start,outputDigest=hashlib.sha256((result.stdout+result.stderr).encode()).hexdigest()))
  print('PASS actual CLI sample policy '+str(values),flush=True)
 (r/'artifacts/phase4w2-cli.json').write_text(json.dumps(dict(codeCommitSha=sha,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),checks=results,status='PASS'),indent=2),encoding='utf-8')
elif action=='BrowserLegacy':
 for phase in ['u','v','w','w1']:
  path=r/f'tests/phase4{phase}_browser_test.py';s=path.read_text(encoding='utf-8-sig').replace('.read_text()',".read_text(encoding='utf-8-sig')")
  for version in ['3.3.3','3.3.4','3.3.5','3.3.6']:s=s.replace(version,'3.3.7')
  for cookie in ['333','334','335','336']:s=s.replace('WorkJournal.LocalGuest.'+cookie,'WorkJournal.LocalGuest.337')
  s=s.replace('artifacts/phase4'+phase+'-browser.json','artifacts/phase4w2-legacy-'+phase+'-browser.json').replace('artifacts/phase4u-legacy-browser.json','artifacts/phase4w2-legacy-t-browser.json')
  exec(compile(s,str(path),'exec'),{'__file__':str(path),'__name__':'__main__'})
elif action=='Guest':
 path=r/'artifacts/guest-live-browser.py';s=path.read_text(encoding='utf-8-sig').replace('WorkJournal.LocalGuest.333','WorkJournal.LocalGuest.337').replace('guest-live-browser.json','guest-live337-browser.json').replace('guest-live-stock.png','guest-live337-stock.png')
 exec(compile(s,str(path),'exec'),{'__file__':str(path),'__name__':'__main__'})
elif action=='Browser':run([sys.executable,'tests/phase4w2_browser_test.py'],'browser')
elif action=='Regression':
 for step in ['Regression','Core']:run([sys.executable,'scripts/verify-phase4w1.py',step],'legacy-'+step)
elif action=='LegacyReplay':
 original=(r/'artifacts/phase4w-current-root.txt').read_text(encoding='utf-8').strip();derived=(r/'artifacts/phase4w1-current-root.txt').read_text(encoding='utf-8').strip()
 runid=next(p.name for p in (r/original).iterdir() if not p.name.startswith('.'))
 cli=['dotnet',os.environ.get('PHASE4W2_CLI','src/WorkJournal.Evidence.Cli/bin/Release/net10.0/WorkJournal.Evidence.Cli.dll')]
 run(cli+['--phase4w-replay',original,runid],'historical-model-replay')
 run(cli+['--phase4w1-replay',original,original+'-oos',derived,runid],'historical-hardening-replay')
elif action=='Publish':run(['dotnet','publish','src/WorkJournal.Api','-c','Release','-o','artifacts/preview337','-p:SourceRevisionId='+sha],'publish')
else:raise SystemExit('Unknown action')
