/* Vérificateur de liens locaux (outil de dev, supprimable) */
const fs = require('fs');
const path = require('path');
const root = __dirname;

const htmlFiles = [];
(function walk(d) {
  for (const f of fs.readdirSync(d)) {
    const p = path.join(d, f);
    if (fs.statSync(p).isDirectory()) walk(p);
    else if (f.endsWith('.html')) htmlFiles.push(p);
  }
})(root);

let bad = 0, total = 0;
for (const f of htmlFiles) {
  const src = fs.readFileSync(f, 'utf8');
  const re = /(?:href|src)="([^"]+)"/g;
  let m;
  while ((m = re.exec(src))) {
    let u = m[1];
    if (/^(https?:|mailto:|#|data:|tel:)/.test(u)) continue;
    u = u.split('#')[0].split('?')[0];
    if (!u) continue;
    total++;
    const target = path.resolve(path.dirname(f), u);
    if (!fs.existsSync(target)) {
      bad++;
      console.log('MANQUANT: ' + path.relative(root, target) + '  <- ' + path.relative(root, f));
    }
  }
}
console.log('---');
console.log('Pages HTML : ' + htmlFiles.length);
console.log('Liens locaux verifies : ' + total);
console.log('Liens casses : ' + bad);
