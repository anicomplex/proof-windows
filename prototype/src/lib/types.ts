export type Sev = 'critical' | 'normal' | 'advice'
/** auto：确定性格式修复；preview：需预览确认后修复；manual：只能由用户核对 */
export type FixMode = 'auto' | 'preview' | 'manual'
export type Status = 'open' | 'fixed' | 'ignored' | 'always' | 'confirmed'
export type Source = 'local' | 'local-ai'
export type StepId = 'structure' | 'format' | 'blank' | 'number' | 'table' | 'review' | 'privacy' | 'attach' | 'ai'

export interface Quote { label: string; page: number; text: string; hit?: string; k: string }
export interface Issue {
  id: string; rule: string; step: StepId; sev: Sev; title: string; where: string; page: number
  quotes: Quote[]; why: string; advice: string; basis: string; source: Source; fix: FixMode
  before?: string; after?: string; compare?: boolean
}
export type DocId = 'grant' | 'notice' | 'expense' | 'minutes'
export interface DocMeta { id: DocId; kind: string; pages: number; toc: { t: string; p: number; lv?: number }[]; issues: Issue[]; scheme: string }

export type FileKind = 'docx' | 'xlsx' | 'pptx' | 'pdf' | 'img' | 'other'
export interface MockFile {
  name: string; size: string; date: string; doc: DocId
  trait?: 'locked' | 'corrupt' | 'partial' | 'unsupported'
  /** 用户从真实桌面拖入的文件：只取文件名，不读取内容 */
  real?: boolean
}
export interface Skipped { name: string; reason: string }
export interface Session {
  file: MockFile; doc: DocId; scheme: string; ai: boolean; ref: string | null
  status: Record<string, Status>; skipped: Skipped[]; at: number; seconds: number
  undo: { label: string; prev: Record<string, Status> }[]; saved: string | null
}
export type StepState = 'wait' | 'run' | 'done' | 'skip' | 'fail' | 'part'
export interface Run {
  file: MockFile; scheme: string; ai: boolean; ref: string | null; idx: number; pct: number
  steps: Record<StepId, StepState>; phase: 'locked' | 'running' | 'failed'; error?: string; skipped: Skipped[]
  carry?: Record<string, Status>; t0: number
}
export type BatchState = 'queued' | 'running' | 'done' | 'failed' | 'locked' | 'unsupported' | 'cancelled'
export interface BatchRow { id: number; file: MockFile; state: BatchState; pct: number; n: [number, number, number]; sec: number; msg?: string }

export interface RuleDef { id: string; name: string; hint: string; param?: { label: string; options: string[] } }
export interface CustomRule { id: string; kind: '禁用词' | '指定单位名称' | '指定年度' | '必须出现的内容' | '正则表达式'; value: string; note: string; on: boolean }
export interface Scheme { id: string; name: string; desc: string; builtin: boolean; on: Record<string, boolean>; params: Record<string, string>; custom: CustomRule[] }

export interface TplRule {
  id: string; item: string; need: string; source: string; now: string
  result: 'ok' | 'bad' | 'ask'; note?: string; page: number; issue?: string; k?: string
}
export interface Template { id: string; name: string; kind: string; rules: TplRule[]; confirmed: string[]; excluded: string[] }

export type Page = 'start' | 'recent' | 'batch' | 'schemes' | 'templates' | 'history' | 'settings' | 'checking' | 'workbench' | 'done'
export interface HistoryRow { id: number; file: MockFile; scheme: string; at: number; n: [number, number, number]; handled: number; status: Record<string, Status>; ai: boolean; ref: string | null }
