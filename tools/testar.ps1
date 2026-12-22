# Bateria de testes do AMS2 Overlay. Compila um exe de teste (não mexe no instalado), roda os testes sem
# abrir nada na tela do autor e resume. Saída em testes\saida\ (imagens para olhar + textos).
#   .\tools\testar.ps1            -> tudo, menos o benchmark de janelas (~1 min)
#   .\tools\testar.ps1 -Completo  -> inclui o benchmark de janelas reais fora da tela (~2 min a mais)
#   .\tools\testar.ps1 -So painel,snapshot -> só os testes citados
# Testes: snapshot, auditoria, selftest, atalhos, demo-tv, painel, layout, bench
param([switch]$Completo, [string[]]$So)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$out = Join-Path $root 'testes\saida'
New-Item -ItemType Directory -Force $out | Out-Null
$exe = Join-Path $out 'ams2-teste.exe'
& (Join-Path $root 'compilar.ps1') -Saida $exe | Out-Null
Write-Host "compilado: $exe"

$todos = 'snapshot', 'auditoria', 'transferencia', 'correndo', 'combustivel', 'paginas', 'analise', 'selftest', 'atalhos', 'demo-tv', 'painel'
if ($Completo) { $todos += 'bench' }
$rodar = if ($So) { $So } else { $todos }
$resumo = New-Object System.Collections.Generic.List[string]
function Run([string[]]$a, [int]$seg = 180) {
    $p = Start-Process -FilePath $exe -ArgumentList $a -PassThru
    if (-not $p.WaitForExit($seg * 1000)) { $p.Kill(); return $false }
    return $true
}
function Limpa([string]$d) { if (Test-Path $d) { Remove-Item -LiteralPath $d -Recurse -Force -Confirm:$false } }

foreach ($t in $rodar) {
    $sw = [Diagnostics.Stopwatch]::StartNew(); $r = ''
    switch ($t) {
        'snapshot' {
            $d = Join-Path $out 'snapshot'; Limpa $d
            $ok = Run @('--snapshot', "`"$d`"")
            $n = @(Get-ChildItem $d -Filter *.png -ErrorAction SilentlyContinue).Count
            $r = "{0} imagens (widgets um a um, _tela.png, _tela_tv.png)" -f $n; if (-not $ok -or $n -lt 20) { $r = 'ERRO: ' + $r }
        }
        'auditoria' {
            # todos os widgets em 4 escalas, corrida, treino com nomes longos e esticados: texto cortado, letra por letra ou fora
            $d = Join-Path $out 'auditoria'; Limpa $d; Run @('--auditoria-teste', "`"$d`"") 300 | Out-Null
            $txt = Get-Content (Join-Path $d 'auditoria.txt') -Encoding UTF8 -ErrorAction SilentlyContinue
            $r = ($txt | Select-Object -First 1); if (-not $txt -or $r -notmatch ': 0 problema') { $r = 'ERRO: ' + $r + ' (veja auditoria\auditoria.txt)' }
        }
        'transferencia' {
            # v3.4: configurações da pasta anterior e Exportar/Importar (.ams2cfg), em pastas de teste
            $d = Join-Path $out 'transferencia'; Run @('--transferencia-teste', "`"$d`"") | Out-Null
            $r = (Get-Content (Join-Path $d 'transferencia.txt') -Encoding UTF8 -ErrorAction SilentlyContinue | Select-Object -First 1); if ($r -notmatch 'todos os casos certos') { $r = 'ERRO: ' + $r + ' (veja transferencia\transferencia.txt)' }
        }
        'combustivel' {
            # v3.6: estimativa na volta de saída, meia volta fora da média, consumo lembrado
            $d = Join-Path $out 'combustivel'; Run @('--combustivel-teste', "`"$d`"") | Out-Null
            $r = (Get-Content (Join-Path $d 'combustivel.txt') -Encoding UTF8 -ErrorAction SilentlyContinue | Select-Object -First 1); if ($r -notmatch 'todos os casos certos') { $r = 'ERRO: ' + $r + ' (veja combustivel\combustivel.txt)' }
        }
        'paginas' {
            # v4.0: painel de páginas (imagens de cada página, navegação, volante simulado, custo da leitura real)
            $d = Join-Path $out 'paginas'; Run @('--paginas-teste', "`"$d`"") | Out-Null
            $r = (Get-Content (Join-Path $d 'paginas.txt') -Encoding UTF8 -ErrorAction SilentlyContinue | Select-Object -First 1); if ($r -notmatch 'todos os casos certos') { $r = 'ERRO: ' + $r + ' (veja paginas\paginas.txt)' }
        }
        'analise' {
            # v5.6: voltas gravadas (o que entra e o que não entra, tempo oficial, sessões, servidor) e custo por quadro
            $d = Join-Path $out 'analise'; Run @('--analise-teste', "`"$d`"", "`"$(Join-Path (Split-Path -Parent $PSScriptRoot) 'mapas')`"") | Out-Null
            $txt = Get-Content (Join-Path $d 'analise.txt') -Encoding UTF8 -ErrorAction SilentlyContinue
            $r = [string]($txt | Select-Object -First 1); if ($r -notmatch 'todos os casos certos') { $r = 'ERRO: ' + $r + ' (veja analise\analise.txt)' } else { $r += '; ' + ($txt | Where-Object { $_ -match '^custo' }) }
        }
        'correndo' {
            # v3.5: Classificação TV sem tempo para garagem e abandono, mesma altura
            $d = Join-Path $out 'correndo'; Limpa $d; Run @('--correndo-teste', "`"$d`"") | Out-Null
            $r = (Get-Content (Join-Path $d 'correndo.txt') -Encoding UTF8 -ErrorAction SilentlyContinue | Select-Object -First 1); if ($r -notmatch 'todos os casos certos') { $r = 'ERRO: ' + $r + ' (veja correndo\correndo.txt)' }
        }
        'selftest' {
            $f = Join-Path $out 'selftest.txt'; Run @('--selftest', "`"$f`"") | Out-Null
            $txt = Get-Content $f -Encoding UTF8 -ErrorAction SilentlyContinue
            $r = ($txt | Select-Object -First 1); if (($txt -join ' ') -match 'ERRO|FALHA') { $r = 'ERRO: ' + $r }
        }
        'atalhos' {
            $f = Join-Path $out 'atalhos-teste.txt'; Run @('--atalhos-teste', "`"$f`"") | Out-Null
            $l = Get-Content $f -Encoding UTF8 | Select-String '^\s+(\d+) de (\d+) certos'
            $bad = @($l | Where-Object { $_.Matches[0].Groups[1].Value -ne $_.Matches[0].Groups[2].Value }).Count
            $r = ($l | ForEach-Object { $_.Line.Trim() }) -join ' | '; if ($bad -or -not $l) { $r = 'ERRO: ' + $r }
        }
        'demo-tv' {
            $d = Join-Path $out 'demo-tv'; Limpa $d; Run @('--demo-tv-teste', "`"$d`"") | Out-Null
            $txt = Get-Content (Join-Path $d 'demo-tv.txt') -Encoding UTF8
            $ev = ($txt | Select-String '^eventos: (\d+)').Matches[0].Groups[1].Value
            $erros = @($txt | Select-String 'ERRO').Count
            $r = "eventos: $ev; verificações: $(@($txt | Select-String '  OK$').Count) OK, $erros com erro"; if ($erros -or [int]$ev -lt 5) { $r = 'ERRO: ' + $r }
        }
        'painel' {
            $d = Join-Path $out 'painel'; Limpa $d; $ok = Run @('--painel-teste', "`"$d`"")
            $foco = Get-Content (Join-Path $d 'foco.txt') -ErrorAction SilentlyContinue
            $sem = @(Get-Content (Join-Path $d 'previa-custo.txt') -Encoding UTF8 -ErrorAction SilentlyContinue | Select-String 'SEM PRÉVIA').Count
            $n = @(Get-ChildItem $d -Filter *.png -ErrorAction SilentlyContinue).Count
            $rest = Get-Content (Join-Path $d 'restaurar.txt') -Encoding UTF8 -ErrorAction SilentlyContinue
            $r = "$n páginas/prévias em PNG; $foco; widgets sem prévia: $sem; restaurar: $rest"; if (-not $ok -or $foco -ne 'foco mudou: False' -or $sem -or $rest -notmatch '^OK') { $r = 'ERRO: ' + $r }
        }
        'bench' {
            $f = Join-Path $out 'bench-janelas.txt'; Run @('--bench-janelas', "`"$f`"") 400 | Out-Null
            $r = (Get-Content $f -Encoding UTF8 | Select-Object -Last 1).Trim()
        }
        default { $r = 'teste desconhecido' }
    }
    $resumo.Add(("{0,-9} {1,5:0.0}s  {2}" -f $t, $sw.Elapsed.TotalSeconds, $r))
}
& (Join-Path $root 'tools\mapa.ps1') | Out-Null
$resumo | Set-Content (Join-Path $out 'resumo.txt') -Encoding UTF8
$resumo | ForEach-Object { Write-Host $_ }
if ($resumo -cmatch 'ERRO:') { exit 1 } # só o prefixo de falha, em maiúsculas
