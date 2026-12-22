# Compila o AMS2Overlay com o compilador C# que já vem no Windows (.NET Framework 4.x, C# 5). Nada a instalar.
#   .\compilar.ps1                      -> AMS2Overlay.exe ao lado deste script (o que está instalado)
#   .\compilar.ps1 -Saida C:\x\teste.exe -> compila em outro lugar (testes), sem tocar no exe instalado
#   .\compilar.ps1 -Canal teste -Saida x.exe -> canal de teste (v4.1: etiqueta TESTE, roda separado do prod)
#   .\compilar.ps1 -Fonte pasta              -> compila o src de outra pasta (o promover.ps1 usa a cópia guardada do teste)
param([string]$Saida, [ValidateSet('prod', 'teste')][string]$Canal = 'prod', [string]$Fonte)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcRoot = if ($Fonte) { $Fonte } else { $root }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
# todos os .cs de src\ e subpastas
$src = Get-ChildItem (Join-Path $srcRoot 'src') -Filter *.cs -Recurse | ForEach-Object { $_.FullName }
$exe = if ($Saida) { $Saida } else { Join-Path $root 'AMS2Overlay.exe' }
$ico = Join-Path $root 'icone.ico'
$refs = '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Security.dll', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll'
$common = @('/nologo', '/target:winexe', '/optimize+', '/platform:anycpu', '/codepage:65001') + $refs
if ($Canal -eq 'teste') { $common += '/define:TESTE' }
# v5.9.1: as páginas de transmissao\ vão dentro do exe, que assim funciona sozinho. pilotos.csv (nomes da liga) nunca entra.
$paginas = Join-Path $srcRoot 'transmissao'
if (-not (Test-Path $paginas)) { $paginas = Join-Path $root 'transmissao' }
$common += Get-ChildItem $paginas -File | Where-Object { $_.Extension -in '.html', '.css', '.js' -or $_.Name -eq 'pilotos.exemplo.csv' } |
    ForEach-Object { "/resource:$($_.FullName),transmissao/$($_.Name)" }

# 1ª passada (sem ícone) só para gerar o ícone, se ainda não existir
if (-not (Test-Path $ico)) {
    & $csc @common "/out:$exe" @src
    if ($LASTEXITCODE -ne 0) { throw 'Falha na compilacao' }
    Start-Process -FilePath $exe -ArgumentList '--icon', "`"$ico`"" -Wait | Out-Null
}
$out = & $csc @common "/out:$exe" "/win32icon:$ico" @src
if ($LASTEXITCODE -ne 0) { $out | Where-Object { $_ -match 'error' } | ForEach-Object { Write-Host $_ }; throw 'Falha na compilacao' }
Write-Host "OK: $exe"
