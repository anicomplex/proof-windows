import { useState } from 'react'
import { ArrowDownWideNarrow, FileOutput, Files, FolderOpen, LoaderCircle, Pause, Play, Plus, Trash2, X } from 'lucide-react'
import { FOLDER } from '../data/files'
import { addBatch, open, openBatchRow, patchBatch, patchRow, set, toast, useS } from '../lib/store'
import type { BatchRow, MockFile } from '../lib/types'
import { cx, kindOf, supported } from '../lib/utils'
import { DropGlyph, FileIcon } from '../components/icons'
import { Bar, Btn, IconBtn, PageHead, Tick } from '../components/ui'

const ST: Record<BatchRow['state'], [string, string]> = {
  queued: ['等待检查', 'text-ink3'], running: ['正在检查', 'text-brand-ink'], done: ['已完成', 'text-ok'], failed: ['检查失败', 'text-crit'],
  locked: ['需要密码', 'text-warn'], unsupported: ['格式不支持', 'text-ink2'], cancelled: ['已取消', 'text-ink3'],
}
export default function Batch() {
  const b = useS((s) => s.batch), schemes = useS((s) => s.schemes)
  const [sort, setSort] = useState(false), [sel, setSel] = useState<number[]>([]), [over, setOver] = useState(false), [pw, setPw] = useState<{ id: number; v: string; bad?: boolean } | null>(null)
  const rows = sort ? [...b.rows].sort((x, y) => y.n[0] - x.n[0] || y.n[1] - x.n[1] || y.n[2] - x.n[2]) : b.rows
  const fin = b.rows.filter((r) => !['queued', 'running'].includes(r.state)).length
  const done = b.rows.filter((r) => r.state === 'done')
  const picked = sel.filter((id) => done.some((r) => r.id === id))
  const live = b.state === 'running' || b.state === 'paused'
  const drop = (e: React.DragEvent) => {
    e.preventDefault(); setOver(false)
    const fs = [...e.dataTransfer.files]
    if (fs.length) { addBatch(fs.map((f): MockFile => ({ name: f.name, size: `${Math.max(1, Math.round(f.size / 1024))} KB`, date: '', doc: kindOf(f.name) === 'xlsx' ? 'expense' : 'notice', trait: supported(f.name) ? undefined : 'unsupported', real: true }))); toast('原型不读取文件内容，检查结果为模拟数据') }
  }
  const retry = (r: BatchRow) => { patchRow(r.id, { state: 'queued', pct: 0, sec: 0, msg: undefined, file: { ...r.file, trait: r.file.trait === 'locked' ? undefined : r.file.trait } }); if (b.state !== 'running') patchBatch({ state: 'running' }) }
  return (
    <div className="flex h-full flex-col" onDragOver={(e) => { e.preventDefault(); setOver(true) }} onDragLeave={(e) => { if (e.target === e.currentTarget) setOver(false) }} onDrop={drop}>
      <div className="sc flex-1"><div className="mx-auto max-w-[1160px] px-4 pb-10 pt-6 sm:px-8">
        <PageHead title="批量检查" sub={b.rows.length ? undefined : '一次检查多份文档，并汇总导出报告'}>
          {b.rows.length > 0 && <>
            <label className="flex items-center gap-2 text-ink2">方案<select id="batch-scheme" className="field !pr-7" value={b.scheme} disabled={live} onChange={(e) => patchBatch({ scheme: e.target.value })}>{schemes.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
            <Btn icon={Plus} onClick={() => open({ type: 'picker', mode: 'batch' })}>添加文件</Btn>
            {b.state === 'running' ? <Btn icon={Pause} onClick={() => patchBatch({ state: 'paused' })}>暂停</Btn> : b.state === 'paused' ? <Btn v="primary" icon={Play} onClick={() => patchBatch({ state: 'running' })}>继续</Btn>
              : <Btn v="primary" icon={Play} disabled={!b.rows.some((r) => r.state === 'queued')} onClick={() => patchBatch({ state: 'running' })}>开始检查</Btn>}
            {live && <Btn v="danger" icon={X} onClick={() => { patchBatch({ state: 'idle', rows: b.rows.map((r) => (['queued', 'running'].includes(r.state) ? { ...r, state: 'cancelled', pct: 0 } : r)) }); toast('已取消剩余文件的检查，已完成的结果保留') }}>取消</Btn>}
          </>}
        </PageHead>
        {!b.rows.length ? (
          <div className={cx('flex min-h-[340px] flex-col items-center justify-center rounded-xl border-[1.5px] border-dashed px-5 text-center', over ? 'border-brand bg-brand-soft' : 'border-line2 bg-surface')}>
            <DropGlyph over={over} /><div className="mt-3 text-[16px] font-semibold">拖入多个文档或整个文件夹</div><div className="text-ink2">不支持的文件会单独列出，不影响其他文件</div>
            <div className="mt-4 flex flex-wrap justify-center gap-2"><Btn v="primary" s="lg" icon={Files} onClick={() => open({ type: 'picker', mode: 'batch' })}>选择多个文件</Btn><Btn s="lg" icon={FolderOpen} onClick={() => open({ type: 'picker', mode: 'folder' })}>选择文件夹</Btn></div>
            <button type="button" className="mt-3 text-[12px] text-brand-ink hover:underline" onClick={() => addBatch(FOLDER)}>载入 9 个示例文件</button>
          </div>
        ) : (
          <>
            <div className="mb-3 flex flex-wrap items-center gap-x-4 gap-y-2">
              <div className="min-w-[200px] flex-1"><div className="num mb-1.5 text-ink2">{b.state === 'paused' ? '已暂停' : b.state === 'running' ? '正在检查' : '共'} {live ? `${fin} / ${b.rows.length}` : `${b.rows.length} 个文件，已完成 ${done.length} 个`}</div><Bar pct={(fin / b.rows.length) * 100} /></div>
              <Btn icon={ArrowDownWideNarrow} aria-pressed={sort} className={sort ? '!bg-brand-soft !text-brand-ink' : ''} onClick={() => setSort(!sort)}>按严重程度排序</Btn>
              <Btn icon={FileOutput} disabled={!done.length} onClick={() => open({ type: 'report', scope: 'batch' })}>导出报告（{picked.length || done.length}）</Btn>
            </div>
            <div className={cx('sc overflow-x-auto rounded-[10px] border bg-surface', over ? 'border-brand' : 'border-line')}>
              <table className="w-full min-w-[860px] text-left">
                <thead><tr className="border-b border-line text-[12px] text-ink2">
                  <th className="h-9 w-10 pl-3"><Tick label="全选已完成的文件" on={!!done.length && picked.length === done.length} half={!!picked.length && picked.length < done.length} disabled={!done.length} set={(v) => setSel(v ? done.map((r) => r.id) : [])} /></th>
                  <th className="px-2 font-normal">文件名</th><th className="w-[200px] px-2 font-normal">检查状态</th>{['严重问题', '一般问题', '建议', '检查耗时'].map((t) => <th key={t} className="w-[76px] whitespace-nowrap px-2 text-right font-normal">{t}</th>)}<th className="w-[150px] px-3 text-right font-normal">操作</th></tr></thead>
                <tbody>{rows.map((r) => {
                  const num = (v: number, c: string) => <td className={cx('num px-2 text-right', r.state === 'done' && v ? c : 'text-ink3')}>{r.state === 'done' ? v : '–'}</td>
                  return (
                    <tr key={r.id} className="border-b border-line last:border-0 hover:bg-sub">
                      <td className="h-11 pl-3"><Tick label={`选择 ${r.file.name}`} disabled={r.state !== 'done'} on={sel.includes(r.id)} set={(v) => setSel(v ? [...sel, r.id] : sel.filter((x) => x !== r.id))} /></td>
                      <td className="max-w-[360px] px-2"><span className="flex items-center gap-2.5"><FileIcon name={r.file.name} size={17} /><span className="truncate" title={r.file.name}>{r.file.name}</span></span></td>
                      <td className="px-2">
                        {pw?.id === r.id ? (
                          <form className="flex items-center gap-1" onSubmit={(e) => { e.preventDefault(); if (pw.v === '2026') { setPw(null); retry(r) } else setPw({ ...pw, bad: true }) }}><input id="batch-pw" autoFocus type="password" className={cx('field !h-7 w-[120px]', pw.bad && '!border-crit')} placeholder={pw.bad ? '密码不正确' : '演示密码 2026'} aria-label="打开密码" value={pw.v} onChange={(e) => setPw({ id: r.id, v: e.target.value })} /><Btn s="sm" type="submit">解锁</Btn></form>
                        ) : (
                          <><span className={cx('flex items-center gap-1.5', ST[r.state][1])}>{r.state === 'running' && b.state === 'running' && <LoaderCircle size={14} className="spin" />}{r.state === 'running' && b.state === 'paused' ? '已暂停' : ST[r.state][0]}{r.state === 'running' && <span className="num text-ink2">{Math.round(r.pct)}%</span>}</span>
                            {r.msg && <span className="block truncate text-[12px] text-ink2" title={r.msg}>{r.msg}</span>}</>
                        )}
                      </td>
                      {num(r.n[0], 'text-crit font-medium')}{num(r.n[1], 'text-warn')}{num(r.n[2], 'text-info')}
                      <td className="num px-2 text-right text-ink2">{r.sec ? `${r.sec.toFixed(1)} 秒` : '–'}</td>
                      <td className="px-3"><span className="flex items-center justify-end gap-1">
                        {r.state === 'done' && <Btn s="sm" onClick={() => openBatchRow(r)}>查看问题</Btn>}
                        {(r.state === 'failed' || r.state === 'cancelled') && <Btn s="sm" onClick={() => retry(r)}>{r.state === 'failed' ? '重试' : '重新检查'}</Btn>}
                        {r.state === 'locked' && pw?.id !== r.id && <Btn s="sm" onClick={() => setPw({ id: r.id, v: '' })}>输入密码</Btn>}
                        <IconBtn icon={Trash2} label="移出列表" size={15} className="!h-7 !w-7" disabled={r.state === 'running'} onClick={() => patchBatch({ rows: b.rows.filter((x) => x.id !== r.id) })} />
                      </span></td>
                    </tr>)
                })}</tbody>
              </table>
            </div>
            <div className="mt-3 flex"><Btn v="ghost" disabled={live} onClick={() => { set({ batch: { ...b, rows: [], state: 'idle' } }); setSel([]) }}>清空列表</Btn></div>
          </>
        )}
      </div></div>
    </div>
  )
}
