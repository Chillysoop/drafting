// Screenshots every UiShots page in a folder: node shoot.js <dir> [scale]  (needs Playwright's Chromium)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
(async () => {
  const dir = path.resolve(process.argv[2] || 'ui-shots');
  const scale = Number(process.argv[3] || 1);
  const pages = fs.readdirSync(dir).filter(f => f.endsWith('.html')).sort();
  const b = await chromium.launch();
  const p = await b.newPage({ viewport: { width: 1920, height: 1080 }, deviceScaleFactor: scale });
  for (const f of pages) {
    await p.goto('file://' + path.join(dir, f));
    await p.evaluate(() => document.fonts.ready);
    await p.waitForTimeout(50);
    await p.screenshot({ path: path.join(dir, f.replace(/\.html$/, '.png')) });
    console.log('shot ' + f);
  }
  await b.close();
})();
