# Tengwang Pavilion Night VR Exhibition Corner

一个面向南昌 VR 内容制作、虚拟仿真与三维可视化岗位的轻写实实时场景作品。项目使用 **Blender 5.0.1 + Unity 2022.3.62f3c1**，覆盖从模型制作、层级管理、PBR 材质、冷暖灯光、反射探针、后处理、菲涅尔选中高亮、按材质合并静态网格到演示片输出的完整流程。

## 演示视频

[![演示片封面](Evidence/Unity/TengwangNight_Unity_v0.8_RimHighlight.png)](Evidence/Video/TengwangNight_VR_Demo_v1.mp4)

[播放 24 秒演示片](Evidence/Video/TengwangNight_VR_Demo_v1.mp4)

## 下载 Windows 独立演示版

- [GitHub Releases v1.0-demo](https://github.com/Aimeringyo/TengwangNightCorner/releases/tag/v1.0-demo)
- [直接下载 TengwangNightCorner_Windows64.zip](https://github.com/Aimeringyo/TengwangNightCorner/releases/download/v1.0-demo/TengwangNightCorner_Windows64.zip)

解压整个压缩包后双击 `TengwangNightCorner.exe`。按 `Space` 切换高亮，按 `Esc` 退出。

- 1280 × 720，25 fps，H.264 MP4
- 600 帧 / 24 秒
- 镜头：全景 → 左侧斜角 → 楼阁与中央灯笼近景 → 菲涅尔高亮 → 返回全景

## 最终画面

![Final scene](Evidence/Unity/TengwangNight_Unity_v0.8_RimIdle.png)

![Fresnel highlight](Evidence/Unity/TengwangNight_Unity_v0.8_RimHighlight.png)

## 阶段对比

| 灰模（Blender Blockout） | v0.4 PBR 材质与夜景灯光 | v0.8 最终画面 |
|---|---|---|
| ![Blockout](Evidence/Blockout/TengwangNight_Corner_preview.png) | ![PBR](Evidence/Unity/TengwangNight_Unity_v0.4_PBR.png) | ![Final](Evidence/Unity/TengwangNight_Unity_v0.8_RimIdle.png) |

## 项目数据

| 指标 | 结果 |
|---|---:|
| 场景尺寸 | 约 4.40m × 2.97m × 3.91m |
| 三角面 | 11,894 |
| Unity 顶点数 | 14,933 |
| Unity 渲染对象 | 36 |
| 材质数量 | 15 |
| 灯光数量 | 7 |
| 静态网格合并（Blender 阶段按材质 Join） | 54 个网格合并为 6 个对象 |
| 渲染对象优化 | 84 → 36，减少约 57.1% |
| 三角面优化 | 19,562 → 11,894，减少约 39.2% |
| 抗锯齿 | MSAA 8× |
| 各向异性过滤 | Force Enable；颜色/法线 16×，AO/光滑度 8× |

> 说明：网格合并发生在 Blender 模型阶段（脚本 Join 后导出 FBX），不是 Unity 的 Static Batching；场景未启用 Unity 静态合批。

## 主要工作

- 在 Blender 中使用脚本与参数化方式搭建展陈空间、木构梁柱、格栅窗、卷轴、地毯、灯笼、展台和三层楼阁模型。
- 建立 `Exhibit_PavilionAssembly > Tower_Miniature` 层级，并校验塔的 9 个部件连接关系。
- 在 Unity 中配置木纹、抹灰、石材 PBR 材质，连接颜色、法线、AO 与打包光滑度贴图。
- 使用冷色月光、暖色中央灯笼、侧灯、主补光与展台重点光建立夜景层次。
- 编写 `FresnelHighlight` Shader、屏幕后处理 Shader 和 `ExhibitHighlightController`。
- 修复窗框、格栅、月洞环的共面/穿插闪烁，设置 MSAA 8× 与高等级各向异性过滤。
- 在 Blender 阶段用脚本把 54 个静态网格按材质合并（Join）为 6 个对象，同时保留塔、展台与灯笼的独立层级。
- 输出 24 秒演示片、真实场景统计、性能与资产记录。

## 操作方式

- `Space`：切换楼阁模型的菲涅尔选中高亮。
- `Esc`：退出独立运行的 Windows 版本。

Windows 64 位独立构建已通过启动验证，构建记录见 [Evidence/Build/Windows_Build_Report.md](Evidence/Build/Windows_Build_Report.md)。二进制程序不直接提交进源码仓库，后续可放入 GitHub Releases。

## 打开工程

使用 Unity **2022.3.62f3c1** 打开 `UnityProject` 文件夹，场景位于：

```text
UnityProject/Assets/Scenes/TengwangNightCorner.unity
```

也可以用编辑器菜单重建场景或打包：

```text
Tengwang/Build Windows 64-bit Demo
```

批处理方法：

```text
Tengwang.Editor.BuildTengwangScene.Build
Tengwang.Editor.BuildWindowsPlayer.Build
Tengwang.Editor.RenderTengwangDemo.Render
```

## 目录

- `UnityProject/`：Unity 工程源文件（Assets、Packages、ProjectSettings）。
- `Blender/`：Blender 生成脚本、`TengwangNight_Corner.blend` 与 FBX。
- `Evidence/`：截图、阶段迭代、场景统计、连接校验、性能记录和演示片。
- `Docs/Portfolio_Case_Study.md`：作品集案例说明与 90 秒讲解结构。
- `Docs/Replication_Guide.md`：从零复刻教程与检查点。
- `Docs/ASSET_SOURCES.md`：CC0 贴图来源与派生贴图说明。

## 真实性与边界

- 项目采用 AI 辅助与脚本化工作流，不声称全部几何由纯手工雕刻。
- 外部贴图仅使用 Poly Haven CC0 资产：`dark_wood`、`painted_plaster_wall`、`large_floor_tiles_02`。
- 当前画面在 Unity Editor 中渲染；尚未在 VR 头显真机测试，不宣称具体真机帧率。
- 这是一个可展示的实时场景原型，不是完整商业游戏或可交互 VR 产品。

## 关于作者

- 求职意向：Unity / VR 内容制作实习（实时场景美术方向，南昌）
- GitHub：[@Aimeringyo](https://github.com/Aimeringyo)
- 其他作品：二次元插画与角色设计（个人美术风格积累）

## 资产许可

外部纹理许可见 [Docs/ASSET_SOURCES.md](Docs/ASSET_SOURCES.md)。项目内自行生成的几何、Shader、脚本、截图、视频与文档由作者保留所有权利（All rights reserved），暂未添加开源许可；如需引用或转载请联系作者。
