$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:DOTNET_ENVIRONMENT='Development'
$env:ConnectionStrings__JournalDatabase='Server=.\SQLEXPRESS;Database=WorkJournal_LocalGuest_322_Phase4T;Trusted_Connection=True;TrustServerCertificate=True;'
$env:LocalGuest__Enabled='true'
$env:LocalGuest__Initialize='true'
$env:Scoring__ResearchEnabled='false'
$previewRoot=Join-Path $PSScriptRoot 'artifacts/preview322-phase4t'
$dll=Join-Path $previewRoot 'WorkJournal.Api.dll'
if([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3) -ne '3.2.2'){throw 'Expected Phase 4T delivery version 3.2.2'}
dotnet $dll --urls http://localhost:5213 --contentRoot $previewRoot
