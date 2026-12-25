# 塔模型连接关系与按材质合并网格验证

验证日期：2026-12-24  
Unity 版本：2022.3.62f3c1  
Blender 版本：5.0.1

## 1. 导入后的层级校验

Unity 构建日志实际输出：

```text
TENGWANG_TOWER_LINKS_OK towerChildren=9 exhibitChildren=3 validatedTowerParts=9
TENGWANG_BUILD_OK ... triangles=11894 renderers=36
```

塔与展台的目标层级：

```text
TengwangNightCorner
└─ Exhibit_PavilionAssembly
   ├─ Plinth_Base
   ├─ Plinth_Cap
   └─ Tower_Miniature
      ├─ Pavilion_Base
      ├─ Mini_Tier1_Body
      ├─ Mini_Tier1_Roof
      ├─ Mini_Tier2_Body
      ├─ Mini_Tier2_Roof
      ├─ Mini_Tier3_Body
      ├─ Mini_Tier3_Roof
      ├─ Mini_FinialBase
      └─ Mini_Finial
```

验证结果：

- `Tower_Miniature` 存在且位于 `Exhibit_PavilionAssembly` 之下。
- 塔基线、三层塔身、三层屋顶、塔刹底座、塔顶宝珠共 9 个部件全部属于 `Tower_Miniature`。
- `Plinth_Base` 与 `Plinth_Cap` 属于 `Exhibit_PavilionAssembly`。
- 左右和中央三盏灯笼各有独立的 `*_Group` 根节点，每个根节点包含 5 个子部件。

## 2. 按材质合并网格（Blender 阶段 Join）

Blender 中对不参与选中高亮、且只使用单一材质的静态环境网格按材质合并（脚本 Join 后导出 FBX；不是 Unity 的 Static Batching）：

| 合并后对象 | 合并前对象数 |
|---|---:|
| `StaticBatch_AntiqueGold` | 13 |
| `StaticBatch_WoodDark` | 21 |
| `StaticBatch_WoodRed` | 11 |
| `StaticBatch_StoneBase` | 4 |
| `StaticBatch_WallPlaster` | 3 |
| `StaticBatch_ScrollPaper` | 2 |

合计将 54 个静态网格合并为 6 个渲染对象，塔、展台和灯笼组保留可编辑层级。

## 3. 实测变化

| 指标 | 合并前 v0.5 | 合并后 v0.6 |
|---|---:|---:|
| 三角面 | 11,894 | 11,894 |
| Unity 渲染对象 | 84 | 36 |
| 渲染对象减少 | — | 48（约 57.1%） |
| 材质数量 | 15 | 15 |
| 灯光数量 | 7 | 7 |

三角面保持不变，画面位置与材质表现正常；减少的是静态环境拆分造成的渲染对象数量，有利于降低 Draw Call 压力。
