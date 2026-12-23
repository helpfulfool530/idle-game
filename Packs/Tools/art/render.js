// Draws the page and its ornaments:  node Packs/Tools/art/render.js [names]
// Saved as .bytes (plain JPEG/PNG inside) so Unity ships them exactly as drawn, with no texture import step.
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), crypto = require('crypto');
const out = path.join(__dirname, '../../Assets/Resources/Art');
(async () => {
  const browser = await chromium.launch(), page = await browser.newPage();
  await page.addScriptTag({ path: path.join(__dirname, process.env.DRAW || 'draw.js') });
  const only = process.argv.slice(2);
  for (const name of await page.evaluate(() => Object.keys(window.ART))) {
    if (only.length && !only.includes(name)) continue;
    const url = await page.evaluate(name => {
      const a = window.ART[name], c = document.createElement('canvas'), k = a.scale || 2; c.width = a.w * k; c.height = a.h * k;
      const g = c.getContext('2d'); g.scale(k, k); seed = 7; a.draw(g, a.w, a.h);
      return a.jpg ? c.toDataURL('image/jpeg', .86) : c.toDataURL('image/png');
    }, name);
    const data = Buffer.from(url.split(',')[1], 'base64'), file = path.join(out, name + '.bytes');
    fs.writeFileSync(file, data);
    if (!fs.existsSync(file + '.meta')) fs.writeFileSync(file + '.meta', `fileFormatVersion: 2\nguid: ${crypto.createHash('md5').update('Packs/Assets/Resources/Art/' + name + '.bytes').digest('hex')}\n`);
    console.log(name, (data.length / 1024).toFixed(0) + ' KB');
  }
  await browser.close();
})();
