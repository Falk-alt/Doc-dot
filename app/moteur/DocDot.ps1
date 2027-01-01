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
    if ($env:DOCDOT_MUET -ne '1') { $titre = if ((Get-UICulture).TwoLetterISOLanguageName -eq 'fr') { "DocDot n'a pas pu demarrer." } else { "DocDot couldn't start." }; (New-Object -ComObject WScript.Shell).Popup("$titre`n`n$m", 0, 'DocDot', 48) | Out-Null }
    exit 99
}
