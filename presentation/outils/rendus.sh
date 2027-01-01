#!/bin/bash
# Redessine les icones de presentation/images apres un changement du moteur.
# Besoin : mono-mcs, libgdiplus, police Inter SemiBold installee.
R="$(cd "$(dirname "$0")/../.." && pwd)"
W="$(mktemp -d)"
mcs -nologo -langversion:5 -r:System.Drawing.dll -r:System.Windows.Forms.dll -main:Rendus -out:"$W/rendus.exe" \
    "$R/app/moteur/DocDot.cs" "$R/presentation/outils/rendus.cs" || exit 1
mono "$W/rendus.exe" "$R/presentation/images/affiche.png" "$R/presentation/images" "${1:-Inter SemiBold}"
