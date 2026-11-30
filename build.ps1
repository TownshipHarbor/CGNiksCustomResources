$ErrorActionPreference = 'Stop'

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$out  = Join-Path $here 'build'

foreach ($f in 'SyncLib.dll', 'MateriaLib-Quest.dll', 'CustomRecipesAPI.dll') {
    if (-not (Test-Path (Join-Path $here "lib\$f"))) { throw "put the Quest build of $f in lib\" }
}

& dotnet build (Join-Path $here 'tools\questbundle\QuestBundle.csproj') -c Release -o (Join-Path $out 'questbundle') -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'questbundle build failed' }
New-Item -ItemType Directory -Force (Join-Path $here 'res\android') | Out-Null
foreach ($b in 'cgnikscustomresources', '!cgnikscustomresources') {
    & (Join-Path $out 'questbundle\QuestBundle.exe') (Join-Path $here "res\pc\$b") (Join-Path $here "res\android\$b")
    if ($LASTEXITCODE -ne 0) { throw "Android bundle $b failed" }
}

& dotnet build (Join-Path $here 'quest\CGNiksCustomResources.Quest.csproj') -c Release -o $out -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'build failed' }
$dll = Join-Path $out 'CGNiksCustomResources.dll'
Write-Host ("{0} {1}" -f $dll, (Get-FileHash $dll -Algorithm SHA256).Hash.Substring(0, 8).ToLower())
