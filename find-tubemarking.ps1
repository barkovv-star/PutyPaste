param([string]$Hint = '')

# Ищет папку установленной PUTY Tube Marking (где лежит TubeMarking.exe).
# Порядок: подсказка (аргумент) -> папка рядом (..\TubeMarking_v2.0) -> ветки Uninstall реестра.
# Печатает путь и завершается с кодом 0; если не нашёл - код 1.

$cands = New-Object System.Collections.Generic.List[string]

if ($Hint) { $cands.Add($Hint.Trim('"')) }
if ($PSScriptRoot) { $cands.Add((Join-Path $PSScriptRoot '..\TubeMarking_v2.0')) }

$roots = @(
  'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*',
  'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*',
  'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'
)
foreach ($r in $roots) {
  try {
    Get-ItemProperty $r -ErrorAction Stop |
      Where-Object { $_.DisplayName -match 'TubeMarking' -and $_.InstallLocation } |
      ForEach-Object { $cands.Add(($_.InstallLocation).TrimEnd('\')) }
  } catch { }
}

foreach ($c in $cands) {
  if ([string]::IsNullOrWhiteSpace($c)) { continue }
  try {
    if (Test-Path (Join-Path $c 'TubeMarking.exe')) {
      Write-Output (Resolve-Path $c).Path
      exit 0
    }
  } catch { }
}
exit 1
