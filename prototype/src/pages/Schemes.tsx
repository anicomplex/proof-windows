import { useState } from 'react'
import { ChevronLeft, Copy, Plus, SlidersHorizontal, Trash2 } from 'lucide-react'
import { GROUPS } from '../data/schemes'
import { get, nav, patchScheme, set, toast, useS } from '../lib/store'
import type { CustomRule, Scheme } from '../lib/types'
import { cx } from '../lib/utils'
import { Btn, IconBtn, Switch, Tag } from '../components/ui'
import { SCHEME_ICON } from './Start'

const KINDS: CustomRule['kind'][] = ['禁用词', '指定单位名称', '指定年度', '必须出现的内容', '正则表达式']
const HINT: Record<CustomRule['kind'], string> = {
  禁用词: '多个词用顿号分隔，例如：最好、第一、绝对', 指定单位名称: '全文应使用的规范名称', 指定年度: '四位年份，例如：2027', 必须出现的内容: '缺少时提示，例如：伦理审查', 正则表达式: '例如：\\d{4}年度',
}
const SAMPLE = '2027年度申报书由青岚职业技术大学提交，第8页写有2026年度字样，参考文献共6条，效果最好。'

/** 自定义规则的即时试运行（真实执行） */
function test(k: CustomRule['kind'], v: string, text: string): { err?: string; hits: [number, number][]; msg: string } {
  if (!v.trim()) return { hits: [], msg: '填写内容后可在此试运行' }
  const all = (re: RegExp) => [...text.matchAll(re)].filter((m) => m[0]).map((m): [number, number] => [m.index!, m.index! + m[0].length])
  const esc = (x: string) => x.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
  try {
    if (k === '正则表达式') { const h = all(new RegExp(v, 'g')); return { hits: h, msg: h.length ? `匹配 ${h.length} 处` : '没有匹配' } }
    if (k === '禁用词') { const h = all(new RegExp(v.split(/[、,，\s]+/).filter(Boolean).map(esc).join('|'), 'g')); return { hits: h, msg: h.length ? `发现 ${h.length} 处禁用词` : '没有发现禁用词' } }
    if (k === '指定年度') { const h = all(/\d{4}(?=年)/g).filter(([a, b]) => text.slice(a, b) !== v.trim()); return { hits: h, msg: h.length ? `发现 ${h.length} 处其他年度` : '年度一致' } }
    const h = all(new RegExp(esc(v.trim()), 'g'))
    return { hits: h, msg: h.length ? `已出现 ${h.length} 次` : k === '必须出现的内容' ? '没有出现，会提示缺失' : '示例文字中没有出现该名称' }
  } catch { return { err: '表达式无法解析，请检查括号与转义', hits: [], msg: '' } }
}
function Marked({ text, hits }: { text: string; hits: [number, number][] }) {
  let at = 0
  const out: React.ReactNode[] = []
  hits.forEach(([a, b], i) => { out.push(text.slice(at, a), <mark key={i} className="rounded-[3px] bg-brand-soft px-0.5 font-medium text-brand-ink">{text.slice(a, b)}</mark>); at = b })
  return <>{out}{text.slice(at)}</>
}
function RuleEditor({ init, onSave, onCancel }: { init: CustomRule; onSave: (r: CustomRule) => void; onCancel: () => void }) {
  const [r, setR] = useState(init), [text, setText] = useState(SAMPLE)
  const t = test(r.kind, r.value, text)
  return (
    <div className="rise border-t border-line bg-sub p-4">
      <div className="grid gap-3 sm:grid-cols-[180px_1fr]">
        <label className="block"><span className="mb-1 block text-[12px] text-ink2">规则类型</span><select id="rule-kind" className="field w-full" value={r.kind} onChange={(e) => setR({ ...r, kind: e.target.value as CustomRule['kind'] })}>{KINDS.map((k) => <option key={k}>{k}</option>)}</select></label>
        <label className="block"><span className="mb-1 block text-[12px] text-ink2">规则内容</span><input id="rule-value" autoFocus className={cx('field w-full', r.kind === '正则表达式' && 'font-mono', t.err && '!border-crit')} value={r.value} placeholder={HINT[r.kind]} onChange={(e) => setR({ ...r, value: e.target.value })} /></label>
        <label className="block sm:col-span-2"><span className="mb-1 block text-[12px] text-ink2">提示文字（检查结果中显示）</span><input id="rule-note" className="field w-full" value={r.note} placeholder="例如：全文单位名称须与公章一致" onChange={(e) => setR({ ...r, note: e.target.value })} /></label>
        <div className="sm:col-span-2">
          <div className="mb-1 flex text-[12px]"><span className="flex-1 text-ink2">试运行</span><span className={t.err ? 'text-crit' : 'text-ink2'} aria-live="polite">{t.err ?? t.msg}</span></div>
          <textarea id="rule-sample" className="field w-full" rows={2} aria-label="试运行文字" value={text} onChange={(e) => setText(e.target.value)} />
          <div className="mt-1.5 rounded-lg border border-line bg-surface px-2.5 py-1.5"><Marked text={text} hits={t.hits} /></div>
        </div>
      </div>
      <div className="mt-3 flex justify-end gap-2"><Btn onClick={onCancel}>取消</Btn><Btn v="primary" disabled={!r.value.trim() || !!t.err} onClick={() => onSave(r)}>保存规则</Btn></div>
    </div>
  )
}
export default function Schemes() {
  const l = useS((s) => s.schemes), id = useS((s) => s.schemeSel), w = useS((s) => s.w)
  const [edit, setEdit] = useState<string | null>(null), [list, setList] = useState(false)
  const sc = l.find((x) => x.id === id) ?? l[0]
  const narrow = w < 820
  const pick = (x: string) => { set({ schemeSel: x }); setEdit(null); setList(false) }
  const copy = (from: Scheme, name: string, blank = false) => {
    const n: Scheme = { ...structuredClone(from), id: 's' + Date.now(), name, builtin: false, desc: blank ? '从空白开始，按需启用规则' : `复制自“${from.name}”`, ...(blank && { on: Object.fromEntries(Object.keys(from.on).map((k) => [k, false])), custom: [] }) }
    set({ schemes: [...get().schemes, n] }); pick(n.id); toast(`已创建方案：${name}`, { tone: 'ok' })
  }
  const onN = Object.values(sc.on).filter(Boolean).length + sc.custom.filter((c) => c.on).length
  const saveRule = (r: CustomRule) => { patchScheme(sc.id, { custom: sc.custom.some((c) => c.id === r.id) ? sc.custom.map((c) => (c.id === r.id ? r : c)) : [...sc.custom, r] }); setEdit(null); toast('规则已保存', { tone: 'ok' }) }
  const side = (
    <aside className={cx('flex flex-none flex-col border-r border-line bg-surface', narrow ? 'w-full' : 'w-[240px]')}>
      <div className="flex items-center gap-2 px-4 pb-2 pt-4"><h1 className="flex-1 text-[16px] font-semibold">检查方案</h1><Btn s="sm" icon={Plus} onClick={() => copy(sc, '未命名方案', true)}>新建</Btn></div>
      <div className="sc flex-1 px-2 pb-3">{l.map((x) => {
        const I = SCHEME_ICON[x.id] ?? SlidersHorizontal, on = x.id === sc.id
        return <button key={x.id} type="button" aria-current={on} onClick={() => pick(x.id)} className={cx('flex w-full items-center gap-2.5 rounded-lg px-2.5 py-2 text-left', on ? 'bg-hover' : 'hover:bg-sub')}><I size={17} strokeWidth={1.6} className={on ? 'text-brand-ink' : 'text-ink3'} /><span className="min-w-0 flex-1"><span className={cx('block truncate', on && 'font-medium')}>{x.name}</span><span className="block truncate text-[12px] text-ink2">{x.desc}</span></span></button>
      })}</div>
    </aside>
  )
  if (narrow && list) return <div className="flex h-full">{side}</div>
  return (
    <div className="flex h-full">
      {!narrow && side}
      <div className="sc min-w-0 flex-1"><div className="mx-auto max-w-[860px] px-4 pb-10 pt-4 sm:px-8">
        <div className="mb-4 flex flex-wrap items-center gap-2">
          {narrow && <IconBtn icon={ChevronLeft} label="全部方案" onClick={() => setList(true)} />}
          <div className="mr-auto min-w-0 flex-1 basis-[200px]">
            {sc.builtin ? <h2 className="flex items-center gap-2 text-[18px] font-semibold">{sc.name}<Tag>内置</Tag></h2> : <input id="scheme-name" aria-label="方案名称" value={sc.name} onChange={(e) => patchScheme(sc.id, { name: e.target.value })} className="field -ml-2.5 !h-9 w-full max-w-[320px] !border-transparent !bg-transparent text-[18px] font-semibold hover:!border-line2 focus:!border-brand" />}
            <p className="num text-ink2">已启用 {onN} 项规则，更改会自动保存</p>
          </div>
          <Btn icon={Copy} onClick={() => copy(sc, `${sc.name} 副本`)}>复制</Btn>
          {!sc.builtin && sc.id !== 'custom' && <Btn v="danger" icon={Trash2} onClick={() => { set((s) => ({ schemes: s.schemes.filter((x) => x.id !== sc.id), schemeSel: 'general', pick: { ...s.pick, scheme: s.pick.scheme === sc.id ? 'general' : s.pick.scheme } })); toast('已删除方案') }}>删除</Btn>}
          <Btn v="primary" onClick={() => { set((s) => ({ pick: { ...s.pick, scheme: sc.id, auto: false } })); nav('start') }}>使用此方案</Btn>
        </div>
        <div className="space-y-4">
          {GROUPS.map((g) => {
            const n = g.rules.filter((r) => sc.on[r.id]).length
            return (
              <section key={g.id} className="overflow-hidden rounded-[10px] border border-line bg-surface">
                <div className="flex h-11 items-center gap-3 border-b border-line px-4"><h3 className="font-semibold">{g.name}</h3><span className="num flex-1 text-[12px] text-ink2">{n} / {g.rules.length}</span>
                  <Switch label={`启用全部${g.name}`} on={n > 0} set={(v) => patchScheme(sc.id, { on: { ...sc.on, ...Object.fromEntries(g.rules.map((r) => [r.id, v])) } })} /></div>
                <div className="@container"><div className="@[600px]:grid @[600px]:grid-cols-2">{g.rules.map((r) => (
                  <div key={r.id} className="flex min-h-[52px] items-center gap-3 border-b border-line px-4 py-2 @[600px]:odd:border-r @[600px]:[&:last-child:nth-child(odd)]:col-span-2 @[600px]:[&:last-child:nth-child(odd)]:border-r-0">
                    <div className="min-w-0 flex-1"><div className={sc.on[r.id] ? '' : 'text-ink3'}>{r.name}</div><div className="text-[12px] text-ink2">{r.hint}</div></div>
                    {r.param && <select id={`param-${r.id}`} aria-label={r.param.label} disabled={!sc.on[r.id]} className="field !h-7 max-w-[124px] flex-none !px-1.5 text-[12px]" value={sc.params[r.id]} onChange={(e) => patchScheme(sc.id, { params: { ...sc.params, [r.id]: e.target.value } })}>{r.param.options.map((o) => <option key={o}>{o}</option>)}</select>}
                    <Switch label={r.name} on={!!sc.on[r.id]} set={(v) => patchScheme(sc.id, { on: { ...sc.on, [r.id]: v } })} />
                  </div>
                ))}</div></div>
              </section>
            )
          })}
          <section className="overflow-hidden rounded-[10px] border border-line bg-surface">
            <div className="flex h-11 items-center gap-3 border-b border-line px-4"><h3 className="font-semibold">自定义规则</h3><span className="num flex-1 text-[12px] text-ink2">{sc.custom.filter((c) => c.on).length} / {sc.custom.length}</span><Btn s="sm" icon={Plus} onClick={() => setEdit('new')}>添加规则</Btn></div>
            {!sc.custom.length && edit !== 'new' && <div className="px-4 py-5 text-ink2">可以添加禁用词、规范单位名称、指定年度、必须出现的内容，或正则表达式。</div>}
            {sc.custom.map((c) => (
              <div key={c.id} className="border-b border-line last:border-0">
                <div className="flex items-center gap-3 px-4 py-2">
                  <button type="button" className="min-w-0 flex-1 text-left" onClick={() => setEdit(edit === c.id ? null : c.id)} aria-expanded={edit === c.id}>
                    <span className="flex items-center gap-2"><Tag>{c.kind}</Tag><span className={cx('truncate', c.kind === '正则表达式' && 'font-mono text-[12px]', !c.on && 'text-ink3')}>{c.value}</span></span>
                    {c.note && <span className="mt-0.5 block truncate text-[12px] text-ink2">{c.note}</span>}
                  </button>
                  <Btn s="sm" v="ghost" onClick={() => setEdit(edit === c.id ? null : c.id)}>{edit === c.id ? '收起' : '编辑'}</Btn>
                  <IconBtn icon={Trash2} label="删除规则" size={15} className="!h-7 !w-7" onClick={() => patchScheme(sc.id, { custom: sc.custom.filter((x) => x.id !== c.id) })} />
                  <Switch label={`启用规则 ${c.value}`} on={c.on} set={(on) => patchScheme(sc.id, { custom: sc.custom.map((x) => (x.id === c.id ? { ...x, on } : x)) })} />
                </div>
                {edit === c.id && <RuleEditor init={c} onSave={saveRule} onCancel={() => setEdit(null)} />}
              </div>
            ))}
            {edit === 'new' && <RuleEditor init={{ id: 'c' + Date.now(), kind: '禁用词', value: '', note: '', on: true }} onSave={saveRule} onCancel={() => setEdit(null)} />}
          </section>
        </div>
      </div></div>
    </div>
  )
}
