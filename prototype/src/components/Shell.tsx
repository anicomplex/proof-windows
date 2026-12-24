import { useEffect, useState } from 'react'
import { Copy, FilePlus2, Files, History, LayoutTemplate, ListChecks, Clock3, Menu, Minus, Moon, PanelLeftClose, PanelLeftOpen, Settings, ShieldCheck, Square, Sun, X, Undo2, CircleCheck, TriangleAlert, type LucideIcon } from 'lucide-react'
import { DOCS } from '../data/docs'
import { dismiss, nav, open, schemeName, set, setTheme, sorted, undo, useS } from '../lib/store'
import type { Page } from '../lib/types'
import { cx } from '../lib/utils'
import { AppIcon } from './icons'
import { IconBtn } from './ui'

export function useDark() {
  const theme = useS((s) => s.theme)
  const sys = () => {
    const a = document.documentElement.dataset.theme
    return a === 'dark' || (a !== 'light' && matchMedia('(prefers-color-scheme: dark)').matches)
  }
  const [d, setD] = useState(sys)
  useEffect(() => {
    const f = () => setD(sys())
    const m = matchMedia('(prefers-color-scheme: dark)')
    m.addEventListener('change', f)
    const o = new MutationObserver(f)
    o.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] })
    return () => { m.removeEventListener('change', f); o.disconnect() }
  }, [])
  return theme === 'system' ? d : theme === 'dark'
}

export function TitleBar({ max, onMin, onMax, onDrag, dark }: { max: boolean; onMin: () => void; onMax: () => void; onDrag: (e: React.PointerEvent) => void; dark: boolean }) {
  const name = useS((s) => (s.page === 'checking' ? s.run?.file.name : s.page === 'workbench' || s.page === 'done' || s.page === 'templates' ? s.session?.file.name : null))
  const dirty = useS((s) => s.page === 'workbench' && !!s.session?.undo.length && !s.session.saved)
  const phone = useS((s) => s.w < 640)
  const cap = 'grid h-full w-[46px] place-items-center text-ink2 hover:bg-hover'
  return (
    <header className="relative z-30 flex h-10 flex-none select-none items-center border-b border-line bg-app" onPointerDown={(e) => { if (!(e.target as HTMLElement).closest('button')) onDrag(e) }} onDoubleClick={(e) => { if (!(e.target as HTMLElement).closest('button')) onMax() }}>
      {phone && <IconBtn icon={Menu} label="打开导航" className="ml-1" onClick={() => set((s) => ({ navOpen: !s.navOpen }))} />}
      <div className="flex items-center gap-2 pl-3 pr-4"><AppIcon size={18} /><span className="whitespace-nowrap text-[12px]">交稿 Proof</span></div>
      <div className="flex min-w-0 flex-1 items-center justify-center gap-1.5 text-[12px] text-ink2">
        {name && <><span className="truncate">{name}</span>{dirty && <span className="flex-none text-ink3">· 修复尚未保存</span>}</>}
      </div>
      <button type="button" className={cx(cap, 'w-10')} title={dark ? '切换到浅色' : '切换到深色'} aria-label={dark ? '切换到浅色' : '切换到深色'} onClick={() => setTheme(dark ? 'light' : 'dark')}>
        {dark ? <Sun size={15} strokeWidth={1.75} /> : <Moon size={15} strokeWidth={1.75} />}
      </button>
      {!phone && <>
        <button type="button" className={cap} title="最小化" aria-label="最小化" onClick={onMin}><Minus size={15} strokeWidth={1.25} /></button>
        <button type="button" className={cap} title={max ? '还原' : '最大化'} aria-label={max ? '还原' : '最大化'} onClick={onMax}>{max ? <Copy size={12} strokeWidth={1.5} className="-scale-x-100" /> : <Square size={11} strokeWidth={1.5} />}</button>
        <button type="button" className="grid h-full w-[46px] place-items-center text-ink2 hover:bg-[#c42b1c] hover:text-white" title="关闭" aria-label="关闭" onClick={() => open({ type: 'quit' })}><X size={16} strokeWidth={1.25} /></button>
      </>}
    </header>
  )
}

const NAV: { id: Page; name: string; icon: LucideIcon }[] = [
  { id: 'start', name: '开始检查', icon: FilePlus2 }, { id: 'recent', name: '最近文档', icon: Clock3 }, { id: 'batch', name: '批量检查', icon: Files },
  { id: 'schemes', name: '检查方案', icon: ListChecks }, { id: 'templates', name: '模板管理', icon: LayoutTemplate }, { id: 'history', name: '检查记录', icon: History },
]
export function NavBar() {
  const page = useS((s) => s.page), wide = useS((s) => s.navOpen), w = useS((s) => s.w)
  const busy = useS((s) => s.batch.state === 'running')
  const inDoc = ['workbench', 'checking', 'done'].includes(page)
  const phone = w < 640
  const full = phone ? true : wide && !inDoc && w >= 900
  if (phone && !wide) return null
  const at = inDoc ? 'start' : page
  const item = (n: (typeof NAV)[number]) => (
    <button key={n.id} type="button" title={full ? undefined : n.name} aria-label={n.name} aria-current={at === n.id ? 'page' : undefined}
      onClick={() => { nav(n.id); if (phone) set({ navOpen: false }) }}
      className={cx('relative flex h-9 w-full items-center gap-3 rounded-lg px-[11px] text-left transition-colors', at === n.id ? 'bg-hover font-medium text-ink' : 'text-ink2 hover:bg-hover hover:text-ink')}>
      {at === n.id && <span className="absolute left-0 top-[10px] h-4 w-[3px] rounded-full bg-brand" />}
      <n.icon size={17} strokeWidth={1.75} className={cx('flex-none', at === n.id && 'text-brand-ink')} />
      {full && <span className="flex-1 truncate">{n.name}</span>}
      {n.id === 'batch' && busy && <span className={cx('h-1.5 w-1.5 rounded-full bg-brand', !full && 'absolute right-1.5 top-1.5')} />}
    </button>
  )
  const body = (
    <nav aria-label="主导航" className={cx('flex flex-none flex-col gap-0.5 border-r border-line bg-app p-1.5', full ? 'w-[200px]' : 'w-[52px]', phone && 'absolute inset-y-0 left-0 z-40 shadow-e3')}>
      {!inDoc && w >= 900 && (
        <button type="button" className="mb-1 flex h-9 items-center gap-3 rounded-lg px-[11px] text-ink2 hover:bg-hover" aria-label={full ? '收起导航' : '展开导航'} title={full ? '收起导航' : '展开导航'} onClick={() => set({ navOpen: !wide })}>
          {full ? <PanelLeftClose size={17} strokeWidth={1.75} /> : <PanelLeftOpen size={17} strokeWidth={1.75} />}
        </button>
      )}
      {NAV.map(item)}
      <div className="flex-1" />
      {item({ id: 'settings', name: '设置', icon: Settings })}
    </nav>
  )
  return phone ? <div className="absolute inset-0 z-40" style={{ background: 'var(--scrim)' }} onClick={() => set({ navOpen: false })}>{body}</div> : body
}

export function StatusBar({ page, zoom }: { page?: string; zoom?: string }) {
  const s = useS((x) => x.session), at = useS((x) => x.page), online = useS((x) => x.settings.online), w = useS((x) => x.w)
  const inDoc = at === 'workbench' && s
  const left = s ? sorted(s).filter((i) => s.status[i.id] === 'open').length : 0
  return (
    <footer className="num flex h-[26px] flex-none items-center gap-4 overflow-hidden whitespace-nowrap border-t border-line bg-app px-3 text-[12px] text-ink2">
      <span className="flex items-center gap-1.5"><ShieldCheck size={13} strokeWidth={1.75} className="text-brand-ink" />{online ? '在线 AI 已开启，上传前会逐次询问' : '仅本地检查，文档未上传'}</span>
      {inDoc && w > 760 && <><span>方案：{schemeName(s.scheme)}</span><span>待处理 {left}</span></>}
      <span className="flex-1" />
      {inDoc && page && <span>{page} / {DOCS[s.doc].pages} 页</span>}
      {inDoc && zoom && w > 640 && <span>{zoom}</span>}
      {w > 520 && <span className="text-ink3">演示原型，检查结果为模拟数据</span>}
    </footer>
  )
}

export function Toasts() {
  const l = useS((s) => s.toasts)
  return (
    <div className="pointer-events-none absolute inset-x-0 bottom-10 z-[60] flex flex-col items-center gap-2 px-3" aria-live="polite">
      {l.map((t) => (
        <div key={t.id} className="rise pointer-events-auto flex max-w-full items-center gap-2 rounded-[10px] border border-line bg-surface py-1.5 pl-3 pr-1.5 shadow-e2">
          {t.tone === 'ok' && <CircleCheck size={15} className="flex-none text-ok" />}
          {t.tone === 'warn' && <TriangleAlert size={15} className="flex-none text-warn" />}
          <span className="py-0.5">{t.text}</span>
          {t.undo && <button type="button" className="flex h-6 flex-none items-center gap-1 rounded-md px-2 font-medium text-brand-ink hover:bg-hover" onClick={undo}><Undo2 size={13} />撤销</button>}
          <IconBtn icon={X} label="关闭提示" size={13} className="!h-6 !w-6" onClick={() => dismiss(t.id)} />
        </div>
      ))}
    </div>
  )
}
