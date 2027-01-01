export DOCDOT_MUET=1 HOME="$W/h"; mkdir -p "$W/h/.local/share" "$W/T"; cd "$W/T"
M="mono $W/dd.exe"; A=$W/h/.local/share/DocDot; F="$1"
ok(){ if eval "$2"; then echo "OK   $1"; else echo "FAIL $1"; fi; }
ini(){ iconv -f utf-16 -t utf-8 "$1/desktop.ini" 2>/dev/null; }
mkdir "Été images" vide docs perso ancien; cp $IMG "Été images/a.png"; head -c 226000000 /dev/zero > "Été images/gros.bin"; echo x > docs/n.blend
$M couleur Orange "Été images"; ok "couleur posee" 'ini "Été images" | grep -q "apercus/[0-9a-f]*_Orange_"'
p1=$(ini "Été images"|grep IconR); rm "Été images/gros.bin"; $M actualiser "Été images"; ok "actualiser change l icone" '[ "$p1" != "$(ini "Été images"|grep IconR)" ]'
ok "actualiser garde la couleur" 'ini "Été images" | grep -q _Orange_'
$M couleur Bleu "Été images"; ok "changer de couleur" 'ini "Été images" | grep -q _Bleu_ && [ $(ini "Été images"|grep -c IconR) = 1 ]'
$M couleur 12ABEF "Été images"; $M actualiser "Été images"; ok "couleur libre" 'ini "Été images" | grep -q _12ABEF_'
$M retirer "Été images"; ok "retirer" '[ ! -e "Été images/desktop.ini" ] && ! grep -q images $A/dossiers.txt'
$M actualiser vide; ok "actualiser sans pastille = avertit" '[ $? != 0 ]; grep -q "pas encore" $A/journal.txt'
printf '[.ShellClassInfo]\r\nLocalizedResourceName=@shell32.dll,-21779\r\nIconResource=C:\\x.dll,-113\r\n' > perso/desktop.ini
$M couleur Vert perso; $M couleur Rouge perso; $M retirer perso; ok "icone d origine rendue" 'ini perso | grep -q "^IconResource=C:.x.dll,-113" && ini perso | grep -q Localized && ! ini perso | grep -q DocDot'
mkdir -p $W/h/.local/share/CouleursDossiers; printf '[.ShellClassInfo]\r\nIconResource=C:\\U\\AppData\\Local\\CouleursDossiers\\apercus\\0123456789abcdef_Violet_63870000.ico,0\r\n' > ancien/desktop.ini
echo $W/T/ancien > $W/h/.local/share/CouleursDossiers/dossiers.txt; $M migrer; ok "migration ancienne version" 'ini ancien | grep -q "DocDot/apercus.*_Violet_"'
$M couleur Rouge vide & $M couleur Jaune docs & wait; ok "deux en parallele" '[ $(grep -c . $A/dossiers.txt) = 3 ]'
# Le style appartient a chaque dossier : le changer sur l'un ne touche pas aux autres.
j1=$(ini docs|grep IconR); $M style vide
ok "style : le dossier clique passe en couleur" 'ini vide | grep -q _Rouge_plein_'
ok "style : les autres ne bougent pas" '[ "$j1" = "$(ini docs|grep IconR)" ] && ini docs | grep -q _Jaune_pastille_'
$M actualiser vide; $M couleur Vert vide; $M tout
ok "style garde apres actualiser, couleur et mise a jour" 'ini vide | grep -q _Vert_plein_ && ini docs | grep -q _Jaune_pastille_'
$M style vide; ok "style : retour a la pastille" 'ini vide | grep -q _Vert_pastille_'
# Icone d'une version precedente avec l'ancien reglage commun : elle garde son aspect.
sed_ini(){ iconv -f utf-16 -t utf-8 "$1/desktop.ini" | sed 's/_pastille_/_/' | iconv -f utf-8 -t utf-16 > "$W/i"; cp "$W/i" "$1/desktop.ini"; }
sed_ini docs; echo teinte > $A/style.txt; $M tout; ok "ancien reglage colore conserve" 'ini docs | grep -q _Jaune_plein_ && ini vide | grep -q _Vert_pastille_'
rm -f $A/style.txt; $M toutretirer; ok "tout retirer" '[ -z "$(find . -name desktop.ini | grep -v perso)" ]'
rm -f $A/style.txt; mkdir blanc; convert -size 400x300 xc:none -fill white -draw "circle 200,150 200,60" png32:blanc/logo.png
$M couleur Bleu blanc; ico=$(ini blanc | sed -n 's/^IconResource=\(.*\),0.*/\1/p' | tr -d '\r')
px(){ convert "$ico[9]" -format "%[pixel:p{$1}]" info: 2>/dev/null; }     # image 256 px de l'icone
v(){ convert "$ico[9]" -format "%[fx:int(255*p{35,70}.$1)]" info:; }
ok "fond interieur aux teintes Windows ($(v r),$(v g),$(v b))" '[ $(v r) -gt 240 ] && [ $(v g) -gt 205 ] && [ $(v b) -gt 130 ] && [ $(v b) -lt 185 ]'
ok "logo blanc visible" '[ $(convert "$ico[9]" -format "%[fx:int(255*p{128,101}.intensity)]" info:) -gt 240 ]'
ok "logo : le haut du dossier reste degage" '[ "$(px 128,53)" = "$(px 14,53)" ]'; $M retirer blanc
mkdir photo; convert -size 400x300 xc:red png24:photo/p.png
$M couleur Bleu photo; ico=$(ini photo | sed -n 's/^IconResource=\(.*\),0.*/\1/p' | tr -d '\r')
ok "image : le haut du dossier reste degage" '[ -n "$(px 128,53)" ] && [ "$(px 128,53)" = "$(px 14,53)" ] && [ "$(px 128,100)" != "$(px 14,100)" ]'; $M retirer photo
$M icones $W/T/ic; ok "icones menu" '[ $(ls ic | wc -l) = 7 ] && identify ic/Rouge.ico | head -1 | grep -q ICO'
