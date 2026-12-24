import type { DocId, DocMeta } from '../lib/types'

export const DOCS: Record<DocId, DocMeta> = {
  grant: {
    id: 'grant', kind: 'Word 文档', pages: 14, scheme: 'research',
    toc: [
      { t: '封面', p: 1 }, { t: '一、项目基本信息', p: 2 }, { t: '二、项目概述', p: 3 }, { t: '三、立项依据', p: 4 },
      { t: '四、研究目标与内容', p: 5 }, { t: '五、技术路线与关键参数', p: 6 }, { t: '六、考核指标', p: 7 },
      { t: '七、进度安排', p: 8 }, { t: '八、承担单位与任务分工', p: 9 }, { t: '九、研究基础与预期效益', p: 10 },
      { t: '十、经费预算说明', p: 11 }, { t: '十一、经费预算表', p: 12 }, { t: '十二、参考文献', p: 13 }, { t: '十三、附件清单与承诺', p: 14 },
    ],
    issues: [
      {
        id: 'money', rule: 'sum', step: 'table', sev: 'critical', title: '经费金额不一致', where: '第 3 页 · 第 12 页', page: 3, compare: true,
        quotes: [
          { label: '第 3 页 · 项目概述', page: 3, text: '项目总经费为200万元，其中申请财政资金150万元，单位自筹50万元。', hit: '200万元', k: 'a' },
          { label: '第 12 页 · 经费预算表', page: 12, text: '合计 198.0（财政资金 150.0，自筹资金 48.0）', hit: '198.0', k: 'b' },
        ],
        why: '正文总经费为 200 万元，预算表各科目相加为 198 万元，相差 2 万元。财政资金两处均为 150 万元，差额出现在自筹资金：正文 50 万元，预算表 48 万元。',
        advice: '请与财务核对自筹资金的实际数额，再在原文中统一。交稿不会自动修改金额。',
        basis: '数字一致性：全文总金额与预算表合计应相等', source: 'local', fix: 'manual',
      },
      {
        id: 'year', rule: 'year', step: 'number', sev: 'critical', title: '申报年度不一致', where: '第 8 页 · 第 2 段', page: 8, compare: true,
        quotes: [
          { label: '第 8 页 · 进度安排', page: 8, text: '本计划按照2026年度项目申报要求编制', hit: '2026年度', k: 'b' },
          { label: '第 1 页 · 封面', page: 1, text: '2027年度贵州省科技支撑计划项目申报书', hit: '2027年度', k: 'a' },
        ],
        why: '封面与页眉的申报年度为 2027 年，第 8 页写作“2026年度项目申报”，可能沿用了上一年度的文本。',
        advice: '如确为笔误，请改为“2027年度”；如是在引用上一年度文件，可标记为已确认。',
        basis: '数字一致性：申报年度应与封面一致', source: 'local', fix: 'manual',
      },
      {
        id: 'unit', rule: 'unitname', step: 'format', sev: 'critical', title: '单位名称不一致', where: '第 1 页 · 第 9 页', page: 9, compare: true,
        quotes: [
          { label: '第 9 页 · 任务分工', page: 9, text: '青岚职业技术学院负责项目总体设计与组织实施', hit: '青岚职业技术学院', k: 'b' },
          { label: '第 1 页 · 封面', page: 1, text: '申报单位：青岚职业技术大学', hit: '青岚职业技术大学', k: 'a' },
        ],
        why: '封面与基本信息表使用“青岚职业技术大学”，第 9 页出现“青岚职业技术学院”。申报单位名称通常需与公章一致。',
        advice: '请以单位公章为准统一全文写法。单位名称涉及申报主体，交稿不会自动替换。',
        basis: '自定义规则：指定单位名称“青岚职业技术大学”', source: 'local', fix: 'manual',
      },
      {
        id: 'review', rule: 'revisions', step: 'review', sev: 'normal', title: '残留修订记录与批注', where: '第 4、6、10 页', page: 4,
        quotes: [
          { label: '第 4 页 · 2 处修订，1 条批注', page: 4, text: '近年来近十年来，受野生资源持续采挖影响……', k: 'a' },
          { label: '第 6 页 · 2 处修订，1 条批注', page: 6, text: '设置三个遮阴梯度（透光率30%、50%、70%）', k: 'b' },
          { label: '第 10 页 · 2 处修订，1 条批注', page: 10, text: '可显著有效缓解野生资源压力', k: 'c' },
        ],
        why: '文档中有 6 条未处理修订和 3 条批注。评审人打开文件时会看到修改痕迹和内部意见。',
        advice: '逐条查看后，接受全部修订并删除批注。原稿中的记录会保留。',
        basis: '文档隐私：正式提交稿不应包含修订与批注', source: 'local', fix: 'preview',
      },
      {
        id: 'blank', rule: 'blank', step: 'blank', sev: 'normal', title: '联系电话尚未填写', where: '第 2 页 · 基本信息表', page: 2,
        quotes: [{ label: '第 2 页 · 项目负责人信息', page: 2, text: '联系电话：（空白）', hit: '（空白）', k: 'a' }],
        why: '基本信息表中“联系电话”单元格为空，同表其他字段均已填写。',
        advice: '请在原文中补充联系电话。如通知允许留空，可标记为已确认。',
        basis: '内容完整性：表格中带标签的空白单元格', source: 'local', fix: 'manual',
      },
      {
        id: 'format', rule: 'size', step: 'format', sev: 'normal', title: '正文字号与模板要求不符', where: '第 5 页 · 第 3–4 段', page: 5,
        quotes: [{ label: '第 5 页 · 研究内容', page: 5, text: '1. 光照与土壤水分对植株生长的影响。以两年生分株苗为材料……', k: 'a' }],
        why: '这两段正文为五号宋体（10.5 磅），全文其余正文与模板均为小四号宋体（12 磅）。',
        advice: '将这两段字号改为小四号，字体与行距保持不变。',
        basis: '版式检查：正文字号应为小四号', source: 'local', fix: 'auto', before: '宋体，五号（10.5 磅）', after: '宋体，小四号（12 磅）',
      },
      {
        id: 'author', rule: 'author', step: 'privacy', sev: 'normal', title: '文档属性保留其他作者姓名', where: '文件属性', page: 0,
        quotes: [{ label: '文件 › 信息 › 属性', page: 0, text: '作者：陈立言　上次修改者：陈立言', hit: '陈立言', k: 'a' }],
        why: '文档属性中的作者与上次修改者不是项目负责人，可能来自早先沿用的文件。提交后接收方可以查看该信息。',
        advice: '清除作者、上次修改者和公司属性。不影响正文内容。',
        basis: '文档隐私：提交稿不应包含无关人员信息', source: 'local', fix: 'auto', before: '作者：陈立言', after: '作者：（已清除）',
      },
      {
        id: 'holder', rule: 'placeholder', step: 'blank', sev: 'normal', title: '占位符残留 3 处', where: '第 6、10、14 页', page: 6,
        quotes: [
          { label: '第 6 页 · 关键参数表', page: 6, text: '采收期：待补充', hit: '待补充', k: 'a' },
          { label: '第 10 页 · 预期效益', page: 10, text: '带动种植户年均增收XX万元', hit: 'XX万元', k: 'b' },
          { label: '第 14 页 · 附件清单', page: 14, text: '合作协议编号：请填写', hit: '请填写', k: 'c' },
        ],
        why: '正文仍有“待补充”“XX万元”“请填写”等起草阶段的占位文字。',
        advice: '请逐处补充实际内容。涉及金额与事实，需要您本人填写。',
        basis: '内容完整性：占位符词表', source: 'local', fix: 'manual',
      },
      {
        id: 'refno', rule: 'refno', step: 'number', sev: 'advice', title: '参考文献编号不连续', where: '第 13 页 · 参考文献', page: 13,
        quotes: [{ label: '第 13 页 · 参考文献', page: 13, text: '[3] CHEN J J, XU Y Q… → [5] YANG L L, ZHANG F…', hit: '[5]', k: 'a' }],
        why: '编号从 [3] 直接跳到 [5]，缺少 [4]。可能删除文献后没有重新编号，也可能漏列了一条文献。',
        advice: '请核对正文引用，确认是漏列文献还是仅需重新编号。',
        basis: '学术规范：参考文献编号应连续', source: 'local', fix: 'manual',
      },
      {
        id: 'thead', rule: 'tablehead', step: 'table', sev: 'advice', title: '跨页表格未重复标题行', where: '第 7–8 页 · 表 2', page: 8,
        quotes: [{ label: '第 8 页 · 表 2 续页', page: 8, text: '续页首行直接为第 7 项指标，没有“序号、考核指标……”标题行', k: 'a' }],
        why: '表 2 从第 7 页延续到第 8 页，续页没有列标题，评审人需要翻回前一页对照。',
        advice: '为表 2 开启“在各页顶端以标题行形式重复出现”。',
        basis: '版式检查：跨页表格应重复标题行', source: 'local', fix: 'auto', before: '续页无标题行', after: '续页重复标题行',
      },
      {
        id: 'latin', rule: 'latin', step: 'format', sev: 'advice', title: '拉丁学名未使用斜体', where: '第 4 页 · 第 1 段', page: 4,
        quotes: [{ label: '第 4 页 · 立项依据', page: 4, text: '箭叶淫羊藿Epimedium sagittatum (Sieb. et Zucc.) Maxim.', hit: 'Epimedium sagittatum', k: 'a' }],
        why: '物种学名的属名与种加词应使用斜体，定名人保持正体。此处全部为正体。',
        advice: '将“Epimedium sagittatum”设为斜体，定名人不变。',
        basis: '学术规范：双名法学名书写格式', source: 'local', fix: 'auto', before: 'Epimedium sagittatum（正体）', after: 'Epimedium sagittatum（斜体）',
      },
      {
        id: 'dup', rule: 'dup', step: 'ai', sev: 'advice', title: '同一段落内容重复', where: '第 11 页 · 劳务费', page: 11, compare: true,
        quotes: [
          { label: '第 11 页 · 劳务费，第 1 句', page: 11, text: '劳务费用于支付参与项目研究的研究生和临时聘用人员的劳务性支出。', k: 'a' },
          { label: '第 11 页 · 劳务费，第 3 句', page: 11, text: '劳务费主要用于支付参与本项目研究的研究生、临时聘用人员的劳务支出。', k: 'b' },
        ],
        why: '两句话语义接近，可能是编辑时重复粘贴。这是本地 AI 的辅助判断，请对照原文确认。',
        advice: '如确认重复，可删除第 3 句，保留第 1 句。',
        basis: '内容完整性：段内语义重复，依据为上方两处原文', source: 'local-ai', fix: 'preview',
      },
    ],
  },
  notice: {
    id: 'notice', kind: 'Word 文档', pages: 2, scheme: 'school',
    toc: [{ t: '一、考核范围', p: 1 }, { t: '二、时间安排', p: 1 }, { t: '三、材料报送', p: 2 }],
    issues: [
      {
        id: 'n-attach', rule: 'blank', step: 'blank', sev: 'critical', title: '正文引用的附件未列出', where: '第 2 页 · 材料报送', page: 2, compare: true,
        quotes: [
          { label: '第 2 页 · 第 1 段', page: 2, text: '请各部门填写《考核结果汇总表》（附件3）', hit: '附件3', k: 'a' },
          { label: '第 2 页 · 附件列表', page: 2, text: '附件：1. 考核登记表　2. 考核工作日程', k: 'b' },
        ],
        why: '正文提到附件 3，文末附件列表只有附件 1 和附件 2。', advice: '请补充附件 3，或更正正文中的附件编号。',
        basis: '内容完整性：引用的附件应在列表中出现', source: 'local', fix: 'manual',
      },
      {
        id: 'n-date', rule: 'dateorder', step: 'number', sev: 'normal', title: '日期先后顺序存疑', where: '第 1 页 · 时间安排', page: 1, compare: true,
        quotes: [
          { label: '第 1 页 · 第（二）项', page: 1, text: '2027年1月8日前完成部门评议', hit: '2027年1月8日', k: 'a' },
          { label: '第 1 页 · 第（三）项', page: 1, text: '2027年1月5日至1月9日公示考核结果', hit: '2027年1月5日', k: 'b' },
        ],
        why: '公示开始日期（1 月 5 日）早于评议完成日期（1 月 8 日）。', advice: '请核对两个日期。日期需要您确认，交稿不会自动修改。',
        basis: '数字一致性：流程日期应依次递增', source: 'local', fix: 'manual',
      },
      {
        id: 'n-line', rule: 'line', step: 'format', sev: 'advice', title: '段落行距不一致', where: '第 1 页 · 考核范围', page: 1,
        quotes: [{ label: '第 1 页 · 考核范围', page: 1, text: '全校在编在岗教职工及人事代理人员均应参加年度考核。', k: 'a' }],
        why: '该段为单倍行距，其余正文为 1.5 倍行距。', advice: '将该段行距改为 1.5 倍。',
        basis: '版式检查：正文行距应为 1.5 倍', source: 'local', fix: 'auto', before: '单倍行距', after: '1.5 倍行距',
      },
    ],
  },
  expense: {
    id: 'expense', kind: 'Excel 工作簿', pages: 1, scheme: 'finance',
    toc: [{ t: '工作表：报销明细', p: 1 }],
    issues: [
      {
        id: 'e-cap', rule: 'capital', step: 'table', sev: 'critical', title: '大小写金额不一致', where: '报销明细 · F9、B10', page: 1, compare: true,
        quotes: [
          { label: '单元格 F9 · 合计（小写）', page: 1, text: '3,486.00', hit: '3,486.00', k: 'a' },
          { label: '单元格 B10 · 合计（大写）', page: 1, text: '叁仟肆佰陆拾捌元整', hit: '肆佰陆拾捌', k: 'b' },
        ],
        why: '各行相加为 3,486.00 元，与小写合计一致；大写金额读作 3,468 元，疑似“捌拾陆”误写为“陆拾捌”。', advice: '请核对票据后更正大写金额。交稿不会自动修改金额。',
        basis: '数字一致性：大写金额应与小写金额一致', source: 'local', fix: 'manual',
      },
      {
        id: 'e-hide', rule: 'hiddensheet', step: 'privacy', sev: 'normal', title: '存在隐藏工作表', where: '工作簿结构', page: 1,
        quotes: [{ label: '工作表标签', page: 1, text: '已隐藏：草稿', hit: '草稿', k: 'a' }],
        why: '工作簿含有隐藏工作表“草稿”，接收方可以取消隐藏并查看内容。', advice: '请确认是否需要保留。如不需要，请在 Excel 中删除后重新检查。',
        basis: '文档隐私：提交稿不应包含隐藏工作表', source: 'local', fix: 'manual',
      },
      {
        id: 'e-date', rule: 'unit', step: 'format', sev: 'advice', title: '日期格式不统一', where: '报销明细 · A6', page: 1,
        quotes: [{ label: '单元格 A6', page: 1, text: '12/9/2026', k: 'a' }],
        why: '同列其余日期为“2026-12-09”格式，此单元格为“12/9/2026”。', advice: '将显示格式统一为“2026-12-09”。只改变显示格式，不改变日期值。',
        basis: '学术规范：数字与日期格式统一', source: 'local', fix: 'auto', before: '12/9/2026', after: '2026-12-09',
      },
    ],
  },
  minutes: { id: 'minutes', kind: 'Word 文档', pages: 1, scheme: 'general', toc: [{ t: '会议纪要', p: 1 }], issues: [] },
}
export const issueOf = (doc: DocId, id: string) => DOCS[doc].issues.find((i) => i.id === id)!
