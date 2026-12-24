import { memo, useEffect, useMemo, useRef, useState } from 'react'
import { CircleCheck, EyeOff, Inbox, UserCheck, UserSearch } from 'lucide-react'
import { DOCS } from '../../data/docs'
import { gotoPage, set, sorted, useS } from '../../lib/store'
import type { Session } from '../../lib/types'
import { cx } from '../../lib/utils'
import { DocPage, pageH, pageW } from '../../docs'
import { DocCtx } from '../../docs/Paper'
import { SevIcon } from '../../components/icons'
import { Seg } from '../../components/ui'

export const FILTERS = [
  { id: 'all', name: '全部问题' }, { id: 'critical', name: '严重问题' }, { id: 'normal', name: '一般问题' }, { id: 'advice', name: '优化建议' },
  { id: 'manual', name: '待人工确认' }, { id: 'fixed', name: '已修复' }, { id: 'confirmed', name: '已确认' }, { id: 'ignored', name: '已忽略' },
]
export const byFilter = (s: Session, f: string) =>
  sorted(s).filter((i) => {
    const st = s.status[i.id]
    if (f === 'fixed' || f === 'confirmed') return st === f
    if (f === 'ignored') return st === 'ignored' || st === 'always'
    if (st !== 'open') return false
    return f === 'all' || (f === 'manual' ? i.fix === 'manual' : i.sev === f)
  })

const Thumb = memo(function Thumb({ s, n, on }: { s: Session; n: number; on: boolean }) {
  const w = pageW(s.doc), h = pageH(s.doc), k = (w > h ? 180 : 84) / w
  const ref = useRef<HTMLButtonElement>(null)
  useEffect(() => { if (on) ref.current?.scrollIntoView({ block: 'nearest' }) }, [on])
  const ctx = useMemo(() => ({ doc: s.doc, status: s.status, active: null }), [s.doc, s.status])
  const c = sorted(s).filter((i) => s.status[i.id] === 'open' && i.quotes.some((q) => q.page === n)).length
  return (
    <button ref={ref} type="button" onClick={() => gotoPage(n)} aria-label={`第 ${n} 页${c ? `，${c} 个问题` : ''}`} aria-current={on ? 'page' : undefined} className="group flex flex-col items-center gap-1 pb-2">
      <span className={cx('relative block overflow-hidden rounded-[4px] bg-white outline outline-1', on ? 'outline-2 outline-brand' : 'outline-line2 group-hover:outline-ink3')} style={{ width: w * k, height: h * k }}>
        <span aria-hidden="true" className="pointer-events-none block text-left" style={{ transform: `scale(${k})`, transformOrigin: '0 0', width: w }}><DocCtx value={ctx}><DocPage doc={s.doc} n={n} /></DocCtx></span>
      </span>
      <span className={cx('num text-[12px] leading-4', on ? 'font-medium text-ink' : 'text-ink2')}>{n}{c > 0 && <span className="text-ink3"> · {c} 处</span>}</span>
    </button>
  )
})

export function LeftPane({ page }: { page: number }) {
  const s = useS((x) => x.session)!, filter = useS((x) => x.filter)
  const [tab, setTab] = useState<'thumb' | 'toc'>('thumb')
  const d = DOCS[s.doc]
  const toc = d.toc.reduce((a, t, i) => (t.p <= page ? i : a), 0)
  return (
    <aside className="flex h-full w-[220px] flex-none flex-col border-r border-line bg-surface" aria-label="文档导航与检查分类">
      <div className="p-2">
        {FILTERS.map((f, i) => {
          const n = byFilter(s, f.id).length, on = filter === f.id
          return (
            <div key={f.id}>
              {i === 4 && <div className="mx-2 my-1 border-t border-line" />}
              <button type="button" aria-pressed={on} onClick={() => set({ filter: f.id })} className={cx('flex h-[30px] w-full items-center gap-2.5 rounded-lg px-2 text-left', on ? 'bg-hover font-medium' : 'text-ink2 hover:bg-sub', !n && !on && 'text-ink3')}>
                {f.id === 'all' ? <Inbox size={15} strokeWidth={1.75} /> : f.id === 'manual' ? <UserSearch size={15} strokeWidth={1.75} /> : f.id === 'fixed' ? <CircleCheck size={15} strokeWidth={1.75} /> : f.id === 'confirmed' ? <UserCheck size={15} strokeWidth={1.75} /> : f.id === 'ignored' ? <EyeOff size={15} strokeWidth={1.75} /> : <SevIcon sev={f.id as 'critical'} size={15} />}
                <span className="flex-1">{f.name}</span><span className="num text-[12px]">{n}</span>
              </button>
            </div>
          )
        })}
      </div>
      <div className="border-t border-line px-2 pb-2 pt-2"><Seg label="文档导航" value={tab} set={setTab} items={[{ id: 'thumb', name: '缩略图' }, { id: 'toc', name: '目录' }]} /></div>
      <div className="sc relative flex-1 px-2 pb-3">
        {tab === 'thumb' ? (
          <div className={cx('grid justify-items-center gap-y-1 pt-1', s.doc !== 'expense' && 'grid-cols-2')}>
            {Array.from({ length: d.pages }, (_, i) => <Thumb key={i} s={s} n={i + 1} on={page === i + 1} />)}
          </div>
        ) : d.toc.map((t, i) => (
          <button key={t.t} type="button" onClick={() => gotoPage(t.p)} className={cx('relative flex min-h-[30px] w-full items-center gap-2 rounded-lg px-2 py-1 text-left', toc === i ? 'bg-hover font-medium' : 'text-ink2 hover:bg-sub')}>
            <span className="flex-1">{t.t}</span><span className="num text-[12px] text-ink3">{t.p}</span>
          </button>
        ))}
      </div>
    </aside>
  )
}
