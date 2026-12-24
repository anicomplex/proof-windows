import { useEffect, useRef, useState, type ButtonHTMLAttributes, type ReactNode } from 'react'
import { Check, LoaderCircle, Minus, X, type LucideIcon } from 'lucide-react'
import { close } from '../lib/store'
import { cx } from '../lib/utils'

type BtnProps = ButtonHTMLAttributes<HTMLButtonElement> & { v?: 'primary' | 'default' | 'ghost' | 'danger'; s?: 'sm' | 'md' | 'lg'; icon?: LucideIcon; busy?: boolean }
export function Btn({ v = 'default', s = 'md', icon: I, busy, className, children, ...p }: BtnProps) {
  return (
    <button
      type="button" {...p} disabled={p.disabled || busy}
      className={cx(
        'inline-flex flex-none items-center justify-center gap-1.5 whitespace-nowrap rounded-lg border transition-colors',
        s === 'sm' ? 'h-7 px-2.5 text-[12px]' : s === 'lg' ? 'h-9 px-5 text-[14px]' : 'h-8 px-3 text-[13px]',
        v === 'primary' && 'border-transparent bg-brand font-medium text-on-brand hover:bg-brand-hover',
        v === 'default' && 'border-line2 bg-surface text-ink hover:bg-sub active:bg-hover',
        v === 'ghost' && 'border-transparent text-ink2 hover:bg-hover hover:text-ink',
        v === 'danger' && 'border-line2 bg-surface text-crit hover:bg-crit-soft',
        className,
      )}
    >
      {busy ? <LoaderCircle size={14} className="spin" /> : I && <I size={s === 'sm' ? 14 : 16} strokeWidth={1.75} />}
      {children}
    </button>
  )
}
export function IconBtn({ icon: I, label, on, size = 16, className, ...p }: ButtonHTMLAttributes<HTMLButtonElement> & { icon: LucideIcon; label: string; on?: boolean; size?: number }) {
  return (
    <button type="button" title={label} aria-label={label} {...p}
      className={cx('grid h-8 w-8 flex-none place-items-center rounded-lg transition-colors', on ? 'bg-brand-soft text-brand-ink' : 'text-ink2 hover:bg-hover hover:text-ink', className)}>
      <I size={size} strokeWidth={1.75} />
    </button>
  )
}
export function Switch({ on, set, label, disabled }: { on: boolean; set: (v: boolean) => void; label: string; disabled?: boolean }) {
  return (
    <button type="button" role="switch" aria-checked={on} aria-label={label} disabled={disabled} onClick={() => set(!on)}
      className={cx('relative h-5 w-9 flex-none rounded-full border transition-colors', on ? 'border-brand bg-brand' : 'border-ink3 bg-surface')}>
      <span className={cx('absolute top-[3px] h-3 w-3 rounded-full transition-[left]', on ? 'left-[19px] bg-on-brand' : 'left-[3px] bg-ink3')} />
    </button>
  )
}
export function Tick({ on, half, set, label, children, disabled }: { on: boolean; half?: boolean; set: (v: boolean) => void; label?: string; children?: ReactNode; disabled?: boolean }) {
  return (
    <button type="button" role="checkbox" aria-checked={half ? 'mixed' : on} aria-label={label} disabled={disabled} onClick={(e) => { e.stopPropagation(); set(!on) }} className="inline-flex items-start gap-2 text-left">
      <span className={cx('mt-[2px] grid h-4 w-4 flex-none place-items-center rounded-[4px] border', on || half ? 'border-brand bg-brand text-on-brand' : 'border-ink3 bg-surface')}>
        {half ? <Minus size={12} strokeWidth={3} /> : on && <Check size={12} strokeWidth={3} />}
      </span>
      {children}
    </button>
  )
}
export function Seg<T extends string>({ value, set, items, label }: { value: T; set: (v: T) => void; items: { id: T; name: string; icon?: LucideIcon }[]; label: string }) {
  return (
    <div role="tablist" aria-label={label} className="flex rounded-lg bg-sub p-0.5">
      {items.map((i) => (
        <button key={i.id} type="button" role="tab" aria-selected={value === i.id} onClick={() => set(i.id)}
          className={cx('flex h-7 flex-1 items-center justify-center gap-1.5 whitespace-nowrap rounded-md px-3 text-[12px] transition-colors', value === i.id ? 'bg-surface font-medium text-ink shadow-e1' : 'text-ink2 hover:text-ink')}>
          {i.icon && <i.icon size={14} strokeWidth={1.75} />}{i.name}
        </button>
      ))}
    </div>
  )
}
export function Tag({ tone = 'mute', children }: { tone?: 'mute' | 'ok' | 'warn' | 'crit' | 'info' | 'brand'; children: ReactNode }) {
  const c = { mute: 'bg-sub text-ink2', ok: 'bg-ok-soft text-ok', warn: 'bg-warn-soft text-warn', crit: 'bg-crit-soft text-crit', info: 'bg-info-soft text-info', brand: 'bg-brand-soft text-brand-ink' }[tone]
  return <span className={cx('inline-flex h-5 flex-none items-center gap-1 whitespace-nowrap rounded px-1.5 text-[12px]', c)}>{children}</span>
}
export function Bar({ pct, busy }: { pct: number; busy?: boolean }) {
  return (
    <div className="relative h-1 w-full overflow-hidden rounded-full bg-hover" role="progressbar" aria-valuenow={Math.round(pct)} aria-valuemin={0} aria-valuemax={100}>
      {busy ? <span className="absolute inset-y-0 w-1/3 rounded-full bg-brand" style={{ animation: 'slide 1.2s ease-in-out infinite' }} /> : <span className="absolute inset-y-0 left-0 rounded-full bg-brand transition-[width] duration-200" style={{ width: `${pct}%` }} />}
    </div>
  )
}
export function Empty({ icon: I, title, children }: { icon: LucideIcon; title: string; children?: ReactNode }) {
  return (
    <div className="flex flex-col items-center justify-center px-6 py-14 text-center">
      <I size={28} strokeWidth={1.25} className="mb-3 text-ink3" />
      <div className="font-medium">{title}</div>
      <div className="mt-1 max-w-[360px] text-ink2">{children}</div>
    </div>
  )
}
/** 弹出层：点击外部或 Esc 关闭 */
export function Pop({ trigger, children, align = 'left', width = 220 }: { trigger: (open: boolean, toggle: () => void) => ReactNode; children: (close: () => void) => ReactNode; align?: 'left' | 'right'; width?: number }) {
  const [o, setO] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  useEffect(() => {
    if (!o) return
    const d = (e: Event) => { if (!ref.current?.contains(e.target as Node)) setO(false) }
    const k = (e: KeyboardEvent) => { if (e.key === 'Escape') { e.stopPropagation(); setO(false) } }
    document.addEventListener('pointerdown', d); document.addEventListener('keydown', k, true)
    return () => { document.removeEventListener('pointerdown', d); document.removeEventListener('keydown', k, true) }
  }, [o])
  return (
    <div ref={ref} className="relative">
      {trigger(o, () => setO(!o))}
      {o && <div className={cx('rise absolute top-full z-40 mt-1 rounded-[10px] border border-line bg-surface p-1 shadow-e2', align === 'right' ? 'right-0' : 'left-0')} style={{ width, maxWidth: '86vw' }}>{children(() => setO(false))}</div>}
    </div>
  )
}
export function MenuItem({ icon: I, on, children, hint, onClick }: { icon?: LucideIcon; on?: boolean; children: ReactNode; hint?: string; onClick: () => void }) {
  return (
    <button type="button" role="menuitem" onClick={onClick} className="flex min-h-8 w-full items-center gap-2 rounded-md px-2 text-left hover:bg-hover">
      {I && <I size={15} strokeWidth={1.75} className="flex-none text-ink2" />}
      <span className="min-w-0 flex-1 truncate">{children}</span>
      {hint && <span className="text-[12px] text-ink3">{hint}</span>}
      {on && <Check size={14} className="text-brand-ink" />}
    </button>
  )
}
export function Dialog({ title, sub, width = 560, children, foot, onClose = close, flush }: { title: string; sub?: ReactNode; width?: number; children: ReactNode; foot?: ReactNode; onClose?: () => void; flush?: boolean }) {
  const ref = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const prev = document.activeElement as HTMLElement | null
    ref.current?.focus()
    return () => prev?.focus?.()
  }, [])
  return (
    <div className="absolute inset-0 z-50 grid place-items-center p-3 sm:p-6" style={{ background: 'var(--scrim)' }} onPointerDown={(e) => e.target === e.currentTarget && onClose()}>
      <div ref={ref} role="dialog" aria-modal="true" aria-label={title} tabIndex={-1}
        onKeyDown={(e) => {
          if (e.key === 'Escape') { e.stopPropagation(); onClose() }
          if (e.key === 'Tab') {
            const f = [...ref.current!.querySelectorAll<HTMLElement>('button:not(:disabled),input,select,textarea,[tabindex="0"]')]
            if (!f.length) return
            const a = document.activeElement
            if (e.shiftKey && (a === f[0] || a === ref.current)) { e.preventDefault(); f[f.length - 1].focus() }
            else if (!e.shiftKey && a === f[f.length - 1]) { e.preventDefault(); f[0].focus() }
          }
        }}
        className="rise flex max-h-full w-full flex-col overflow-hidden rounded-xl border border-line bg-surface shadow-e3 outline-none" style={{ maxWidth: width }}>
        <div className="flex items-start gap-3 px-5 pb-3 pt-4">
          <div className="min-w-0 flex-1"><h2 className="text-[16px] font-semibold leading-6">{title}</h2>{sub && <div className="text-ink2">{sub}</div>}</div>
          <IconBtn icon={X} label="关闭" onClick={onClose} className="-mr-2 -mt-1" />
        </div>
        <div className={cx('sc flex-1', !flush && 'px-5 pb-5')}>{children}</div>
        {foot && <div className="flex flex-wrap items-center justify-end gap-2 border-t border-line bg-app px-5 py-3">{foot}</div>}
      </div>
    </div>
  )
}
export function PageHead({ title, sub, children }: { title: string; sub?: string; children?: ReactNode }) {
  return (
    <div className="mb-4 flex flex-wrap items-center gap-x-3 gap-y-2">
      <div className="mr-auto min-w-0"><h1 className="text-[20px] font-semibold leading-7">{title}</h1>{sub && <p className="text-ink2">{sub}</p>}</div>
      {children}
    </div>
  )
}
/** 高亮引文中的关键片段 */
export function Hit({ text, hit, className }: { text: string; hit?: string; className?: string }) {
  if (!hit || !text.includes(hit)) return <>{text}</>
  const [a, ...b] = text.split(hit)
  return <>{a}<mark className={cx('rounded-[3px] bg-transparent font-semibold', className ?? 'text-inherit')}>{hit}</mark>{b.join(hit)}</>
}
/** 严重程度计数，零值弱化 */
export function Counts({ n, dim }: { n: [number, number, number]; dim?: boolean }) {
  const t = ['text-crit', 'text-warn', 'text-info'], l = ['严重', '一般', '建议']
  return (
    <span className={cx('num inline-flex gap-2.5', dim && 'opacity-60')}>
      {n.map((x, i) => <span key={i} className={cx('whitespace-nowrap', x ? t[i] : 'text-ink3')}>{l[i]} {x}</span>)}
    </span>
  )
}
