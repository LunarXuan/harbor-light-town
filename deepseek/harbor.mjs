// DeepSeek Harness 原生 Cordis 插件。只观察事件，不拦截模型、工具或审批。
import { execFile } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { basename, isAbsolute } from 'node:path'

// 只有单独移动插件时才需要填写，例如 'D:/候时小镇/Harbor.exe'。
const receiverPath = ''
const receiver = receiverPath || fileURLToPath(new URL('../Harbor.exe', import.meta.url))

export const name = 'harbor-town-monitor'
let nextNumber = 0

function dispatch(signal, label) {
  // 只传状态和进程内代号，不转发会话原始 ID、正文、工作目录或报错内容。
  return new Promise(resolve => {
    try {
      execFile(receiver, ['--signal', 'deepseek', signal, label], {
        windowsHide: true, shell: false, timeout: 5000
      }, () => resolve())
    } catch {
      resolve()
    }
  })
}

export function apply(ctx) {
  if (!isAbsolute(receiver) || basename(receiver).toLowerCase() !== 'harbor.exe') return
  const sessions = new Map()
  // 按产生顺序交给接收器。监听器不等待进程结束，也不改变 Harness 的决定。
  let pending = Promise.resolve()
  function report(s, signal) {
    if (s.last === signal) return
    s.last = signal
    pending = pending.then(() => dispatch(signal, s.label))
  }
  function finish(s, signal) {
    if (!s?.running) return
    s.running = false
    s.pauses.clear()
    report(s, signal)
  }

  ctx.on('agent/status', ({ agent, status }) => {
    const { id, session } = agent
    const origin = session.header.origin
    if (origin === 'subagent' || origin === 'side') return
    let s = sessions.get(id)
    if (status === 'running') {
      if (s?.running) return
      if (!s) {
        s = { label: 'dsh-' + process.pid + '-' + (++nextNumber), pauses: new Set() }
        sessions.set(id, s)
      }
      s.running = true
      s.outcome = null
      report(s, 'running')
    } else if (status === 'idle') {
      finish(s, s?.outcome || 'done')
    }
  })
  ctx.on('session/event', (session, event) => {
    if (event.type !== 'turn/start' && event.type !== 'turn/end') return
    const s = sessions.get(session.id)
    if (!s?.running) return
    // 一轮结束时可能还有排队输入。只在整个驱动回到 idle 时发送最后的结果。
    if (event.type === 'turn/start') {
      s.outcome = null
      return
    }
    switch (event.data.reason.kind) {
      case 'aborted': s.outcome = 'cancel'; break
      case 'blocked': case 'error': case 'max-tokens': case 'interrupted':
        s.outcome = 'error'; break
      default: s.outcome = 'done'
    }
  })
  ctx.on('agent/paused', ({ agent, id }) => {
    const s = sessions.get(agent.id)
    if (!s?.running) return
    s.pauses.add(id)
    report(s, 'input')
  })
  ctx.on('agent/resumed', ({ agent, id }) => {
    const s = sessions.get(agent.id)
    if (!s?.running || !s.pauses.delete(id) || s.pauses.size) return
    report(s, 'running')
  })
  ctx.on('agent/disposed', ({ agent }) => {
    finish(sessions.get(agent.id), 'cancel')
    sessions.delete(agent.id)
  })
  ctx.effect(() => () => {
    for (const s of sessions.values()) finish(s, 'cancel')
    sessions.clear()
  })
}
