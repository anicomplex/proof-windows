import { useCallback, useEffect, useRef, useState } from 'react'
import { ArrowLeft, ChevronDown, ChevronUp, FileOutput, MoveHorizontal, PanelLeft, RefreshCw, Save, Search, Undo2, X, ZoomIn, ZoomOut } from 'lucide-react'
import { DOCS } from '../../data/docs'
import { nav, open, set, sorted, startCheck, stepIssue, undo, useS } from '../../lib/store'
import { cx } from '../../lib/utils'
import { SCHEME_ICON } from '../Start'
import { FileIcon } from '../../components/icons'
import { StatusBar } from '../../components/Shell'
import { Btn, IconBtn, MenuItem, Pop } from '../../components/ui'
import { DocView } from './DocView'
import { IssuePane } from './IssuePane'
import { LeftPane } from './LeftPane'

const ZOOMS = [0.5, 0.75, 0.9, 1, 1.25, 1.5, 2]
const Sep = () => <span className="mx-1 h-5 w-px flex-none bg-line" />

export default function Workbench() {
  const s = useS((x) => x.session), w = useS((x) => x.w), zoom = useS((x) => x.zoom), active = useS((x) => x.active), schemes = useS((x) => x.schemes)
  const dialog = useS((x) => !!x.dialog)
  const [page, setPage] = useState(1), [z, setZ] = useState([1, 1]), [drawer, setDrawer] = useState(false)
  const [find, setFind] = useState(false), [q, setQ] = useState(''), [hits, setHits] = useState(0), [at, setAt] = useState(0)
  const inp = useRef<HTMLInputElement>(null)
  const onZoom = useCallback((a: number, b: number) => setZ([a, b]), [])
  const onHits = useCallback((n: number) => { setHits(n); setAt(0) }, [])
  const step = useCallback((d: 1 | -1) => {
    const cur = z[0]
    const n = d > 0 ? ZOOMS.find((x) => x > cur + 0.01) : [...ZOOMS].reverse().find((x) => x < cur - 0.01)
    if (n) set({ zoom: n })
  }, [z])
  const openFind = () => { setFind(true); setTimeout(() => inp.current?.select(), 0) }

  useEffect(() => {
    const k = (e: KeyboardEvent) => {
      if (dialog) return
      const typing = (e.target as HTMLElement).tagName === 'INPUT', c = e.ctrlKey || e.metaKey
      if (c && e.key.toLowerCase() === 'f') { e.preventDefault(); openFind() }
      else if (e.key === 'F8') { e.preventDefault(); stepIssue(e.shiftKey ? -1 : 1) }
      else if (c && e.key.toLowerCase() === 'z' && !typing) { e.preventDefault(); undo() }
      else if (c && (e.key === '=' || e.key === '+')) { e.preventDefault(); step(1) }
      else if (c && e.key === '-') { e.preventDefault(); step(-1) }
      else if (c && e.key === '0') { e.preventDefault(); set({ zoom: 0 }) }
      else if (c && e.key.toLowerCase() === 's') { e.preventDefault(); open({ type: 'saveAs' }) }
      else if (e.key === 'Escape' && find) { setFind(false); setQ('') }
    }
    window.addEventListener('keydown', k)
    return () => window.removeEventListener('keydown', k)
  }, [dialog, find, step])

  if (!s) return null
  const narrow = w < 1024, phone = w < 760, tight = w < 1240
  const openL = sorted(s).filter((i) => s.status[i.id] === 'open').sort((a, b) => a.page - b.page)
  const pos = openL.findIndex((i) => i.id === active) + 1
  const pct = `${Math.round(z[0] * 100)}%`
  const recheck = (scheme: string) => startCheck({ ...s.file, trait: s.file.trait === 'locked' ? undefined : s.file.trait }, scheme, s.ref, s.status)

  return (
    <div className="flex h-full flex-col">
      <div className="relative z-20 flex h-11 flex-none items-center gap-0.5 border-b border-line bg-surface px-1.5" role="toolbar" aria-label="检查工作台">
        <IconBtn icon={ArrowLeft} label="返回" onClick={() => nav('start')} />
        {narrow && <IconBtn icon={PanelLeft} label="分类与页面" on={drawer} onClick={() => setDrawer(!drawer)} />}
        <div className="flex min-w-0 flex-1 items-center gap-2 px-1.5 max-sm:gap-0 max-sm:px-0">{w >= 640 ? <><FileIcon name={s.file.name} size={15} /><span className="truncate font-medium">{s.file.name}</span></> : <><IconBtn icon={ZoomOut} label="缩小" onClick={() => step(-1)} /><IconBtn icon={ZoomIn} label="放大" onClick={() => step(1)} /></>}</div>
        <div className="flex flex-none items-center gap-0.5">
          <IconBtn icon={Search} label="查找（Ctrl+F）" on={find} onClick={openFind} />
          {!phone && <Sep />}
          <IconBtn icon={ChevronUp} label="上一处问题（Shift+F8）" disabled={!openL.length} onClick={() => stepIssue(-1)} />
          {!phone && <span className="num min-w-[44px] text-center text-[12px] text-ink2" title="当前问题 / 待处理问题">{pos || '–'} / {openL.length}</span>}
          <IconBtn icon={ChevronDown} label="下一处问题（F8）" disabled={!openL.length} onClick={() => stepIssue(1)} />
          {!phone && <>
            <Sep />
            <IconBtn icon={ZoomOut} label="缩小（Ctrl+-）" onClick={() => step(-1)} />
            <Pop width={140} trigger={(o, t) => <button type="button" aria-expanded={o} aria-label="缩放比例" onClick={t} className="num h-8 w-[50px] rounded-lg text-[12px] text-ink2 hover:bg-hover">{pct}</button>}>
              {(c) => <>{ZOOMS.map((v) => <MenuItem key={v} on={zoom === v} onClick={() => { set({ zoom: v }); c() }}>{v * 100}%</MenuItem>)}</>}
            </Pop>
            <IconBtn icon={ZoomIn} label="放大（Ctrl++）" onClick={() => step(1)} />
            <IconBtn icon={MoveHorizontal} label="适合页面宽度（Ctrl+0）" on={zoom === 0} onClick={() => set({ zoom: 0 })} />
            <Sep />
          </>}
          <IconBtn icon={Undo2} label={s.undo.length ? `撤销：${s.undo[s.undo.length - 1].label}` : '撤销（Ctrl+Z）'} disabled={!s.undo.length} onClick={undo} />
          <Pop align="right" width={224} trigger={(o, t) => tight ? <IconBtn icon={RefreshCw} label="重新检查" on={o} onClick={t} /> : <Btn v="ghost" icon={RefreshCw} aria-expanded={o} onClick={t}>重新检查<ChevronDown size={13} /></Btn>}>
            {(c) => <>
              <div className="px-2 pb-1 pt-1.5 text-[12px] text-ink2">选择方案并重新检查</div>
              {schemes.map((x) => <MenuItem key={x.id} icon={SCHEME_ICON[x.id] ?? SCHEME_ICON.custom} on={x.id === s.scheme} onClick={() => { c(); recheck(x.id) }}>{x.name}</MenuItem>)}
            </>}
          </Pop>
          {phone ? <IconBtn icon={Save} label="另存修复副本" onClick={() => open({ type: 'saveAs' })} /> : tight ? <IconBtn icon={FileOutput} label="导出报告" onClick={() => open({ type: 'report' })} /> : <Btn v="ghost" icon={FileOutput} onClick={() => open({ type: 'report' })}>导出报告</Btn>}
          {!phone && <Btn v="primary" className="ml-1.5" icon={narrow ? undefined : Save} onClick={() => open({ type: 'saveAs' })}>{narrow ? '另存副本' : '另存修复副本'}</Btn>}
        </div>
      </div>
      <div className={cx('relative flex min-h-0 flex-1', phone && 'flex-col')}>
        {!narrow && <LeftPane page={page} />}
        {narrow && drawer && <div className="absolute inset-0 z-30" style={{ background: 'var(--scrim)' }} onClick={() => setDrawer(false)}><div className="h-full w-[220px] shadow-e3" onClick={(e) => { if ((e.target as HTMLElement).closest('button[aria-pressed],button[aria-label^="第"]')) return; e.stopPropagation() }}><LeftPane page={page} /></div></div>}
        <div className="relative flex min-h-0 min-w-0 flex-1 flex-col">
          {find && (
            <div className="rise absolute right-7 top-2 z-20 flex items-center gap-0.5 rounded-[10px] border border-line bg-surface p-1 shadow-e2">
              <input id="find" ref={inp} autoFocus value={q} onChange={(e) => setQ(e.target.value)} placeholder="在文档中查找" aria-label="在文档中查找" className="h-7 w-[150px] bg-transparent px-2 outline-none sm:w-[190px]"
                onKeyDown={(e) => { if (e.key === 'Enter' && hits) setAt((at + (e.shiftKey ? -1 : 1) + hits) % hits) }} />
              <span className="num min-w-[48px] px-1 text-right text-[12px] text-ink2">{q ? (hits ? `${at + 1} / ${hits}` : '无结果') : ''}</span>
              <IconBtn icon={ChevronUp} label="上一个结果" className="!h-7 !w-7" disabled={!hits} onClick={() => setAt((at - 1 + hits) % hits)} />
              <IconBtn icon={ChevronDown} label="下一个结果" className="!h-7 !w-7" disabled={!hits} onClick={() => setAt((at + 1) % hits)} />
              <IconBtn icon={X} label="关闭查找" className="!h-7 !w-7" onClick={() => { setFind(false); setQ('') }} />
            </div>
          )}
          <DocView onPage={setPage} onZoom={onZoom} query={find ? q.trim() : ''} hitAt={at} onHits={onHits} />
        </div>
        <IssuePane className={phone ? 'w-full border-t border-line' : 'border-l border-line'} style={phone ? { height: '52%' } : { width: narrow ? 312 : tight ? 336 : 360 }} />
      </div>
      <StatusBar page={`第 ${page}`} zoom={zoom === 0 ? `适合宽度 ${pct}` : pct} />
      <span className="sr-only">{DOCS[s.doc].kind}</span>
    </div>
  )
}
