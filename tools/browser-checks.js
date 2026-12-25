// The demo's checks of every function, in a real Chrome: node tools/browser-checks.js <wwwroot of the published demo> [port]. Needs playwright-core (PLAYWRIGHT=<path> when it is not installed here).
const { chromium } = require(process.env.PLAYWRIGHT || 'playwright-core'), http = require('http'), fs = require('fs'), path = require('path')
const root = process.argv[2], port = Number(process.argv[3] || 5091), types = { '.html': 'text/html', '.js': 'text/javascript', '.wasm': 'application/wasm', '.json': 'application/json', '.css': 'text/css' }
const server = http.createServer((q, r) => { const f = path.join(root, decodeURIComponent(q.url.split('?')[0])); const file = fs.existsSync(f) && fs.statSync(f).isFile() ? f : path.join(root, 'index.html'); r.writeHead(200, { 'content-type': types[path.extname(file)] || 'application/octet-stream' }); fs.createReadStream(file).pipe(r) }).listen(port)
;(async () => {
  const b = await chromium.launch({ channel: 'chrome', headless: true }), p = await b.newPage(), lines = []; p.on('console', m => lines.push(m.text())); p.on('pageerror', e => lines.push('page error: ' + e.message))
  await p.goto(`http://localhost:${port}/`); let said; try { said = await (await p.waitForFunction(() => window.asyncFSChecks, null, { timeout: 40000 })).jsonValue() } catch { said = 'no result\n' + lines.slice(-12).join('\n').slice(0, 3000) }
  await b.close(); server.close(); console.log(said); const ok = /^\d+ right, 0 wrong$/.test(said) && !lines.some(l => l.startsWith('page error')); console.log(ok ? 'ALL OK' : 'FAILED'); process.exit(ok ? 0 : 1)
})().catch(e => { console.log(String(e).slice(0, 400)); process.exit(1) })
