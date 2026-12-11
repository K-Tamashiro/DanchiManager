<#
  インストーラー（Inno Setup）を作成する。
  1. framework-dependent（.NET 10 Desktop Runtime 別インストール）で発行
  2. release\DanchiManager-Setup-<バージョン>.exe を作成
  バージョンは DanchiManager.csproj の <Version> が正。
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$project = Join-Path $repoRoot 'DanchiManager\DanchiManager.csproj'
$script = Join-Path $repoRoot 'installer\DanchiManager.iss'
$releaseRoot = Join-Path $repoRoot 'release'

[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = [string]$projectXml.Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid version: $version" }

$candidates = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue | ForEach-Object Source),
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
)
$iscc = $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (-not $iscc) { throw 'ISCC.exe (Inno Setup 6) was not found.' }

# 発行物は毎回作り直す（古いファイルをインストーラーに混ぜない）
$publish = Join-Path $releaseRoot 'publish'
if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }
& dotnet publish $project -p:PublishProfile=Release-win-x64 -c Release -r win-x64 --self-contained false -o $publish
if ($LASTEXITCODE -ne 0) { throw "Publish failed: $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath (Join-Path $publish 'DanchiManager.exe'))) { throw 'DanchiManager.exe was not published.' }

& $iscc "/DMyAppVersion=$version" "/DSourceDir=$publish" $script
if ($LASTEXITCODE -ne 0) { throw "ISCC failed: $LASTEXITCODE" }

$setup = Join-Path $releaseRoot "DanchiManager-Setup-$version.exe"
if (-not (Test-Path -LiteralPath $setup)) { throw "Installer was not created: $setup" }
Write-Output "Installer: $setup"