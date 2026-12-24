import { CircleAlert, CircleX, Info, TriangleAlert, CircleCheck, EyeOff, UserCheck } from 'lucide-react'
import type { Sev, Status } from '../lib/types'
import { cx, kindOf } from '../lib/utils'

/** 应用图标：稿纸与越出纸边的校对勾 */
export function AppIcon({ size = 18 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 48 48" aria-hidden="true">
      <rect x="1" y="1" width="46" height="46" rx="11" fill="#0D9488" />
      <path d="M13 9.5h15.5L36 17v19.5a2.5 2.5 0 0 1-2.5 2.5h-20.5a2.5 2.5 0 0 1-2.5-2.5v-24.5a2.5 2.5 0 0 1 2.5-2.5z" fill="#fff" />
      <path d="M28.5 9.5 36 17h-5.5a2 2 0 0 1-2-2z" fill="#A9DAD5" />
      <path d="M15.5 18h8M15.5 23.5h5" stroke="#A9DAD5" strokeWidth="2.4" strokeLinecap="round" />
      <path d="m17 29.5 6 6L41 19" fill="none" stroke="#0D9488" strokeWidth="8.5" strokeLinejoin="round" />
      <path d="m17 29.5 6 6L41 19" fill="none" stroke="#fff" strokeWidth="0" />
      <path d="m17 29.5 6 6L40.5 19.5" fill="none" stroke="#14312E" strokeWidth="3.8" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  )
}
/** 首页拖放区的文档图形 */
export function DropGlyph({ over }: { over?: boolean }) {
  return (
    <svg width="92" height="76" viewBox="0 0 92 76" aria-hidden="true" fill="none">
      <g style={{ transform: over ? 'rotate(-7deg) translate(-3px,1px)' : 'rotate(-4deg)', transformOrigin: '34px 60px', transition: 'transform .2s' }}>
        <rect x="14" y="13" width="38" height="50" rx="5" fill="var(--sub)" stroke="var(--line2)" strokeWidth="1.5" />
      </g>
      <g style={{ transform: over ? 'translateY(-4px)' : 'none', transition: 'transform .2s' }}>
        <path d="M34 7h23l14 14v41a5 5 0 0 1-5 5H34a5 5 0 0 1-5-5V12a5 5 0 0 1 5-5z" fill="var(--surface)" stroke="var(--brand)" strokeWidth="1.75" />
        <path d="M57 7v10a4 4 0 0 0 4 4h10" stroke="var(--brand)" strokeWidth="1.75" />
        <path d="M37 26h13M37 34h24M37 42h9" stroke="var(--line2)" strokeWidth="2.5" strokeLinecap="round" />
        <path d="m45 52 8 8 26-25" stroke="var(--surface)" strokeWidth="9" strokeLinejoin="round" />
        <path d="m45 52 8 8 26-25" stroke="var(--brand)" strokeWidth="3.5" strokeLinecap="round" strokeLinejoin="round" />
      </g>
    </svg>
  )
}
const FT = { docx: ['#2B62A8', 'W'], xlsx: ['#23774A', 'X'], pptx: ['#B9532B', 'P'], pdf: ['#A93A37', 'PDF'], img: ['#6B7780', 'IMG'], other: ['#6B7780', '?'] } as const
export function FileIcon({ name, size = 20 }: { name: string; size?: number }) {
  const [c, t] = FT[kindOf(name)]
  return (
    <svg width={size} height={size * 1.2} viewBox="0 0 20 24" aria-hidden="true" className="flex-none">
      <path d="M3 1h10l5 5v15a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V3a2 2 0 0 1 2-2z" fill="var(--surface)" stroke="var(--line2)" />
      <path d="M13 1v4a1 1 0 0 0 1 1h4" fill="none" stroke="var(--line2)" />
      <rect x="0" y="11" width={t.length > 1 ? 17 : 11} height="9" rx="1.5" fill={c} />
      <text x={t.length > 1 ? 8.5 : 5.5} y="17.9" fontSize={t.length > 1 ? 6.2 : 7.5} fontWeight="700" fill="#fff" textAnchor="middle" fontFamily="Segoe UI, Arial, sans-serif">{t}</text>
    </svg>
  )
}
export function SevIcon({ sev, size = 16, className }: { sev: Sev; size?: number; className?: string }) {
  const I = sev === 'critical' ? CircleAlert : sev === 'normal' ? TriangleAlert : Info
  return <I size={size} strokeWidth={2} className={cx('flex-none', sev === 'critical' ? 'text-crit' : sev === 'normal' ? 'text-warn' : 'text-info', className)} aria-hidden />
}
export function StatusIcon({ st, sev, size = 16 }: { st: Status; sev: Sev; size?: number }) {
  if (st === 'open') return <SevIcon sev={sev} size={size} />
  const I = st === 'fixed' ? CircleCheck : st === 'confirmed' ? UserCheck : st === 'ignored' || st === 'always' ? EyeOff : CircleX
  return <I size={size} className={cx('flex-none', st === 'fixed' || st === 'confirmed' ? 'text-ok' : 'text-ink3')} aria-hidden />
}
