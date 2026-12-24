import { useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { ArrowRight, ArrowUp, Check, CloudUpload, Copy, FileOutput, Folder, HardDrive, Monitor, Search, ShieldCheck, TriangleAlert, Clock3 } from 'lucide-react'
import { issueOf } from '../data/docs'
import { CORRUPT, EXPENSE, FILES, FOLDER, GRANT, IMAGE, LOCKED, MINUTES, NOTICE, REFS } from '../data/files'
import { IMPORTED } from '../data/templates'
import { addBatch, close, focusIssue, get, mark, nav, open, patchSettings, pickFile, schemeName, scoreOf, set, sorted, tally, toast, useS } from '../lib/store'
import { SEV, STATUS, cx, stamp } from '../lib/utils'
import { DocPage, pageW } from '../docs'
import { DocCtx } from '../docs/Paper'
import { AppIcon, FileIcon, SevIcon } from '../components/icons'
import { Bar, Btn, Dialog, IconBtn, Seg, Tick } from '../components/ui'

/* ── 模拟 Windows 文件选择窗口 ── */
function Picker({ mode }: { mode: 'open' | 'folder' | 'ref' | 'batch' | 'template' }) {
  const multi = mode === 'batch', isRef = mode === 'ref' || mode === 'template'
  const [sel, setSel] = useState<string[]>(mode === 'folder' ? ['申报材料'] : [])
  const [q, setQ] = useState('')
  const rows = mode === 'folder' ? [{ name: '申报材料', size: `${FOLDER.length} 个文件`, date: '2026/12/23 17:42' }] : mode === 'template' ? [{ name: IMPORTED.name, size: '52 KB', date: '2026/12/20 09:16' }] : isRef ? REFS : multi ? FOLDER : FILES
  const list = rows.filter((r) => r.name.includes(q))
  const note = (n: string) => ({ [LOCKED.name]: '受密码保护', [CORRUPT.name]: '文件损坏', [IMAGE.name]: '格式不支持', [EXPENSE.name]: '部分内容无法读取', [MINUTES.name]: '没有问题', [NOTICE.name]: '3 个问题', [GRANT.name]: '12 个问题，推荐' })[n]
  const go = (names = sel) => {
    if (!names.length) return
    if (mode === 'folder') return addBatch(FOLDER)
    if (mode === 'batch') return addBatch(FOLDER.filter((f) => names.includes(f.name)))
    if (mode === 'ref') { set((s) => ({ dialog: null, pick: { ...s.pick, ref: names[0] } })); return }
    if (mode === 'template') {
      if (get().templates.some((t) => t.id === 'new')) { set({ dialog: null, tplSel: 'new' }); return toast('这份模板已经导入') }
      set((s) => ({ dialog: null, templates: [...s.templates, IMPORTED], tplSel: 'new' })); return
    }
    pickFile(FILES.find((f) => f.name === names[0])!)
  }
  const title = { open: '选择要检查的文件', folder: '选择文件夹', ref: '选择检查依据', batch: '选择多个文件', template: '导入通知、指南或模板' }[mode]
  return (
    <Dialog title={title} width={820} flush foot={<>
      <span className="mr-auto text-[12px] text-ink2">{mode === 'folder' ? '将检查文件夹中的全部文档' : multi ? `已选 ${sel.length} 个文件` : isRef ? 'Word、PDF 与 Word 模板' : '内置示例文件，覆盖各种检查情形'}</span>
      <Btn onClick={close}>取消</Btn><Btn v="primary" disabled={!sel.length} onClick={() => go()}>{mode === 'folder' ? '选择文件夹' : '打开'}</Btn></>}>
      <div className="flex items-center gap-2 border-y border-line bg-app px-3 py-2">
        <IconBtn icon={ArrowUp} label="上一级" disabled />
        <div className="field flex min-w-0 flex-1 items-center gap-1.5 text-ink2"><Folder size={15} className="flex-none" /><span className="truncate">文档 › {isRef ? '通知与模板' : mode === 'folder' ? '2026年底' : '申报材料'}</span></div>
        <label className="relative hidden w-[190px] sm:block"><Search size={14} className="absolute left-2.5 top-[9px] text-ink3" /><input id="picker-search" className="field w-full !pl-8" placeholder="搜索" aria-label="搜索文件" value={q} onChange={(e) => setQ(e.target.value)} /></label>
      </div>
      <div className="flex min-h-[300px]">
        <div className="hidden w-[150px] flex-none border-r border-line p-2 md:block" aria-hidden="true">{[[Clock3, '最近使用'], [Monitor, '桌面'], [Folder, '文档'], [Folder, '下载'], [HardDrive, '本地磁盘 (D:)']].map(([I, n], i) => { const C = I as typeof Folder; return <div key={i} className={cx('flex h-8 items-center gap-2 rounded-lg px-2', i === 2 ? 'bg-hover' : 'text-ink2')}><C size={15} strokeWidth={1.75} />{n as string}</div> })}</div>
        <div className="min-w-0 flex-1 p-2" role="listbox" aria-multiselectable={multi}>
          {multi && <div className="flex h-8 items-center px-2"><Tick on={sel.length === list.length && !!list.length} half={!!sel.length && sel.length < list.length} set={(v) => setSel(v ? list.map((x) => x.name) : [])}><span className="text-ink2">全选</span></Tick></div>}
          {list.map((f) => {
            const on = sel.includes(f.name)
            return (
              <button key={f.name} type="button" role="option" aria-selected={on} onDoubleClick={() => go([f.name])} onClick={() => setSel(multi ? (on ? sel.filter((x) => x !== f.name) : [...sel, f.name]) : [f.name])}
                className={cx('flex min-h-9 w-full items-center gap-2.5 rounded-lg px-2 py-1 text-left', on ? 'bg-brand-soft' : 'hover:bg-sub')}>
                {multi && <span className={cx('grid h-4 w-4 flex-none place-items-center rounded-[4px] border', on ? 'border-brand bg-brand text-on-brand' : 'border-ink3')}>{on && <Check size={12} strokeWidth={3} />}</span>}
                {mode === 'folder' ? <Folder size={18} className="text-warn" strokeWidth={1.75} /> : <FileIcon name={f.name} size={16} />}
                <span className="min-w-0 flex-1"><span className="block truncate">{f.name}</span>{!isRef && note(f.name) && <span className="block truncate text-[12px] leading-4 text-ink2">示例：{note(f.name)}</span>}</span>
                <span className="num hidden w-[118px] flex-none text-[12px] text-ink2 sm:block">{f.date}</span><span className="num w-[64px] flex-none text-right text-[12px] text-ink2">{f.size}</span>
              </button>
            )
          })}
          {!list.length && <div className="px-3 py-8 text-center text-ink2">没有匹配的文件</div>}
        </div>
      </div>
    </Dialog>
  )
}

/* ── 比较两处 ── */
function Clip({ page, mk, issue }: { page: number; mk: string; issue: string }) {
  const doc = get().session!.doc, box = useRef<HTMLDivElement>(null), [k, setK] = useState(0)
  useLayoutEffect(() => { const w = box.current!.clientWidth; setK(Math.max(0.68, Math.min(1, w / (pageW(doc) - 150)))) }, [doc])
  useLayoutEffect(() => {
    if (!k) return
    const b = box.current!, e = b.querySelector(`[data-mk="${mk}"]`)
    if (!e) return
    const r = e.getBoundingClientRect(), c = b.getBoundingClientRect()
    b.scrollTop = r.top - c.top - (b.clientHeight - r.height) / 2
    b.scrollLeft = pageW(doc) * k > b.clientWidth ? Math.max(0, Math.min(75 * k, r.left - c.left - 20)) : 0
    if (r.right - c.left - b.scrollLeft > b.clientWidth) b.scrollLeft = r.right - c.left - b.clientWidth + 30
  }, [k, mk, doc])
  const ctx = useMemo(() => ({ doc, status: { [issue]: 'open' as const }, active: issue }), [doc, issue])
  return <div ref={box} className="sc h-[250px] rounded-lg border border-line bg-canvas"><div style={{ width: pageW(doc) * (k || 1), height: (doc === 'expense' ? 794 : 1123) * (k || 1), overflow: 'hidden' }}>{k > 0 && <div style={{ transform: `scale(${k})`, transformOrigin: '0 0', width: pageW(doc) }}><DocCtx value={ctx}><DocPage doc={doc} n={page} /></DocCtx></div>}</div></div>
}
const DIFF: Record<string, [string, string, string][]> = {
  money: [['财政资金', '150 万元', '150.0 万元'], ['自筹资金', '50 万元', '48.0 万元'], ['总经费', '200 万元', '198.0 万元']],
  'e-cap': [['合计金额', '3,486.00 元', '3,468 元']],
}
function Compare({ issue }: { issue: string }) {
  const s = useS((x) => x.session)!
  const i = issueOf(s.doc, issue)
  return (
    <Dialog title={`比较两处：${i.title}`} sub={i.why} width={1000} foot={<>
      <span className="mr-auto text-[12px] text-ink2">交稿不判断哪一处正确，请核对后在原文中修改</span>
      <Btn onClick={close}>关闭</Btn>
      {s.status[issue] === 'open' && <Btn v="primary" icon={Check} onClick={() => { mark([issue], 'confirmed', `已确认：${i.title}`); close() }}>标记为已确认</Btn>}</>}>
      <div className="grid gap-4 md:grid-cols-2">
        {i.quotes.slice(0, 2).map((q) => (
          <div key={q.k} className="min-w-0"><div className="mb-1.5 flex items-center"><span className="flex-1 font-medium">{q.label}</span><button type="button" className="text-[12px] text-brand-ink hover:underline" onClick={() => { close(); nav('workbench'); focusIssue(issue, q.k) }}>在文档中定位</button></div><Clip page={q.page} mk={`${issue}-${q.k}`} issue={issue} /></div>
        ))}
      </div>
      {DIFF[issue] && <table className="num mt-4 w-full"><thead><tr className="border-b border-line text-left text-[12px] text-ink2"><th className="h-8 font-normal">项目</th><th className="font-normal">{i.quotes[0].label.split(' · ')[0]}</th><th className="font-normal">{i.quotes[1].label.split(' · ')[0]}</th><th className="font-normal">结果</th></tr></thead>
        <tbody>{DIFF[issue].map(([a, b, c]) => { const same = parseFloat(b.replace(',', '')) === parseFloat(c.replace(',', '')); return <tr key={a} className="border-b border-line last:border-0"><td className="h-9">{a}</td><td>{b}</td><td>{c}</td><td className={same ? 'text-ok' : 'text-crit'}>{same ? '一致' : `相差 ${Math.abs(parseFloat(b.replace(',', '')) - parseFloat(c.replace(',', '')))} ${issue === 'money' ? '万元' : '元'}`}</td></tr> })}</tbody></table>}
    </Dialog>
  )
}

/* ── 需预览的修复 ── */
const REVS: [number, React.ReactNode][] = [
  [4, <><del className="text-ink3">近年来</del>（删除）</>], [4, <><ins>近十年来</ins>（插入）</>], [6, <><ins>（透光率30%、50%、70%）</ins>（插入）</>],
  [6, <><del className="text-ink3">大约</del>（删除）</>], [10, <><del className="text-ink3">显著</del>（删除）</>], [10, <><ins>有效</ins>（插入）</>],
]
const CMTS: [number, string][] = [[4, '此处建议补充数据来源。'], [6, '梯度设置的依据请在答辩时说明。'], [10, '是否有监测方案？请与正文对应。']]
function FixPreview({ issue }: { issue: string }) {
  const s = useS((x) => x.session)!, i = issueOf(s.doc, issue), rev = issue === 'review'
  const [ok, setOk] = useState(false)
  return (
    <Dialog title={rev ? '接受修订并删除批注' : '删除重复内容'} sub="修改只写入修复副本，原稿保持不变" width={600} foot={<>
      <span className="mr-auto"><Tick on={ok} set={setOk}><span>{rev ? '我已逐条查看以上修订与批注' : '我已对照原文，确认内容重复'}</span></Tick></span>
      <Btn onClick={close}>取消</Btn><Btn v="primary" disabled={!ok} onClick={() => { mark([issue], 'fixed', rev ? '已接受 6 条修订，删除 3 条批注' : `已修复：${i.title}`); close(); focusIssue(issue) }}>应用修复</Btn></>}>
      {rev ? <>
        <h3 className="mb-1 font-medium">将接受 6 条修订</h3>
        <ul className="rounded-[10px] border border-line">{REVS.map(([p, t], k) => <li key={k} className="flex gap-3 border-b border-line px-3 py-1.5 last:border-0"><span className="num w-[52px] flex-none text-ink2">第 {p} 页</span><span>{t}</span></li>)}</ul>
        <h3 className="mb-1 mt-4 font-medium">将删除 3 条批注</h3>
        <ul className="rounded-[10px] border border-line">{CMTS.map(([p, t]) => <li key={p} className="flex gap-3 border-b border-line px-3 py-1.5 last:border-0"><span className="num w-[52px] flex-none text-ink2">第 {p} 页</span><span>{t}</span></li>)}</ul>
      </> : <>
        <div className="text-[12px] text-ink2">修改前</div>
        <p className="mb-3 mt-1 rounded-[10px] border border-line px-3 py-2">{i.quotes[0].text}发放标准参照申报单位现行规定执行，通过银行转账发放。<del className="rounded bg-crit-soft text-crit">{i.quotes[1].text}</del></p>
        <div className="text-[12px] text-ink2">修改后</div>
        <p className="mt-1 rounded-[10px] border border-line px-3 py-2">{i.quotes[0].text}发放标准参照申报单位现行规定执行，通过银行转账发放。</p>
      </>}
    </Dialog>
  )
}

/* ── 批量修复 ── */
function BatchFix() {
  const s = useS((x) => x.session)!
  const l = sorted(s).filter((i) => i.fix === 'auto' && s.status[i.id] === 'open')
  const hold = sorted(s).filter((i) => i.fix !== 'auto' && s.status[i.id] === 'open').length
  const [sel, setSel] = useState(l.map((i) => i.id))
  return (
    <Dialog title="一键修复格式问题" sub="只包含结果确定的格式与属性调整，每项都可以单独撤销" width={620} foot={<><Btn onClick={close}>取消</Btn><Btn v="primary" disabled={!sel.length} onClick={() => { mark(sel, 'fixed', `已修复 ${sel.length} 项格式问题`); close() }}>修复所选 {sel.length} 项</Btn></>}>
      <div className="overflow-hidden rounded-[10px] border border-line">
        {l.map((i) => (
          <div key={i.id} className="border-b border-line px-3 py-2.5 last:border-0"><Tick on={sel.includes(i.id)} set={(v) => setSel(v ? [...sel, i.id] : sel.filter((x) => x !== i.id))}>
            <span><span className="font-medium">{i.title}</span><span className="num ml-2 text-[12px] text-ink2">{i.where}</span><span className="flex flex-wrap items-center gap-x-2 text-ink2"><span>{i.before}</span><ArrowRight size={13} /><span className="text-ok">{i.after}</span></span></span></Tick></div>
        ))}
      </div>
      {hold > 0 && <p className="mt-3 text-ink2">另有 {hold} 项涉及金额、日期、单位名称或正文内容，需要您逐项确认，不在一键修复范围内。</p>}
    </Dialog>
  )
}

/* ── 另存为 ── */
function SaveAs() {
  const s = useS((x) => x.session)!, suffix = useS((x) => x.settings.suffix), clearMeta = useS((x) => x.settings.clearMeta)
  const ext = s.file.name.slice(s.file.name.lastIndexOf('.')), base = s.file.name.slice(0, -ext.length)
  const [name, setName] = useState(s.saved ? s.saved.slice(0, -ext.length) : base + suffix), [ok, setOk] = useState(false), [busy, setBusy] = useState(false)
  const l = sorted(s), fixed = l.filter((i) => s.status[i.id] === 'fixed').length, left = l.filter((i) => s.status[i.id] === 'open').length
  const same = name.trim() === base, bad = /[\\/:*?"<>|]/.test(name)
  useEffect(() => { if (!busy) return; const t = setTimeout(() => { set((x) => ({ session: x.session && { ...x.session, saved: name.trim() + ext }, dialog: null, page: 'done' })); toast('模拟保存完成，原型不会写入真实文件', { tone: 'ok' }) }, 900); return () => clearTimeout(t) }, [busy])
  return (
    <Dialog title="另存修复副本" sub={`包含 ${fixed} 项修复${left ? `，仍有 ${left} 项待确认` : ''}`} width={560} foot={<><Btn onClick={close}>取消</Btn><Btn v={same ? 'danger' : 'primary'} busy={busy} disabled={!name.trim() || bad || (same && !ok)} onClick={() => setBusy(true)}>{same ? '覆盖原稿' : '保存副本'}</Btn></>}>
      <label className="mb-1 block text-[12px] text-ink2" htmlFor="save-name">文件名</label>
      <div className="flex items-center gap-2"><input id="save-name" className={cx('field flex-1', bad && '!border-crit')} value={name} onChange={(e) => { setName(e.target.value); setOk(false) }} /><span className="text-ink2">{ext}</span></div>
      {bad && <p className="mt-1 text-[12px] text-crit">文件名不能包含 \ / : * ? " &lt; &gt; |</p>}
      <div className="mt-3 text-[12px] text-ink2">保存位置</div><div className="mt-1 flex items-center gap-2"><Folder size={15} className="text-ink2" />文档 › 申报材料</div>
      {same ? (
        <div className="mt-4 rounded-[10px] bg-crit-soft p-3" role="alert"><div className="flex items-center gap-2 font-medium text-crit"><TriangleAlert size={16} />这会覆盖原始文档</div><p className="mt-1">覆盖后无法通过“撤销”恢复原稿。建议使用其他文件名。</p><div className="mt-2"><Tick on={ok} set={setOk}><span>我了解原稿将被覆盖</span></Tick></div></div>
      ) : <div className="mt-4 flex items-start gap-2 rounded-[10px] bg-ok-soft px-3 py-2"><ShieldCheck size={16} className="mt-0.5 flex-none text-ok" />原始文档保持不变，修复只写入副本。</div>}
      {clearMeta && <p className="mt-2 text-[12px] text-ink2">按设置，副本会同时清除文档属性。</p>}
    </Dialog>
  )
}

/* ── 检查报告 ── */
function Report({ batch }: { batch?: boolean }) {
  const s = useS((x) => x.session), b = useS((x) => x.batch)
  const [fmt, setFmt] = useState<'pdf' | 'docx' | 'html'>('pdf'), [quote, setQuote] = useState(true), [ign, setIgn] = useState(true), [skip, setSkip] = useState(true), [pct, setPct] = useState(-1)
  useEffect(() => {
    if (pct < 0) return
    if (pct >= 100) { close(); toast(`${fmt.toUpperCase()} 报告已生成（模拟，未写入真实文件）`, { tone: 'ok' }); return }
    const t = setTimeout(() => setPct(pct + 12), 90)
    return () => clearTimeout(t)
  }, [pct, fmt])
  const paper = useRef<HTMLDivElement>(null)
  const copy = async () => { try { await navigator.clipboard.writeText(paper.current!.innerText); toast('报告文字已复制', { tone: 'ok' }) } catch { toast('无法访问剪贴板，请在报告中手动选择文字', { tone: 'warn' }) } }
  const l = s && !batch ? sorted(s).filter((i) => ign || !['ignored', 'always'].includes(s.status[i.id])) : []
  const done = b.rows.filter((r) => r.state === 'done')
  const td = 'border border-[#c9d1d4] px-2 py-1 align-top', th = td + ' bg-[#f3f6f7] text-left font-medium'
  return (
    <Dialog title={batch ? '导出批量检查报告' : '导出检查报告'} width={980} flush foot={<>
      {pct >= 0 && <div className="mr-auto w-[200px]"><Bar pct={pct} /></div>}
      <Btn icon={Copy} onClick={copy}>复制文字</Btn><Btn onClick={close}>取消</Btn><Btn v="primary" icon={FileOutput} busy={pct >= 0} onClick={() => setPct(0)}>导出 {fmt === 'pdf' ? 'PDF' : fmt === 'docx' ? 'Word' : '网页'}</Btn></>}>
      <div className="flex flex-col border-t border-line md:h-[600px] md:flex-row">
        <div className="sc order-2 flex-1 bg-canvas p-4 sm:p-6 md:order-1">
          <div ref={paper} className="mx-auto max-w-[660px] bg-white px-7 py-8 text-[12px] leading-[1.6] text-[#1b1b1b] shadow-e2 sm:px-10" style={{ colorScheme: 'light' }}>
            <div className="flex items-center gap-2 border-b border-[#1b1b1b] pb-2"><AppIcon size={18} /><span className="flex-1">交稿 Proof</span><span className="num">{stamp(batch ? Date.now() : s!.at)}</span></div>
            <h3 className="mt-4 text-[20px] font-semibold">{batch ? '批量检查报告' : '文档检查报告'}</h3>
            {batch ? <>
              <p className="mt-1">共 {b.rows.length} 个文件，完成检查 {done.length} 个。方案：{schemeName(b.scheme)}。</p>
              <table className="num mt-3 w-full border-collapse"><thead><tr>{['文件', '结果', '严重', '一般', '建议'].map((x) => <th key={x} className={th + ' whitespace-nowrap'}>{x}</th>)}</tr></thead><tbody>{b.rows.map((r) => <tr key={r.id}><td className={td + ' [overflow-wrap:anywhere]'}>{r.file.name}</td><td className={td + ' whitespace-nowrap'}>{{ done: '已完成', failed: '检查失败', locked: '需要密码', unsupported: '格式不支持' }[r.state as string] ?? '未检查'}</td>{r.n.map((n, i) => <td key={i} className={td + ' text-right'}>{r.state === 'done' ? n : '–'}</td>)}</tr>)}</tbody></table>
            </> : s && <>
              <table className="mt-3 w-full border-collapse"><tbody>
                <tr><th className={th + ' w-[84px]'}>文档</th><td className={td + ' [overflow-wrap:anywhere]'} colSpan={3}>{s.file.name}</td></tr>
                <tr><th className={th}>检查方案</th><td className={td}>{schemeName(s.scheme)}</td><th className={th + ' w-[84px]'}>质量评分</th><td className={td + ' num'}>{scoreOf(s)}</td></tr>
                <tr><th className={th}>检查依据</th><td className={td}>{s.ref ?? '未附通知或模板'}</td><th className={th}>检查方式</th><td className={td}>{s.ai ? '本地规则、本地 AI' : '本地规则'}</td></tr>
              </tbody></table>
              <p className="num mt-3">共发现 {Object.keys(s.status).length} 个问题，其中严重 {tally(s, ['open', 'fixed', 'ignored', 'always', 'confirmed'])[0]} 项。已修复 {Object.values(s.status).filter((x) => x === 'fixed').length} 项，已确认 {Object.values(s.status).filter((x) => x === 'confirmed').length} 项，已忽略 {Object.values(s.status).filter((x) => x === 'ignored' || x === 'always').length} 项，待处理 {Object.values(s.status).filter((x) => x === 'open').length} 项。</p>
              <h4 className="mb-1.5 mt-4 text-[14px] font-semibold">问题明细</h4>
              {l.length ? <table className="w-full border-collapse"><thead><tr><th className={th + ' w-[44px]'}>级别</th><th className={th}>问题</th><th className={th + ' w-[64px]'}>状态</th></tr></thead><tbody>{l.map((i) => <tr key={i.id}><td className={td} style={{ color: `rgb(var(--p-${i.sev === 'critical' ? 'crit' : i.sev === 'normal' ? 'warn' : 'info'}))` }}>{SEV[i.sev].name}</td><td className={td}><b className="font-semibold">{i.title}</b><span className="num ml-1.5 text-[#5d6a70]">{i.where}</span>{quote && i.quotes.map((q) => <span key={q.k} className="block text-[#444]">“{q.text}”</span>)}<span className="block">{i.advice}</span></td><td className={td}>{STATUS[s.status[i.id]]}</td></tr>)}</tbody></table> : <p>已检查的项目均未发现问题。</p>}
              {skip && <><h4 className="mb-1.5 mt-4 text-[14px] font-semibold">未检查项目</h4><ul className="list-disc pl-5">{s.skipped.map((x) => <li key={x.name}>{x.name}：{x.reason}</li>)}</ul></>}
            </>}
            <p className="mt-5 border-t border-[#c9d1d4] pt-2 text-[#5d6a70]">本报告由软件辅助生成，仅反映已检查的项目。金额、日期、单位名称与学术内容请以人工核对为准。演示数据。</p>
          </div>
        </div>
        <div className="order-1 w-full flex-none space-y-3 border-b border-line p-4 md:order-2 md:w-[220px] md:border-b-0 md:border-l">
          <div><div className="mb-1.5 text-[12px] text-ink2">导出格式</div><Seg label="导出格式" value={fmt} set={setFmt} items={[{ id: 'pdf', name: 'PDF' }, { id: 'docx', name: 'Word' }, { id: 'html', name: '网页' }]} /></div>
          {!batch && <div className="flex flex-wrap gap-x-4 gap-y-2 md:flex-col"><div className="text-[12px] text-ink2 max-md:w-full">报告内容</div><Tick on={quote} set={setQuote}>原文摘录</Tick><Tick on={ign} set={setIgn}>已忽略的问题</Tick><Tick on={skip} set={setSkip}>未检查项目</Tick></div>}
        </div>
      </div>
    </Dialog>
  )
}

function Changes() {
  const s = useS((x) => x.session)!, l = sorted(s).filter((i) => s.status[i.id] === 'fixed')
  return (
    <Dialog title="预览修改" sub={`共 ${l.length} 项，只写入修复副本`} width={640} foot={<Btn v="primary" onClick={close}>完成</Btn>}>
      {l.length ? <div className="overflow-hidden rounded-[10px] border border-line">{l.map((i) => (
        <div key={i.id} className="flex flex-wrap items-center gap-x-3 gap-y-1.5 border-b border-line px-3 py-2.5 last:border-0">
          <SevIcon sev={i.sev} size={15} /><div className="min-w-0 flex-1 basis-[240px]"><div className="font-medium">{i.title}<span className="num ml-2 text-[12px] font-normal text-ink2">{i.where}</span></div><div className="flex flex-wrap items-center gap-x-2 text-ink2"><span className="line-through decoration-ink3">{i.before ?? (i.id === 'review' ? '6 条修订，3 条批注' : i.quotes[1]?.text)}</span><ArrowRight size={13} /><span className="text-ok">{i.after ?? (i.id === 'review' ? '已接受并清除' : '已删除')}</span></div></div>
          <Btn s="sm" onClick={() => { close(); nav('workbench'); focusIssue(i.id) }}>查看</Btn><Btn s="sm" onClick={() => mark([i.id], 'open', `已恢复为待处理：${i.title}`)}>撤销</Btn>
        </div>))}</div> : <p className="py-6 text-center text-ink2">没有已应用的修改。</p>}
    </Dialog>
  )
}
function Explorer() {
  const s = useS((x) => x.session)!
  return (
    <Dialog title="文件位置" sub="文档 › 申报材料" width={620} foot={<Btn v="primary" onClick={close}>关闭</Btn>}>
      {[...(s.saved ? [{ n: s.saved, d: '刚刚', on: true }] : []), { n: s.file.name, d: s.file.date || '—', on: false }].map((f) => <div key={f.n} className={cx('flex h-10 items-center gap-2.5 rounded-lg px-2.5', f.on && 'bg-brand-soft')}><FileIcon name={f.n} size={17} /><span className="min-w-0 flex-1 truncate">{f.n}</span><span className="num text-[12px] text-ink2">{f.d}</span></div>)}
      <p className="mt-3 text-[12px] text-ink2">原型中为模拟窗口。正式版会打开 Windows 文件资源管理器，并选中修复副本。</p>
    </Dialog>
  )
}
function Online() {
  const [ok, setOk] = useState(false)
  const Li = ({ y, children }: { y?: boolean; children: React.ReactNode }) => <li className="flex gap-2 py-1"><span className={cx('w-[52px] flex-none', y ? 'text-warn' : 'text-ok')}>{y ? '会发送' : '不发送'}</span><span>{children}</span></li>
  return (
    <Dialog title="开启在线 AI 辅助检查" sub="开启后，部分文字会离开这台电脑。请先了解传输范围。" width={560} foot={<><Btn onClick={close}>保持关闭</Btn><Btn v="primary" disabled={!ok} onClick={() => { patchSettings({ online: true }); close(); toast('在线 AI 已开启，每次上传前都会再次询问', { tone: 'warn' }) }}>开启</Btn></>}>
      <ul className="rounded-[10px] border border-line px-3 py-1.5"><Li y>您在每次检查时选定的段落文字</Li><Li>文件本身、图片与附件</Li><Li>作者信息、批注与修订记录</Li><Li>未选定的正文、表格与金额</Li></ul>
      <div className="mt-3 flex gap-2 text-ink2"><CloudUpload size={16} className="mt-0.5 flex-none" /><p>每次上传前会显示将要发送的文字。涉密或未公开的材料请勿使用在线检查。</p></div>
      <div className="mt-4"><Tick on={ok} set={setOk}><span>我了解传输范围，并确认有权处理这些内容</span></Tick></div>
    </Dialog>
  )
}
function Quit() {
  const s = useS((x) => x.session), dirty = !!s && !!s.undo.length && !s.saved
  return (
    <Dialog title={dirty ? '修复尚未保存，仍要关闭吗？' : '关闭交稿 Proof？'} width={440} foot={<><Btn onClick={close}>取消</Btn>{dirty && <Btn onClick={() => open({ type: 'saveAs' })}>另存副本</Btn>}<Btn v="danger" onClick={() => { close(); window.dispatchEvent(new Event('proof-quit')) }}>关闭</Btn></>}>
      <p className="text-ink2">{dirty ? '处理记录会保留在本机，但修复内容还没有写入副本。' : '检查记录会保留在本机，下次可以继续。'}</p>
    </Dialog>
  )
}
export function DialogHost() {
  const d = useS((s) => s.dialog), has = useS((s) => !!s.session)
  if (!d) return null
  if (d.type === 'picker') return <Picker key={d.mode} mode={d.mode} />
  if (d.type === 'online') return <Online />
  if (d.type === 'quit') return <Quit />
  if (d.type === 'report' && d.scope === 'batch') return <Report batch />
  if (!has) return null
  switch (d.type) {
    case 'compare': return <Compare issue={d.issue} />
    case 'fixPreview': return <FixPreview issue={d.issue} />
    case 'batchFix': return <BatchFix />
    case 'report': return <Report />
    case 'saveAs': return <SaveAs />
    case 'explorer': return <Explorer />
    case 'changes': return <Changes />
  }
}
