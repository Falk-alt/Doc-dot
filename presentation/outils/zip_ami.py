#!/usr/bin/env python3
"""Fabrique le zip a envoyer : le programme et la page « Comment ca marche » en un seul fichier.
Usage : python3 presentation/outils/zip_ami.py sortie.zip"""
import base64, json, pathlib, sys, zipfile

R = pathlib.Path(__file__).resolve().parents[2]
P = R / 'presentation'
TYPES = {'.png': 'image/png', '.svg': 'image/svg+xml'}
images = {f.name: 'data:%s;base64,%s' % (TYPES[f.suffix], base64.b64encode(f.read_bytes()).decode())
          for f in (P / 'images').iterdir() if f.suffix in TYPES}

page = (P / 'index.html').read_text(encoding='utf-8')
def remplace(avant, apres):
    global page
    assert avant in page, avant
    page = page.replace(avant, apres)
# images choisies par le script de la page
remplace("""'<img src="images/'+f[2]+'.png" alt="">""", """'<img src="'+IMG[f[2]+'.png']+'" alt="">""")
remplace('img.src="images/"+teinte+"-"+style+".png";', 'img.src=IMG[teinte+"-"+style+".png"];')
remplace('return "images/"+n+".png"', 'return IMG[n+".png"]')
remplace('var LOOP=10', 'var IMG=%s;\n  var LOOP=10' % json.dumps({n: d for n, d in images.items() if n.endswith('.png')}))
for nom, donnees in images.items():
    page = page.replace('src="images/%s"' % nom, 'src="%s"' % donnees)
assert 'src="images/' not in page

FICHIERS = ['Desinstaller.cmd', 'Installer DocDot.cmd', 'Installer.ps1', 'LISEZ-MOI.txt', 'Menu direct (activer ou annuler).cmd',
            'moteur/DocDot.cs', 'moteur/DocDot.ps1', 'moteur/Inter-LICENCE.txt', 'moteur/Inter-SemiBold.ttf', 'moteur/Lanceur.vbs']
with zipfile.ZipFile(sys.argv[1], 'w', zipfile.ZIP_DEFLATED) as z:
    for f in FICHIERS:
        z.write(R / 'app' / f, 'DocDot/' + f)
    z.write(R / 'LICENSE', 'DocDot/LICENSE.txt')
    z.writestr('DocDot/Comment ça marche.html', page)
