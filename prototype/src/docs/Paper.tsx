import { createContext, useContext, type CSSProperties, type ReactNode } from 'react'
import type { DocId, Status } from '../lib/types'
import { issueOf } from '../data/docs'
import { SEV, cx } from '../lib/utils'

interface Ctx { doc: DocId; status: Record<string, Status>; active: string | null; pick?: (id: string) => void }
export const DocCtx = createContext<Ctx>({ doc: 'grant', status: {}, active: null })

export const useFixed = (id: string) => useContext(DocCtx).status[id] === 'fixed'

function useMk(i: string, k: string) {
  const c = useContext(DocCtx)
  const st = c.status[i]
  if (!st) return null
  const live = !!c.pick
  return {
    className: cx('mk', SEV[issueOf(c.doc, i).sev].mk, `st-${st}`, c.active === i && 'on'),
    'data-mk': `${i}-${k}`,
    ...(live && {
      role: 'button', tabIndex: 0, 'aria-label': `问题：${issueOf(c.doc, i).title}`,
      onClick: () => c.pick!(i),
      onKeyDown: (e: React.KeyboardEvent) => { if (e.key === 'Enter') c.pick!(i) },
    }),
  }
}
/** 行内标记 */
export function M({ i, k = 'a', children }: { i: string; k?: string; children: ReactNode }) {
  const p = useMk(i, k)
  return p ? <span {...p}>{children}</span> : <>{children}</>
}
/** 整段标记 */
export function MB({ i, k = 'a', children }: { i: string; k?: string; children: ReactNode }) {
  const p = useMk(i, k)
  return p ? <div {...p} className={p.className + ' blk'}>{children}</div> : <div>{children}</div>
}
/** 表格行标记 */
export function MR({ i, k = 'a', children }: { i: string; k?: string; children: ReactNode }) {
  const p = useMk(i, k)
  return <tr {...(p ?? {})}>{children}</tr>
}
export function Rev({ t, children }: { t: 'ins' | 'del'; children: ReactNode }) {
  const { status } = useContext(DocCtx)
  if (status.review === 'fixed') return t === 'ins' ? <>{children}</> : null
  return t === 'ins' ? <ins>{children}</ins> : <del>{children}</del>
}
export function Note({ who, top, children }: { who: string; top: number; children: ReactNode }) {
  const { status } = useContext(DocCtx)
  if (status.review === 'fixed') return null
  return <div className="note" style={{ top }}><b>{who}</b>{children}</div>
}
export function Anchor({ children }: { children: ReactNode }) {
  const { status } = useContext(DocCtx)
  return status.review === 'fixed' ? <>{children}</> : <span className="anchor">{children}</span>
}
export function Paper({ n, total, head, land, style, children }: { n: number; total: number; head?: string; land?: boolean; style?: CSSProperties; children: ReactNode }) {
  return (
    <div className={cx('paper', land && 'land')} style={style} lang="zh-CN">
      {head && <div className="hd">{head}</div>}
      {children}
      {head && <div className="ft">第 {n} 页 共 {total} 页</div>}
    </div>
  )
}
