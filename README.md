# AgyCapsule — Antigravity 极简桌面额度悬浮胶囊

基于 Google 官方 Antigravity CLI (`agy usage --json`) 打造的 Windows 原生轻量级悬浮胶囊（C# WPF，零第三方依赖，编译后单文件仅 ~100 KB）。

<p align="center">
  <img src="assets/AgyCapsule_promo.gif" alt="AgyCapsule 演示效果" width="720" />
</p>

> 高清 720p 宣传视频：[assets/AgyCapsule_promo.mp4](assets/AgyCapsule_promo.mp4)

## 前置准备：安装 Antigravity CLI (`agy`)

本工具通过调用本机的官方 `agy.exe` 查询实时额度。如果你的电脑还没有安装 `agy`，请先按以下 3 步安装并登录：

### 1. 一键安装 `agy`（Windows PowerShell）

打开 **PowerShell** 运行 Google 官方安装脚本：

```powershell
irm https://antigravity.google/cli/install.ps1 | iex
```

> 官方脚本默认会将 `agy.exe` 安装到 `%LOCALAPPDATA%\agy\bin\agy.exe` 并自动写入环境变量 `PATH`。

### 2. 登录认证并测试额度查询

**重新打开**一个 PowerShell 窗口，依次执行：

```powershell
agy --version    # 验证安装成功
agy              # 首次运行按提示完成 Google 账号登录授权（完成后按 Ctrl+D 两次退出）
agy usage        # 实测官方额度查询是否正常输出
```

### 3. 查看本机 `agy.exe` 实际路径（可选）

```powershell
(Get-Command agy).Source
```

---

## 快速使用与 `AgyPath` 路径配置

直接下载并双击运行 [AgyCapsule.exe](AgyCapsule.exe) 即可（也可在源码目录运行 `powershell -ExecutionPolicy Bypass -File .\build.ps1` 自行编译）。

### `AgyPath` 自动查找顺序

程序启动时会按以下顺序自动寻找 `agy.exe`，**通过官方脚本安装或已加入 `PATH` 的用户通常无需手动配置**：

1. 同目录 `config.json` 中手动填写的 `AgyPath`
2. 系统环境变量 `PATH` 中的 `agy.exe`
3. 官方脚本默认安装路径：`%LOCALAPPDATA%\agy\bin\agy.exe`
4. 常见自定义目录：`D:\Program Files\agy\agy.exe`

### 手动修改 `AgyPath`

如果你的 `agy.exe` 放在其他自定义目录（或程序提示「未找到 agy.exe」）：

1. 运行一次 `AgyCapsule.exe`，同目录会自动生成 `config.json`（也可右键胶囊 → `打开程序与配置目录`，参考 [config.example.json](config.example.json)）。
2. 编辑 `config.json`，将 `AgyPath` 修改为你本机 `agy.exe` 的完整路径（**注意 JSON 中反斜杠 `\` 必须双写为 `\\`**）：

```json
{
  "AgyPath": "C:\\Users\\你的用户名\\AppData\\Local\\agy\\bin\\agy.exe",
  "PollIntervalMinutes": 5,
  "Theme": "minion",
  "Opacity": 0.96,
  "DisplayMode": "double_line",
  "PrimaryGroup": "Gemini",
  "EdgeAutoHide": true,
  "PetEnabled": true,
  "AlwaysOnTop": true,
  "NotificationsEnabled": true,
  "LowQuotaThresholdPercent": 20
}
```

3. 保存 `config.json` 后重启 `AgyCapsule.exe` 即可生效。

> **排查提示**：如果提示「无法解析 agy usage 返回数据」，请先在 PowerShell 中手动运行 `agy usage --json`，确认已完成 `agy` 账号登录且网络可正常访问 Google 服务。

---

## 核心特性

- **三种胶囊显示形态**：
  - **双行胶囊（默认）**：上下两行逐列对齐展示主模型组（默认 Gemini）的 **5H 额度** 与 **7D 周额度**、双进度条及本地每秒倒计时。
  - **单行双显**：紧凑单行展示 `GEM` + 倒计时 + `CLD`。
  - **超迷你单显**：极简展示主模型百分比与倒计时。
- **贴边只露一只活眼睛**：
  - 拖到屏幕左 / 右 / 上边缘松手，鼠标移开后自动缩成贴紧侧边的半圆侧耳 + 一只眼睛；瞳孔实时追踪鼠标方向，鼠标静止则眼睛静止；鼠标移入立刻丝滑展开完整胶囊。
- **活着的 `G e m i n i` 象形字小人团**：
  - 胶囊顶部 6 个带眼睛和小短腿的拟人化 `Gemini` 字母（保持严格顺序），会自主齐步走、波浪跳、手风琴伸缩玩耍、翻跟头、打盹；左键戳任意字母可触发互动跳跃，刷新时集体跳波浪舞，空白区鼠标穿透。
- **七套精选主题**：
  - **小黄人 (`minion`)**（香蕉黄 + 牛仔蓝 + 金属护目镜大眼 & 专属托盘图标）、**暗夜曜石 (`dark`)**、**极简浅霜 (`light`)**、**赛博霓虹 (`cyber`)**、**抹茶拿铁 (`matcha`)**、**樱花粉雾 (`sakura`)**、**深海极光 (`ocean`)**；详情卡片底部色板一键实时换肤。
- **精细透明度与详情卡片**：
  - 支持右键 9 档透明度（`20%`–`100%`）及详情卡片内置实时滑块；点击胶囊展开毛玻璃卡片，查看全模型组 5h/Weekly 额度、消耗速率估算与近期折线图。
- **系统托盘与实用工具**：
  - 后台静默异步查询（无黑框闪烁）+ 本地缓存秒开、低额度与满血重置气泡提醒、始终置顶、开机自启动。

## 快捷操作

- **左键拖动**：自由移动，靠近屏幕边缘自动磁吸
- **左键单击**：展开 / 收起详情卡片
- **中键单击**：立即后台刷新额度
- **右键胶囊 / 托盘图标**：样式、主题、透明度、刷新频率、小精灵开关、贴边隐藏、开机自启等全部选项
