#!/bin/bash
# Tests du moteur sous Linux (mono). Ils ne remplacent pas un essai sur un vrai Windows.
# Besoin : mono-mcs, libgdiplus, imagemagick. Usage : bash tests/run.sh
export DOCDOT_LANGUE=fr
export REPO="$(cd "$(dirname "$0")/.." && pwd)"
export W="$(mktemp -d)" IMG="$REPO/presentation/images/affiche.png"
mcs -nologo -langversion:5 -r:System.Drawing.dll -r:System.Windows.Forms.dll -out:"$W/dd.exe" "$REPO/app/moteur/DocDot.cs" || exit 1
echo "== Ligne de commande"; bash "$REPO/tests/cli.sh"
echo "== Application residente"; bash "$REPO/tests/agent.sh"
echo "== Programme .exe (clic droit)"; bash "$REPO/tests/programme.sh"
