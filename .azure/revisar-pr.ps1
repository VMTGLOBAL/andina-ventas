# Revisa un pull request con Claude y deja el resultado como comentario.
$ErrorActionPreference = 'Stop'

# 1. Lo que trae el PR. En un PR, Azure compila un commit que une main (primer padre) con la rama.
New-Item -ItemType Directory -Force .revision | Out-Null
git diff --name-only HEAD^1 HEAD | Set-Content .revision/archivos.txt
git diff HEAD^1 HEAD | Set-Content .revision/cambios.diff
if (-not (Get-Content .revision/archivos.txt)) { Write-Host 'El PR no cambia archivos.'; exit 0 }

# 2. Claude sin supervisión: solo lee, sin MCP, con tope de turnos y de gasto.
$salida = claude -p (Get-Content .azure/revision-prompt.md -Raw) `
  --output-format json `
  --json-schema (Get-Content .azure/revision-esquema.json -Raw) `
  --tools 'Read,Grep,Glob,Agent' --allowedTools 'Read,Grep,Glob,Agent' `
  --permission-mode dontAsk --strict-mcp-config `
  --max-turns 20 --max-budget-usd 1 --no-session-persistence
$r = $salida | Out-String | ConvertFrom-Json
if ($r.is_error -or -not $r.structured_output) { throw "La revisión no terminó: $($r.subtype)" }
$rev = $r.structured_output

# 3. El comentario lo arma el script, no Claude.
function Celda($t) { ("$t" -replace '\|', '/') -replace '\r?\n', ' ' }
$texto = @('## Revisión automática de seguridad', '', (Celda $rev.resumen), '')
if (@($rev.hallazgos).Count -gt 0) {
  $texto += '| Severidad | OWASP | Archivo | Problema | Arreglo |'
  $texto += '|---|---|---|---|---|'
  foreach ($h in $rev.hallazgos) {
    $texto += "| $($h.severidad) | $(Celda $h.owasp) | $(Celda $h.archivo):$($h.linea) | $(Celda $h.problema) | $(Celda $h.arreglo) |"
  }
}
$texto += '', ("Costo de esta revisión: US$ {0:N3}. La decisión de unir es de una persona." -f $r.total_cost_usd)

$proyecto = [uri]::EscapeDataString($env:SYSTEM_TEAMPROJECT)
$url = "$($env:SYSTEM_COLLECTIONURI)$proyecto/_apis/git/repositories/$($env:BUILD_REPOSITORY_ID)/pullRequests/$($env:SYSTEM_PULLREQUEST_PULLREQUESTID)/threads?api-version=7.1"
$cuerpo = @{ comments = @(@{ parentCommentId = 0; content = ($texto -join "`n"); commentType = 1 }); status = 1 } | ConvertTo-Json -Depth 5
Invoke-RestMethod -Method Post -Uri $url -ContentType 'application/json; charset=utf-8' `
  -Headers @{ Authorization = "Bearer $env:SYSTEM_ACCESSTOKEN" } -Body ([Text.Encoding]::UTF8.GetBytes($cuerpo)) | Out-Null

# 4. La regla de bloqueo es del script: un hallazgo Alta deja el check en rojo.
$altas = @($rev.hallazgos | Where-Object { $_.severidad -eq 'Alta' })
if ($altas.Count -gt 0) {
  Write-Host "##vso[task.logissue type=error]La revisión encontró $($altas.Count) hallazgo(s) de severidad Alta."
  exit 1
}