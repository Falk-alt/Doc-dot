#!/bin/bash
# Refait presentation/apercu.webp (l'aperçu animé du README) à partir de la page.
# Besoin : Node avec Playwright (Chromium), Python avec Pillow.
R="$(cd "$(dirname "$0")/../.." && pwd)"
W="$(mktemp -d)"
cat > "$W/capture.js" <<'JS'
const {chromium}=require('playwright');
(async()=>{const [page,dossier]=process.argv.slice(2),px=process.env.HTTPS_PROXY;
const b=await chromium.launch(px?{proxy:{server:px}}:{});const p=await b.newPage({viewport:{width:1180,height:900}});
await p.goto('file://'+page);await p.waitForTimeout(1500);
await p.addStyleTag({content:'header,h1,.hero p,.controls,.note,section,footer{visibility:hidden}'});
const r=await p.evaluate(()=>{const b=document.getElementById('box').getBoundingClientRect();return {x:b.x,y:b.y}});
for(let i=0;i<200;i++){await p.evaluate(t=>docdot.seek(t,0),(4.2+i*0.05)%10);   // une boucle de 10 s, 20 images par seconde
  await p.screenshot({path:`${dossier}/${String(i).padStart(3,'0')}.png`,clip:{x:r.x-80,y:r.y-80,width:840,height:580}})}
await b.close()})();
JS
node "$W/capture.js" "$R/presentation/index.html" "$W" || exit 1
python3 -I - "$W" "$R/presentation/apercu.webp" <<'PY'
import sys
from PIL import Image
images = [Image.open(f'{sys.argv[1]}/{i:03d}.png').convert('RGB') for i in range(200)]
images = [i.resize((720, round(i.height * 720 / i.width)), Image.LANCZOS) for i in images]
images[0].save(sys.argv[2], save_all=True, append_images=images[1:], duration=50, loop=0, quality=85, method=4)
PY
