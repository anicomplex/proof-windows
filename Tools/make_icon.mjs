// 由应用图标的矢量路径生成 Assets/app.ico 所需的各尺寸 PNG，随后由 make_icon.py 合成
import { createRequire } from 'module'
import fs from 'fs'
const { chromium } = createRequire(import.meta.url)('playwright')
const out = process.argv[2]
fs.mkdirSync(out, { recursive: true })
const full = `<path d="M12 1h24a11 11 0 0 1 11 11v24a11 11 0 0 1-11 11h-24a11 11 0 0 1-11-11v-24a11 11 0 0 1 11-11z" fill="#0D9488"/><path d="M13 9.5h15.5L36 17v19.5a2.5 2.5 0 0 1-2.5 2.5h-20.5a2.5 2.5 0 0 1-2.5-2.5v-24.5a2.5 2.5 0 0 1 2.5-2.5z" fill="#fff"/><path d="M28.5 9.5 36 17h-5.5a2 2 0 0 1-2-2z" fill="#A9DAD5"/><path d="M15.5 18h8M15.5 23.5h5" stroke="#A9DAD5" stroke-width="2.4" stroke-linecap="round" fill="none"/><path d="m17 29.5 6 6L41 19" stroke="#0D9488" stroke-width="8.5" stroke-linecap="round" stroke-linejoin="round" fill="none"/><path d="m17 29.5 6 6L40.5 19.5" stroke="#14312E" stroke-width="3.8" stroke-linecap="round" stroke-linejoin="round" fill="none"/>`
// 小尺寸去掉文字线与折角，加粗校对勾，避免糊成一团
const small = `<path d="M11 0h26a11 11 0 0 1 11 11v26a11 11 0 0 1-11 11h-26a11 11 0 0 1-11-11v-26a11 11 0 0 1 11-11z" fill="#0D9488"/><path d="M12 7.5h17.5L36 14v23a3 3 0 0 1-3 3h-21a3 3 0 0 1-3-3v-26.500a3 3 0 0 1 3-3z" fill="#fff"/><path d="m16 27 7.5 7.500L42 17" stroke="#0D9488" stroke-width="12" stroke-linecap="round" stroke-linejoin="round" fill="none"/><path d="m16 27 7.500 7.500L41 18" stroke="#14312E" stroke-width="5.500" stroke-linecap="round" stroke-linejoin="round" fill="none"/>`
const b = await chromium.launch(), p = await b.newPage()
for (const s of [16, 20, 24, 32, 40, 48, 64, 128, 256]) {
  await p.setViewportSize({ width: s, height: s })
  await p.setContent(`<body style="margin:0"><svg xmlns="http://www.w3.org/2000/svg" width="${s}" height="${s}" viewBox="0 0 48 48" style="display:block">${s <= 32 ? small : full}</svg>`)
  await p.screenshot({ path: `${out}/${s}.png`, omitBackground: true })
}
await b.close()
