import { useSyncExternalStore } from 'react'
import type { BatchRow, DocId, HistoryRow, MockFile, Page, Run, Scheme, Session, Skipped, Status, StepId, StepState, Template } from './types'
import { DOCS } from '../data/docs'
import { SCHEMES } from '../data/schemes'
import { TEMPLATES } from '../data/templates'
import { seedHistory } from '../data/files'
import { supported } from './utils'

export type DialogState =
  | { type: 'picker'; mode: 'open' | 'folder' | 'ref' | 'batch' | 'template' }
  | { type: 'compare'; issue: string }
  | { type: 'fixPreview'; issue: string }
  | { type: 'batchFix' }
  | { type: 'report'; scope?: 'batch' }
  | { type: 'saveAs' }
  | { type: 'explorer' }
  | { type: 'changes' }
  | { type: 'online' }
  | { type: 'quit' }

export interface State {
  page: Page
  theme: 'system' | 'light' | 'dark'
  navOpen: boolean
  w: number
  dialog: DialogState | null
  toasts: { id: number; text: string; undo?: boolean; tone?: 'ok' | 'warn' }[]
  pick: { file: MockFile | null; scheme: string; auto: boolean; ref: string | null }
  run: Run | null
  session: Session | null
  active: string | null
  /** 定位请求：n 自增以便重复点击同一处仍会滚动 */
  goto: { mark?: string; page?: number; n: number }
  filter: string
  zoom: number
  schemes: Scheme[]
  schemeSel: string
  templates: Template[]
  tplSel: string
  history: HistoryRow[]
  batch: { rows: BatchRow[]; state: 'idle' | 'running' | 'paused' | 'done'; scheme: string }
  always: { doc: DocId; issue: string }[]
  settings: { localAi: boolean; online: boolean; suffix: string; keepBackup: boolean; clearMeta: boolean; notify: boolean; historyDays: string }
}

let savedTheme: State['theme'] = 'system'
try { savedTheme = (localStorage.getItem('proof-theme') as State['theme']) || 'system' } catch { /* 沙箱环境无存储 */ }

let S: State = {
  page: 'start', theme: savedTheme, navOpen: true, w: 1440, dialog: null, toasts: [],
  pick: { file: null, scheme: 'general', auto: true, ref: null },
  run: null, session: null, active: null, goto: { n: 0 }, filter: 'all', zoom: 0,
  schemes: SCHEMES, schemeSel: 'research', templates: TEMPLATES, tplSel: 'guide',
  history: seedHistory(), batch: { rows: [], state: 'idle', scheme: 'general' }, always: [],
  settings: { localAi: true, online: false, suffix: '_交稿修复副本', keepBackup: true, clearMeta: false, notify: true, historyDays: '90 天' },
}
const subs = new Set<() => void>()
export const get = () => S
export const set = (p: Partial<State> | ((s: State) => Partial<State>)) => {
  S = { ...S, ...(typeof p === 'function' ? p(S) : p) }
  subs.forEach((f) => f())
}
export const useS = <T,>(sel: (s: State) => T): T =>
  useSyncExternalStore((f) => { subs.add(f); return () => { subs.delete(f) } }, () => sel(S), () => sel(S))

/* ── 提示 ── */
let tid = 0
export const toast = (text: string, o: { undo?: boolean; tone?: 'ok' | 'warn' } = {}) => {
  const id = ++tid
  set((s) => ({ toasts: [...s.toasts.filter((t) => !t.undo).slice(-1), { id, text, ...o }] }))
  setTimeout(() => dismiss(id), o.undo ? 6000 : 3800)
}
export const dismiss = (id: number) => set((s) => ({ toasts: s.toasts.filter((t) => t.id !== id) }))
export const open = (dialog: DialogState) => set({ dialog })
export const close = () => set({ dialog: null })
export const nav = (page: Page) => set({ page })
export const setTheme = (theme: State['theme']) => {
  set({ theme })
  try { localStorage.setItem('proof-theme', theme) } catch { /* 忽略 */ }
}

/* ── 选择文件 ── */
export const pickFile = (file: MockFile) => {
  const auto = S.pick.auto && supported(file.name)
  set({ page: 'start', dialog: null, pick: { ...S.pick, file, scheme: auto ? DOCS[file.doc].scheme : S.pick.scheme } })
}

/* ── 检查流程 ── */
export const STEPS: { id: StepId; name: string; ms: number }[] = [
  { id: 'structure', name: '读取文档结构', ms: 1100 },
  { id: 'format', name: '检查格式规范', ms: 1000 },
  { id: 'blank', name: '检查空白与占位符', ms: 800 },
  { id: 'number', name: '检查日期与数字', ms: 900 },
  { id: 'table', name: '检查表格与金额', ms: 1100 },
  { id: 'review', name: '检查批注与修订', ms: 600 },
  { id: 'privacy', name: '检查文档隐私', ms: 600 },
  { id: 'attach', name: '检查附件完整性', ms: 700 },
  { id: 'ai', name: 'AI 辅助语义检查', ms: 2000 },
]
const blankSteps = () => Object.fromEntries(STEPS.map((s) => [s.id, 'wait'])) as Record<StepId, StepState>

export const startCheck = (file: MockFile, scheme: string, ref: string | null, carry?: Record<string, Status>) =>
  set({
    page: 'checking', dialog: null,
    run: { file, scheme, ref, ai: S.settings.localAi, idx: 0, pct: 0, steps: blankSteps(), phase: file.trait === 'locked' ? 'locked' : 'running', skipped: [], carry, t0: Date.now() },
  })

/** 方案启用了哪些规则，决定能发现哪些问题 */
export const ruleOn = (sc: Scheme, rule: string) =>
  rule === 'unitname' ? sc.custom.some((c) => c.kind === '指定单位名称' && c.on) : !!sc.on[rule]
export const findIssues = (doc: DocId, scheme: string, ai: boolean) => {
  const sc = S.schemes.find((x) => x.id === scheme) ?? S.schemes[0]
  return DOCS[doc].issues.filter((i) => ruleOn(sc, i.rule) && (ai || i.source !== 'local-ai'))
}

const buildSkipped = (scheme: string, ai: boolean, ref: string | null, extra: Skipped[]): Skipped[] => {
  const sc = S.schemes.find((x) => x.id === scheme) ?? S.schemes[0]
  const off = Object.values(sc.on).filter((v) => !v).length
  return [
    ...extra,
    ...(ref ? [] : [{ name: '附件完整性', reason: '未提供通知文件，无法核对附件清单' }]),
    ...(ai ? [] : [{ name: 'AI 辅助语义检查', reason: '已由您关闭' }]),
    { name: '图片中的文字', reason: '本次未识别图片内容' },
    { name: '签字与盖章', reason: '需在签署后人工核对' },
    ...(off ? [{ name: `方案中关闭的 ${off} 项规则`, reason: `“${sc.name}”未启用` }] : []),
  ]
}

const makeSession = (file: MockFile, scheme: string, ai: boolean, ref: string | null, extra: Skipped[], prior: Record<string, Status> | undefined, at: number, seconds: number): Session => {
  const status: Record<string, Status> = {}
  for (const i of findIssues(file.doc, scheme, ai)) {
    const p = prior?.[i.id]
    status[i.id] = S.always.some((a) => a.doc === file.doc && a.issue === i.id) ? 'always' : p === 'fixed' || p === 'confirmed' || p === 'always' ? p : 'open'
  }
  return { file, doc: file.doc, scheme, ai, ref, status, skipped: buildSkipped(scheme, ai, ref, extra), at, seconds, undo: [], saved: null }
}

export const finishRun = () => {
  const r = S.run
  if (!r) return
  const at = Date.now()
  const session = makeSession(r.file, r.scheme, r.ai, r.ref, r.skipped, r.carry, at, Math.max(1, (at - r.t0) / 1000))
  const first = sorted(session).find((i) => session.status[i.id] === 'open')
  set({ session, run: null, page: 'workbench', active: first?.id ?? null, filter: 'all', goto: { n: S.goto.n + 1, page: 1 } })
  record()
}

const sevRank = { critical: 0, normal: 1, advice: 2 }
export const sorted = (s: Session) =>
  DOCS[s.doc].issues.filter((i) => i.id in s.status).sort((a, b) => sevRank[a.sev] - sevRank[b.sev] || a.page - b.page)
export const tally = (s: Session, st: Status[] = ['open']): [number, number, number] => {
  const l = sorted(s).filter((i) => st.includes(s.status[i.id]))
  return [l.filter((i) => i.sev === 'critical').length, l.filter((i) => i.sev === 'normal').length, l.filter((i) => i.sev === 'advice').length]
}
export const WEIGHT = { critical: 8, normal: 3, advice: 1 }
/** 已修复与已确认恢复分数；忽略不恢复，避免“点掉问题”换来虚高的评分 */
export const scoreOf = (s: Session) =>
  sorted(s).reduce((v, i) => (['fixed', 'confirmed'].includes(s.status[i.id]) ? v : v - WEIGHT[i.sev]), 100)

const record = () => {
  const s = S.session
  if (!s) return
  const row: HistoryRow = {
    id: s.at, file: s.file, scheme: s.scheme, at: s.at, n: tally(s, ['open', 'fixed', 'ignored', 'always', 'confirmed']),
    handled: Object.values(s.status).filter((x) => x !== 'open').length, status: s.status, ai: s.ai, ref: s.ref,
  }
  set({ history: [row, ...S.history.filter((h) => h.id !== s.at)] })
}

export const openHistory = (h: HistoryRow, page: Page = 'workbench') => {
  const sess = makeSession(h.file, h.scheme, h.ai, h.ref, [], undefined, h.at, 8.4)
  sess.status = { ...h.status }
  const first = sorted(sess).find((i) => sess.status[i.id] === 'open')
  set({ session: sess, page, active: first?.id ?? null, filter: 'all', goto: { n: S.goto.n + 1, page: 1 } })
}

/* ── 问题处理 ── */
export const mark = (ids: string[], st: Status, label: string) => {
  const s = S.session
  if (!s || !ids.length) return
  const status = { ...s.status }
  ids.forEach((i) => (status[i] = st))
  let always = S.always.filter((a) => !(a.doc === s.doc && ids.includes(a.issue)))
  if (st === 'always') always = [...always, ...ids.map((issue) => ({ doc: s.doc, issue }))]
  set({ always, session: { ...s, status, undo: [...s.undo, { label, prev: s.status }], saved: null } })
  record()
  toast(label, { undo: true, tone: 'ok' })
}
/** 处理后自动前往下一处未处理的问题 */
export const advance = (id: string) => {
  const s = S.session
  if (!s) return
  const l = sorted(s)
  const at = l.findIndex((i) => i.id === id)
  const next = [...l.slice(at + 1), ...l.slice(0, at)].find((i) => s.status[i.id] === 'open')
  if (next) focusIssue(next.id)
}
export const undo = () => {
  const s = S.session
  if (!s?.undo.length) return
  const last = s.undo[s.undo.length - 1]
  const always = S.always.filter((a) => a.doc !== s.doc || last.prev[a.issue] === 'always')
  set({ always, session: { ...s, status: last.prev, undo: s.undo.slice(0, -1), saved: null }, toasts: [] })
  record()
  toast(`已撤销：${last.label}`)
}
export const focusIssue = (id: string, k?: string) => {
  const s = S.session
  if (!s) return
  const i = DOCS[s.doc].issues.find((x) => x.id === id)
  set({ active: id, goto: { n: S.goto.n + 1, mark: `${id}-${k ?? i?.quotes[0]?.k ?? 'a'}` } })
}
export const gotoPage = (page: number) => set({ goto: { n: S.goto.n + 1, page } })
export const stepIssue = (d: 1 | -1) => {
  const s = S.session
  if (!s) return
  const l = sorted(s).filter((i) => s.status[i.id] === 'open').sort((a, b) => a.page - b.page)
  if (!l.length) return
  const at = l.findIndex((i) => i.id === S.active)
  set({ filter: 'all' })
  focusIssue(l[at < 0 ? 0 : (at + d + l.length) % l.length].id)
}

/* ── 批量检查 ── */
let bid = 0
export const addBatch = (files: MockFile[]) => {
  const rows = files
    .filter((f) => !S.batch.rows.some((r) => r.file.name === f.name))
    .map((file): BatchRow => ({ id: ++bid, file, state: 'queued', pct: 0, n: [0, 0, 0], sec: 0 }))
  set({ page: 'batch', dialog: null, batch: { ...S.batch, rows: [...S.batch.rows, ...rows], state: S.batch.state === 'done' ? 'idle' : S.batch.state } })
}
export const patchBatch = (p: Partial<State['batch']>) => set({ batch: { ...S.batch, ...p } })
export const patchRow = (id: number, p: Partial<BatchRow>) => patchBatch({ rows: S.batch.rows.map((r) => (r.id === id ? { ...r, ...p } : r)) })
export const tickBatch = () => {
  const b = S.batch
  if (b.state !== 'running') return
  const cur = b.rows.find((r) => r.state === 'running')
  if (!cur) {
    const next = b.rows.find((r) => r.state === 'queued')
    if (!next) {
      const done = b.rows.filter((r) => r.state === 'done').length
      patchBatch({ state: 'done' })
      toast(`批量检查结束：${done} 份完成，${b.rows.length - done} 份需要处理`, { tone: 'ok' })
      return
    }
    if (!supported(next.file.name)) return patchRow(next.id, { state: 'unsupported', msg: '请先转为 PDF 或 Word' })
    if (next.file.trait === 'locked') return patchRow(next.id, { state: 'locked', msg: '解锁后可继续检查' })
    return patchRow(next.id, { state: 'running', pct: 2, sec: 0 })
  }
  const pct = cur.pct + 4 + Math.random() * 7
  const sec = cur.sec + 0.12
  if (cur.file.trait === 'corrupt' && pct > 24) return patchRow(cur.id, { state: 'failed', pct, sec, msg: '文件不完整，无法读取' })
  if (pct < 100) return patchRow(cur.id, { pct, sec })
  const l = findIssues(cur.file.doc, b.scheme, S.settings.localAi)
  const c = (x: string) => l.filter((i) => i.sev === x).length
  patchRow(cur.id, { state: 'done', pct: 100, sec, n: [c('critical'), c('normal'), c('advice')], msg: cur.file.trait === 'partial' ? '1 张工作表未能读取' : undefined })
}
export const openBatchRow = (r: BatchRow) => {
  const extra = r.file.trait === 'partial' ? [{ name: '工作表“明细-旧”', reason: '文件结构损坏，未能读取' }] : []
  const sess = makeSession(r.file, S.batch.scheme, S.settings.localAi, null, extra, undefined, Date.now(), r.sec)
  set({ session: sess, page: 'workbench', active: sorted(sess)[0]?.id ?? null, filter: 'all', goto: { n: S.goto.n + 1, page: 1 } })
  record()
}

export const patchScheme = (id: string, p: Partial<Scheme>) => set({ schemes: S.schemes.map((x) => (x.id === id ? { ...x, ...p } : x)) })
export const patchTpl = (id: string, p: Partial<Template>) => set({ templates: S.templates.map((x) => (x.id === id ? { ...x, ...p } : x)) })
export const patchSettings = (p: Partial<State['settings']>) => set({ settings: { ...S.settings, ...p } })
export const schemeName = (id: string) => S.schemes.find((x) => x.id === id)?.name ?? '已删除的方案'
