import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { NavBar, StatusBar, TitleBar, Toasts, useDark } from './components/Shell'
import { AppIcon } from './components/icons'
import { DialogHost } from './dialogs'
import { get, nav, open, set, tickBatch, useS } from './lib/store'
import type { Page } from './lib/types'
import Batch from './pages/Batch'
import Checking from './pages/Checking'
import Done from './pages/Done'
import { HistoryPage, Recent } from './pages/Lists'
import Schemes from './pages/Schemes'
import SettingsPage from './pages/Settings'
import Start from './pages/Start'
import Templates from './pages/Templates'
import Workbench from './pages/workbench'

const MIN = { w: 1024, h: 680 }
/** 可书签的页面；“设置”的锚点避开宿主保留字 */
const HASH: Partial<Record<Page, string>> = { start: 'start', recent: 'recent', batch: 'batch', schemes: 'schemes', templates: 'templates', history: 'history', settings: 'preferences', workbench: 'workbench', done: 'result' }

export default function App() {
  const dark = useDark(), page = useS((s) => s.page), batch = useS((s) => s.batch.state)
  const win = useRef<HTMLDivElement>(null)
  const [vp, setVp] = useState({ w: innerWidth, h: innerHeight })
  const [mode, setMode] = useState<'normal' | 'min' | 'closed'>('normal'), [max, setMax] = useState(false)
  const [box, setBox] = useState(() => ({ w: 1440, h: 900, x: Math.max(0, (innerWidth - 1440) / 2), y: Math.max(0, (innerHeight - 900) / 2) }))
  const roomy = vp.w >= MIN.w + 60 && vp.h >= MIN.h + 40
  const fill = max || !roomy || (vp.w < 1480 && box.w === 1440) || (vp.h < 930 && box.h === 900)

  useLayoutEffect(() => { document.documentElement.dataset.appTheme = dark ? 'dark' : 'light' }, [dark])
  useEffect(() => {
    const r = () => setVp({ w: innerWidth, h: innerHeight })
    addEventListener('resize', r)
    const q = () => setMode('closed')
    addEventListener('proof-quit', q)
    return () => { removeEventListener('resize', r); removeEventListener('proof-quit', q) }
  }, [])
  useLayoutEffect(() => {
    if (!win.current) return
    set({ w: win.current.clientWidth })
    const o = new ResizeObserver(() => win.current && win.current.clientWidth !== get().w && set({ w: win.current.clientWidth }))
    o.observe(win.current)
    return () => o.disconnect()
  }, [mode])
  useEffect(() => { if (innerWidth < 640) set({ navOpen: false }) }, [])
  useEffect(() => { if (batch !== 'running') return; const t = setInterval(tickBatch, 120); return () => clearInterval(t) }, [batch])

  useEffect(() => {
    const f = () => {
      const p = (Object.keys(HASH) as Page[]).find((k) => HASH[k] === location.hash.slice(1))
      if (p && p !== get().page && (get().session || !['workbench', 'done'].includes(p))) nav(p)
    }
    f(); addEventListener('hashchange', f)
    const k = (e: KeyboardEvent) => { if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'o' && !get().dialog) { e.preventDefault(); open({ type: 'picker', mode: 'open' }) } }
    addEventListener('keydown', k)
    return () => { removeEventListener('hashchange', f); removeEventListener('keydown', k) }
  }, [])
  useEffect(() => { const h = HASH[page]; if (!h || location.hash.slice(1) === h) return; try { history.replaceState(null, '', '#' + h) } catch { /* 沙箱中不可用 */ } }, [page])

  const toWindow = () => {
    const w = Math.max(MIN.w, Math.min(1440, vp.w - 48)), h = Math.max(MIN.h, Math.min(900, vp.h - 36))
    setBox({ w: w === 1440 && vp.w < 1480 ? 1439 : w, h: h === 900 && vp.h < 930 ? 899 : h, x: (vp.w - w) / 2, y: Math.max(4, (vp.h - h) / 2) })
    setMax(false)
  }
  const track = (e: React.PointerEvent, f: (dx: number, dy: number) => void) => {
    const x = e.clientX, y = e.clientY
    const mv = (m: PointerEvent) => f(m.clientX - x, m.clientY - y)
    const up = () => { removeEventListener('pointermove', mv); removeEventListener('pointerup', up) }
    addEventListener('pointermove', mv); addEventListener('pointerup', up)
  }
  const drag = (e: React.PointerEvent) => { if (fill || e.button) return; const b = box; track(e, (dx, dy) => setBox({ ...b, x: Math.max(120 - b.w, Math.min(vp.w - 120, b.x + dx)), y: Math.max(0, Math.min(vp.h - 60, b.y + dy)) })) }
  const size = (e: React.PointerEvent, ax: 0 | 1, ay: 0 | 1) => { e.preventDefault(); const b = box; track(e, (dx, dy) => setBox({ ...b, w: Math.max(MIN.w, b.w + dx * ax), h: Math.max(MIN.h, b.h + dy * ay) })) }

  if (mode !== 'normal') return (
    <div className="grid h-full place-items-center">
      <button type="button" onClick={() => { if (mode === 'closed') nav('start'); setMode('normal') }} className="flex items-center gap-3 rounded-xl border border-line bg-surface px-5 py-3.5 text-left shadow-e2 hover:bg-sub">
        <AppIcon size={34} /><span><span className="block font-medium">交稿 Proof</span><span className="block text-ink2">{mode === 'min' ? '窗口已最小化，点击还原' : '应用已关闭，点击重新打开'}</span></span>
      </button>
    </div>
  )
  const P = { start: Start, recent: Recent, batch: Batch, schemes: Schemes, templates: Templates, history: HistoryPage, settings: SettingsPage, checking: Checking, workbench: Workbench, done: Done }[page]
  return (
    <div ref={win} className={fill ? 'relative flex h-full flex-col overflow-hidden bg-app' : 'absolute flex flex-col overflow-hidden rounded-[10px] border border-line2 bg-app shadow-e3'} style={fill ? undefined : { width: box.w, height: box.h, left: box.x, top: box.y }}>
      <TitleBar dark={dark} max={fill} onMin={() => setMode('min')} onMax={() => (fill ? toWindow() : setMax(true))} onDrag={drag} />
      <div className="relative flex min-h-0 flex-1">
        <NavBar />
        <main className="min-w-0 flex-1"><P /></main>
      </div>
      {page !== 'workbench' && <StatusBar />}
      <Toasts />
      <DialogHost />
      {!fill && <>
        <span className="absolute inset-y-2 right-0 z-50 w-1.5 cursor-ew-resize" onPointerDown={(e) => size(e, 1, 0)} />
        <span className="absolute inset-x-2 bottom-0 z-50 h-1.5 cursor-ns-resize" onPointerDown={(e) => size(e, 0, 1)} />
        <span className="absolute bottom-0 right-0 z-50 h-4 w-4 cursor-nwse-resize" onPointerDown={(e) => size(e, 1, 1)} />
      </>}
    </div>
  )
}
