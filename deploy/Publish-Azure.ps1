param(
    [string]$ResourceGroup = 'rg-worklog-test',
    [string]$WebAppName = 'worklog-a7716013-test',
    [Parameter(Mandatory=$true)][ValidatePattern('^[a-f0-9]{40}$')][string]$SourceSha,
    [Parameter(Mandatory=$true)][string]$CiEvidencePath
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
Set-Location -LiteralPath $root
$ci = Get-Content -LiteralPath $CiEvidencePath -Raw | ConvertFrom-Json
if ($ci.head_sha -ne $SourceSha -or $ci.conclusion -ne 'success') { throw 'Successful same-SHA CI evidence is required.' }
$account = az account show -o json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'Run az login before deployment.' }
if ($account.state -ne 'Enabled') { throw 'Select an enabled Azure subscription.' }
$web = az webapp show -g $ResourceGroup -n $WebAppName -o json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'The configured Azure web app does not exist.' }
$publish = Join-Path $root ('artifacts/azure-publish-' + $SourceSha)
if (Test-Path -LiteralPath $publish) { throw 'Publish output must be fresh.' }
dotnet publish src/WorkJournal.Api -c Release -o $publish --artifacts-path artifacts/azure-release-build -p:SourceRevisionId=$SourceSha --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
Compress-Archive -Path "$publish/*" -DestinationPath artifacts/worklog-azure.zip -Force
az webapp deploy -g $ResourceGroup -n $WebAppName --src-path artifacts/worklog-azure.zip --type zip --output none --only-show-errors
if ($LASTEXITCODE -ne 0) { throw 'Azure deployment failed.' }
Write-Output ("Deployed: https://" + $web.defaultHostName)
