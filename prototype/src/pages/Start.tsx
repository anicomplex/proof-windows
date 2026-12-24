import { useRef, useState } from 'react'
import { BadgeCheck, BookOpenText, Briefcase, ChevronRight, FileText, FlaskConical, FolderOpen, Landmark, Paperclip, Receipt, SlidersHorizontal, TriangleAlert, X, type LucideIcon } from 'lucide-react'
import { GRANT } from '../data/files'
import { addBatch, nav, open, pickFile, set, startCheck, toast, useS } from '../lib/store'
import type { HistoryRow, MockFile } from '../lib/types'
import { cx, kindOf, supported, when } from '../lib/utils'
import { DropGlyph, FileIcon } from '../components/icons'
import { Btn, Counts, IconBtn } from '../components/ui'
import { openHistory } from '../lib/store'

export const SCHEME_ICON: Record<string, LucideIcon> = { general: Briefcase, research: FlaskConical, thesis: BookOpenText, school: Landmark, finance: Receipt, custom: SlidersHorizontal }

const fromReal = (f: File): MockFile => {
  const kb = f.size / 1024
  return { name: f.name, size: kb > 1024 ? `${(kb / 1024).toFixed(1)} MB` : `${Math.max(1, Math.round(kb))} KB`, date: '', doc: /通知|公告|纪要/.test(f.name) ? 'notice' : kindOf(f.name) === 'xlsx' ? 'expense' : 'grant', trait: supported(f.name) ? undefined : 'unsupported', real: true }
}

function DropZone() {
  const [over, setOver] = useState(false)
  const depth = useRef(0)
  const file = useS((s) => s.pick.file), scheme = useS((s) => s.pick.scheme), ref = useS((s) => s.pick.ref)
  const bad = file && !supported(file.name)
  const drop = (e: React.DragEvent) => {
    e.preventDefault(); depth.current = 0; setOver(false)
    if (e.dataTransfer.getData('text/proof')) return pickFile(GRANT)
    const fs = [...e.dataTransfer.files]
    if (!fs.length) return
    if (fs.length > 1) { addBatch(fs.map(fromReal)); toast('已加入批量检查。原型不读取文件内容，结果为模拟数据') } else pickFile(fromReal(fs[0]))
  }
  return (
    <section aria-label="选择要检查的文件"
      onDragEnter={(e) => { e.preventDefault(); depth.current++; setOver(true) }} onDragOver={(e) => e.preventDefault()}
      onDragLeave={() => { if (--depth.current <= 0) { depth.current = 0; setOver(false) } }} onDrop={drop}
      className={cx('flex min-h-[252px] flex-col items-center justify-center rounded-xl border-[1.5px] px-5 py-6 text-center transition-colors', over ? 'border-brand bg-brand-soft' : file ? 'border-line bg-surface shadow-e1' : 'border-dashed border-line2 bg-surface')}>
      {!file || over ? (
        <>
          <DropGlyph over={over} />
          <div className="mt-3 text-[18px] font-semibold leading-7">{over ? '松开即可添加' : '将文件拖到这里'}</div>
          <div className="text-ink2">支持 Word、Excel、PowerPoint 和 PDF</div>
          <div className="mt-4 flex flex-wrap justify-center gap-2">
            <Btn v="primary" s="lg" icon={FileText} onClick={() => open({ type: 'picker', mode: 'open' })}>选择文件</Btn>
            <Btn s="lg" icon={FolderOpen} onClick={() => open({ type: 'picker', mode: 'folder' })}>选择文件夹</Btn>
          </div>
          <div draggable onDragStart={(e) => { e.dataTransfer.setData('text/proof', '1'); e.dataTransfer.effectAllowed = 'copy' }}
            className="mt-4 flex max-w-full items-center gap-2 rounded-lg px-2.5 py-1 text-[12px] text-ink2 hover:bg-sub">
            <FileIcon name={GRANT.name} size={14} />
            <span className="truncate">示例：把这份申报书拖入上方，或<button type="button" className="ml-0.5 font-medium text-brand-ink hover:underline" onClick={() => pickFile(GRANT)}>直接使用</button></span>
          </div>
        </>
      ) : (
        <div className="rise w-full max-w-[560px]">
          <div className="flex items-center gap-3 text-left">
            <FileIcon name={file.name} size={34} />
            <div className="min-w-0 flex-1">
              <div className="text-[15px] font-semibold leading-6 [overflow-wrap:anywhere]">{file.name}</div>
              <div className="num text-[12px] text-ink2">{file.size}{file.date && ` · 修改于 ${file.date}`}</div>
            </div>
            <IconBtn icon={X} label="移除文件" onClick={() => set((s) => ({ pick: { ...s.pick, file: null } }))} />
          </div>
          {bad ? (
            <div className="mt-4 flex gap-2.5 rounded-[10px] bg-warn-soft p-3 text-left">
              <TriangleAlert size={17} className="mt-0.5 flex-none text-warn" />
              <div><div className="font-medium">不支持这种文件格式</div>
                <div className="text-ink2">{kindOf(file.name) === 'img' ? '图片无法检查文字与格式。请先用扫描软件识别文字并保存为 PDF 或 Word。' : '请在原软件中另存为 docx、xlsx、pptx 或 PDF 后重新选择。'}</div></div>
            </div>
          ) : (
            <>
              {file.real && <div className="mt-3 rounded-lg bg-info-soft px-3 py-2 text-left text-ink2">这是交互原型，没有读取您的文件内容。接下来会用内置示例文档演示检查过程。</div>}
              {file.trait === 'locked' && <div className="mt-3 rounded-lg bg-sub px-3 py-2 text-left text-ink2">此文档受密码保护，开始检查时需要输入密码。</div>}
            </>
          )}
          <div className="mt-5 flex justify-center gap-2">
            {!bad && <Btn v="primary" s="lg" className="min-w-[132px]" onClick={() => startCheck(file, scheme, ref)}>开始检查</Btn>}
            <Btn s="lg" v={bad ? 'primary' : 'default'} onClick={() => open({ type: 'picker', mode: 'open' })}>{bad ? '重新选择' : '更换文件'}</Btn>
          </div>
        </div>
      )}
    </section>
  )
}

function SchemePick() {
  const schemes = useS((s) => s.schemes), pick = useS((s) => s.pick)
  return (
    <section>
      <div className="mb-2 flex items-center gap-2">
        <h2 id="sp" className="font-semibold">检查方案</h2>
        {pick.file && pick.auto && supported(pick.file.name) && <span className="text-[12px] text-ink2">已按文件名推荐</span>}
        <button type="button" className="ml-auto text-[12px] text-brand-ink hover:underline" onClick={() => { set({ schemeSel: pick.scheme }); nav('schemes') }}>查看规则</button>
      </div>
      <div role="radiogroup" aria-labelledby="sp" className="grid grid-cols-2 gap-2 sm:grid-cols-3">
        {schemes.map((x) => {
          const I = SCHEME_ICON[x.id] ?? SlidersHorizontal, on = pick.scheme === x.id
          return (
            <button key={x.id} type="button" role="radio" aria-checked={on} onClick={() => set((s) => ({ pick: { ...s.pick, scheme: x.id, auto: false } }))}
              className={cx('flex items-center gap-2.5 rounded-[10px] border px-3 py-2.5 text-left transition-colors', on ? 'border-brand bg-brand-soft' : 'border-line bg-surface hover:border-line2')}>
              <I size={18} strokeWidth={1.6} className={cx('flex-none', on ? 'text-brand-ink' : 'text-ink3')} />
              <span className="min-w-0"><span className={cx('block truncate', on && 'font-medium')}>{x.name}</span><span className="block truncate text-[12px] text-ink2">{x.desc}</span></span>
            </button>
          )
        })}
      </div>
    </section>
  )
}
function RefRow() {
  const ref = useS((s) => s.pick.ref)
  return (
    <section className="flex flex-wrap items-center gap-x-3 gap-y-2 rounded-[10px] border border-line bg-surface px-3 py-2.5">
      <Paperclip size={17} strokeWidth={1.6} className="text-ink3" />
      <div className="min-w-0 flex-1 basis-[200px]">
        {ref ? <div className="truncate">{ref}</div> : <div>附加通知文件或标准模板 <span className="text-ink3">（可选）</span></div>}
        <div className="text-[12px] text-ink2">{ref ? '将用它核对附件清单与格式要求' : '作为本次检查的参考依据，用于核对附件清单与格式要求'}</div>
      </div>
      {ref && <Btn v="ghost" onClick={() => set((s) => ({ pick: { ...s.pick, ref: null } }))}>移除</Btn>}
      <Btn onClick={() => open({ type: 'picker', mode: 'ref' })}>{ref ? '更换' : '添加依据'}</Btn>
    </section>
  )
}
export const doneState = (h: HistoryRow) => {
  const t = h.n[0] + h.n[1] + h.n[2]
  return t === 0 ? { t: '未发现问题', c: 'text-ok' } : h.handled >= t ? { t: '已处理完', c: 'text-ok' } : h.handled ? { t: `已处理 ${h.handled} / ${t}`, c: 'text-ink2' } : { t: '未处理', c: 'text-warn' }
}
export function FileRow({ h }: { h: HistoryRow }) {
  const d = doneState(h)
  return (
    <button type="button" onClick={() => openHistory(h)} className="group flex w-full items-center gap-3 border-b border-line px-3 py-2 text-left last:border-0 hover:bg-sub">
      <FileIcon name={h.file.name} size={18} />
      <span className="min-w-0 flex-1 truncate">{h.file.name}</span>
      <span className="hidden w-[180px] flex-none text-[12px] md:block">{h.n[0] + h.n[1] + h.n[2] ? <Counts n={h.n} /> : <span className="text-ink3">0 个问题</span>}</span>
      <span className={cx('num w-[88px] flex-none text-[12px]', d.c)}>{d.t}</span>
      <span className="num hidden w-[104px] flex-none text-right text-[12px] text-ink2 sm:block">{when(h.at)}</span>
      <ChevronRight size={15} className="flex-none text-ink3 group-hover:text-ink" />
    </button>
  )
}
export default function Start() {
  const hist = useS((s) => s.history)
  const seen = new Set<string>()
  const recent = hist.filter((h) => !seen.has(h.file.name) && seen.add(h.file.name)).slice(0, 5)
  return (
    <div className="sc h-full">
      <div className="mx-auto flex max-w-[920px] flex-col gap-5 px-4 pb-10 pt-6 sm:px-8">
        <h1 className="sr-only">开始检查</h1>
        <DropZone />
        <SchemePick />
        <RefRow />
        <section>
          <div className="mb-2 flex items-center"><h2 className="font-semibold">最近检查</h2><button type="button" className="ml-auto text-[12px] text-brand-ink hover:underline" onClick={() => nav('recent')}>全部文档</button></div>
          <div className="overflow-hidden rounded-[10px] border border-line bg-surface">
            {recent.length ? recent.map((h) => <FileRow key={h.id} h={h} />) : <div className="flex items-center gap-2 px-4 py-6 text-ink2"><BadgeCheck size={16} />检查过的文档会显示在这里</div>}
          </div>
        </section>
      </div>
    </div>
  )
}
