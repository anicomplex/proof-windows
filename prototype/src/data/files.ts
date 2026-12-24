import type { HistoryRow, MockFile, Status } from '../lib/types'

const f = (name: string, size: string, date: string, doc: MockFile['doc'], trait?: MockFile['trait']): MockFile => ({ name, size, date, doc, trait })

export const GRANT = f('2027年度贵州省科技支撑计划项目申报书.docx', '1.8 MB', '2026/12/23 17:42', 'grant')
export const NOTICE = f('关于开展2026年度教职工考核工作的通知.docx', '96 KB', '2026/12/22 10:15', 'notice')
export const EXPENSE = f('差旅费报销明细.xlsx', '48 KB', '2026/12/18 16:30', 'expense', 'partial')
export const LOCKED = f('教研室会议纪要（加密）.docx', '64 KB', '2026/12/16 09:20', 'minutes', 'locked')
export const CORRUPT = f('附件汇总_传输中断.pdf', '3.1 MB', '2026/12/15 20:08', 'grant', 'corrupt')
export const IMAGE = f('签字盖章页.jpg', '2.4 MB', '2026/12/21 14:51', 'grant', 'unsupported')
export const MINUTES = f('教研室会议纪要.docx', '61 KB', '2026/12/16 09:02', 'minutes')

export const FILES = [GRANT, NOTICE, EXPENSE, MINUTES, LOCKED, CORRUPT, IMAGE]
export const FOLDER = [
  GRANT, NOTICE, EXPENSE, MINUTES, LOCKED, CORRUPT, IMAGE,
  f('差旅费报销明细_补充.xlsx', '44 KB', '2026/12/19 11:06', 'expense'),
  f('关于开展2026年度教职工考核工作的通知（修订稿）.docx', '98 KB', '2026/12/22 15:37', 'notice'),
]
export const REFS = [
  { name: '2027年度科技支撑计划申报指南.pdf', size: '620 KB', date: '2026/12/01 08:30' },
  { name: '项目申报书标准模板.dotx', size: '88 KB', date: '2026/12/01 08:31' },
  { name: '财务处关于规范经费预算编制的通知.pdf', size: '210 KB', date: '2026/11/18 11:20' },
]

export const seedHistory = (): HistoryRow[] => {
  const now = Date.now(), H = 36e5
  const st = (ids: string[], v: Status[]): Record<string, Status> => Object.fromEntries(ids.map((x, i) => [x, v[i] ?? 'open']))
  return [
    {
      id: 4, file: GRANT, scheme: 'research', at: now - 20 * H, n: [3, 5, 4], handled: 4, ai: true, ref: null,
      status: st(['format', 'thead', 'latin', 'author', 'money', 'year', 'unit', 'review', 'blank', 'holder', 'refno', 'dup'], ['fixed', 'fixed', 'fixed', 'fixed']),
    },
    { id: 3, file: NOTICE, scheme: 'school', at: now - 47 * H, n: [1, 1, 1], handled: 3, ai: true, ref: null, status: st(['n-attach', 'n-date', 'n-line'], ['confirmed', 'confirmed', 'fixed']) },
    { id: 2, file: { ...EXPENSE, trait: undefined }, scheme: 'finance', at: now - 142 * H, n: [1, 1, 1], handled: 0, ai: true, ref: null, status: st(['e-cap', 'e-hide', 'e-date'], []) },
    { id: 1, file: MINUTES, scheme: 'general', at: now - 193 * H, n: [0, 0, 0], handled: 0, ai: true, ref: null, status: {} },
  ]
}
