import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { FileCog } from 'lucide-react'
import { DOCS, issueOf } from '../../data/docs'
import { focusIssue, set, useS } from '../../lib/store'
import type { Sev } from '../../lib/types'
import { SEV } from '../../lib/utils'
import { DocPage, pageH, pageW } from '../../docs'
import { DocCtx, M } from '../../docs/Paper'

const GAP = 20
interface Spot { id: string; sev: Sev; top: number; h: number; left: number }

/** 文档属性不在纸面上，用独立卡片呈现，使“作者信息”问题也有可定位的原文 */
function Props({ w }: { w: number }) {
  const fixed = useS((s) => s.session?.status.author === 'fixed')
  const v = fixed ? <span className="text-ink3">（已清除）</span> : '陈立言'
  return (
    <div className="mx-auto mb-4 flex flex-wrap items-center gap-x-5 gap-y-1 rounded-[10px] border border-line bg-surface px-4 py-2.5 text-[12px]" style={{ width: Math.max(w, 280), maxWidth: '100%' }}>
      <span className="flex items-center gap-2 font-medium"><FileCog size={15} strokeWidth={1.75} className="text-ink2" />文档属性</span>
      <M i="author" k="a"><span className="px-1">作者：{v}　上次修改者：{v}</span></M>
      <span className="text-ink2">标题：项目申报书</span>
    </div>
  )
}

export function DocView({ onPage, onZoom, query, hitAt, onHits }: { onPage: (n: number) => void; onZoom: (z: number, fit: number) => void; query: string; hitAt: number; onHits: (n: number) => void }) {
  const doc = useS((s) => s.session!.doc), status = useS((s) => s.session!.status), active = useS((s) => s.active)
  const zoom = useS((s) => s.zoom), goto = useS((s) => s.goto)
  const box = useRef<HTMLDivElement>(null), inner = useRef<HTMLDivElement>(null)
  const [cw, setCw] = useState(0)
  const [spots, setSpots] = useState<Spot[]>([]), [full, setFull] = useState(1)
  const W = pageW(doc), H = pageH(doc), n = DOCS[doc].pages
  const fit = Math.min(1.6, Math.max(0.3, (cw - (cw < 560 ? 24 : 56)) / W))
  const z = zoom || fit

  useLayoutEffect(() => {
    const o = new ResizeObserver(() => setCw(box.current?.clientWidth ?? 0))
    o.observe(box.current!)
    return () => o.disconnect()
  }, [])
  useEffect(() => onZoom(z, fit), [z, fit, onZoom])

  const ctx = useMemo(() => ({ doc, status, active, pick: (id: string) => { set({ active: id, filter: 'all' }) } }), [doc, status, active])

  // 边缘标记与右侧总览标尺的位置
  useLayoutEffect(() => {
    if (!cw) return
    const base = inner.current!.getBoundingClientRect()
    const l: Spot[] = []
    inner.current!.querySelectorAll<HTMLElement>('[data-mk]').forEach((e) => {
      const id = e.dataset.mk!.slice(0, e.dataset.mk!.lastIndexOf('-'))
      if (status[id] !== 'open') return
      const r = e.getBoundingClientRect(), pg = e.closest('[data-page]')?.getBoundingClientRect()
      l.push({ id, sev: issueOf(doc, id).sev, top: r.top - base.top, h: r.height, left: (pg?.left ?? r.left) - base.left })
    })
    setSpots(l)
    setFull(inner.current!.offsetHeight || 1)
  }, [cw, z, status, doc])

  // 定位到原文或页面
  const last = useRef(0)
  useEffect(() => {
    if (!cw || goto.n === last.current) return
    const smooth = last.current !== 0 && !matchMedia('(prefers-reduced-motion: reduce)').matches
    last.current = goto.n
    const c = box.current!
    const el = goto.mark ? c.querySelector(`[data-mk="${goto.mark}"]`) : goto.page ? c.querySelector(`[data-page="${goto.page}"]`) : null
    if (!el) return
    const r = el.getBoundingClientRect(), b = c.getBoundingClientRect()
    const top = goto.mark ? c.scrollTop + r.top - b.top - Math.max(40, (c.clientHeight - Math.min(r.height, c.clientHeight * 0.6)) * 0.38) : c.scrollTop + r.top - b.top - 12
    const left = goto.mark ? c.scrollLeft + r.left - b.left - Math.max(16, (c.clientWidth - r.width) / 2) : c.scrollLeft
    c.scrollTo({ top: goto.page === 1 ? 0 : top, left, behavior: smooth && Math.abs(top - c.scrollTop) < 6000 ? 'smooth' : 'auto' })
  }, [goto, cw, z])

  const onScroll = useCallback(() => {
    const c = box.current!
    const mid = c.getBoundingClientRect().top + c.clientHeight * 0.4
    let p = 1
    c.querySelectorAll<HTMLElement>('[data-page]').forEach((e) => { if (e.getBoundingClientRect().top <= mid) p = +e.dataset.page! })
    onPage(p)
  }, [onPage])
  useEffect(onScroll, [onScroll, z, cw])

  // 查找：使用 CSS Custom Highlight，不改动文档 DOM
  const hits = useRef<Range[]>([])
  useEffect(() => {
    const HL = (CSS as unknown as { highlights?: Map<string, unknown> }).highlights
    hits.current = []
    if (query) {
      box.current!.querySelectorAll<HTMLElement>('[data-page]').forEach((pg) => {
        const w = document.createTreeWalker(pg, NodeFilter.SHOW_TEXT)
        let all = '', nodes: { n: Node; at: number }[] = []
        while (w.nextNode()) { nodes.push({ n: w.currentNode, at: all.length }); all += w.currentNode.nodeValue }
        const at = (i: number) => { let k = nodes.length - 1; while (nodes[k].at > i) k--; return nodes[k] }
        const low = all.toLowerCase(), q = query.toLowerCase()
        for (let i = low.indexOf(q); i >= 0; i = low.indexOf(q, i + q.length)) {
          const r = document.createRange(), a = at(i), b = at(i + q.length - 1)
          r.setStart(a.n, i - a.at); r.setEnd(b.n, i + q.length - b.at)
          hits.current.push(r)
        }
      })
    }
    onHits(hits.current.length)
    if (HL) {
      const Hl = (window as unknown as { Highlight: new (...r: Range[]) => unknown }).Highlight
      if (hits.current.length) HL.set('find', new Hl(...hits.current)); else { HL.delete('find'); HL.delete('find-now') }
    }
    return () => { HL?.delete('find'); HL?.delete('find-now') }
  }, [query, status, onHits])
  useEffect(() => {
    const r = hits.current[hitAt]
    if (!r) return
    const g = globalThis as unknown as { CSS: { highlights?: Map<string, unknown> }; Highlight: new (...r: Range[]) => unknown }
    g.CSS.highlights?.set('find-now', new g.Highlight(r))
    const c = box.current!, b = c.getBoundingClientRect(), q = r.getBoundingClientRect()
    if (q.top < b.top + 40 || q.bottom > b.bottom - 40) c.scrollTo({ top: c.scrollTop + q.top - b.top - c.clientHeight * 0.4 })
  }, [hitAt, query])

  return (
    <div className="relative min-h-0 min-w-0 flex-1 bg-canvas">
      <div ref={box} className="sc absolute inset-0" onScroll={onScroll} tabIndex={0} aria-label="文档预览">
        <div ref={inner} className="relative mx-auto px-3 py-5" style={{ width: Math.max(W * z + 24, cw || 0) }}>
          <DocCtx value={ctx}>
            {doc === 'grant' && <Props w={W * z} />}
            {Array.from({ length: n }, (_, i) => (
              <div key={i} data-page={i + 1} className="relative mx-auto overflow-hidden shadow-e2" style={{ width: W * z, height: H * z, marginBottom: i < n - 1 ? GAP : 0 }}>
                <div style={{ transform: `scale(${z})`, transformOrigin: '0 0', width: W, height: H }}><DocPage doc={doc} n={i + 1} /></div>
              </div>
            ))}
          </DocCtx>
          {spots.map((s, i) => (
            <button key={i} type="button" tabIndex={-1} aria-hidden="true" onClick={() => focusIssue(s.id)} className="absolute rounded-full" title={issueOf(doc, s.id).title}
              style={{ top: s.top, left: s.left - 9, width: 4, height: Math.max(14, s.h), background: `rgb(var(--p-${s.sev === 'critical' ? 'crit' : s.sev === 'normal' ? 'warn' : 'info'}))`, opacity: active === s.id ? 1 : 0.55 }} />
          ))}
        </div>
      </div>
      <div className="pointer-events-none absolute inset-y-1 right-3 w-2">
        {spots.map((s, i) => (
          <button key={i} type="button" tabIndex={-1} aria-hidden="true" title={`${SEV[s.sev].name}：${issueOf(doc, s.id).title}`} onClick={() => focusIssue(s.id)}
            className="pointer-events-auto absolute right-0 h-[4px] rounded-full" style={{ top: `${(s.top / full) * 100}%`, width: active === s.id ? 12 : 8, background: `rgb(var(--p-${s.sev === 'critical' ? 'crit' : s.sev === 'normal' ? 'warn' : 'info'}))` }} />
        ))}
      </div>
    </div>
  )
}
