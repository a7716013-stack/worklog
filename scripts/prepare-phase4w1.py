"""Idempotent local 3.3.6 delivery wiring; never modifies historical research evidence."""
from pathlib import Path
r=Path(__file__).resolve().parents[1]
def replace(path,old,new):
 p=r/path;s=p.read_text(encoding='utf-8-sig');p.write_text(s.replace(old,new),encoding='utf-8')
for project in ['Domain','Application','Web','Api','Evidence.Cli']:
 replace(f'src/WorkJournal.{project}/WorkJournal.{project}.csproj','<Version>3.3.5</Version>','<Version>3.3.6</Version>')
replace('tests/ApiContractChecks/Program.cs','=="3.3.5","release version"','=="3.3.6","release version"')
replace('src/WorkJournal.Api/Services/ModelResearchReadService.cs','new("3.3.5",runs.Length','new("3.3.6",runs.Length')
p=r/'src/WorkJournal.Web/Security/LocalGuestHost.cs';s=p.read_text(encoding='utf-8-sig')
if '"WorkJournal_LocalGuest_336"' not in s:
 s=s.replace('or "WorkJournal_LocalGuest_335"','or "WorkJournal_LocalGuest_335" or "WorkJournal_LocalGuest_336"')
 s=s.replace('database switch {','database switch { "WorkJournal_LocalGuest_336" => "WorkJournal.LocalGuest.336",')
 p.write_text(s,encoding='utf-8')
s=(r/'Start-WorkJournal3350.ps1').read_text(encoding='utf-8-sig').replace('335','336').replace('3.3.5','3.3.6')
s=s.replace('$previewRoot=',"$env:Research4W1__Root=Join-Path $PSScriptRoot ((Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'artifacts/phase4w1-current-root.txt')).Trim())\n$previewRoot=")
(r/'Start-WorkJournal3360.ps1').write_text(s,encoding='utf-8-sig')
replace('Start-WorkJournal.ps1','Start-WorkJournal3350.ps1','Start-WorkJournal3360.ps1')
s=(r/'artifacts/start-local335.ps1').read_text(encoding='utf-8-sig').replace('335','336').replace('3.3.5','3.3.6').replace('(334|336)','(334|335|336)')
(r/'artifacts/start-local336.ps1').write_text(s,encoding='utf-8-sig')
p=r/'.github/workflows/ci.yml';s=p.read_text(encoding='utf-8-sig')
if 'tests/Phase4W1Checks' not in s:
 line=next(line for line in s.splitlines() if 'dotnet run --project tests/Phase4WChecks' in line)
 s=s.replace(line,line+'\n'+line.replace('Phase4WChecks','Phase4W1Checks').replace('phase4w.log','phase4w1.log'));p.write_text(s,encoding='utf-8')
# Original eight-tab regression stays intact; count only its original tablist now that a second tablist exists.
replace('tests/phase4w_browser_test.py',"panel.get_by_role('tab').count()==8","panel.get_by_role('tablist',name='模型研究工作台').get_by_role('tab').count()==8")
print('3.3.6 version, CI core gate, isolated 336 DB/cookie, fixed localhost:5214 wired')
