#!/bin/bash
# Refait les aperçus animés des README (apercu.webp et apercu-en.webp) à partir de la page.
# Besoin : Node avec Playwright (Chromium), Python avec Pillow.
R="$(cd "$(dirname "$0")/../.." && pwd)"
W="$(mktemp -d)"
for LANGUE in fr en; do
F="$W/$LANGUE"; mkdir -p "$F"; S=""; [ $LANGUE = en ] && S="-en"
cat > "$W/capture.js" <<'JS'
const {chromium}=require('playwright');
(async()=>{const [page,dossier,langue]=process.argv.slice(2),px=process.env.HTTPS_PROXY;
const b=await chromium.launch(px?{proxy:{server:px}}:{});const p=await b.newPage({viewport:{width:1180,height:900}});
await p.goto('file://'+page);await p.click('[data-langue="'+langue+'"]');await p.mouse.move(0,0);await p.waitForTimeout(1500);
await p.addStyleTag({content:'header,.logo-vivant,.curseur,h1,.hero p,.controls,.note,section,footer{visibility:hidden}'});
const r=await p.evaluate(()=>{const b=document.getElementById('box').getBoundingClientRect();return {x:b.x,y:b.y}});
for(let i=0;i<200;i++){await p.evaluate(t=>docdot.seek(t,0),(4.2+i*0.05)%10);   // une boucle de 10 s, 20 images par seconde
  await p.screenshot({path:`${dossier}/${String(i).padStart(3,'0')}.png`,clip:{x:r.x-80,y:r.y-80,width:840,height:580}})}
await b.close()})();
JS
node "$W/capture.js" "$R/presentation/index.html" "$F" $LANGUE || exit 1
python3 -I - "$F" "$R/presentation/apercu$S.webp" <<'PY'
import sys
from PIL import Image
images = [Image.open(f'{sys.argv[1]}/{i:03d}.png').convert('RGB') for i in range(200)]
images = [i.resize((720, round(i.height * 720 / i.width)), Image.LANCZOS) for i in images]
images[0].save(sys.argv[2], save_all=True, append_images=images[1:], duration=50, loop=0, quality=85, method=4)
PY
done
