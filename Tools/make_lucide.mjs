// 从 lucide-react 提取用到的图标路径，生成 UI/IconData.cs。先在本目录 npm i lucide-react react react-dom，再 node make_lucide.mjs "图标名 图标名"
import * as L from './node_modules/lucide-react/dist/esm/lucide-react.mjs'
import React from './node_modules/react/index.js'
import { renderToStaticMarkup as r } from './node_modules/react-dom/server.node.js'
import fs from 'fs'
const names = process.argv[2].split(' ')
const out = []
for (const n of names) {
  const s = r(React.createElement(L[n])); const ds = []
  for (const m of s.matchAll(/<(path|circle|rect|line|polyline|polygon|ellipse)\s([^>]*?)\/?>/g)) {
    const a = Object.fromEntries([...m[2].matchAll(/([\w-]+)="([^"]*)"/g)].map((x) => [x[1], x[2]])), f = (k) => +(a[k] ?? 0)
    if (m[1] === 'path') ds.push(a.d.replace(/^m\s*(-?\d*\.?\d+)[\s,]*(-?\d*\.?\d+)([\s\S]*)$/, (_, x, y, r) => `M${x} ${y}` + (/^\s*[-\d.]/.test(r) ? 'l' + r.trim() : r)))
    else if (m[1] === 'circle') { const [x, y, q] = [f('cx'), f('cy'), f('r')]; ds.push(`M${x - q} ${y}a${q} ${q} 0 1 0 ${2 * q} 0a${q} ${q} 0 1 0 ${-2 * q} 0z`) }
    else if (m[1] === 'rect') { const [x, y, w, h] = ['x', 'y', 'width', 'height'].map(f), q = +(a.rx ?? a.ry ?? 0); ds.push(q ? `M${x + q} ${y}h${w - 2 * q}a${q} ${q} 0 0 1 ${q} ${q}v${h - 2 * q}a${q} ${q} 0 0 1 ${-q} ${q}h${2 * q - w}a${q} ${q} 0 0 1 ${-q} ${-q}v${2 * q - h}a${q} ${q} 0 0 1 ${q} ${-q}z` : `M${x} ${y}h${w}v${h}h${-w}z`) }
    else if (m[1] === 'line') ds.push(`M${a.x1} ${a.y1}L${a.x2} ${a.y2}`)
    else ds.push('M' + a.points + (m[1] === 'polygon' ? 'z' : ''))
  }
  if (!ds.length) throw n
  out.push(`        ["${n}"] = "${ds.join(' ')}",`)
}
fs.mkdirSync('../UI', { recursive: true })
fs.writeFileSync('../UI/IconData.cs', `namespace Proof.UI;\n/// <summary>线性图标路径，来自 Lucide（ISC 许可）</summary>\npublic static class IconData\n{\n    public static readonly Dictionary<string, string> All = new()\n    {\n${out.join('\n')}\n    };\n}\n`)
console.log(out.length)
