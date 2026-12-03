from pathlib import Path
import json, hashlib, datetime
r=Path(__file__).resolve().parents[1]
def edit(name, old, new):
    p=r/name
    text=p.read_text(encoding='utf-8-sig')
    if new in text:return
    if old not in text:raise RuntimeError('Missing edit anchor: '+name)
    p.write_text(text.replace(old,new),encoding='utf-8')
for project in ['Api','Application','Domain','Web','Evidence.Cli']:
    edit(f'src/WorkJournal.{project}/WorkJournal.{project}.csproj','<Version>3.3.2</Version>','<Version>3.3.3</Version>')
edit('tests/ApiContractChecks/Program.cs','GetValue<string>()=="3.3.2","release version"','GetValue<string>()=="3.3.3","release version"')
edit('src/WorkJournal.Web/Security/LocalGuestHost.cs','("WorkJournal_LocalGuest_331" or "WorkJournal_LocalGuest_332")','("WorkJournal_LocalGuest_331" or "WorkJournal_LocalGuest_332" or "WorkJournal_LocalGuest_333")')
edit('src/WorkJournal.Web/Security/LocalGuestHost.cs','var cookie = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("JournalDatabase")).InitialCatalog == "WorkJournal_LocalGuest_332" ? "WorkJournal.LocalGuest.332" : "WorkJournal.LocalGuest.331";',
'''var database = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("JournalDatabase")).InitialCatalog;
        var cookie = database switch { "WorkJournal_LocalGuest_333" => "WorkJournal.LocalGuest.333", "WorkJournal_LocalGuest_332" => "WorkJournal.LocalGuest.332", _ => "WorkJournal.LocalGuest.331" };''')
launcher=(r/'Start-WorkJournal3320.ps1').read_text(encoding='utf-8-sig').replace('332','333').replace('phase4t','phase4u').replace('Phase 4T','Phase 4U').replace('3.3.2','3.3.3').replace("Scoring__ResearchEnabled='false'","Scoring__ResearchEnabled='true'\n$env:LocalGuest__ResearchPreview='true'\n$env:Scoring__SnapshotRoot=Join-Path $PSScriptRoot 'artifacts/phase4u-execution/scoring'\n$env:Scoring__ResearchRoot=Join-Path $PSScriptRoot 'artifacts/phase4u-execution/research'\n$env:Api__RateLimits__ReadPolicy__PermitLimit='240'\n$env:Api__RateLimits__ReadPolicy__WindowSeconds='60'")
launcher=launcher.replace("$env:Scoring__SnapshotRoot=Join-Path $PSScriptRoot 'artifacts/phase4u-execution/scoring'\n$env:Scoring__ResearchRoot=Join-Path $PSScriptRoot 'artifacts/phase4u-execution/research'",'''$receipt=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'artifacts/phase4u-execution-current.json') -Raw | ConvertFrom-Json
$executionRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot $receipt.root))
$allowedRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'artifacts'))+[IO.Path]::DirectorySeparatorChar
if(-not $executionRoot.StartsWith($allowedRoot,[StringComparison]::OrdinalIgnoreCase)){throw 'Execution evidence must remain in local artifacts'}
$env:Scoring__SnapshotRoot=Join-Path $executionRoot 'scoring'
$env:Scoring__ResearchRoot=Join-Path $executionRoot 'research' ''')
launcher='param([switch]$SyntheticMarketData)\n'+launcher
launcher=launcher.replace('artifacts/preview333-phase4u','artifacts/preview333-guest-live')
launcher=launcher.replace("$env:LocalGuest__Initialize='true'", "$env:LocalGuest__Initialize='true'\n$env:LocalGuest__SyntheticMarketData=$SyntheticMarketData.IsPresent.ToString()\n$env:MarketData__Enabled='true'")
(r/'Start-WorkJournal3330.ps1').write_text(launcher,encoding='utf-8')
edit('Start-WorkJournal.ps1','Start-WorkJournal3320.ps1','Start-WorkJournal3330.ps1')
files={}
for base in ['src','tests','scripts']:
    for p in sorted((r/base).rglob('*')):
        if p.is_file() and not set(p.relative_to(r).parts)&{'bin','obj','__pycache__','App_Data','artifacts'} and p.suffix in {'.cs','.csproj','.py','.js','.css','.cshtml','.json'}:
            files[p.relative_to(r).as_posix()]=hashlib.sha256(p.read_bytes()).hexdigest()
for p in sorted(r.glob('Start-WorkJournal*.ps1')):
    files[p.name]=hashlib.sha256(p.read_bytes()).hexdigest()
digest=hashlib.sha256(json.dumps(files,sort_keys=True,separators=(',',':')).encode()).hexdigest()
out=r/'artifacts/phase4u-source-manifest.json'
out.write_text(json.dumps(dict(version='3.3.3',baseSha='69eb9ae978282ba543b481bbeb704052011058a1',workingTreeDigest=digest,files=files,at=datetime.datetime.now(datetime.timezone.utc).isoformat(),gitStatus='LOCAL_UNCOMMITTED_NOT_UPLOADED'),indent=2),encoding='utf-8')
print('Prepared 3.3.3 isolated launcher at http://localhost:5214; source digest',digest)
