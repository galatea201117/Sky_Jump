# Sky Jump V2.0 · 云端拾遗

一个 Unity 2D 竖版攀爬游戏，包含两种模式：

- **剧情模式《云端拾遗》**：三章、送信、支路拿铃、云顶白鸽结局；
- **无尽模式《云梯》**：自动弹跳、随机平台、三条命、越高越难。

两种模式共用一个外壳（标题 → 模式 → 角色），共用同一套美术、物理与 UI 技术。

---

## 技术栈

| 项 | 内容 |
| --- | --- |
| 引擎 | Unity 2022.3.62f3c1 |
| 渲染 | URP 2D（Sprite Renderer + 自定义挤压 Shader） |
| 物理 | Rigidbody2D / BoxCollider2D，触发器判定 |
| UI | uGUI，运行时构建 Canvas + 动态系统字体 |
| 存储 | PlayerPrefs（最高分） |
| 语言 | C# |

---

## 目录结构

```
Assets/
  SkyJump/          剧情模式：状态机、角色、云朵、UI、章节数据
  CloudClimb/       无尽模式：生成器、云型、角色、HUD（含 Resources 贴图）
  V2/               合并外壳：ShellUI、截图工具、构建脚本
  Scenes/           SampleScene（剧情）、Shell、Climb（后两个由构建脚本生成）
Packages/           Unity 包清单
ProjectSettings/    工程设置
Builds/             本地构建产物（仓库不含，构建后生成）
```

---

## 运行方式

### 用 Unity 打开（推荐）
1. 解压后，用 **Unity 2022.3.62f3c1** 打开工程根目录（含 `Assets/`、`Packages/`、`ProjectSettings/` 的那一层）；
2. 首次导入需要几分钟；
3. 打开 `Assets/Scenes/SampleScene.unity` 点 Play，或执行菜单 **V2 → Build Windows x64** 生成可执行包（会自动生成 Shell、Climb 场景并输出到 `Builds/`）。

### 直接玩
仓库不包含 `Builds/`，如需可执行版本，请按上面的方式自行构建；或到本仓库的 **Releases** 页面下载打包好的 `SkyJumpV2.0-Windows.zip`。

---

## 架构：外壳 + 场景 + 会话

```
Shell（标题 → 模式选择）
  ├─ 剧情模式 → SampleScene（Sky Jump 自己的菜单与选角）
  └─ 无尽模式 → 角色选择 → Climb
```

场景之间不互相引用，只通过静态会话传一次选择：

```csharp
public static class V2Session
{
    public static bool AutoStart;   // 进入场景后是否直接开局
    public static bool StoryMode;   // 剧情 / 无尽
    public static bool IsGirl;      // 角色
    public static int StartStage;   // 外壳从哪一页开始（0 标题 / 1 模式）
}
```

`ShellUI` 设置参数后 `SceneManager.LoadScene`，目标场景在 `Awake` 里读取并消费，因此每个场景都能单独启动调试。

---

## 剧情模式

- **状态机**：`GameState { Menu, Prologue, Playing, Journal, Won, Lost, Paused }`，所有进度只由 `GameManager` 修改；
- **事件驱动 UI**：UI 订阅 `Changed` 事件刷新，不反向操作数据；
- **数据驱动章节**：`PostRoute` 的昼景/夜景/配乐数组按章节下标取，文案集中在 `PostLetters`；
- **昼夜**：进入章节 60 秒后夜景层 alpha 从 0 渐到 1（约 2 秒），夜间羽毛 20 分；
- **胜负**：碰白鸽胜利；三次坠落失败；结算页有「再试一次 / 返回主菜单」。

---

## 云朵挤压（Shader + 弹簧）

踩云时云要凹、离开要弹，但不能影响碰撞体：

1. **片元**：以踩点为中心取高斯权重，把采样点上移，云顶出现软坑，云底不动；
2. **顶点**：以云底为支点做整体压扁，避免云陷进地面；
3. **弹簧**：`a = -280s - 11v` 的欠阻尼弹簧驱动形变量，落地给正冲量、离云给负冲量。

Shader 只改渲染，`BoxCollider2D` 完全不动，手感与判定不受影响。

---

## 无尽模式：程序化生成

1. **X 纯随机**：每块平台在屏幕范围内独立均匀取点，不基于上一行偏移；
2. **环形距离**：左右边界连通，水平距离取绕过去更近的一侧：

```csharp
float RingDistance(float a, float b)
{
    float w = PlayHalf * 2f + .7f;
    float d = Mathf.Abs(a - b);
    return Mathf.Min(d, w - d);
}
```

3. **条件补路**：只有环形距离超过最大跳跃距离 4.6 时，才在两者之间补一块垫脚石；补不到就把最近平台挪过去，绝不堆平台。

| 参数 | 值 |
| --- | --- |
| 每行平台数 | 1–2 块随机 + 最多 1 块补路 = ≤3 |
| 行距 | 1.8–3.0 随机 |
| 同行最小间距 | 2.2 |
| 最大跳跃距离 | 4.6 |
| 弹跳速度 / 有效重力 | 13.4 / 26（用 gravityScale 实现，不改全局重力） |

离线用 Python 复刻生成器跑 20,000 行：平均 2.0 块/行、最多 3 块、同行最小间距 2.2、几何死路率约 2.5%（均来自屏幕边缘夹取）。

---

## 相机与 UI

- 剧情相机只向上跟随，背景按视口等比缩放；
- 无尽相机台阶式跟随，只有落到更高的云才推进目标高度，死亡线跟着画面下沿；
- 换章时旧背景留在临时图层上 0.55 秒淡出；
- 外壳标题页与模式页使用像素背景图，文字与按钮由 UI 绘制，保证清晰可改。

---

## 操作

| 操作 | 键位 |
| --- | --- |
| 左右移动 | A / D 或 ← / → |
| 跳跃 | ↑ 或 空格（剧情模式） |
| 手记 | J（剧情模式） |
| 暂停 / 返回 | Esc |
| 无尽模式 | 自动弹跳，Esc 暂停后可「继续」或「返回模式选择」 |

---

## 已知限制

- 剧情模式使用自身菜单与选角，无尽模式使用外壳选角，两者尚未统一；
- 无尽模式生成器只做几何可达性验证，未量化难度曲线；
- 菜单背景为像素图，文字烘焙在图中，改动文案需要改图。

---

## 说明

- `Library/`、`Builds/`、`Logs/` 等目录已通过 `.gitignore` 排除；
- 若自行构建，请确认已安装 Windows Build Support。
