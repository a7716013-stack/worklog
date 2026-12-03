param([switch]$SyntheticMarketData)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:DOTNET_ENVIRONMENT='Development'
$env:ConnectionStrings__JournalDatabase='Server=.\SQLEXPRESS;Database=WorkJournal_LocalGuest_334;Trusted_Connection=True;TrustServerCertificate=True;'
$env:LocalGuest__Enabled='true'
$env:LocalGuest__Initialize='true'
$env:LocalGuest__SyntheticMarketData=$SyntheticMarketData.IsPresent.ToString()
$env:MarketData__Enabled='true'
$env:Scoring__ResearchEnabled='true'
$env:LocalGuest__ResearchPreview='true'
$receipt=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'artifacts/phase4u-execution-current.json') -Raw | ConvertFrom-Json
$executionRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot $receipt.root))
$allowedRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'artifacts'))+[IO.Path]::DirectorySeparatorChar
if(-not $executionRoot.StartsWith($allowedRoot,[StringComparison]::OrdinalIgnoreCase)){throw 'Execution evidence must remain in local artifacts'}
$env:Scoring__SnapshotRoot=Join-Path $executionRoot 'scoring'
$env:Scoring__ResearchRoot=Join-Path $executionRoot 'research' 
$env:Api__RateLimits__ReadPolicy__PermitLimit='240'
$env:Api__RateLimits__ReadPolicy__WindowSeconds='60'
$env:Research4V__Root=Join-Path $PSScriptRoot 'artifacts/phase4v-runtime'
$previewRoot=Join-Path $PSScriptRoot 'artifacts/preview334'
$dll=Join-Path $previewRoot 'WorkJournal.Api.dll'
if([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3) -ne '3.3.4'){throw 'Expected Phase 4V delivery version 3.3.4'}
dotnet $dll --urls http://localhost:5214 --contentRoot $previewRoot
