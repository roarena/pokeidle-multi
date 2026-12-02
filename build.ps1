# Builds dist\PokeIdleMulti.exe (single self-contained file, win-x64).
# Needs the .NET 10 SDK:  winget install Microsoft.DotNet.SDK.10
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
dotnet publish "$root\src\PokeIdleMulti.csproj" -c Release -o "$root\dist"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Get-ChildItem "$root\dist" -Exclude 'PokeIdleMulti.exe' | Remove-Item -Recurse -Force
Write-Host "Built $root\dist\PokeIdleMulti.exe"
