# 交稿 Proof 交互原型

React 19、TypeScript、Tailwind CSS 4、Lucide。检查过程与结果均为本地模拟数据，不解析真实文件，也不调用 AI。

```bash
npm install
npm run dev      # 开发
npm run build    # 类型检查并打包为单个 dist/index.html，可双击离线打开
```

原生开发说明见 [HANDOFF.md](./HANDOFF.md)。

| 目录 | 内容 |
| --- | --- |
| `src/index.css` | 设计令牌（浅色、深色）、纸张与问题标记样式 |
| `src/lib/types.ts` | 数据模型，原生版可直接对照 |
| `src/lib/store.ts` | 状态与全部业务动作：检查、处理、撤销、评分、批量 |
| `src/data/` | 问题案例、检查方案、模板规则、模拟文件 |
| `src/docs/` | 示例文档正文（14 页申报书、通知、报销表、会议纪要） |
| `src/components/`、`src/pages/`、`src/dialogs/` | 组件库、页面、对话框 |
