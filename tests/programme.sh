# Le clic droit de DocDot.exe : la demande est deposee puis executee par l'application residente.
export DOCDOT_MUET=1 HOME="$W/hp" DOCDOT_SUIVI="$W/TP" DOCDOT_POLICE="$REPO/app/moteur/Inter-SemiBold.ttf"; A="$W/hp/.local/share/DocDot"; mkdir -p "$A/file" "$W/TP"; cd "$W/TP"
ok(){ if eval "$2"; then echo "OK   $1"; else echo "FAIL $1"; fi; }
ini(){ iconv -f utf-16 -t utf-8 "$1/desktop.ini" 2>/dev/null; }
mcs -nologo -langversion:5 -target:winexe -main:Programme -r:System.Drawing.dll -r:System.Windows.Forms.dll -out:"$W/DocDot.exe" \
    "$REPO/app/moteur/DocDot.cs" "$REPO/app/moteur/Programme.cs" "$REPO/app/moteur/Infos.cs" || { echo "FAIL compilation du programme"; exit 1; }
echo "OK   compilation du programme"
mkdir "Été 2"; head -c 3000000 /dev/zero > "Été 2/a.bin"
mono $W/DocDot.exe agent & AG=$!; sleep 2
mono $W/DocDot.exe clic couleur Rouge "$W/TP/Été 2"; sleep 2; ok "clic couleur" 'ini "Été 2" | grep -q _Rouge_'
mono $W/DocDot.exe clic retirer "$W/TP/Été 2"; sleep 2; ok "clic retirer" '[ ! -e "Été 2/desktop.ini" ]'
mono $W/DocDot.exe clic quitter; sleep 2; ok "quitter" '! kill -0 $AG 2>/dev/null'
# Sous mono, le verrou ne se voit pas toujours d'un processus a l'autre : on ferme une seconde application eventuelle.
kill $AG 2>/dev/null; pkill -f "$W/DocDot.exe"; grep ERREUR $A/journal.txt; true
