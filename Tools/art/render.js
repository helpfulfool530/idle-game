// Draws the book's pages and ornaments:  node Tools/art/render.js
// Saved as .bytes (plain JPEG/PNG inside) so Unity ships them exactly as drawn, with no texture import step.
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
const out = path.join(__dirname, '../../Assets/Resources/Art');
(async () => {
  const browser = await chromium.launch(), page = await browser.newPage();
  const font = fs.readFileSync(path.join(__dirname, '../../Assets/Resources/Fonts/SilvaeRoman.ttf')).toString('base64');
  await page.evaluate(async f => { const face = new FontFace('Fell', `url(data:font/ttf;base64,${f})`); await face.load(); document.fonts.add(face); }, font);
  await page.addScriptTag({ path: path.join(__dirname, 'draw.js') });
  const only = process.argv.slice(2); // names to draw; none means all
  for (const name of await page.evaluate(() => Object.keys(window.ART))) {
    if (only.length && !only.includes(name)) continue;
    const url = await page.evaluate(name => {
      const a = window.ART[name], c = document.createElement('canvas'), k = a.scale || 2; c.width = a.w * k; c.height = a.h * k;
      const g = c.getContext('2d'); g.scale(k, k); seed = 7; a.draw(g, a.w, a.h);
      return a.jpg ? c.toDataURL('image/jpeg', .86) : c.toDataURL('image/png');
    }, name);
    const data = Buffer.from(url.split(',')[1], 'base64');
    fs.writeFileSync(path.join(out, name + '.bytes'), data);
    console.log(name, (data.length / 1024).toFixed(0) + ' KB');
  }
  await browser.close();
})();
