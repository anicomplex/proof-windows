import { ArrowRight, CircleCheck, CircleDashed, Eye, EyeOff, FileOutput, FolderOpen, Save, Undo2, UserSearch, type LucideIcon } from 'lucide-react'
import { focusIssue, nav, open, sorted, undo, useS } from '../lib/store'
import type { Issue } from '../lib/types'
import { SEV, cx } from '../lib/utils'
import { FileIcon, SevIcon } from '../components/icons'
import { Btn, Tag } from '../components/ui'

function Group({ icon: I, tone, title, l, empty, note }: { icon: LucideIcon; tone: string; title: string; l: (Issue | { name: string; reason: string })[]; empty: string; note?: (i: Issue) => string }) {
  return (
    <section>
      <h2 className="mb-1.5 flex items-center gap-2 font-semibold"><I size={16} strokeWidth={1.9} className={tone} />{title}<span className="num font-normal text-ink2">{l.length}</span></h2>
      <div className="overflow-hidden rounded-[10px] border border-line bg-surface">
        {!l.length && <div className="px-3 py-2.5 text-ink2">{empty}</div>}
        {l.map((x) => 'id' in x ? (
          <button key={x.id} type="button" onClick={() => { nav('workbench'); focusIssue(x.id) }} className="group flex w-full items-center gap-2.5 border-b border-line px-3 py-2 text-left last:border-0 hover:bg-sub">
            <SevIcon sev={x.sev} size={15} /><span className="min-w-0 flex-1"><span className="block truncate">{x.title}</span><span className="num block truncate text-[12px] text-ink2">{note?.(x) ?? x.where}</span></span>
            <span className="hidden text-[12px] text-ink3 sm:inline">{SEV[x.sev].name}</span><ArrowRight size={14} className="text-ink3 group-hover:text-ink" />
          </button>
        ) : (
          <div key={x.name} className="flex flex-wrap gap-x-3 border-b border-line px-3 py-2 last:border-0"><span className="flex-1">{x.name}</span><span className="text-[12px] leading-5 text-ink2">{x.reason}</span></div>
        ))}
      </div>
    </section>
  )
}
export default function Done() {
  const s = useS((x) => x.session)
  if (!s) return null
  const l = sorted(s), by = (...st: string[]) => l.filter((i) => st.includes(s.status[i.id]))
  const fixed = by('fixed'), openL = by('open'), ign = by('ignored', 'always'), conf = by('confirmed')
  const crit = openL.filter((i) => i.sev === 'critical').length
  return (
    <div className="sc h-full">
      <div className="mx-auto max-w-[960px] px-4 pb-10 pt-6 sm:px-8">
        <div className="mb-4 flex flex-wrap items-start gap-3">
          <div className="min-w-0 flex-1 basis-[260px]">
            <h1 className="text-[20px] font-semibold leading-7">{s.saved ? (s.saved === s.file.name ? '修复已写入原稿' : '修复副本已保存') : fixed.length ? '修复已完成，尚未保存副本' : '处理结果'}</h1>
            <p className="text-ink2">{openL.length ? `提交前还有 ${openL.length} 项需要您确认${crit ? `，其中 ${crit} 项为严重问题` : ''}。` : l.length ? '所有问题均已处理。提交前请再通读一遍全文。' : '已检查的项目均未发现问题。'}</p>
          </div>
          <Btn onClick={() => nav('workbench')}>返回工作台</Btn>
        </div>

        <div className="grid items-stretch gap-2 md:grid-cols-[1fr_28px_1fr]">
          <div className="flex items-center gap-3 rounded-[10px] border border-line bg-surface p-3.5">
            <FileIcon name={s.file.name} size={28} />
            <div className="min-w-0 flex-1"><div className="flex items-center gap-2 text-[12px] text-ink2">原始文档{s.saved === s.file.name ? <Tag tone="crit">已被覆盖</Tag> : <Tag>未改动</Tag>}</div><div className="[overflow-wrap:anywhere]">{s.file.name}</div></div>
          </div>
          <ArrowRight size={18} className="m-auto hidden text-ink3 md:block" />
          <div className={cx('flex items-center gap-3 rounded-[10px] border p-3.5', s.saved ? 'border-brand bg-brand-soft' : 'border-dashed border-line2 bg-surface')}>
            <FileIcon name={s.file.name} size={28} />
            <div className="min-w-0 flex-1"><div className="flex items-center gap-2 text-[12px] text-ink2">修复后副本{s.saved ? <Tag tone="ok">已保存</Tag> : <Tag tone="warn">未保存</Tag>}</div><div className="[overflow-wrap:anywhere]">{s.saved ?? (fixed.length ? `包含 ${fixed.length} 项修复` : '还没有应用任何修复')}</div></div>
          </div>
        </div>
        <div className="mb-6 mt-3 flex flex-wrap gap-2">
          <Btn v={s.saved ? 'default' : 'primary'} icon={Save} onClick={() => open({ type: 'saveAs' })}>另存为</Btn>
          <Btn v={s.saved ? 'primary' : 'default'} icon={FileOutput} onClick={() => open({ type: 'report' })}>导出 PDF 检查报告</Btn>
          <Btn icon={Eye} disabled={!fixed.length} onClick={() => open({ type: 'changes' })}>预览修改</Btn>
          <Btn icon={FolderOpen} disabled={!s.saved} title={s.saved ? undefined : '保存副本后可用'} onClick={() => open({ type: 'explorer' })}>打开文件位置</Btn>
          <Btn icon={Undo2} disabled={!s.undo.length} onClick={undo}>撤销修改</Btn>
        </div>

        <div className="grid items-start gap-5 md:grid-cols-2">
          <div className="space-y-5">
            <Group icon={UserSearch} tone="text-warn" title="仍需人工确认" l={openL} empty="没有待确认的问题" />
            <Group icon={CircleDashed} tone="text-ink3" title="未能检查的项目" l={s.skipped} empty="所有项目均已检查" />
          </div>
          <div className="space-y-5">
            <Group icon={CircleCheck} tone="text-ok" title="已修复" l={fixed} empty="还没有修复任何问题" note={(i) => i.after ?? (i.id === 'review' ? '已接受 6 条修订，删除 3 条批注' : '已删除重复句')} />
            {conf.length > 0 && <Group icon={CircleCheck} tone="text-ok" title="您已确认" l={conf} empty="" />}
            <Group icon={EyeOff} tone="text-ink3" title="已忽略" l={ign} empty="没有忽略任何问题" />
          </div>
        </div>
      </div>
    </div>
  )
}
