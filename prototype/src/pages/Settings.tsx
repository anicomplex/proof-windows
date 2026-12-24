import { useState } from 'react'
import { CloudUpload, Cpu, HardDrive, Sparkle, type LucideIcon } from 'lucide-react'
import { DOCS, issueOf } from '../data/docs'
import { open, patchSettings, set, setTheme, toast, useS } from '../lib/store'
import { cx } from '../lib/utils'
import { AppIcon } from '../components/icons'
import { Btn, Seg, Switch, Tag } from '../components/ui'

const Row = ({ title, sub, children }: { title: React.ReactNode; sub?: React.ReactNode; children?: React.ReactNode }) => (
  <div className="flex flex-wrap items-center gap-x-4 gap-y-2 border-b border-line px-4 py-3 last:border-0"><div className="min-w-0 flex-1 basis-[200px]"><div>{title}</div>{sub && <div className="text-[12px] text-ink2">{sub}</div>}</div>{children}</div>
)
const Box = ({ title, children }: { title: string; children: React.ReactNode }) => <section className="mb-6"><h2 className="mb-2 font-semibold">{title}</h2><div className="overflow-hidden rounded-[10px] border border-line bg-surface">{children}</div></section>
const Mode = ({ icon: I, name, tag, desc, scope, children }: { icon: LucideIcon; name: string; tag: React.ReactNode; desc: string; scope: string; children: React.ReactNode }) => (
  <div className="flex gap-3 border-b border-line px-4 py-3.5 last:border-0">
    <I size={18} strokeWidth={1.6} className="mt-0.5 flex-none text-ink2" />
    <div className="min-w-0 flex-1"><div className="flex flex-wrap items-center gap-2 font-medium">{name}{tag}</div><p className="text-ink2">{desc}</p><p className="mt-1 text-[12px] text-ink2">数据范围：{scope}</p></div>
    <div className="pt-0.5">{children}</div>
  </div>
)
export default function SettingsPage() {
  const v = useS((s) => s.settings), theme = useS((s) => s.theme), always = useS((s) => s.always)
  const [tab, setTab] = useState<'privacy' | 'general' | 'ignore' | 'about'>('privacy')
  return (
    <div className="sc h-full"><div className="mx-auto max-w-[760px] px-4 pb-10 pt-6 sm:px-8">
      <h1 className="mb-3 text-[20px] font-semibold leading-7">设置</h1>
      <div className="mb-5"><Seg label="设置分类" value={tab} set={setTab} items={[{ id: 'privacy', name: '检查与隐私' }, { id: 'general', name: '外观与保存' }, { id: 'ignore', name: '忽略规则' }, { id: 'about', name: '关于' }]} /></div>
      {tab === 'privacy' && <>
        <Box title="检查方式">
          <Mode icon={Cpu} name="本地规则检查" tag={<Tag tone="ok">始终开启</Tag>} desc="按固定规则检查格式、空白、日期、金额与隐私信息，结果可复核。" scope="全部在本机完成，不联网。"><Switch on label="本地规则检查" set={() => {}} disabled /></Mode>
          <Mode icon={Sparkle} name="本地 AI 检查" tag={<Tag tone={v.localAi ? 'ok' : 'mute'}>{v.localAi ? '已开启' : '已关闭'}</Tag>} desc="用本机模型辅助发现重复内容，并从模板中提取规则。结果均附原文，由您确认。" scope="模型与文档都在本机，不联网。"><Switch on={v.localAi} label="本地 AI 检查" set={(localAi) => patchSettings({ localAi })} /></Mode>
          <Mode icon={CloudUpload} name="在线 AI 辅助检查" tag={<Tag tone={v.online ? 'warn' : 'mute'}>{v.online ? '已开启' : '默认关闭'}</Tag>} desc="用于较长段落的语义核查。每次上传前会显示将要发送的文字，由您决定是否继续。" scope="仅发送您选定段落的文字。不发送文件本身、文档属性与批注。"><Switch on={v.online} label="在线 AI 辅助检查" set={(x) => (x ? open({ type: 'online' }) : (patchSettings({ online: false }), toast('已关闭在线 AI，文档不会上传')))} /></Mode>
        </Box>
        <Box title="本机记录">
          <Row title="检查记录保留时间" sub="只保存文件名、问题数量与处理状态"><select id="hist-days" className="field" aria-label="检查记录保留时间" value={v.historyDays} onChange={(e) => patchSettings({ historyDays: e.target.value })}>{['30 天', '90 天', '一年', '不保留'].map((x) => <option key={x}>{x}</option>)}</select></Row>
          <Row title="清除全部检查记录" sub="不影响任何文档"><Btn v="danger" onClick={() => { set({ history: [] }); toast('检查记录已清除') }}>清除记录</Btn></Row>
        </Box>
      </>}
      {tab === 'general' && <>
        <Box title="外观"><Row title="主题" sub="纸张在深色主题下会略微调暗，颜色不反转"><div className="w-[240px]"><Seg label="主题" value={theme} set={setTheme} items={[{ id: 'system', name: '跟随系统' }, { id: 'light', name: '浅色' }, { id: 'dark', name: '深色' }]} /></div></Row></Box>
        <Box title="保存修复副本">
          <Row title="副本文件名后缀" sub={`例如：项目申报书${v.suffix}.docx`}><input id="suffix" className="field w-[180px]" aria-label="副本文件名后缀" value={v.suffix} onChange={(e) => patchSettings({ suffix: e.target.value })} /></Row>
          <Row title="保留原始文件" sub="默认另存为副本。覆盖原稿前总会要求您再次确认"><Tag tone="ok"><HardDrive size={12} />始终保留</Tag></Row>
          <Row title="保存副本时清除文档属性" sub="作者、上次修改者、公司"><Switch on={v.clearMeta} label="保存副本时清除文档属性" set={(clearMeta) => patchSettings({ clearMeta })} /></Row>
          <Row title="批量检查完成后通知" sub="使用 Windows 通知"><Switch on={v.notify} label="批量检查完成后通知" set={(notify) => patchSettings({ notify })} /></Row>
        </Box>
      </>}
      {tab === 'ignore' && <Box title="始终忽略的问题">
        {always.length ? always.map((a) => <Row key={a.doc + a.issue} title={issueOf(a.doc, a.issue).title} sub={`${DOCS[a.doc].kind} · ${issueOf(a.doc, a.issue).where}`}><Btn onClick={() => set((s) => ({ always: s.always.filter((x) => x !== a), session: s.session?.doc === a.doc ? { ...s.session, status: { ...s.session.status, [a.issue]: 'open' } } : s.session }))}>恢复提醒</Btn></Row>)
          : <div className="px-4 py-6 text-ink2">还没有始终忽略的问题。在工作台中对某个问题选择“始终忽略”后，会显示在这里。</div>}
      </Box>}
      {tab === 'about' && <Box title="关于"><div className="flex items-center gap-4 px-4 py-5"><AppIcon size={52} /><div><div className="text-[15px] font-semibold">交稿 Proof</div><div className="text-ink2">原型 0.1，检查过程与结果均为模拟数据</div></div></div>
        {[['F8 / Shift+F8', '下一处 / 上一处问题'], ['Ctrl+F', '在文档中查找'], ['Ctrl+Z', '撤销上一次处理'], ['Ctrl+0', '适合页面宽度'], ['Ctrl+S', '另存修复副本'], ['Ctrl+O', '选择文件']].map(([k, d]) => <Row key={k} title={d}><kbd className={cx('rounded-md border border-line2 bg-sub px-2 py-0.5 text-[12px]')}>{k}</kbd></Row>)}</Box>}
    </div></div>
  )
}
