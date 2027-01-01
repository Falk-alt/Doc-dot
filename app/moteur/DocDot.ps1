# Charge le moteur DocDot en memoire (aucun .exe ni .dll : Smart App Control les bloque) et l'execute.
$ErrorActionPreference = 'Stop'
try {
    $code  = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot 'DocDot.cs')
    $types = Add-Type -TypeDefinition $code -ReferencedAssemblies 'System.Drawing', 'System.Windows.Forms' -IgnoreWarnings -PassThru
    $cls   = @($types | Where-Object { $_.Name -eq 'DocDot' })[0]
    exit [int]$cls::Main([string[]]$args)
} catch {
    $m = $_.Exception.Message
    try { Add-Content -LiteralPath (Join-Path $PSScriptRoot 'journal.txt') -Value "ERREUR demarrage : $m" -Encoding UTF8 } catch { }
    if ($env:DOCDOT_MUET -ne '1') { (New-Object -ComObject WScript.Shell).Popup("DocDot n'a pas pu demarrer.`n`n$m", 0, 'DocDot', 48) | Out-Null }
    exit 99
}
