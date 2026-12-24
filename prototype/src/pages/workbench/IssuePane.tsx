import { useEffect, useRef } from 'react'
import { ArrowRight, ChevronDown, CircleCheck, Columns2, Cpu, EllipsisVertical, EyeOff, Eye, Info, LocateFixed, Undo2, UserCheck, WandSparkles, BellOff, Sparkle } from 'lucide-react'
import { DOCS } from '../../data/docs'
import { WEIGHT, focusIssue, mark, nav, open, scoreOf, set, sorted, tally, useS } from '../../lib/store'
import type { Issue, Session } from '../../lib/types'
import { SEV, STATUS, cx } from '../../lib/utils'
import { StatusIcon } from '../../components/icons'
import { Btn, Counts, Empty, Hit, MenuItem, Pop, Tag, IconBtn } from '../../components/ui'
import { FILTERS, byFilter } from './LeftPane'

function Score({ s }: { s: Session }) {
  const v = scoreOf(s), l = sorted(s)
  const row = (['critical', 'normal', 'advice'] as const).map((k) => {
    const n = l.filter((i) => i.sev === k && !['fixed', 'confirmed'].includes(s.status[i.id])).length
    return { k, n, d: n * WEIGHT[k] }
  })
  return (
    <Pop align="right" width={308} trigger={(o, t) => (
      <button type="button" aria-expanded={o} onClick={t} className="flex flex-none items-center gap-2 rounded-lg border border-line px-2.5 py-1 text-left hover:bg-sub" title="查看评分依据">
        <span><span className="num block text-[18px] font-semibold leading-5">{v}</span><span className="block text-[12px] leading-4 text-ink2">质量评分</span></span><ChevronDown size={14} className="text-ink3" />
      </button>
    )}>
      {() => (
        <div className="p-2.5">
          <div className="font-semibold">评分依据</div>
          <p className="text-[12px] text-ink2">从 100 分起，按未解决的问题扣分。忽略问题不会恢复分数。</p>
          <table className="num mt-2 w-full"><tbody>
            {row.map((r) => <tr key={r.k}><td className="py-0.5">{SEV[r.k].name}</td><td className="text-ink2">{r.n} 项 × {WEIGHT[r.k]} 分</td><td className="text-right">−{r.d}</td></tr>)}
            <tr className="border-t border-line font-medium"><td className="py-1">当前评分</td><td /><td className="text-right">{v}</td></tr>
          </tbody></table>
          <div className="mt-2.5 font-semibold">未检查项目</div>
          <ul className="mt-1 space-y-1.5">{s.skipped.map((x) => <li key={x.name}>{x.name}<span className="block text-[12px] text-ink2">{x.reason}</span></li>)}</ul>
          <p className="mt-2.5 border-t border-line pt-2 text-[12px] text-ink2">评分只反映已检查的项目，不代表文档一定符合提交要求。</p>
        </div>
      )}
    </Pop>
  )
}

function Card({ i, s, on }: { i: Issue; s: Session; on: boolean }) {
  const st = s.status[i.id], ref = useRef<HTMLDivElement>(null)
  useEffect(() => { if (on) ref.current?.scrollIntoView({ block: 'nearest', behavior: 'smooth' }) }, [on])
  const act = () => (i.fix === 'auto' ? mark([i.id], 'fixed', `已修复：${i.title}`) : open({ type: 'fixPreview', issue: i.id }))
  return (
    <div ref={ref} className={cx('scroll-my-2 rounded-[10px] border transition-colors', on ? 'border-line2 bg-surface shadow-e1' : 'border-transparent hover:bg-sub')}>
      <button type="button" aria-expanded={on} onClick={() => (on ? set({ active: null }) : focusIssue(i.id))} className="flex w-full items-start gap-2.5 px-2.5 py-2 text-left">
        <span className="mt-[2px]"><StatusIcon st={st} sev={i.sev} /></span>
        <span className="min-w-0 flex-1">
          <span className={cx('block', on ? 'font-semibold' : 'font-medium', st !== 'open' && 'text-ink2')}>{i.title}</span>
          <span className="num block text-[12px] text-ink2">{i.where}</span>
        </span>
        {st !== 'open' ? <span className={cx('text-[12px] leading-5', st === 'fixed' || st === 'confirmed' ? 'text-ok' : 'text-ink3')}>{STATUS[st]}</span> : i.fix === 'auto' && !on ? <span className="text-[12px] leading-5 text-ink3">可一键修复</span> : null}
        <ChevronDown size={14} className={cx('mt-1 flex-none text-ink3 transition-transform', on && 'rotate-180')} />
      </button>
      {on && (
        <div className="rise px-2.5 pb-3 pl-[36px]">
          <div className="mb-2 flex flex-wrap gap-1.5">
            <Tag tone={i.sev === 'critical' ? 'crit' : i.sev === 'normal' ? 'warn' : 'info'}>{SEV[i.sev].name}</Tag>
            {i.source === 'local-ai' ? <Tag><Sparkle size={12} />本地 AI 辅助判断</Tag> : <Tag><Cpu size={12} />本地规则</Tag>}
            {(i.fix === 'manual' || i.source === 'local-ai') && st === 'open' && <Tag tone="brand">待人工确认</Tag>}
          </div>
          <div className="space-y-1.5">
            {i.quotes.map((q) => (
              <button key={q.k} type="button" onClick={() => focusIssue(i.id, q.k)} title="定位到原文" className="group block w-full rounded-lg bg-sub px-2.5 py-1.5 text-left hover:bg-hover">
                <span className="flex items-center text-[12px] text-ink2"><span className="flex-1">{q.label}</span><LocateFixed size={13} className="text-ink3 group-hover:text-brand-ink" /></span>
                <span className="block [overflow-wrap:anywhere]"><Hit text={q.text} hit={q.hit} className={SEV[i.sev].text} /></span>
              </button>
            ))}
          </div>
          <dl className="mt-2.5 space-y-2">
            <div><dt className="text-[12px] text-ink2">问题原因</dt><dd>{i.why}</dd></div>
            <div><dt className="text-[12px] text-ink2">修改建议</dt><dd>{i.advice}</dd></div>
            {i.before && <div className="flex flex-wrap items-center gap-x-2 rounded-lg border border-line px-2.5 py-1.5"><span className="text-ink2 line-through decoration-ink3">{i.before}</span><ArrowRight size={13} className="text-ink3" /><span className="font-medium text-ok">{i.after}</span></div>}
            <div className="flex gap-1.5 text-[12px] text-ink2"><Info size={13} className="mt-[3px] flex-none" /><span>检查依据：{i.basis}</span></div>
          </dl>
          {st === 'open' ? (
            <div className="mt-3 flex flex-wrap items-center gap-1.5">
              {i.fix === 'auto' && <Btn v="primary" s="sm" icon={WandSparkles} onClick={act}>应用修复</Btn>}
              {i.fix === 'preview' && <Btn v="primary" s="sm" icon={Eye} onClick={act}>预览修复</Btn>}
              {i.compare && <Btn s="sm" v={i.fix === 'manual' ? 'primary' : 'default'} icon={Columns2} onClick={() => open({ type: 'compare', issue: i.id })}>比较两处</Btn>}
              {!i.compare && <Btn s="sm" v={i.fix === 'manual' ? 'primary' : 'default'} icon={LocateFixed} onClick={() => focusIssue(i.id)}>查看原文</Btn>}
              {i.fix === 'manual' ? <Btn s="sm" icon={UserCheck} onClick={() => mark([i.id], 'confirmed', `已确认：${i.title}`)}>标记为已确认</Btn> : <Btn s="sm" onClick={() => mark([i.id], 'ignored', `已忽略：${i.title}`)}>忽略本次</Btn>}
              <Pop align="right" width={188} trigger={(o, t) => <IconBtn icon={EllipsisVertical} label="更多操作" className="!h-7 !w-7" on={o} onClick={t} />}>
                {(c) => <>
                  {i.compare && <MenuItem icon={LocateFixed} onClick={() => { c(); focusIssue(i.id) }}>查看原文</MenuItem>}
                  <MenuItem icon={EyeOff} onClick={() => { c(); mark([i.id], 'ignored', `已忽略：${i.title}`) }}>忽略本次</MenuItem>
                  <MenuItem icon={BellOff} onClick={() => { c(); mark([i.id], 'always', `此文档将始终忽略：${i.title}`) }}>始终忽略</MenuItem>
                  {i.fix !== 'manual' && <MenuItem icon={UserCheck} onClick={() => { c(); mark([i.id], 'confirmed', `已确认：${i.title}`) }}>标记为已确认</MenuItem>}
                </>}
              </Pop>
            </div>
          ) : (
            <div className="mt-3 flex items-center gap-1.5"><Btn s="sm" icon={Undo2} onClick={() => mark([i.id], 'open', `已恢复为待处理：${i.title}`)}>{st === 'fixed' ? '撤销修复' : '恢复为待处理'}</Btn><Btn s="sm" v="ghost" icon={LocateFixed} onClick={() => focusIssue(i.id)}>查看原文</Btn></div>
          )}
        </div>
      )}
    </div>
  )
}

export function IssuePane({ className, style }: { className?: string; style?: React.CSSProperties }) {
  const s = useS((x) => x.session)!, filter = useS((x) => x.filter), active = useS((x) => x.active)
  const all = sorted(s), openN = all.filter((i) => s.status[i.id] === 'open').length
  const auto = all.filter((i) => s.status[i.id] === 'open' && i.fix === 'auto')
  const total = tally(s, ['open', 'fixed', 'ignored', 'always', 'confirmed'])
  const list = byFilter(s, filter)
  // 刚处理的问题在离开前保留在原位，便于对照结果或撤销
  const cur = all.find((i) => i.id === active)
  const shown = filter !== 'all' ? (cur && !list.includes(cur) && ['critical', 'normal', 'advice', 'manual'].includes(filter) && (cur.sev === filter || filter === 'manual') && s.status[cur.id] !== 'open' ? all.filter((i) => list.includes(i) || i === cur) : list) : all.filter((i) => s.status[i.id] === 'open' || i === cur)
  const handled = filter === 'all' ? all.filter((i) => !shown.includes(i)) : []
  const groups = (['critical', 'normal', 'advice'] as const).map((k) => ({ k, l: shown.filter((i) => i.sev === k) })).filter((g) => g.l.length)
  return (
    <aside className={cx('flex min-h-0 flex-none flex-col bg-surface', className)} style={style} aria-label="问题列表与修复建议">
      <div className="flex items-start gap-3 border-b border-line px-4 pb-3 pt-3">
        <div className="min-w-0 flex-1">
          <div className="flex items-center gap-1.5 text-[12px] text-ink2"><CircleCheck size={14} className="text-ok" />检查完成</div>
          <div className="text-[16px] font-semibold leading-6">{all.length === 0 ? '未发现问题' : openN === all.length ? `发现 ${all.length} 个问题` : openN ? `还有 ${openN} 个待处理` : '问题已全部处理'}</div>
          <div className="text-[12px]">{all.length > 0 && (openN === all.length || !openN ? <Counts n={total} dim={!openN} /> : <Counts n={tally(s)} />)}</div>
        </div>
        <Score s={s} />
      </div>
      {auto.length > 0 && (filter === 'all' || filter === 'normal' || filter === 'advice') && (
        <div className="flex items-center gap-2 border-b border-line bg-brand-soft py-1.5 pl-4 pr-2.5">
          <WandSparkles size={15} strokeWidth={1.75} className="flex-none text-brand-ink" /><span className="flex-1">{auto.length} 项格式问题可一键修复</span>
          <Btn s="sm" onClick={() => open({ type: 'batchFix' })}>查看并修复</Btn>
        </div>
      )}
      <div className="sc flex-1 px-1.5 pb-4">
        {filter !== 'all' && <div className="flex items-center px-2.5 pt-2.5 text-[12px] text-ink2"><span className="flex-1">{FILTERS.find((f) => f.id === filter)?.name}</span><button type="button" className="text-brand-ink hover:underline" onClick={() => set({ filter: 'all' })}>显示全部</button></div>}
        {groups.map((g) => (
          <section key={g.k}>
            <h3 className="flex items-center gap-1.5 px-2.5 pb-1 pt-3 text-[12px] font-medium text-ink2">{SEV[g.k].name}<span className="num font-normal text-ink3">{g.l.length}</span></h3>
            <div className="space-y-0.5">{g.l.map((i) => <Card key={i.id} i={i} s={s} on={active === i.id} />)}</div>
          </section>
        ))}
        {handled.length > 0 && (
          <section>
            <h3 className="px-2.5 pb-1 pt-4 text-[12px] font-medium text-ink2">已处理<span className="num ml-1.5 font-normal text-ink3">{handled.length}</span></h3>
            <div className="space-y-0.5">{handled.map((i) => <Card key={i.id} i={i} s={s} on={false} />)}</div>
          </section>
        )}
        {!shown.length && !handled.length && (all.length === 0
          ? <Empty icon={CircleCheck} title="已检查的项目均未发现问题">仍有 {s.skipped.length} 个项目未检查，提交前请留意。</Empty>
          : <Empty icon={CircleCheck} title="这个分类下没有问题">{filter === 'ignored' ? '忽略的问题会显示在这里，可以随时恢复。' : filter === 'fixed' ? '修复过的问题会显示在这里，可以逐项撤销。' : filter === 'confirmed' ? '您核对并确认的问题会显示在这里。' : '可以查看其他分类，或前往下一步。'}</Empty>)}
      </div>
      <div className="flex items-center gap-2 border-t border-line px-3 py-2.5">
        <span className="min-w-0 flex-1 text-[12px] text-ink2">{openN ? `${openN} 项未处理，也可以稍后继续` : `${DOCS[s.doc].kind}已处理完`}</span>
        <Btn v={openN ? 'default' : 'primary'} onClick={() => nav('done')}>查看处理结果</Btn>
      </div>
    </aside>
  )
}
