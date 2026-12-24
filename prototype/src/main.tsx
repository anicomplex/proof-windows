import { createRoot } from 'react-dom/client'
import App from './App'
import { get, set, type State } from './lib/store'
import './index.css'

/** 宿主热更新时保留界面状态；独立运行时该对象不存在 */
interface Hot { snapshot: (f: () => unknown) => void; ready?: (f: (d: Partial<State>) => void) => void; data?: Partial<State> }
const hot = (window as unknown as { claude?: { hot?: Hot } }).claude?.hot

function start(d: Partial<State> = {}) {
  if (d.page) set({ ...d, dialog: null, toasts: [], ...(d.page === 'checking' && !d.run && { page: 'start' as const }) })
  createRoot(document.getElementById('root')!).render(<App />)
}
hot?.snapshot(() => ({ ...get(), dialog: null, toasts: [], w: undefined }))
if (hot?.ready) hot.ready(start)
else start(hot?.data)
