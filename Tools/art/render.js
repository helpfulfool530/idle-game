// Draws the book's pages and ornaments:  node Tools/art/render.js
// Saved as .bytes (plain JPEG/PNG inside) so Unity ships them exactly as drawn, with no texture import step.
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
const out = path.join(__dirname, '../../Assets/Resources/Art');
(async () => {
  const browser = await chromium.launch(), page = await browser.newPage();
  await page.addScriptTag({ path: path.join(__dirname, 'draw.js') });
  for (const name of await page.evaluate(() => Object.keys(window.ART))) {
    const url = await page.evaluate(name => {
      const a = window.ART[name], c = document.createElement('canvas'); c.width = a.w * 2; c.height = a.h * 2;
      const g = c.getContext('2d'); g.scale(2, 2); seed = 7; a.draw(g, a.w, a.h);
      return a.jpg ? c.toDataURL('image/jpeg', .86) : c.toDataURL('image/png');
    }, name);
    const data = Buffer.from(url.split(',')[1], 'base64');
    fs.writeFileSync(path.join(out, name + '.bytes'), data);
    console.log(name, (data.length / 1024).toFixed(0) + ' KB');
  }
  await browser.close();
})();
