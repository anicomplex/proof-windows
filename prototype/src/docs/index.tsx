import type { DocId } from '../lib/types'
import { GrantPage } from './GrantDoc'
import { M, MB, Paper, useFixed } from './Paper'

function Notice({ n }: { n: number }) {
  const lh = useFixed('n-line') ? 1.5 : 1.1
  return (
    <Paper n={n} total={2} head="关于开展2026年度教职工考核工作的通知">
      {n === 1 ? (
        <>
          <h1 style={{ fontSize: 25, textAlign: 'center', lineHeight: 1.5, margin: '26px 0 34px' }}>关于开展2026年度<br />教职工考核工作的通知</h1>
          <p className="n">各部门、各教学单位：</p>
          <p>为做好本年度教职工考核工作，客观评价教职工履职情况，根据学校有关规定，现将有关事项通知如下。</p>
          <h3>一、考核范围</h3>
          <MB i="n-line" k="a"><p style={{ lineHeight: lh }}>全校在编在岗教职工及人事代理人员均应参加年度考核。本年度新进人员按实际在岗时间参加考核，只写评语，不定等次。因病、因事累计请假超过半年的人员，不参加本年度考核。</p></MB>
          <h3>二、时间安排</h3>
          <p>（一）2026年12月31日前，教职工完成个人总结，填写考核登记表。</p>
          <p>（二）<M i="n-date" k="a">2027年1月8日</M>前，各部门完成民主测评与部门评议，提出考核等次建议。</p>
          <p>（三）<M i="n-date" k="b">2027年1月5日</M>至1月9日，公示考核结果。</p>
          <p>（四）2027年1月15日前，人事部门汇总归档。</p>
          <h3>三、考核内容</h3>
          <p>考核内容包括德、能、勤、绩、廉五个方面，重点考核履行岗位职责的实际表现。教学人员侧重教学质量与教研成果，管理人员侧重服务质量与工作效率，工勤人员侧重岗位任务完成情况。</p>
          <h3>四、等次与比例</h3>
          <p>考核结果分为优秀、合格、基本合格和不合格四个等次。优秀等次人数按学校规定比例控制，由各部门在限额内推荐，学校考核工作小组审定。</p>
        </>
      ) : (
        <>
          <h3>五、材料报送</h3>
          <p>请各部门填写《考核结果汇总表》（<M i="n-attach" k="a">附件3</M>），由部门负责人签字并加盖公章后，将纸质版一式两份报送人事部门，电子版发送至指定邮箱。</p>
          <h3>六、工作要求</h3>
          <p>各部门要高度重视，严格程序，坚持客观公正。考核过程中如有异议，教职工可以在公示期内向人事部门提出书面意见，人事部门应在五个工作日内答复。</p>
          <div style={{ marginTop: 34 }}><MB i="n-attach" k="b"><p>附件：1. 考核登记表</p><p style={{ paddingLeft: 48 }}>2. 考核工作日程</p></MB></div>
          <p className="n" style={{ textAlign: 'right', marginTop: 60 }}>人事处</p>
          <p className="n" style={{ textAlign: 'right' }}>2026年12月22日</p>
        </>
      )}
    </Paper>
  )
}
const E = [
  ['2026-12-07', '高铁二等座', '昆明—成都（往返）', '2', '536.50', '1,073.00'],
  ['2026-12-07', '住宿费', '3 晚', '3', '420.00', '1,260.00'],
  ['2026-12-08', '会议注册费', '1 人', '1', '600.00', '600.00'],
  ['12/9/2026', '市内交通', '出租车、地铁', '1', '153.00', '153.00'],
  ['2026-12-10', '伙食补助', '4 天', '4', '100.00', '400.00'],
]
function Expense() {
  const fixed = useFixed('e-date')
  const g = { background: 'rgb(0 0 0 / .05)', color: '#666', textAlign: 'center', fontSize: 12, padding: '4px 6px' } as const
  return (
    <Paper n={1} total={1} land style={{ fontFamily: "'Noto Sans SC','Microsoft YaHei',sans-serif", fontSize: 14 }}>
      <table>
        <colgroup><col width="40" /><col width="130" /><col width="160" /><col /><col width="80" /><col width="120" /><col width="140" /></colgroup>
        <tbody>
          <tr>{['', 'A', 'B', 'C', 'D', 'E', 'F'].map((c) => <td key={c} style={g}>{c}</td>)}</tr>
          <tr><td style={g}>1</td><td colSpan={6} className="c" style={{ fontWeight: 600, fontSize: 18, padding: 12 }}>差旅费报销明细</td></tr>
          <tr><td style={g}>2</td>{['日期', '项目', '说明', '数量', '单价（元）', '金额（元）'].map((c) => <th key={c}>{c}</th>)}</tr>
          {E.map((r, i) => (
            <tr key={i}><td style={g}>{i + 3}</td><td>{i === 3 ? <M i="e-date" k="a">{fixed ? '2026-12-09' : r[0]}</M> : r[0]}</td><td>{r[1]}</td><td>{r[2]}</td><td className="r">{r[3]}</td><td className="r">{r[4]}</td><td className="r">{r[5]}</td></tr>
          ))}
          <tr><td style={g}>8</td>{Array.from({ length: 6 }, (_, i) => <td key={i}>&nbsp;</td>)}</tr>
          <tr><td style={g}>9</td><td colSpan={5} className="r">合计（小写）</td><td className="r"><M i="e-cap" k="a">3,486.00</M></td></tr>
          <tr><td style={g}>10</td><td>合计（大写）</td><td colSpan={5}><M i="e-cap" k="b">叁仟肆佰陆拾捌元整</M></td></tr>
          <tr><td style={g}>11</td><td>附单据</td><td colSpan={5}>6 张</td></tr>
        </tbody>
      </table>
      <div style={{ position: 'absolute', left: 84, bottom: 60, display: 'flex', gap: 2, fontSize: 13 }}>
        <span style={{ border: '1px solid #999', borderTop: '2px solid #1d7044', padding: '5px 16px', background: '#fff' }}>报销明细</span>
        <span style={{ border: '1px solid #bbb', padding: '5px 16px', color: '#666' }}>明细-旧</span>
        <M i="e-hide" k="a"><span style={{ display: 'inline-block', border: '1px dashed #999', padding: '5px 16px', color: '#666' }}>草稿（已隐藏）</span></M>
      </div>
    </Paper>
  )
}
function Minutes() {
  return (
    <Paper n={1} total={1} head="教研室会议纪要">
      <h1 style={{ fontSize: 25, textAlign: 'center', margin: '26px 0 30px' }}>教研室会议纪要</h1>
      <table><tbody>
        <tr><th style={{ width: 90 }}>时间</th><td>2026年12月15日 14:30</td><th style={{ width: 90 }}>地点</th><td>综合楼 305 会议室</td></tr>
        <tr><th>主持</th><td>教研室主任</td><th>记录</th><td>教学秘书</td></tr>
      </tbody></table>
      <h3>一、期末教学安排</h3>
      <p>会议确定，本学期期末考试安排在2027年1月11日至1月15日。各课程负责人于2026年12月28日前提交试卷与评分标准，由教研室统一审核。</p>
      <h3>二、教学资料归档</h3>
      <p>教案、作业样本和课程总结于2027年1月20日前归档。归档材料由教学秘书检查，缺项的及时补齐。</p>
      <h3>三、下学期课程准备</h3>
      <p>会议讨论了下学期课程分工。新开课程须在开学前完成教学大纲和前四周教案，并安排一次集体备课。</p>
      <h3>四、其他事项</h3>
      <p>请各位教师在放假前检查实验室水电与门窗，做好安全登记。</p>
    </Paper>
  )
}
/** 文档页面的唯一入口：缩略图、预览、对比视图均由此渲染 */
export function DocPage({ doc, n }: { doc: DocId; n: number }) {
  if (doc === 'grant') return <GrantPage n={n} />
  if (doc === 'notice') return <Notice n={n} />
  if (doc === 'expense') return <Expense />
  return <Minutes />
}
export const pageW = (doc: DocId) => (doc === 'expense' ? 1123 : 794)
export const pageH = (doc: DocId) => (doc === 'expense' ? 794 : 1123)
