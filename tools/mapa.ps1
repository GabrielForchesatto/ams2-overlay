# Gera docs\MAPA-DO-CODIGO.md: cada arquivo de src\ com as linhas, os tipos (com o resumo /// <summary>) e os métodos.
# Rode depois de criar, mover ou renomear arquivos (o tools\testar.ps1 já roda).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$src = Join-Path $root 'src'
$u = [Text.Encoding]::UTF8
$sb = New-Object Text.StringBuilder
[void]$sb.AppendLine('# Mapa do código')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('> Gerado por `tools\mapa.ps1` em ' + (Get-Date).ToString('yyyy-MM-dd HH:mm') + '. Não edite à mão: rode o script de novo.')
[void]$sb.AppendLine('')
$typeRx = '^\s*(?:public |internal |static |sealed |abstract |partial )*(class|struct|enum) (\w+)'
$memRx = '^\s{8}(?:public |internal |protected |private |static |override |virtual |extern )*[\w<>\[\],.]+ (\w+)\([^;]*\)\s*(\{.*)?$'
$total = 0
foreach ($dir in Get-ChildItem $src -Directory -Recurse | Sort-Object FullName) {
    $files = Get-ChildItem $dir.FullName -Filter *.cs | Sort-Object Name
    if (-not $files) { continue }
    [void]$sb.AppendLine('## ' + $dir.FullName.Substring($src.Length + 1))
    [void]$sb.AppendLine('')
    foreach ($f in $files) {
        $lines = [IO.File]::ReadAllLines($f.FullName, $u)
        $total += $lines.Count
        [void]$sb.AppendLine(('**{0}** ({1} linhas)' -f $f.Name, $lines.Count))
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -notmatch '^    \S' -or $lines[$i] -notmatch $typeRx) { continue } # nessa ordem: $matches fica com o tipo
            $name = $matches[2]
            # resumo: o /// <summary> logo acima
            $sum = ''
            $j = $i - 1
            while ($j -ge 0 -and ($lines[$j].Trim().StartsWith('///') -or $lines[$j].Trim().StartsWith('['))) { $j-- }
            $doc = @(); for ($k = $j + 1; $k -lt $i; $k++) { if ($lines[$k].Trim().StartsWith('///')) { $doc += $lines[$k].Trim().TrimStart('/').Trim() } }
            $sum = (($doc -join ' ') -replace '</?summary>', '' -replace '<[^>]+>', '' -replace '\s+', ' ').Trim()
            if ($sum.Length -gt 220) { $sum = $sum.Substring(0, 217) + '...' }
            # métodos do tipo (até a chave que fecha o tipo)
            $mets = @()
            for ($k = $i + 1; $k -lt $lines.Count -and $lines[$k] -ne '    }'; $k++) { if ($lines[$k] -match $memRx) { $mets += $matches[1] + ':' + ($k + 1) } }
            $line = '- `{0}` (linha {1}){2}' -f $name, ($i + 1), $(if ($sum) { ' — ' + $sum } else { '' })
            [void]$sb.AppendLine($line)
            if ($mets) { [void]$sb.AppendLine('  - métodos: ' + (($mets | Select-Object -Unique) -join ', ')) }
        }
        [void]$sb.AppendLine('')
    }
}
[void]$sb.AppendLine(('Total: {0} linhas em {1} arquivos.' -f $total, @(Get-ChildItem $src -Filter *.cs -Recurse).Count))
$out = Join-Path $root 'docs\MAPA-DO-CODIGO.md'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
[IO.File]::WriteAllText($out, $sb.ToString(), (New-Object Text.UTF8Encoding($false)))
Write-Host "mapa: $out ($total linhas de código)"
