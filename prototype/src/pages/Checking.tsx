import { useEffect, useState } from 'react'
import { Check, CircleDashed, FileWarning, LoaderCircle, LockKeyhole, Minus, RotateCcw, TriangleAlert, X } from 'lucide-react'
import { DOCS } from '../data/docs'
import { STEPS, findIssues, finishRun, get, nav, open, schemeName, set, startCheck, toast, useS } from '../lib/store'
import type { Run, StepState } from '../lib/types'
import { KIND_NAME, cx, kindOf } from '../lib/utils'
import { DocPage, pageH, pageW } from '../docs'
import { DocCtx } from '../docs/Paper'
import { FileIcon } from '../components/icons'
import { Bar, Btn, Switch } from '../components/ui'

const patch = (p: Partial<Run>) => set((s) => ({ run: s.run && { ...s.run, ...p } }))
const putStep = (id: string, v: StepState) => set((s) => ({ run: s.run && { ...s.run, steps: { ...s.run.steps, [id]: v } } }))

/** 单个定时器推进模拟检查；真实实现应替换为检查引擎的进度事件 */
function useEngine() {
  const phase = useS((s) => s.run?.phase), idx = useS((s) => s.run?.idx ?? -1)
  useEffect(() => {
    if (phase !== 'running') return
    const r = get().run!
    const total = STEPS.reduce((a, s) => a + s.ms, 0)
    const before = STEPS.slice(0, idx).reduce((a, s) => a + s.ms, 0)
    if (idx >= STEPS.length) {
      patch({ pct: 100 })
      const t = setTimeout(finishRun, 450)
      return () => clearTimeout(t)
    }
    const st = STEPS[idx]
    if ((st.id === 'attach' && !r.ref) || (st.id === 'ai' && !r.ai)) {
      putStep(st.id, 'skip')
      const t = setTimeout(() => patch({ idx: idx + 1 }), 160)
      return () => clearTimeout(t)
    }
    putStep(st.id, 'run')
    const t0 = Date.now()
    const t = setInterval(() => {
      const now = get().run
      if (!now) return
      if (st.id === 'ai' && !now.ai) { clearInterval(t); putStep('ai', 'skip'); patch({ idx: idx + 1 }); return }
      const el = Date.now() - t0
      patch({ pct: ((before + Math.min(el, st.ms)) / total) * 100 })
      const f = now.file.trait
      if (el > st.ms * 0.7 && ((f === 'corrupt' && st.id === 'structure') || (f === 'partial' && st.id === 'table' && now.steps.table !== 'part' && !now.skipped.length))) {
        clearInterval(t); putStep(st.id, 'fail')
        patch({ phase: 'failed', error: f === 'corrupt' ? '文件末尾缺失，无法读取文档结构' : '工作表“明细-旧”结构损坏，未能读取' })
        return
      }
      if (el >= st.ms) { clearInterval(t); putStep(st.id, now.skipped.length && st.id === 'table' ? 'part' : 'done'); patch({ idx: idx + 1 }) }
    }, 60)
    return () => clearInterval(t)
  }, [phase, idx])
}

function Thumb({ run }: { run: Run }) {
  const loading = run.phase === 'locked' || run.idx === 0
  const w = pageW(run.file.doc), h = pageH(run.file.doc), k = w > h ? 232 / w : 200 / w
  return (
    <div className="relative overflow-hidden rounded-md border border-line bg-surface shadow-e2" style={{ width: w * k, height: h * k }} aria-hidden>
      {loading ? (
        <div className="flex h-full flex-col gap-2.5 p-6">
          {run.phase === 'locked' ? <LockKeyhole size={30} strokeWidth={1.25} className="m-auto text-ink3" /> : [70, 100, 92, 100, 60, 100, 84].map((x, i) => <div key={i} className="skeleton h-2.5" style={{ width: `${x}%` }} />)}
        </div>
      ) : (
        <DocCtx value={{ doc: run.file.doc, status: {}, active: null }}><div style={{ transform: `scale(${k})`, transformOrigin: '0 0', width: w }}><DocPage doc={run.file.doc} n={1} /></div></DocCtx>
      )}
      {run.phase === 'running' && run.idx > 0 && <div className="absolute inset-x-0 top-0 h-px bg-brand" style={{ animation: 'scan 2.6s ease-in-out infinite alternate' }} />}
    </div>
  )
}
function Locked({ run }: { run: Run }) {
  const [v, setV] = useState(''), [err, setErr] = useState('')
  return (
    <form className="rounded-[10px] border border-line bg-surface p-4" onSubmit={(e) => { e.preventDefault(); if (v === '2026') patch({ phase: 'running', t0: Date.now() }); else setErr(v ? '密码不正确，请重试' : '请输入打开密码') }}>
      <div className="flex items-center gap-2 font-medium"><LockKeyhole size={16} strokeWidth={1.75} />此文档受密码保护</div>
      <p className="mt-1 text-ink2">输入打开密码后继续检查。密码只在本次检查中使用，不会保存。</p>
      <div className="mt-3 flex flex-wrap gap-2">
        <input id="doc-password" type="password" autoComplete="off" aria-label="打开密码" aria-invalid={!!err} placeholder="打开密码" value={v} onChange={(e) => { setV(e.target.value); setErr('') }} className="field flex-1" />
        <Btn v="primary" type="submit">解锁并检查</Btn>
      </div>
      <div className="mt-2 text-[12px]">{err ? <span className="text-crit">{err}</span> : <span className="text-ink2">演示密码：2026</span>}</div>
      <div className="mt-3 border-t border-line pt-3"><Btn v="ghost" className="-ml-3" onClick={() => { set({ run: null }); nav('start') }}>返回，选择其他文件</Btn><span className="sr-only">{run.file.name}</span></div>
    </form>
  )
}
function Failed({ run }: { run: Run }) {
  const all = run.file.trait === 'corrupt'
  return (
    <div className="rounded-[10px] bg-crit-soft p-4" role="alert">
      <div className="flex items-center gap-2 font-medium text-crit"><FileWarning size={16} strokeWidth={1.75} />{all ? '检查失败' : '有一项内容未能检查'}</div>
      <p className="mt-1">{run.error}。</p>
      <p className="text-ink2">{all ? '文件可能没有下载完整。请重新获取原文件，或用原软件打开并另存一份后再检查。' : '跳过后，其余内容会照常检查，这张工作表会列入“未检查项目”。'}</p>
      <div className="mt-3 flex flex-wrap gap-2">
        {all ? <Btn v="primary" onClick={() => { set({ run: null, page: 'start' }); open({ type: 'picker', mode: 'open' }) }}>选择其他文件</Btn>
          : <Btn v="primary" onClick={() => patch({ phase: 'running', skipped: [{ name: '工作表“明细-旧”', reason: '文件结构损坏，未能读取' }] })}>跳过并继续</Btn>}
        <Btn icon={RotateCcw} onClick={() => startCheck(run.file, run.scheme, run.ref)}>重试</Btn>
      </div>
    </div>
  )
}
export default function Checking() {
  const run = useS((s) => s.run)
  useEngine()
  if (!run) return null
  const issues = findIssues(run.file.doc, run.scheme, run.ai)
  const pct = Math.round(run.pct)
  return (
    <div className="sc h-full">
      <div className="mx-auto flex max-w-[860px] flex-col items-center gap-8 px-4 py-8 sm:px-8 md:flex-row md:items-start md:py-14">
        <div className="flex flex-none flex-col items-center gap-3">
          <Thumb run={run} />
          <div className="num text-[12px] text-ink2">{KIND_NAME[kindOf(run.file.name)]} · {run.file.size}</div>
        </div>
        <div className="w-full min-w-0 flex-1">
          <div className="flex items-start gap-2.5"><span className="mt-0.5"><FileIcon name={run.file.name} size={18} /></span><h1 className="text-[16px] font-semibold leading-6 [overflow-wrap:anywhere]">{run.file.name}</h1></div>
          <div className="mt-1 text-ink2">方案：{schemeName(run.scheme)}{run.ref && ` · 依据：${run.ref}`}</div>
          <div className="mb-5 mt-5">
            <div className="num mb-2 flex items-baseline"><span>{run.phase === 'locked' ? '等待解锁' : run.phase === 'failed' ? '已暂停' : pct >= 100 ? '正在整理结果' : '正在检查'}</span><span className="ml-auto text-ink2">{pct}%</span></div>
            <Bar pct={run.pct} />
          </div>
          {run.phase === 'locked' && <Locked run={run} />}
          {run.phase === 'failed' && <div className="mb-4"><Failed run={run} /></div>}
          {run.phase !== 'locked' && (
            <ul className="overflow-hidden rounded-[10px] border border-line bg-surface">
              {STEPS.map((st) => {
                const v = run.steps[st.id]
                const n = v === 'done' || v === 'part' ? issues.filter((i) => i.step === st.id).length : 0
                return (
                  <li key={st.id} className="flex min-h-9 items-center gap-3 border-b border-line px-3 last:border-0">
                    <span className="grid w-4 flex-none place-items-center">
                      {v === 'done' ? <Check size={16} strokeWidth={2.25} className="text-ok" aria-label="已完成" /> : v === 'run' ? <LoaderCircle size={16} className="spin text-brand-ink" aria-label="进行中" /> : v === 'fail' ? <X size={16} className="text-crit" aria-label="失败" /> : v === 'part' ? <TriangleAlert size={15} className="text-warn" aria-label="部分完成" /> : v === 'skip' ? <Minus size={16} className="text-ink3" aria-label="已跳过" /> : <CircleDashed size={15} className="text-line2" aria-label="等待中" />}
                    </span>
                    <span className={cx('min-w-0 flex-1 truncate', v === 'wait' || v === 'skip' ? 'text-ink3' : v === 'run' && 'font-medium')}>{st.name}</span>
                    {v === 'skip' ? <span className="text-[12px] text-ink3">{st.id === 'attach' ? '未附通知文件，已跳过' : '已关闭'}</span>
                      : v === 'part' ? <span className="text-[12px] text-warn">1 张工作表未读取</span>
                      : n > 0 ? <span className="num text-[12px] text-ink2">{n} 处需要留意</span>
                      : v === 'done' ? <span className="text-[12px] text-ok">{st.id === 'structure' ? `共 ${DOCS[run.file.doc].pages} 页` : '通过'}</span> : null}
                    {st.id === 'ai' && (v === 'wait' || v === 'run') && <label className="flex items-center gap-2 text-[12px] text-ink2">在本机运行<Switch on={run.ai} label="AI 辅助语义检查" set={(ai) => patch({ ai })} /></label>}
                  </li>
                )
              })}
            </ul>
          )}
          {run.phase === 'running' && <div className="mt-4 flex items-center gap-3"><Btn onClick={() => { set({ run: null, page: 'start' }); toast('已取消检查，原文件没有变化') }}>取消检查</Btn><span className="text-[12px] text-ink2">检查期间不会修改原文件</span></div>}
        </div>
      </div>
    </div>
  )
}
