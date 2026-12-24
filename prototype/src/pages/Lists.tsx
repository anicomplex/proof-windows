import { useState } from 'react'
import { Clock3, FileSearch, Search, Trash2 } from 'lucide-react'
import { nav, openHistory, open, schemeName, set, toast, useS } from '../lib/store'
import type { HistoryRow } from '../lib/types'
import { cx, when } from '../lib/utils'
import { FileIcon } from '../components/icons'
import { Btn, Counts, Empty, IconBtn, PageHead, Seg } from '../components/ui'
import { FileRow, doneState } from './Start'

const Find = ({ v, set: s, label }: { v: string; set: (x: string) => void; label: string }) => (
  <label className="relative block w-[220px] max-w-full"><Search size={15} className="absolute left-2.5 top-2 text-ink3" /><input id="list-search" className="field w-full !pl-8" value={v} onChange={(e) => s(e.target.value)} placeholder={label} aria-label={label} /></label>
)
export function Recent() {
  const hist = useS((s) => s.history)
  const [q, setQ] = useState(''), [f, setF] = useState<'all' | 'todo' | 'done'>('all')
  const seen = new Set<string>()
  const l = hist.filter((h) => !seen.has(h.file.name) && seen.add(h.file.name)).filter((h) => h.file.name.includes(q)).filter((h) => {
    const d = h.handled >= h.n[0] + h.n[1] + h.n[2]
    return f === 'all' || (f === 'done') === d
  })
  return (
    <div className="sc h-full"><div className="mx-auto max-w-[1000px] px-4 pb-10 pt-6 sm:px-8">
      <PageHead title="最近文档" sub="每份文档显示最近一次的检查结果"><Find v={q} set={setQ} label="搜索文件名" /><div className="w-[220px]"><Seg label="状态" value={f} set={setF} items={[{ id: 'all', name: '全部' }, { id: 'todo', name: '未完成' }, { id: 'done', name: '已完成' }]} /></div></PageHead>
      <div className="overflow-hidden rounded-[10px] border border-line bg-surface">
        {l.length ? l.map((h) => <FileRow key={h.id} h={h} />) : hist.length ? <Empty icon={FileSearch} title="没有符合条件的文档">换个关键词，或切换到“全部”。</Empty> : <Empty icon={Clock3} title="还没有检查过文档"><Btn v="primary" className="mt-3" onClick={() => nav('start')}>选择文件</Btn></Empty>}
      </div>
    </div></div>
  )
}
export function HistoryPage() {
  const hist = useS((s) => s.history)
  const [q, setQ] = useState('')
  const l = hist.filter((h) => h.file.name.includes(q) || schemeName(h.scheme).includes(q))
  const report = (h: HistoryRow) => { openHistory(h, 'history'); open({ type: 'report' }) }
  return (
    <div className="sc h-full"><div className="mx-auto max-w-[1080px] px-4 pb-10 pt-6 sm:px-8">
      <PageHead title="检查记录" sub="记录只保存在本机，不包含文档正文"><Find v={q} set={setQ} label="搜索文件名或方案" /></PageHead>
      <div className="sc overflow-x-auto rounded-[10px] border border-line bg-surface">
        {l.length ? (
          <table className="w-full min-w-[760px] text-left">
            <thead><tr className="border-b border-line text-[12px] text-ink2">{['检查时间', '文件', '方案', '发现问题', '处理状态', ''].map((t, i) => <th key={i} className="h-9 px-3 font-normal">{t}</th>)}</tr></thead>
            <tbody>{l.map((h) => { const d = doneState(h); return (
              <tr key={h.id} className="border-b border-line last:border-0 hover:bg-sub">
                <td className="num whitespace-nowrap px-3 text-ink2">{when(h.at)}</td>
                <td className="max-w-[320px] px-3"><span className="flex items-center gap-2"><FileIcon name={h.file.name} size={16} /><span className="truncate">{h.file.name}</span></span></td>
                <td className="whitespace-nowrap px-3">{schemeName(h.scheme)}</td>
                <td className="px-3"><Counts n={h.n} /></td>
                <td className={cx('num whitespace-nowrap px-3', d.c)}>{d.t}</td>
                <td className="px-2 py-1.5"><span className="flex justify-end gap-1"><Btn s="sm" onClick={() => openHistory(h)}>打开</Btn><Btn s="sm" onClick={() => report(h)}>查看报告</Btn>
                  <IconBtn icon={Trash2} label="删除记录" size={15} className="!h-7 !w-7" onClick={() => { set((s) => ({ history: s.history.filter((x) => x.id !== h.id) })); toast('已删除这条检查记录，文档不受影响') }} /></span></td>
              </tr>) })}</tbody>
          </table>
        ) : <Empty icon={FileSearch} title={q ? '没有匹配的记录' : '还没有检查记录'}>{q ? '换个关键词再试。' : '完成一次检查后，结果会保存在这里。'}</Empty>}
      </div>
    </div></div>
  )
}
