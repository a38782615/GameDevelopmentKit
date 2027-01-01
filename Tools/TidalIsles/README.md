# 潮汐群岛

## Unity 生存演练场

在 Unity 中打开 `Assets/Launcher.unity`，通过 `ET → GenAtom → Tidal Isles → Animation Lab` 直接测试人物、动物和装备。普通 Play 从「海岛生存」进入地图后，按 **T** 试装，按 **B** 操作本局行囊。详见[操作和验证记录](../../Unity/20270101_193701_海岛生存演练场与修仙表清理.md)与[编辑器实机动图](animation-preview.webp)。

`bake-cast.cjs` 根据原创矢量绘图和固定随机种子，生成 Unity 使用的 `Cast.png` 和 `Cast.json`。运行游戏直接使用仓库内的成品图集。只有修改图集时才需要 Node.js 和 `@napi-rs/canvas`，本次使用 Node.js 24.13.0 和 `@napi-rs/canvas` 0.1.100。在仓库根目录、依赖可被 Node 解析的环境下执行以下命令。

```powershell
node Tools/TidalIsles/bake-cast.cjs
```

生成后刷新 Unity 资源。图集由手持、头戴、躯干、关节、动物和物品等部件组成。图集布局与逻辑坐标必须同步更新。

## HTML 航图

用浏览器直接打开 [index.html](index.html)。页面内含生成器、绘图代码和纹理，不需要安装依赖、启动服务或连接 Steam。种子可通过网址片段指定，例如 `index.html#731952`。

## 查看生态分布

1. 按 **E** 打开生态图。点击「沙滩」，再选「椰子树」，查看该生境的数量和落点。重复点击同一物种会依次定位。物种统计按当前生态区计算，单个物件图鉴显示全图合计。
2. 按 **M** 查看全图，红点表示所选物种在该生态区的所有落点。再次按 **M** 回到原视角。点击全图可放大查看。左下角小地图可以定位，**H** 返回起始海湾。
3. 拖动或用方向键移动，滚轮、双指或加减键缩放。点击物件查看图鉴。按空格暂停或恢复，**G** 隐藏界面，**F** 全屏。缩到 25% 及以下时，页面显示静态概览并简化小物件。
4. 点击左上角的种子，可输入 1 至 9 位数字或点骰子随机生成。点击右上角问号，选择「导出地图数据」可保存当前种子的 JSON。

## 本机脚本中可以核实的机制

在用户指定的 Steam 安装目录下只读检查了 `dont_starve/data/DLC0002/scripts/` 中直接可读的 Lua。下方路径和行号相对该目录，适用于本次看到的本机版本。未运行游戏或反编译引擎。

| 环节 | 脚本证据 | 可观察到的规则 |
| --- | --- | --- |
| 选择岛型 | `map/levels/shipwrecked.lua` 13–18、37–73，`worldgen_main.lua` 474–490、605–629，`map/tasks/island.lua` 126–160 | 按权重选择开局任务，再从任务组合中组织岛屿。岛型可包含多种生境。 |
| 构建区域 | `map/storygen.lua` 1210–1280、1363–1386，`map/forest_map.lua` 367–402、638–682 | 根据局部区域定义生成节点，调用 WorldSim 划分地形和分离岛屿，填海后分别处理陆海物件。 |
| 陆地分布 | `map/graphnode.lua` 84–134、274–460，`map/forest_map.lua` 11–47，`map/terrain.lua` 121–174 | 先尝试定量放置，余下位置结合区域密度、物种权重、地表过滤和占用情况决定。数量受可用空间限制。 |
| 植被和资源 | `map/rooms/terrain_beach.lua` 54–87，`terrain_jungle.lua` 78–112，`terrain_meadow.lua` 1–28，`terrain_magmafield.lua` 2–22，`terrain_tidalmarsh.lua` 2–31，`terrain_mangrove.lua` 2–34，以上均在 `map/rooms/` | 沙地、丛林、草地、岩地和潮沼的候选物不同。红树林属于水域。 |
| 海域 | `map/water.lua` 232–413、820–915，`map/rooms/water_content.lua` 2–181 | 贴岸浅水、离岸水深、珊瑚与沉船区分开处理。普通海上物件避开岸线，部分物件有间距条件。 |
| 动画 | `components/wavemanager.lua` 27–83、104–164、204–215、295–337，`prefabs/wave_shore.lua` 10–55，`stategraphs/SGwave.lua` 14–79，`prefabs/seaweed_planted.lua` 55–57 | 岸浪由附近陆地方向和两端的水陆条件决定。外海移动浪有升起、保持、消退阶段。海藻带独立水纹。 |

## HTML 的实现与差异

页面用独立的 JavaScript 和 Canvas 2D 实现群岛生成与浏览。未复制游戏源码、贴图或动画包。水面细纹来自用户上传的海岸参考图，经去除大范围明暗变化和边缘融合后嵌入。其余图形、帆船地标、概率和动画参数为本页设计。原作的 WorldSim 内部划分和渲染过程未验证，本页种子不能对应到原作存档。这里没有移植整套任务进度、季节系统或生存玩法。

| 要调整的内容 | 在 HTML 内搜索 | 当前实现 |
| --- | --- | --- |
| 岛群与海岸形状 | `planIslands`、`recipes` | 尝试放置 24 座分离的岛屿，采用椭圆轮廓、多频半径扰动和多尺度噪声。 |
| 陆地与海水分区 | `habitat`、`landscapes` | 岸线内保留沙带，岛内按扰动后的最近区域中心分类，海域按距岸场和独立噪声划分。 |
| 物品权重与间距 | `rules`、`accepts`、`populate` | 每组规则依次为采样步距、基础概率、相对权重。先尝试预置资源，再按生境筛选、加权抽取，用空间网格排除重叠。 |
| 伴生物 | `dependents` | 椰子靠近椰树、蟹洞靠近沙蟹、贻贝靠近海藻、帽贝岩靠近潮线的扇贝壳。这些邻近关系是本页设定。 |
| 岸浪与波峰 | `currents`、`foam`、`offshore` | 沿岸采样并平滑法线，两组错相的弧线向岸移动、变宽再消散。外海分开绘制波峰与反光。 |
| 动植物 | `catalog`、`drawItem`、`crabX` | 树冠与树干分开绘制，植物随风倾斜，鱼群、沙蟹、水母和漂浮物按相位运动。石块、贝壳等静物保持不动。 |

## JSON 坐标与核验

`TidalIsles-1` 导出种子、起点、岛屿中心与分区中心、生态网格、分类统计和物件基础坐标。X 向右，Y 向下。网格左上采样点为 `(-5040, -3600)`，步距 5，共 2016 列、1440 行。每行按「生态区编号、连续格数」交替存储。可用下列代码查询导出数据中任意物件脚下的生境。

```js
function biomeAt(map, object) {
  const { origin, spacing, data } = map.grid;
  let x = Math.round((object.x - origin[0]) / spacing);
  const y = Math.round((object.y - origin[1]) / spacing);
  const row = data[y];
  for (let i = 0; i < row.length; i += 2) {
    if (x < row[i + 1]) return map.biomes[row[i]].name;
    x -= row[i + 1];
  }
}
```

本机 Chrome 用 `file://` 验证过种子 731952、0、1、999999999、90091、123456、650248。七组都生成 24 座岛、11 类生境及 30 类物件。重建 731952 后物件数据一致，默认图共 5947 个物件。已对默认导出做完整网格解码比对，并按坐标逐个核对物件所属生境。
