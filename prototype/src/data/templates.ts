import type { Template } from '../lib/types'

/** 当前值均取自内置示例申报书 */
export const TEMPLATES: Template[] = [
  {
    id: 'guide', name: '2027年度科技支撑计划申报指南.pdf', kind: '申报指南', confirmed: ['paper', 'font', 'size', 'line'], excluded: [],
    rules: [
      { id: 'paper', item: '纸张与页边距', need: 'A4，上下 2.54 cm，左右 3.17 cm', source: '“申报书采用A4纸，页边距为上下2.54厘米、左右3.17厘米。”（第四条）', now: 'A4，上下 2.54 cm，左右 3.17 cm', result: 'ok', page: 2 },
      { id: 'font', item: '正文字体', need: '宋体', source: '“正文使用宋体小四号，1.5倍行距。”（第四条）', now: '宋体', result: 'ok', page: 3 },
      { id: 'size', item: '正文字号', need: '小四号', source: '“正文使用宋体小四号，1.5倍行距。”（第四条）', now: '第 5 页有 2 段为五号', result: 'bad', page: 5, issue: 'format', k: 'a' },
      { id: 'line', item: '正文行距', need: '1.5 倍', source: '“正文使用宋体小四号，1.5倍行距。”（第四条）', now: '1.5 倍', result: 'ok', page: 3 },
      { id: 'year', item: '申报年度', need: '2027 年度', source: '“现启动2027年度贵州省科技支撑计划项目申报工作。”（引言）', now: '第 8 页出现“2026年度”', result: 'bad', page: 8, issue: 'year', k: 'b' },
      { id: 'cap', item: '总经费上限', need: '不超过 200 万元', source: '“单个项目总经费原则上不超过200万元。”（第三条）', now: '正文 200 万元，预算表 198 万元', result: 'bad', page: 12, issue: 'money', k: 'b', note: '两处均未超过上限，但数额不一致' },
      { id: 'org', item: '申报单位名称', need: '与单位公章一致', source: '“申报单位名称应与公章一致，不得使用简称。”（第五条）', now: '出现“职业大学”“职业学院”两种写法', result: 'bad', page: 9, issue: 'unit', k: 'b' },
      { id: 'period', item: '实施周期', need: '不超过 3 年', source: '“项目实施周期一般不超过3年。”（第三条）', now: '2027年4月至2030年3月', result: 'ok', page: 2 },
      { id: 'attach', item: '必备附件', need: '合作协议、查新报告', source: '“联合申报的须附合作协议；鼓励提供科技查新报告。”（第六条）', now: '清单列有 2 项，未找到对应文件', result: 'ask', page: 14, note: '“鼓励提供”是否为必备，需要您判断' },
    ],
  },
  {
    id: 'tpl', name: '项目申报书标准模板.dotx', kind: 'Word 模板', confirmed: ['h', 'pn', 'th'], excluded: [],
    rules: [
      { id: 'h', item: '一级标题', need: '黑体，三号', source: '样式“标题 1”', now: '黑体，三号', result: 'ok', page: 3 },
      { id: 'pn', item: '页码格式', need: '第 X 页 共 Y 页，居中', source: '页脚第 1 节', now: '第 X 页 共 Y 页，居中', result: 'ok', page: 2 },
      { id: 'th', item: '跨页表格', need: '重复标题行', source: '样式“申报表格”', now: '表 2 续页无标题行', result: 'bad', page: 8, issue: 'thead', k: 'a' },
    ],
  },
  {
    id: 'budget', name: '财务处关于规范经费预算编制的通知.pdf', kind: '学校通知', confirmed: [], excluded: [],
    rules: [
      { id: 'eq', item: '预算平衡', need: '分项合计等于总经费', source: '“各科目之和须与项目总经费一致。”（第二条）', now: '相差 2 万元', result: 'bad', page: 12, issue: 'money', k: 'b' },
      { id: 'ind', item: '间接费用比例', need: '不超过直接费用的 30%', source: '“间接费用不得超过直接费用的30%。”（第三条）', now: '24 ÷ 174 ≈ 13.8%', result: 'ok', page: 12 },
      { id: 'dev', item: '设备费说明', need: '单价 10 万元以上须单列', source: '“单价10万元以上设备应单独列示并说明理由。”（第四条）', now: '说明中未注明单价', result: 'ask', page: 11, note: '文中没有单价信息，无法判断' },
    ],
  },
]
/** 模拟“导入”后新增的模板 */
export const IMPORTED: Template = {
  id: 'new', name: '学院申报材料形式审查要点.docx', kind: '学校通知', confirmed: [], excluded: [],
  rules: [
    { id: 'n1', item: '联系方式', need: '负责人电话必填', source: '“负责人联系电话须填写完整。”（第 2 项）', now: '联系电话为空', result: 'bad', page: 2, issue: 'blank', k: 'a' },
    { id: 'n2', item: '修订与批注', need: '不得保留', source: '“提交电子版不得含有修订和批注。”（第 5 项）', now: '6 条修订，3 条批注', result: 'bad', page: 4, issue: 'review', k: 'a' },
    { id: 'n3', item: '参考文献', need: '编号连续', source: '“参考文献按引用顺序连续编号。”（第 7 项）', now: '缺少 [4]', result: 'bad', page: 13, issue: 'refno', k: 'a' },
    { id: 'n4', item: '摘要字数', need: '300 字以内', source: '“项目摘要控制在300字左右。”（第 3 项）', now: '约 180 字', result: 'ask', page: 2, note: '“左右”为约数，未作硬性判断' },
  ],
}
