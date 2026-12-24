import type { FileKind, Sev, Status } from './types'

export const cx = (...a: (string | false | null | undefined)[]) => a.filter(Boolean).join(' ')

export const kindOf = (name: string): FileKind => {
  const e = name.split('.').pop()?.toLowerCase() ?? ''
  if (['doc', 'docx', 'dot', 'dotx'].includes(e)) return 'docx'
  if (['xls', 'xlsx', 'xlsm', 'csv'].includes(e)) return 'xlsx'
  if (['ppt', 'pptx'].includes(e)) return 'pptx'
  if (e === 'pdf') return 'pdf'
  if (['jpg', 'jpeg', 'png', 'tif', 'tiff', 'bmp', 'heic'].includes(e)) return 'img'
  return 'other'
}
export const KIND_NAME: Record<FileKind, string> = { docx: 'Word 文档', xlsx: 'Excel 工作簿', pptx: 'PowerPoint 演示文稿', pdf: 'PDF 文档', img: '图片', other: '文件' }
export const supported = (name: string) => !['img', 'other'].includes(kindOf(name))

const two = (n: number) => String(n).padStart(2, '0')
export const clock = (t: number) => { const d = new Date(t); return `${two(d.getHours())}:${two(d.getMinutes())}` }
export const when = (t: number) => {
  const d = new Date(t), now = new Date()
  const day = (x: Date) => new Date(x.getFullYear(), x.getMonth(), x.getDate()).getTime()
  const diff = Math.round((day(now) - day(d)) / 864e5)
  if (diff === 0) return `今天 ${clock(t)}`
  if (diff === 1) return `昨天 ${clock(t)}`
  return `${d.getMonth() + 1}月${d.getDate()}日 ${clock(t)}`
}
export const stamp = (t: number) => { const d = new Date(t); return `${d.getFullYear()}年${d.getMonth() + 1}月${d.getDate()}日 ${clock(t)}` }

export const SEV: Record<Sev, { name: string; text: string; soft: string; mk: string }> = {
  critical: { name: '严重', text: 'text-crit', soft: 'bg-crit-soft', mk: 'crit' },
  normal: { name: '一般', text: 'text-warn', soft: 'bg-warn-soft', mk: 'norm' },
  advice: { name: '建议', text: 'text-info', soft: 'bg-info-soft', mk: 'adv' },
}
export const STATUS: Record<Status, string> = { open: '待处理', fixed: '已修复', ignored: '已忽略', always: '始终忽略', confirmed: '已确认' }
