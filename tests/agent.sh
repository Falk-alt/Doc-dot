export DOCDOT_MUET=1 HOME="$W/ha" DOCDOT_SUIVI="$W/TA" DOCDOT_POLICE="$REPO/app/moteur/Inter-SemiBold.ttf"; A="$W/ha/.local/share/DocDot"; mkdir -p "$A/file" "$W/TA"; cd "$W/TA"
ok(){ if eval "$2"; then echo "OK   $1"; else echo "FAIL $1"; fi; }
ini(){ iconv -f utf-16 -t utf-8 "$1/desktop.ini" 2>/dev/null; }
ask(){ printf '%s\n' "$@" > $A/file/$(date +%s%N).tmp; for f in $A/file/*.tmp; do mv "$f" "${f%.tmp}.ask"; done; }
mkdir P; head -c 3000000 /dev/zero > P/a.bin
mono $W/dd.exe agent & AG=$!; sleep 2
ask couleur Orange $W/TA/P; sleep 2; ok "clic execute par l'application" 'ini P | grep -q _Orange_'
ok "poids note" 'grep -q "|2,9 Mo|" $A/apercus/*.sig'
i1=$(ini P|grep Icon); mkdir P/sous; head -c 50000000 /dev/zero > P/sous/b.bin; sleep 5; ok "poids mis a jour tout seul" 'grep -q "|51 Mo|" $A/apercus/*.sig && [ "$i1" != "$(ini P|grep Icon)" ]'
i2=$(ini P|grep Icon); touch P/vide.tmp; sleep 4; ok "pas de redessin inutile" '[ "$i2" = "$(ini P|grep Icon)" ]'
mv P Q; sleep 5; ok "dossier renomme suivi" 'grep -q "TA/Q" $A/dossiers.txt && ! grep -q "TA/P" $A/dossiers.txt'
rm -r Q/sous; sleep 5; ok "suppression suivie apres renommage" 'grep -q "|2,9 Mo|" $A/apercus/*.sig || cat $A/apercus/*.sig | grep -q "|2,9 Mo|"'
ask couleur Bleu $W/TA/Q; sleep 2; ok "changer de couleur" 'ini Q | grep -q _Bleu_'
ask style $W/TA/Q; sleep 4; ok "style applique au dossier clique" 'ini Q | grep -q _Bleu_plein_ && grep -q "|True|" $A/apercus/*.sig'
ask retirer $W/TA/Q; sleep 2; ok "retirer" '[ ! -e Q/desktop.ini ]'

ask quitter; sleep 2; ok "quitter" '! kill -0 $AG 2>/dev/null'
kill $AG 2>/dev/null; grep ERREUR $A/journal.txt
