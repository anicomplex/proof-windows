import { useEffect, useState } from 'react'
import { ArrowRightLeft, CircleCheck, CircleHelp, CircleX, FileText, LocateFixed, Plus, Quote, Save, ScrollText, Undo2, X } from 'lucide-react'
import { GRANT } from '../data/files'
import { TEMPLATES } from '../data/templates'
import { get, nav, open, openHistory, patchTpl, set, startCheck, toast, useS } from '../lib/store'
import type { Session, Template, TplRule } from '../lib/types'
import { cx } from '../lib/utils'
import { FileIcon } from '../components/icons'
import { Btn, Empty, Tag } from '../components/ui'

const resultOf = (r: TplRule, s: Session | null): 'ok' | 'bad' | 'ask' => {
  const st = r.issue && s?.doc === 'grant' ? s.status[r.issue] : undefined
  return st === 'fixed' ? 'ok' : r.result
}
const RES = { ok: ['符合', 'text-ok', CircleCheck], bad: ['不符合', 'text-crit', CircleX], ask: ['待人工确认', 'text-warn', CircleHelp] } as const

function Row({ t, r, s }: { t: Template; r: TplRule; s: Session | null }) {
  const on = t.confirmed.includes(r.id), res = resultOf(r, s), [name, tone, I] = RES[res]
  const st = r.issue && s?.doc === 'grant' ? s.status[r.issue] : undefined
  const locate = () => {
    if (get().session?.doc !== 'grant') {
      const h = get().history.find((x) => x.file.doc === 'grant')
      if (h) openHistory(h); else return startCheck(GRANT, 'research', null)
    }
    set((x) => ({ page: 'workbench', filter: 'all', active: r.issue && x.session?.status[r.issue] ? r.issue : null, goto: { n: x.goto.n + 1, ...(r.issue && x.session?.status[r.issue] ? { mark: `${r.issue}-${r.k}` } : { page: r.page }) } }))
  }
  return (
    <div className="grid border-b border-line last:border-0 md:grid-cols-2">
      <div className="px-4 py-3 md:border-r md:border-line">
        <div className="flex items-start gap-3">
          <div className="min-w-0 flex-1"><div className="text-[12px] text-ink2">{r.item}</div><div className="font-medium">{r.need}</div><div className="mt-1 flex gap-1.5 text-[12px] text-ink2"><Quote size={12} className="mt-1 flex-none text-ink3" />{r.source}</div></div>
          {on ? <Btn s="sm" v="ghost" icon={Undo2} title="改为未确认" aria-label={`撤回确认：${r.item}`} onClick={() => patchTpl(t.id, { confirmed: t.confirmed.filter((x) => x !== r.id) })}>已确认</Btn>
            : <span className="flex gap-1"><Btn s="sm" onClick={() => patchTpl(t.id, { confirmed: [...t.confirmed, r.id] })}>确认</Btn><Btn s="sm" v="ghost" icon={X} aria-label={`不采用：${r.item}`} title="不采用这条规则" onClick={() => patchTpl(t.id, { excluded: [...t.excluded, r.id] })} /></span>}
        </div>
      </div>
      <div className={cx('flex items-start gap-3 border-t border-line px-4 py-3 md:border-t-0', !on && 'bg-sub')}>
        <div className="min-w-0 flex-1">
          <div className="text-[12px] text-ink2">当前值</div>
          <div>{st === 'fixed' ? `已修复，${r.need}` : r.now}</div>
          {on ? <div className={cx('mt-1 flex items-center gap-1.5 text-[12px]', tone)}><I size={14} strokeWidth={2} />{name}{r.note && <span className="text-ink2">{r.note}</span>}</div> : <div className="mt-1 text-[12px] text-ink3">确认左侧规则后显示检查结果</div>}
        </div>
        <Btn s="sm" icon={LocateFixed} onClick={locate}>第 {r.page} 页</Btn>
      </div>
    </div>
  )
}
export default function Templates() {
  const l = useS((s) => s.templates), id = useS((s) => s.tplSel), sess = useS((s) => s.session), w = useS((s) => s.w)
  const [busy, setBusy] = useState(false)
  const t = l.find((x) => x.id === id) ?? l[0]
  const imported = !TEMPLATES.some((x) => x.id === t?.id)
  useEffect(() => { if (imported && t && !t.confirmed.length && !t.excluded.length) { setBusy(true); const h = setTimeout(() => setBusy(false), 1500); return () => { clearTimeout(h); setBusy(false) } } }, [t?.id])
  const s = sess?.doc === 'grant' ? sess : null
  const rules = t?.rules.filter((r) => !t.excluded.includes(r.id)) ?? []
  const wait = rules.filter((r) => !t.confirmed.includes(r.id))
  const c = (k: string) => rules.filter((r) => t.confirmed.includes(r.id) && resultOf(r, s) === k).length
  const save = () => {
    const base = get().schemes.find((x) => x.id === 'research')!
    const nid = 's' + Date.now()
    set({ schemes: [...get().schemes, { ...structuredClone(base), id: nid, name: t.name.replace(/\.\w+$/, ''), desc: `来自模板，含 ${t.confirmed.length} 条已确认规则`, builtin: false }], schemeSel: nid })
    toast('已保存为检查方案，可在“检查方案”中编辑', { tone: 'ok' })
  }
  return (
    <div className={cx('flex h-full', w < 900 && 'flex-col')}>
      <aside className={cx('flex flex-none flex-col border-line bg-surface', w < 900 ? 'border-b' : 'w-[248px] border-r')}>
        <div className="flex items-center gap-2 px-4 pb-2 pt-4"><h1 className="flex-1 text-[16px] font-semibold">模板管理</h1><Btn s="sm" icon={Plus} onClick={() => open({ type: 'picker', mode: 'template' })}>导入</Btn></div>
        <div className={cx('sc px-2 pb-3', w < 900 ? 'flex gap-1' : 'flex-1')}>{l.map((x) => (
          <button key={x.id} type="button" aria-current={x.id === t.id} onClick={() => set({ tplSel: x.id })} className={cx('flex items-start gap-2.5 rounded-lg px-2.5 py-2 text-left', w < 900 ? 'w-[220px] flex-none' : 'w-full', x.id === t.id ? 'bg-hover' : 'hover:bg-sub')}><FileIcon name={x.name} size={16} /><span className="min-w-0"><span className={cx('line-clamp-2', x.id === t.id && 'font-medium')}>{x.name}</span><span className="num block text-[12px] text-ink2">{x.kind} · {x.rules.length - x.excluded.length} 条规则</span></span></button>
        ))}</div>
      </aside>
      <div className="sc min-w-0 flex-1"><div className="mx-auto max-w-[1080px] px-4 pb-10 pt-4 sm:px-8">
        <div className="mb-3 flex flex-wrap items-center gap-2">
          <div className="min-w-0 flex-1 basis-[340px]"><h2 className="text-[18px] font-semibold">模板对照</h2><p className="num text-ink2">符合 {c('ok')} · 不符合 {c('bad')} · 待人工确认 {c('ask')} · 规则待确认 {wait.length}</p></div>
          <Btn icon={Save} disabled={!t.confirmed.length || busy} onClick={save}>保存为检查方案</Btn>
          <Btn v="primary" icon={CircleCheck} disabled={!wait.length || busy} onClick={() => patchTpl(t.id, { confirmed: rules.map((r) => r.id) })}>全部确认（{wait.length}）</Btn>
        </div>
        {wait.length > 0 && !busy && <div className="mb-3 rounded-[10px] bg-info-soft px-3.5 py-2">以下规则由本地 AI 从文件中提取，可能有误。请对照原文确认，确认后才会参与检查。</div>}
        <div className="overflow-hidden rounded-[10px] border border-line bg-surface">
          <div className="hidden border-b border-line bg-app md:grid md:grid-cols-2">
            <div className="flex items-center gap-2 border-r border-line px-4 py-2.5"><ScrollText size={15} strokeWidth={1.75} className="flex-none text-ink2" /><span className="flex-none text-ink2">标准要求</span><span className="truncate font-medium" title={t.name}>{t.name}</span></div>
            <div className="flex items-center gap-2 px-4 py-2.5"><FileText size={15} strokeWidth={1.75} className="flex-none text-ink2" /><span className="flex-none text-ink2">当前文档</span><span className="truncate font-medium" title={GRANT.name}>{s?.file.name ?? GRANT.name}</span>{!s && <Tag>示例</Tag>}</div>
          </div>
          {busy ? <div className="space-y-4 p-5" aria-busy="true"><div className="text-ink2">正在从文件中提取规则……</div>{[80, 60, 72, 50].map((x) => <div key={x} className="grid gap-6 md:grid-cols-2"><div className="skeleton h-9" style={{ width: `${x}%` }} /><div className="skeleton h-9" style={{ width: `${x - 20}%` }} /></div>)}</div>
            : rules.length ? rules.map((r) => <Row key={r.id} t={t} r={r} s={s} />)
            : <Empty icon={ArrowRightLeft} title="没有可对照的规则"><Btn className="mt-3" onClick={() => patchTpl(t.id, { excluded: [] })}>恢复已排除的规则</Btn></Empty>}
        </div>
        {t.excluded.length > 0 && rules.length > 0 && <button type="button" className="mt-2 text-[12px] text-brand-ink hover:underline" onClick={() => patchTpl(t.id, { excluded: [] })}>恢复已排除的 {t.excluded.length} 条规则</button>}
        {s && <div className="mt-3"><Btn v="ghost" onClick={() => nav('workbench')}>返回当前文档的检查工作台</Btn></div>}
      </div></div>
    </div>
  )
}
