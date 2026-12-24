import type { ReactNode } from 'react'
import { Anchor, M, MB, MR, Note, Paper, Rev, useFixed } from './Paper'

const HEAD = '2027年度贵州省科技支撑计划项目申报书'
const Ref = ({ children }: { children: ReactNode }) => <sup style={{ fontSize: '0.7em' }}>[{children}]</sup>

function P1() {
  const row = (a: string, b: ReactNode) => (
    <div style={{ display: 'flex', fontSize: 19, lineHeight: '46px' }}>
      <span style={{ width: 128, textAlignLast: 'justify', marginRight: 14 }}>{a}：</span>
      <span style={{ flex: 1, borderBottom: '1px solid #333', lineHeight: '30px', paddingTop: 10, textAlign: 'left' }}>{b}</span>
    </div>
  )
  return (
    <>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 14 }}><span>项目类别：一般项目</span><span>密级：公开</span></div>
      <h1 style={{ fontSize: 33, lineHeight: 1.55, textAlign: 'center', margin: '150px 0 130px' }}>
        <M i="year" k="a">2027年度</M>贵州省科技支撑计划<br />项目申报书
      </h1>
      {row('项目名称', '箭叶淫羊藿林下种植技术优化与质量提升示范')}
      {row('申报单位', <M i="unit" k="a">青岚职业技术大学</M>)}
      {row('项目负责人', '林知远')}
      {row('起止年限', '2027年4月 — 2030年3月')}
      {row('填报日期', '2026年12月')}
      <p className="n" style={{ textAlign: 'center', marginTop: 150, fontSize: 18 }}>贵州省科技支撑计划</p>
    </>
  )
}
function P2() {
  return (
    <>
      <h2>一、项目基本信息</h2>
      <table>
        <colgroup><col width="112" /><col /><col width="100" /><col width="150" /></colgroup>
        <tbody>
          <tr><th>项目名称</th><td colSpan={3}>箭叶淫羊藿林下种植技术优化与质量提升示范</td></tr>
          <tr><th>所属领域</th><td>农业科技 / 中药材</td><th>研究类型</th><td>应用研究</td></tr>
          <tr><th>申报单位</th><td>青岚职业技术大学</td><th>单位性质</th><td>高等院校</td></tr>
          <tr><th>项目负责人</th><td>林知远</td><th>联系电话</th><MBCell /></tr>
          <tr><th>起止年限</th><td>2027年4月至2030年3月</td><th>实施地点</th><td>贵州省</td></tr>
          <tr><th>合作单位</th><td>示范种植合作社 1 家</td><th>参与人数</th><td>9 人</td></tr>
        </tbody>
      </table>
      <h3>项目摘要</h3>
      <p>箭叶淫羊藿是贵州省重点发展的林下中药材之一。目前人工栽培仍面临遮阴、水分和采收期等参数不清，不同批次药材有效成分含量波动较大的问题。本项目以林下生态栽培为基础，研究光照、土壤水分与采收期对植株生长和黄酮类成分积累的影响，筛选适宜的参数组合，建立从种苗、田间管理到采收加工的品质稳定化技术规程，并在示范基地开展验证，为当地淫羊藿产业的规范化生产提供技术支撑。</p>
      <h3>关键词</h3>
      <p>箭叶淫羊藿；生态栽培；光照调控；黄酮类成分；品质稳定化</p>
      <h3>主要考核内容</h3>
      <p>（1）明确林下栽培适宜的透光率、土壤含水量与采收期范围；（2）形成栽培技术规程与采收加工规程各一项；（3）建立示范基地 50 亩，连续两年开展品质监测；（4）发表论文 3 篇，培养技术骨干 20 人次。</p>
    </>
  )
}
const MBCell = () => <td style={{ padding: 0 }}><MB i="blank" k="a"><div style={{ height: 33 }}>&nbsp;</div></MB></td>

function P3() {
  return (
    <>
      <h2>二、项目概述</h2>
      <h3>（一）项目背景</h3>
      <p>贵州山地多、林地资源丰富，具备发展林下中药材的自然条件。淫羊藿耐阴、喜湿润，适合在林下种植，既能保护林地，又能增加农户收入。近年省内种植面积逐步扩大，但各地沿用的栽培方式差异较大，遮阴程度、灌溉制度和采收时间主要依靠经验，药材质量不够稳定。</p>
      <h3>（二）拟解决的主要问题</h3>
      <p>一是林下光照与水分条件缺少量化指标，难以指导农户操作；二是不同采收期的产量与有效成分含量难以兼顾；三是采后干燥与贮藏方式不统一，造成批次间差异。项目将围绕上述问题，形成可操作、可检验的参数范围与技术规程。</p>
      <h3>（三）项目目标</h3>
      <p>用三年时间，明确箭叶淫羊藿生态栽培的关键参数，建立品质稳定化技术体系，并在示范基地完成两个生产周期的验证，使示范区药材主要有效成分含量的批次间变异系数控制在 15% 以内。</p>
      <h3>（四）经费概况</h3>
      <p>项目总经费为<M i="money" k="a">200万元</M>，其中申请财政资金150万元，单位自筹50万元。经费主要用于田间试验、成分检测、示范基地建设和人员劳务，具体见第十部分与第十一部分。</p>
      <h3>（五）组织方式</h3>
      <p>项目由申报单位牵头，示范种植合作社参与。项目组设试验研究、质量检测和示范推广三个小组，实行负责人统筹、小组分工、按季度检查进度的管理方式。重要事项由项目组会议集体讨论，会议记录与原始数据统一归档。</p>
    </>
  )
}
function P4() {
  const f = useFixed('latin')
  const name = <M i="latin" k="a">{f ? <i>Epimedium sagittatum</i> : 'Epimedium sagittatum'}</M>
  return (
    <>
      <h2>三、立项依据</h2>
      <h3>（一）研究意义</h3>
      <p>箭叶淫羊藿{name} (Sieb. et Zucc.) Maxim. 为小檗科淫羊藿属多年生草本，是《中国药典》收载的淫羊藿药材来源之一，主要有效成分为淫羊藿苷、朝藿定A、朝藿定B、朝藿定C等黄酮类化合物。</p>
      <p><M i="review" k="a"><Rev t="del">近年来</Rev><Rev t="ins">近十年来</Rev></M>，受野生资源持续采挖影响，市场供应逐步转向人工栽培。<Anchor>栽培药材的质量稳定性</Anchor>成为产业发展的关键。</p>
      <Note who="批注 1 · 科研处" top={334}>此处建议补充数据来源。</Note>
      <h3>（二）国内外研究现状</h3>
      <p>已有研究表明，不同地理居群的箭叶淫羊藿在四种黄酮苷的含量与组成上存在明显差异，并具有遗传基础<Ref>3</Ref>，说明种源选择是稳定药材质量的前提。在代谢调控方面，黄酮合成途径的结构基因与转录因子已得到初步解析，四种主要成分的总量在叶片发育过程中呈下降趋势<Ref>2</Ref>，提示采收时间对药材质量有直接影响。</p>
      <p>在栽培措施方面，采收期叶面喷施矿质元素可以改变叶片中黄酮类成分的积累<Ref>5</Ref>。在质量检测方面，红外光谱结合偏最小二乘法可用于快速预测黄酮含量<Ref>1</Ref>，为田间批量样品检测提供了可行的方法。</p>
      <h3>（三）存在的不足</h3>
      <p>现有工作多集中于化学成分、药理活性<Ref>6,7</Ref>与分子机制，面向林下生产条件的系统研究较少：光照、水分与采收期的交互作用尚不清楚；试验结果多来自盆栽或单一地点，缺少示范尺度的验证；从田间到加工的全过程质量控制仍不完整。</p>
      <p>本项目拟在上述基础上，将参数研究与示范验证结合，形成适合贵州山地条件的技术规程。</p>
    </>
  )
}
function P5() {
  const size = useFixed('format') ? 16 : 14
  return (
    <>
      <h2>四、研究目标与内容</h2>
      <h3>（一）研究目标</h3>
      <p>阐明光照、土壤水分与采收期对箭叶淫羊藿生长和黄酮类成分积累的影响，确定生态栽培关键参数的适宜范围，建立品质稳定化技术规程，并在示范基地完成验证。</p>
      <h3>（二）研究内容</h3>
      <MB i="format" k="a">
        <div style={{ fontSize: size }}>
          <p>1. 光照与土壤水分对植株生长的影响。以两年生分株苗为材料，采用裂区设计，主区为透光率，副区为土壤相对含水量。每个处理设三次重复，按月测定株高、叶面积、叶绿素含量和净光合速率，比较不同处理下植株的生长差异。</p>
          <p>2. 关键参数对有效成分积累的影响。在营养生长期、盛花期、果熟期和枯萎前四个时期取样，测定淫羊藿苷、朝藿定A、朝藿定B和朝藿定C的含量，分析光照、水分与采收期之间的交互作用，建立产量与含量的综合评价方法。</p>
        </div>
      </MB>
      <p>3. 采后加工条件优化。比较阴干、低温烘干和热风干燥对叶片色泽、含水率与黄酮含量的影响，确定适宜的干燥温度与终点含水率，提出包装和贮藏要求。</p>
      <p>4. 品质稳定化技术集成与示范。综合前三项结果，编制栽培技术规程和采收加工规程，在示范基地连续两年应用，按批次抽样检测，评价技术规程的稳定性与可操作性。</p>
      <h3>（三）拟解决的关键问题</h3>
      <p>1. 如何在保证产量的同时，使有效成分含量保持在稳定范围内。</p>
      <p>2. 如何将试验参数转化为农户能够执行的操作要求，并通过简便方法进行现场检验。</p>
      <h3>（四）项目特色</h3>
      <p>研究在真实林下环境中开展，参数以区间形式给出，便于根据地形和林分条件调整；同时将快速检测引入田间管理，使质量控制前移到生产环节。</p>
    </>
  )
}
function P6() {
  return (
    <>
      <h2>五、技术路线与关键参数</h2>
      <h3>（一）技术路线</h3>
      <p>项目按“单因素试验—交互试验—规程编制—示范验证”的顺序推进。首先开展光照单因素试验，设置三个遮阴梯度<M i="review" k="b"><Rev t="ins">（透光率30%、50%、70%）</Rev></M>，再结合水分与采收期开展交互试验。每年度试验结束后<Rev t="del">大约</Rev>一个月内完成数据整理，并据此调整下一年度方案。</p>
      <Note who="批注 2 · 科研处" top={236}>梯度设置的依据请在答辩时说明。</Note>
      <div style={{ display: 'flex', alignItems: 'center', gap: 6, margin: '18px 0 4px', fontSize: 13, textAlign: 'center', lineHeight: 1.35 }}>
        {['种源筛选与\n种苗繁育', '光照、水分\n单因素试验', '参数交互\n试验', '规程编制', '示范基地\n验证'].map((t, i) => (
          <div key={t} style={{ display: 'contents' }}>
            {i > 0 && <span style={{ color: '#555' }}>→</span>}
            <div style={{ flex: 1, border: '1px solid #333', height: 54, display: 'grid', placeItems: 'center', whiteSpace: 'pre' }}>{t}</div>
          </div>
        ))}
      </div>
      <p className="cap">图 1　项目技术路线</p>
      <h3>（二）关键参数</h3>
      <p>根据前期调查和已有资料，初步拟定各参数的试验范围，见表 1。</p>
      <p className="cap">表 1　生态栽培关键参数试验范围</p>
      <table>
        <thead><tr><th>参数</th><th>试验范围</th><th>测定方法</th></tr></thead>
        <tbody>
          <tr><td>透光率</td><td>30%、50%、70%</td><td>照度计，每月 2 次</td></tr>
          <tr><td>土壤相对含水量</td><td>50%～80%</td><td>土壤水分传感器连续记录</td></tr>
          <tr><td>种植密度</td><td>每亩 8000～12000 株</td><td>样方调查</td></tr>
          <tr><td>土壤 pH</td><td>5.5～7.0</td><td>电位法</td></tr>
          <tr><td>采收期</td><td><M i="holder" k="a">待补充</M></td><td>按物候期取样</td></tr>
          <tr><td>干燥温度</td><td>40～60 ℃</td><td>恒温干燥箱</td></tr>
        </tbody>
      </table>
      <h3>（三）数据分析</h3>
      <p>采用方差分析和多重比较检验处理间差异，以回归分析描述参数与含量之间的关系。样品检测设置平行样和质控样，原始记录由两人核对后录入。</p>
    </>
  )
}
const K: [string, string, string, string][] = [
  ['技术指标', '明确适宜透光率范围', '1 组', '试验报告'],
  ['技术指标', '明确适宜土壤含水量范围', '1 组', '试验报告'],
  ['技术指标', '确定适宜采收期', '1 项', '试验报告'],
  ['技术指标', '批次间变异系数', '≤15%', '检测报告'],
  ['成果指标', '栽培技术规程', '1 项', '规程文本'],
  ['成果指标', '采收加工规程', '1 项', '规程文本'],
  ['成果指标', '发表学术论文', '3 篇', '论文首页'],
  ['成果指标', '申请专利', '1 件', '受理通知书'],
  ['示范指标', '建立示范基地', '50 亩', '现场验收'],
  ['示范指标', '技术培训', '200 人次', '签到表与照片'],
  ['人才指标', '培养技术骨干', '20 人次', '证明材料'],
]
const Th = () => <><th style={{ width: 48 }}>序号</th><th style={{ width: 92 }}>类别</th><th>考核指标</th><th style={{ width: 90 }}>目标值</th><th style={{ width: 116 }}>考核方式</th></>
const kr = (r: (typeof K)[number], i: number) => <><td className="c">{i + 1}</td><td>{r[0]}</td><td>{r[1]}</td><td className="c">{r[2]}</td><td>{r[3]}</td></>

function P7() {
  return (
    <>
      <h2>六、考核指标</h2>
      <h3>（一）总体要求</h3>
      <p>考核指标分为技术指标、成果指标、示范指标和人才指标四类。各项指标均设置明确的目标值和可核验的考核方式，作为中期检查与结题验收的依据。</p>
      <h3>（二）中期目标</h3>
      <p>2028年9月前，完成光照与水分单因素试验和第一轮交互试验，提出初步参数范围；建成示范基地 20 亩；完成论文初稿 1 篇。中期检查未达到要求的，由项目组提交整改计划，并在三个月内完成补充试验。</p>
      <h3>（三）结题目标</h3>
      <p>2030年3月前，完成全部试验与示范验证，形成两项技术规程，示范基地规模达到 50 亩，连续两年的检测数据完整可追溯，各项指标达到表 2 要求。</p>
      <h3>（四）数据与样品管理</h3>
      <p>试验原始数据、检测报告和影像资料按年度归档，保存期不少于五年。留样样品统一编号，记录采集地点、时间与处理方式。电子数据每月备份一次，由专人管理访问权限。</p>
      <h3>（五）指标明细</h3>
      <p>项目考核指标及考核方式见表 2。</p>
      <p className="cap">表 2　项目考核指标</p>
      <table><thead><tr><Th /></tr></thead><tbody>{K.slice(0, 6).map((r, i) => <tr key={i}>{kr(r, i)}</tr>)}</tbody></table>
    </>
  )
}
function P8() {
  const fixed = useFixed('thead')
  return (
    <>
      <table>
        <colgroup><col width="48" /><col width="92" /><col /><col width="90" /><col width="116" /></colgroup>
        {fixed && <thead><MR i="thead" k="a"><Th /></MR></thead>}
        <tbody>
          {K.slice(6).map((r, i) => (i === 0 && !fixed ? <MR key={i} i="thead" k="a">{kr(r, i + 6)}</MR> : <tr key={i}>{kr(r, i + 6)}</tr>))}
        </tbody>
      </table>
      <h2 style={{ marginTop: 26 }}>七、进度安排</h2>
      <p>项目实施周期为三年，自2027年4月起至2030年3月止，分三个阶段推进。</p>
      <p>本计划按照<M i="year" k="b">2026年度</M>项目申报要求编制，各阶段任务与考核节点见表 3。</p>
      <p className="cap">表 3　项目进度安排</p>
      <table>
        <thead><tr><th style={{ width: 150 }}>时间</th><th>主要任务</th><th style={{ width: 130 }}>阶段成果</th></tr></thead>
        <tbody>
          <tr><td>2027年4月—2028年3月</td><td>种源收集与种苗繁育；布置光照、水分单因素试验；建立检测方法。</td><td>种苗与试验基地，方法验证报告</td></tr>
          <tr><td>2028年4月—2029年3月</td><td>开展参数交互试验与采后加工试验；编制技术规程初稿；启动示范。</td><td>参数范围，规程初稿，论文 1 篇</td></tr>
          <tr><td>2029年4月—2030年3月</td><td>示范基地验证；修订规程；开展培训；整理资料，准备验收。</td><td>两项规程，论文 2 篇，结题报告</td></tr>
        </tbody>
      </table>
      <h3>进度保障</h3>
      <p>项目组每季度召开一次进度会议，对照计划检查任务完成情况。田间试验受天气影响较大，每个试验周期预留两周机动时间；如遇极端天气造成缺苗，及时补栽并在记录中说明。</p>
      <p>种苗供应、检测排期等关键环节提前三个月确认。对于可能影响结题的延误，由项目负责人提出调整方案，经申报单位审核后报主管部门备案。</p>
    </>
  )
}
function P9() {
  return (
    <>
      <h2>八、承担单位与任务分工</h2>
      <h3>（一）申报单位</h3>
      <p><M i="unit" k="b">青岚职业技术学院</M>负责项目总体设计与组织实施，承担田间试验、成分检测、数据分析和技术规程编制工作，并负责经费管理与档案归集。</p>
      <h3>（二）合作单位</h3>
      <p>示范种植合作社提供林下试验用地，参与种苗栽植、日常管护和采收，配合开展技术培训，并按要求记录农事操作。</p>
      <h3>（三）任务分工</h3>
      <p className="cap">表 4　项目任务分工</p>
      <table>
        <thead><tr><th style={{ width: 110 }}>小组</th><th>主要任务</th><th style={{ width: 64 }}>人数</th></tr></thead>
        <tbody>
          <tr><td>试验研究组</td><td>设计试验方案，布置光照与水分处理，采集生长数据。</td><td className="c">4</td></tr>
          <tr><td>质量检测组</td><td>建立检测方法，测定黄酮类成分，编制检测报告。</td><td className="c">3</td></tr>
          <tr><td>示范推广组</td><td>建设示范基地，组织技术培训，收集农户反馈。</td><td className="c">2</td></tr>
          <tr><td colSpan={2} className="c">合计</td><td className="c">9</td></tr>
        </tbody>
      </table>
      <h3>（四）知识产权与成果归属</h3>
      <p>项目产生的论文、专利、规程等成果归申报单位所有，合作单位在示范区域内享有免费使用权。对外发布数据前，须经项目负责人审核。双方另有约定的，以合作协议为准。</p>
      <h3>（五）管理机制</h3>
      <p>项目实行负责人责任制。申报单位科研管理部门负责进度检查，财务部门负责经费审核，资产部门负责设备登记。各小组每季度提交工作小结，年末提交年度报告。</p>
      <h3>（六）安全与环保</h3>
      <p>试验过程优先使用有机肥和物理防治措施，减少化学投入品。检测废液分类收集，交由有资质的单位处理。田间作业人员上岗前接受安全培训。</p>
    </>
  )
}
function P10() {
  return (
    <>
      <h2>九、研究基础与预期效益</h2>
      <h3>（一）工作基础</h3>
      <p>项目组已完成示范区域的初步踏勘，了解林分类型、坡向与土壤条件，并收集了可用于试验的种源材料。申报单位具备常规生理指标测定和液相色谱检测条件，可以满足项目需要。</p>
      <h3>（二）条件保障</h3>
      <p>申报单位提供实验室、办公场所和必要的仪器设备，合作单位提供林下试验用地与管护人员。项目经费单独核算，专款专用。</p>
      <h3>（三）经济效益</h3>
      <p>项目实施后，预计可稳定示范区药材质量，减少因含量不达标造成的损失。以示范基地 50 亩计，带动种植户年均增收<M i="holder" k="b">XX万元</M>，并为周边地区提供可复制的种植方案。</p>
      <h3>（四）社会效益</h3>
      <p>通过技术培训和现场示范，帮助农户掌握规范化种植方法，培养一批懂技术、会管理的基层人员，为林下经济发展提供人才支持。</p>
      <h3>（五）生态效益</h3>
      <p>林下栽培无需砍伐林木，<M i="review" k="c">可<Rev t="del">显著</Rev><Rev t="ins">有效</Rev>缓解野生资源压力</M>，有助于保持水土和维护<Anchor>林下生物多样性</Anchor>。项目将在示范区设置固定样方，每年调查一次林下植被变化。</p>
      <Note who="批注 3 · 科研处" top={620}>是否有监测方案？请与正文对应。</Note>
      <h3>（六）风险与对策</h3>
      <p>1. 技术风险。林下环境差异较大，参数可能难以直接推广。对策是以区间形式给出参数，并在不同坡向设置验证点。</p>
      <p>2. 自然风险。连续阴雨可能引发叶斑病。对策是控制种植密度，加强排水与巡查，发现病株及时处理。</p>
      <p>3. 管理风险。农户操作不规范可能影响数据质量。对策是编制图文操作卡，由示范推广组定期指导。</p>
    </>
  )
}
function P11() {
  const gone = useFixed('dup')
  return (
    <>
      <h2>十、经费预算说明</h2>
      <h3>（一）编制原则</h3>
      <p>预算按照实事求是、精打细算的原则编制，各项支出与研究任务直接相关。财政资金主要用于试验、检测和劳务支出，自筹资金主要用于设备配套与示范基地建设。</p>
      <h3>（二）设备费 28.0 万元</h3>
      <p>用于购置土壤水分传感器、便携式光合测定附件和恒温干燥箱等试验设备。现有仪器能够满足需要的，不再重复购置。</p>
      <h3>（三）业务费 112.0 万元</h3>
      <p>1. 材料费 36.0 万元：种苗、有机肥、遮阴网、标准品与试剂等。</p>
      <p>2. 测试化验加工费 42.0 万元：黄酮类成分测定、土壤理化性质分析和样品前处理。</p>
      <p>3. 燃料动力费 6.0 万元：干燥设备与灌溉设施的用电支出。</p>
      <p>4. 差旅、会议费 14.0 万元：田间调查、学术交流与项目会议。</p>
      <p>5. 出版、文献、知识产权费 8.0 万元：论文出版、文献检索和专利申请。</p>
      <p>6. 其他费用 6.0 万元：技术培训资料与示范基地标识等。</p>
      <h3>（四）劳务费 34.0 万元</h3>
      <p>
        <M i="dup" k="a">劳务费用于支付参与项目研究的研究生和临时聘用人员的劳务性支出。</M>
        发放标准参照申报单位现行规定执行，通过银行转账发放。
        {!gone && <M i="dup" k="b">劳务费主要用于支付参与本项目研究的研究生、临时聘用人员的劳务支出。</M>}
      </p>
      <h3>（五）间接费用 24.0 万元</h3>
      <p>用于补偿申报单位在项目实施过程中发生的管理支出、水电消耗与绩效支出，按有关规定比例核定。</p>
      <h3>（六）其他说明</h3>
      <p>预算执行过程中确需调整的，按照经费管理办法履行审批程序。结余资金按规定处理。</p>
    </>
  )
}
const B: [string, string, string, string, 0 | 1][] = [
  ['一、设备费', '28.0', '20.0', '8.0', 0],
  ['二、业务费', '112.0', '86.0', '26.0', 0],
  ['1. 材料费', '36.0', '30.0', '6.0', 1],
  ['2. 测试化验加工费', '42.0', '34.0', '8.0', 1],
  ['3. 燃料动力费', '6.0', '2.0', '4.0', 1],
  ['4. 差旅、会议费', '14.0', '10.0', '4.0', 1],
  ['5. 出版、文献、知识产权费', '8.0', '6.0', '2.0', 1],
  ['6. 其他费用', '6.0', '4.0', '2.0', 1],
  ['三、劳务费', '34.0', '24.0', '10.0', 0],
  ['四、间接费用', '24.0', '20.0', '4.0', 0],
]
function P12() {
  return (
    <>
      <h2>十一、经费预算表</h2>
      <p className="cap" style={{ textAlign: 'right', fontSize: 13 }}>单位：万元</p>
      <table>
        <thead><tr><th>预算科目</th><th style={{ width: 90 }}>合计</th><th style={{ width: 100 }}>财政资金</th><th style={{ width: 100 }}>自筹资金</th></tr></thead>
        <tbody>
          {B.map((r) => (
            <tr key={r[0]}><td style={r[4] ? { paddingLeft: 34 } : undefined}>{r[0]}</td><td className="r">{r[1]}</td><td className="r">{r[2]}</td><td className="r">{r[3]}</td></tr>
          ))}
          <tr style={{ fontWeight: 600 }}><td className="c">合计</td><td className="r"><M i="money" k="b">198.0</M></td><td className="r">150.0</td><td className="r">48.0</td></tr>
        </tbody>
      </table>
      <h3 style={{ marginTop: 22 }}>分年度预算</h3>
      <table>
        <thead><tr><th>资金来源</th><th>第一年度</th><th>第二年度</th><th>第三年度</th><th>小计</th></tr></thead>
        <tbody>
          <tr><td>财政资金</td><td className="r">60.0</td><td className="r">55.0</td><td className="r">35.0</td><td className="r">150.0</td></tr>
          <tr><td>自筹资金</td><td className="r">20.0</td><td className="r">16.0</td><td className="r">12.0</td><td className="r">48.0</td></tr>
        </tbody>
      </table>
      <h3 style={{ marginTop: 18 }}>填表说明</h3>
      <p>1. 本表金额保留一位小数，各科目合计为该科目财政资金与自筹资金之和。</p>
      <p>2. 间接费用按规定比例核定，不得在直接费用中重复列支。</p>
      <p>3. 自筹资金由申报单位统筹安排，按年度拨付到位，并提供相应证明。</p>
      <p>4. 单价较高的设备须在预算说明中写明用途与必要性。</p>
    </>
  )
}
/** 文献题录来自 PubMed，仅作为版面示例；缺少 [4] 是有意设置的问题 */
function P13() {
  const li = (n: ReactNode, t: string) => (
    <div style={{ display: 'flex', gap: 8, marginBottom: 10, fontSize: 15, lineHeight: 1.5, textAlign: 'left' }}><span style={{ width: 28, flex: 'none' }}>{n}</span><span style={{ overflowWrap: 'anywhere' }}>{t}</span></div>
  )
  return (
    <>
      <h2>十二、参考文献</h2>
      {li('[1]', 'WEN C M, ZHANG C W, XU R, et al. Rapid prediction of flavonoid content in Epimedium sagittatum by infrared spectroscopy[J]. Zhongguo Zhong Yao Za Zhi, 2022, 47(22): 6020-6026. DOI: 10.19540/j.cnki.cjcmm.20220809.102.')}
      {li('[2]', 'HUANG W J, ZENG S H, XIAO G, et al. Elucidating the biosynthetic and regulatory mechanisms of flavonoid-derived bioactive components in Epimedium sagittatum[J]. Frontiers in Plant Science, 2015, 6: 689. DOI: 10.3389/fpls.2015.00689.')}
      {li('[3]', 'CHEN J J, XU Y Q, WEI G Y, et al. Chemotypic and genetic diversity in Epimedium sagittatum from different geographical regions of China[J]. Phytochemistry, 2015, 116: 180-187. DOI: 10.1016/j.phytochem.2015.04.005.')}
      {li(<M i="refno" k="a">[5]</M>, 'YANG L L, ZHANG F, YAN Y C, et al. A comprehensive analysis to elucidate the effects of spraying mineral elements on the accumulation of flavonoids in Epimedium sagittatum during the harvesting period[J]. Metabolites, 2023, 13(2): 294. DOI: 10.3390/metabo13020294.')}
      {li('[6]', 'XIE S S, ZENG M N, ZHANG J K, et al. Epimesatines A-I, nine undescribed prenylated flavonoids with SPHK1 inhibitory activities from Epimedium sagittatum maxim.[J]. Phytochemistry, 2022, 202: 113314. DOI: 10.1016/j.phytochem.2022.113314.')}
      {li('[7]', 'WANG R, ZENG M N, ZHANG B B, et al. Epimedium sagittatum Maxim ameliorates adriamycin-induced nephropathy by restraining inflammation and apoptosis via the PI3K/AKT signaling pathway[J]. Immunity, Inflammation and Disease, 2023, 11(6): e904. DOI: 10.1002/iid3.904.')}
    </>
  )
}
function P14() {
  return (
    <>
      <h2>十三、附件清单与承诺</h2>
      <h3>（一）附件清单</h3>
      <table>
        <thead><tr><th style={{ width: 48 }}>序号</th><th>附件名称</th><th style={{ width: 210 }}>说明</th></tr></thead>
        <tbody>
          <tr><td className="c">1</td><td>合作协议</td><td>合作协议编号：<M i="holder" k="c">请填写</M></td></tr>
          <tr><td className="c">2</td><td>科技查新报告</td><td>由具有资质的机构出具</td></tr>
        </tbody>
      </table>
      <h3 style={{ marginTop: 22 }}>（二）项目负责人承诺</h3>
      <p>本人承诺申报书内容真实、完整，不存在弄虚作假、重复申报等情形；项目立项后，将严格按照计划组织实施，按时报送进展情况，合理使用经费，并接受监督检查。</p>
      <div style={{ margin: '44px 0 50px', display: 'flex', justifyContent: 'space-between' }}><span>项目负责人（签字）：</span><span>年　　月　　日</span></div>
      <h3>（三）申报单位意见</h3>
      <p>经审核，本项目申报材料符合要求，同意推荐。本单位将提供必要的条件保障，落实自筹资金，并对项目实施进行管理与监督。</p>
      <div style={{ margin: '70px 0 0', display: 'flex', justifyContent: 'space-between' }}><span>单位负责人（签字）：</span><span>（单位公章）</span></div>
      <p className="n" style={{ textAlign: 'right', marginTop: 30 }}>年　　月　　日</p>
    </>
  )
}
const PAGES = [P1, P2, P3, P4, P5, P6, P7, P8, P9, P10, P11, P12, P13, P14]
export function GrantPage({ n }: { n: number }) {
  const C = PAGES[n - 1]
  return <Paper n={n} total={14} head={n > 1 ? HEAD : undefined}><C /></Paper>
}
