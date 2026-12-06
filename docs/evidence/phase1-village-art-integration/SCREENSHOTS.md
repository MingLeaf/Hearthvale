# Village Art Screenshot Evidence

- 截图日期：2026-12-06（Asia/Shanghai）
- 采集时间：2026-12-06 16:30:44 +08:00
- 工程：Unity `2022.3.62f3c1`，URP `14.0.12`
- 场景：`Assets/_Project/Scenes/Village.unity`，GUID `48d50c9e36743b5478872439d8aacf31`
- 采集工具：`Tools/Hearthvale/Capture Village Screenshots`（`VillageArtScreenshotCapture`）
- 采集方式：在 Unity Editor 中加载 Village，创建临时验收 Camera，使用 `Camera.Render` 输出 RenderTexture，再读取像素并编码为 PNG；未使用 Network、概念图或生成式图像。
- 分辨率：全部为 1920 × 1080。
- 拍摄参数与逐图 SHA-256：见 `SCREENSHOT_CAPTURE.tsv`。

**证据性质：以下七张图均为当前 Unity 工程实际场景渲染截图，不是概念参考图、网络图片或生成图。**

## 截图清单

| 文件 | 场景区域 | 视图类型与用途 | SHA-256 |
|---|---|---|---|
| `village-overview.png` | 村庄全局 | 主摄像机参数视图；使用固定 Camera 的位置、旋转与 FOV 45，展示道路骨架、中央集市、农场、铁匠铺、酒馆、住宅区和外围林地。 | `6C906B42D708565127917F9CBB811F629687E2EE4132A3222F23D0DC983CD7F0` |
| `market.png` | 中央集市 | 区域斜俯视；展示开放广场、摊位、水井、篝火及低矮生活道具。 | `D4235DA1DD93292F841516B4413A070FB992B92BD75B7C7E555DCAEAF2281FBC` |
| `farm.png` | 农场 | 区域斜俯视；展示农舍、Stable、农田土地区域、田垄、围栏、干草与农产品道具。 | `3ACAAA2985A186E81D332B51B60B8C8682D2FDBFA225F8864B3DD9ABB8769933` |
| `smithy.png` | 铁匠铺 | 区域斜俯视；展示铁匠铺、砧、工作台、磨刀石、工具与工坊门前空间。 | `95689DCEDD8E38D92C3A0176206E7920BCDCCB2AC53E3AC087C3C44E74FE63FB` |
| `tavern.png` | 酒馆 | 区域斜俯视；展示 Inn、招牌、桌凳、灯具及酒馆室外活动空间。 | `15351E9FCD931D6A92A9AA335BD2DF9523624D36A375D22CA795070B30859FE5` |
| `residences.png` | 住宅区 | 区域斜俯视；展示民居围合、水井与住宅生活道具。 | `0263FD19038B6CA11E49993DD29D9845793C918FD8B269A72F83E3874DA07881` |
| `woodland-and-roads.png` | 林地与道路总体 | 宽角度区域斜俯视；展示外围植被层次、方形地面边界弱化以及连接功能区的道路。 | `99417BAA67C0B9D5A0678C88A22B71C1892C71B7AD660A0D49CECCAFCB6A053A` |

## 拍摄参数摘要

- `village-overview.png`：位置 `(34, 57, -42)`，欧拉角 `(47, 320, 0)`，FOV `45`。
- `market.png`：位置 `(15, 16, -15)`，欧拉角 `(35.623, 315, 0)`，FOV `45`。
- `farm.png`：位置 `(-11, 16, 31)`，欧拉角 `(39.583, 225, 0)`，FOV `45`。
- `smithy.png`：位置 `(30, 16, 27)`，欧拉角 `(39.583, 225, 0)`，FOV `45`。
- `tavern.png`：位置 `(-7, 16, -28)`，欧拉角 `(41.850, 315, 0)`，FOV `45`。
- `residences.png`：位置 `(30, 15, -35)`，欧拉角 `(37.600, 319.399, 0)`，FOV `45`。
- `woodland-and-roads.png`：位置 `(50, 42, -55)`，欧拉角 `(30.099, 315.567, 0)`，FOV `45`。

## 检查状态

- 已逐张检查文件存在性、1920 × 1080 实际尺寸、SHA-256 与 TSV 一致性，以及区域内容可辨识性。
- 外围已采用不规则混合树种、尺寸、旋转和疏密形成森林缓冲，四向保留约 10 米道路缺口；树冠可越过地面视觉边缘，树干 Collider 位于 80 × 80 米地面内。
- 方框地面边缘在部分视角仍可辨识，但外围断崖感已被植被明显弱化。

## 人工视觉验收

- 验收日期：2026-12-06（Asia/Shanghai）。
- 人工已在 Unity Scene View / Game View 检查村庄全景与六个功能区域，并确认暖亮 Low Poly 风格、区域辨识度、道路连通、外围植被缓冲和主要空间表现通过。
- 后续新增的地图安全边界仅由不可见、非 Trigger 的 `BoxCollider` 组成，不包含 Renderer 或材质，因此不改变上述七张已验收截图的任何可见内容；无需重拍。
- 新增边界后已完成场景重开检查，Village GUID、Build Settings、材质、纹理、Prefab 和已验收视觉内容保持稳定。
- 当前 Change 等待 Apply 最终人工复核与 Archive 授权；尚未执行 Archive、commit 或 push。
