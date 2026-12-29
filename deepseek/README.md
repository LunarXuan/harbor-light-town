# 用 DeepSeek Harness 的任务状态控制候时小镇

适用于官方 [deepseek-ai/deepseek-harness](https://github.com/deepseek-ai/deepseek-harness) 的 `dsh web`。本插件使用 Harness 原生 Cordis 事件。第三方 DeepSeek TUI 和只调用 DeepSeek API 的聊天软件需要各自的接入方式。

## 关联 Web 版

1. 打开候时小镇，在“AI 设置”里找到 DeepSeek Harness，点“关联”。
2. 核对弹窗中的配置和插件路径，点“允许关联”。小镇会备份已有文件，把本目录的 `harbor.mjs` 注册到 Web 配置。
3. 下次在终端运行 `dsh web` 时，Web 版会自动加载小镇插件。如果服务正在运行，等手头任务结束后再重启。用过旧版的临时补丁时，请去掉旧的 `--patch` 参数，避免重复加载。
4. 向主会话发一条消息，回到小镇查看是否显示“已收到提醒”。

默认写入 `%USERPROFILE%\.dsh\profiles\web\cordis.patch.yml`。自定义了 `DSH_HOME` 时，请让小镇和 Harness 使用同一个目录。小镇不会启动、关闭或重启 Harness。

## 解除或移动

点 DeepSeek Harness 旁的“解除”并确认，下次启动 Web 版时生效。移动小镇前先解除，移动后在新位置重新关联。请保留插件和上级目录中的 `Harbor.exe`。

## 状态的含义

- 插件观察本次启动实例里的主会话。它按照 `session.header.origin` 忽略子代理 `subagent` 和旁支会话 `side`，保留回退后继续工作的 `rewind`。多个主会话独立编号，不判断你当前选中了哪个标签页。
- `agent/status` 进入 `running` 时发出运行信号。运行期间发生 `agent/paused` 时提示你查看 Harness，这可能是审批、提问或其他阻塞等待。插件不读取问题内容。多次等待可以重叠，所有对应的 `agent/resumed` 到齐后才恢复运行状态。
- 同一会话可能排队运行几轮。插件等驱动回到 `idle`，再按最后一轮 `turn/end` 的原因发送结束、取消或异常信号。缺少明确原因时，结束仅表示驱动已经空闲，工作质量仍需你核查。运行中的会话被释放时发送取消信号。进程被强制结束时可能来不及发送。
- 每次只向本机 `Harbor.exe` 传递来源、状态和临时编号。插件不发送提示词、模型回复、工具参数、文件路径、原始会话标识或错误正文。接收器不可用时，Harness 继续运行。插件不会代答、自动批准或修改普通任务。

## 官方依据

[本地插件与绝对路径](https://github.com/deepseek-ai/deepseek-harness/blob/master/docs/user/develop/basic/index.md) · [CLI 启动参数](https://github.com/deepseek-ai/deepseek-harness/blob/master/apps/cli/reference/README.md) · [运行和暂停事件](https://github.com/deepseek-ai/deepseek-harness/blob/master/docs/subsystems/core.md) · [会话事件与结束原因](https://github.com/deepseek-ai/deepseek-harness/blob/master/docs/subsystems/session.md) · [会话来源字段](https://github.com/deepseek-ai/deepseek-harness/blob/master/packages/core/session/src/types.ts)

