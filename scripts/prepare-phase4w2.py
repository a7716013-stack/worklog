from pathlib import Path
root=Path(__file__).resolve().parents[1]
for name in ['Domain','Application','Web','Api','Evidence.Cli']:
 p=root/f'src/WorkJournal.{name}/WorkJournal.{name}.csproj'
 s=p.read_text(encoding='utf-8-sig');p.write_text(s.replace('<Version>3.3.6</Version>','<Version>3.3.7</Version>'),encoding='utf-8')
p=root/'src/WorkJournal.Web/Security/LocalGuestHost.cs';s=p.read_text(encoding='utf-8-sig')
if 'or "WorkJournal_LocalGuest_337"' not in s:
 s=s.replace('or "WorkJournal_LocalGuest_336"','or "WorkJournal_LocalGuest_336" or "WorkJournal_LocalGuest_337"')
if '"WorkJournal_LocalGuest_337" => ' not in s:
 s=s.replace('database switch {','database switch { "WorkJournal_LocalGuest_337" => "WorkJournal.LocalGuest.337",')
p.write_text(s,encoding='utf-8')
s=(root/'Start-WorkJournal3360.ps1').read_text(encoding='utf-8-sig').replace('336','337').replace('3.3.6','3.3.7')
s=s.replace("$previewRoot=", "$env:Research4W2__Root=Join-Path $PSScriptRoot 'artifacts/phase4w2-runtime'\n$previewRoot=",1)
(root/'Start-WorkJournal3370.ps1').write_text(s,encoding='utf-8-sig')
p=root/'Start-WorkJournal.ps1';p.write_text(p.read_text(encoding='utf-8-sig').replace('Start-WorkJournal3360.ps1','Start-WorkJournal3370.ps1'),encoding='utf-8-sig')
print('Prepared version 3.3.7; isolated database/cookie 337; stable URL localhost:5214')
