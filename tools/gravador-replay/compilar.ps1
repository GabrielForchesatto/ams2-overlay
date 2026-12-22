# Compila o gravador de replay (teste) com o csc do .NET Framework 4 (C# 5).
# Usa a leitura da memoria compartilhada do overlay (src\Jogo), sem alterar o overlay.
$ErrorActionPreference = 'Stop'
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
$codigo = Split-Path -Parent (Split-Path -Parent $aqui)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$src = @(
    (Join-Path $aqui 'Gravador.cs'),
    (Join-Path $codigo 'src\Jogo\SharedMemory.cs'),
    (Join-Path $codigo 'src\Jogo\SharedMemoryReader.cs')
)
$exe = Join-Path $aqui 'GravadorReplay.exe'
$out = & $csc /nologo /target:exe /optimize+ /platform:anycpu /codepage:65001 /r:System.dll "/out:$exe" @src
if ($LASTEXITCODE -ne 0) { $out | ForEach-Object { Write-Host $_ }; throw 'Falha na compilacao' }
Write-Host "OK: $exe"
