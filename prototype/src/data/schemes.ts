import type { RuleDef, Scheme } from '../lib/types'

export const GROUPS: { id: string; name: string; rules: RuleDef[] }[] = [
  {
    id: 'layout', name: '版式检查', rules: [
      { id: 'font', name: '字体', hint: '正文使用的中文字体', param: { label: '正文字体', options: ['宋体', '仿宋', '仿宋_GB2312', '楷体'] } },
      { id: 'size', name: '字号', hint: '正文字号是否统一', param: { label: '正文字号', options: ['小四号', '四号', '三号', '五号'] } },
      { id: 'line', name: '行距', hint: '段落行距是否统一', param: { label: '行距', options: ['1.5 倍', '固定值 28 磅', '固定值 20 磅', '单倍'] } },
      { id: 'margin', name: '页边距', hint: '上下 / 左右，单位 cm', param: { label: '页边距', options: ['2.54 / 3.17', '3.7 / 2.8（公文）'] } },
      { id: 'spacing', name: '段前段后', hint: '段落间距是否统一' },
      { id: 'heading', name: '标题层级', hint: '标题编号与样式是否逐级使用' },
      { id: 'pageno', name: '页码', hint: '页码是否存在且连续' },
      { id: 'blankpage', name: '空白页', hint: '是否有多余的空白页' },
      { id: 'tablehead', name: '表格跨页', hint: '续页是否重复标题行' },
    ],
  },
  {
    id: 'complete', name: '内容完整性', rules: [
      { id: 'blank', name: '空白字段', hint: '带标签但未填写的单元格' },
      { id: 'placeholder', name: '占位符', hint: '“XX”“待补充”“请填写”等' },
      { id: 'dup', name: '重复段落', hint: '相同或近似的内容，使用本地 AI 辅助' },
      { id: 'attach', name: '缺失附件', hint: '需要提供通知文件' },
      { id: 'signdate', name: '未填写签字日期', hint: '签字栏日期为空' },
    ],
  },
  {
    id: 'number', name: '数字一致性', rules: [
      { id: 'sum', name: '金额合计', hint: '分项相加是否等于合计，全文金额是否一致' },
      { id: 'percent', name: '百分比合计', hint: '占比相加是否为 100%' },
      { id: 'capital', name: '大小写金额', hint: '大写与小写金额是否一致' },
      { id: 'year', name: '年份', hint: '年度表述是否前后一致' },
      { id: 'dateorder', name: '日期顺序', hint: '开始日期是否早于结束日期' },
    ],
  },
  {
    id: 'privacy', name: '文档隐私', rules: [
      { id: 'author', name: '作者信息', hint: '作者、上次修改者、公司' },
      { id: 'comments', name: '批注', hint: '未删除的批注' },
      { id: 'revisions', name: '修订', hint: '未接受或拒绝的修订' },
      { id: 'hiddentext', name: '隐藏文字', hint: '设为隐藏的文字' },
      { id: 'hiddensheet', name: '隐藏工作表', hint: 'Excel 中隐藏的工作表' },
      { id: 'extlink', name: '外部链接', hint: '指向本机或内网的链接' },
    ],
  },
  {
    id: 'academic', name: '学术规范', rules: [
      { id: 'latin', name: '学名斜体', hint: '属名与种加词使用斜体' },
      { id: 'unit', name: '数字与单位', hint: '单位符号与数字写法统一' },
      { id: 'refno', name: '参考文献编号', hint: '编号连续且正文均有引用' },
      { id: 'figref', name: '图表引用', hint: '图表均在正文中提及' },
    ],
  },
]
const ALL = GROUPS.flatMap((g) => g.rules.map((r) => r.id))
const on = (...off: string[]) => Object.fromEntries(ALL.map((r) => [r, !off.includes(r)]))
const base = { font: '宋体', size: '小四号', line: '1.5 倍', margin: '2.54 / 3.17' }
const ACA = ['latin', 'refno', 'figref']

export const SCHEMES: Scheme[] = [
  { id: 'general', name: '通用办公', desc: '通知、报告、总结等日常文件', builtin: true, on: on(...ACA, 'signdate'), params: { ...base }, custom: [] },
  {
    id: 'research', name: '科研项目申报', desc: '申报书、任务书、预算书', builtin: true, on: on(), params: { ...base },
    custom: [
      { id: 'c1', kind: '指定单位名称', value: '青岚职业技术大学', note: '全文单位名称须与公章一致', on: true },
      { id: 'c2', kind: '指定年度', value: '2027', note: '申报年度', on: true },
      { id: 'c3', kind: '正则表达式', value: '\\d{4}年度(?!贵州省)', note: '查找其他年度表述，供人工核对', on: false },
    ],
  },
  { id: 'thesis', name: '学术论文', desc: '学位论文、期刊投稿', builtin: true, on: on('capital', 'signdate', 'hiddensheet'), params: { ...base, line: '固定值 20 磅' }, custom: [{ id: 'c4', kind: '必须出现的内容', value: '参考文献', note: '论文须包含参考文献章节', on: true }] },
  { id: 'school', name: '学校行政材料', desc: '公文、通知、考核材料', builtin: true, on: on(...ACA), params: { ...base }, custom: [{ id: 'c5', kind: '禁用词', value: '最好、第一、绝对', note: '避免绝对化表述', on: true }] },
  { id: 'finance', name: '财务报销', desc: '报销单、明细表、决算', builtin: true, on: on(...ACA, 'heading', 'blankpage', 'dup'), params: { ...base, size: '五号' }, custom: [] },
  { id: 'custom', name: '自定义方案', desc: '从空白开始，按需启用规则', builtin: false, on: Object.fromEntries(ALL.map((r) => [r, ['size', 'blank', 'placeholder', 'sum', 'year', 'author', 'revisions'].includes(r)])), params: { ...base }, custom: [] },
]
