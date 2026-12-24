# 餐具集中清洗与归位 · Blender 建模记录

2026 年 12 月 24 日，北京时间。门店流程由项目作者描述、拍摄并确认。设备网格、参数化脚本、材质与机械动作由 Codex 辅助原创，通过 Blender MCP 和 Blender 5.2.5 LTS 制作。没有引入外部模型、贴图、品牌或人物。研究阶段参考了[翻转多孔篮结构](https://patents.google.com/patent/CN205796687U/zh)，台下采用门店确认的双桶。实拍照片留在本地，未打包。

最终导入版本见 [分柜修改与 Unity 测试](Unity.md)。以下保留初次审阅记录。

1. 查看 [MCP 调用和结果摘录](MCP.json)。连接时交互工程有未保存内容，另用干净的后台进程创建 [空场景](00_Empty.blend)。[中间版](01_Basins.blend) 保存双槽和架子，分离台尚未完成。
2. 打开 [洗碗区](02_Wash.blend) 播放 1 至 110 帧。核对 [全景](Overview.png)、[操作视角](Operator.png)、[收残](Collect.png)、[翻起](Tip.png)、[双桶](Chutes.png) 和 [无声动作片段](Basket.mp4)。面向水池时右洗左漂，滤篮前沿上提向墙翻，前桶接汤，后桶收渣。白盒放在双层架下层。台面总宽 1.8 米，台高 0.82 米。架子和柜体尺寸、桶位与颜色、提手、翻角均为建模估计。双槽洗碗区在后厨左侧，分离台右侧邻门，门和整店不在审阅场景内。
3. 打开 [归位区](03_Counter.blend) 查看 [柜门关闭](Counter.png) 和 [打开](Access.png)。大碗在后厨煮米线机旁堆放。白盒仅收集洗净筷勺，集中送至前厅吧台下消毒，再移到右侧分类盒。双门、内部四层架和底层两个目标格为预览假设。Review only 集合仅供打光和示意，归位区的背景不是当前 Unity 布局。
4. 运行记录见 MCP.json。滤篮抬起 20 至 40 帧检查与分离台固定网格的相交，排除共轴连接件。检查两个出口位置和复位角度。柜门开启 1 至 35 帧检查门部件与柜侧、饰面、台板、控制面板的相交，并核对相邻碗和复位角度。片段在排水接头调整前开始渲染，滤篮几何与运动未变。55 帧 MP4 已通过解码检查。未仿真液体或固体颗粒。
5. 初审后根据实店反馈将双门方案改为两台设备，详见 [分柜修改与 Unity 测试](Unity.md)。

## 在此目录的副本中复现

使用 Blender 5.2.5，在本目录副本中运行。脚本会覆盖副本中的同名输出。common.py 提供建模函数，lights.py 提供预览灯光。脚本中的尺寸按毫米输入，写入场景时换算为米。记录保留阶段工程和最终脚本，未逐次保留每份试写脚本。

```powershell
blender -b --factory-startup 00_Empty.blend --python-exit-code 1 -P build.py
blender -b --factory-startup 00_Empty.blend --python-exit-code 1 -P front.py
blender -b --factory-startup 02_Wash.blend --python-exit-code 1 -P check.py
blender -b --factory-startup 03_Counter.blend --python-exit-code 1 -P counter_check.py
blender -b --factory-startup 02_Wash.blend --python-exit-code 1 -P render.py
blender -b --factory-startup 03_Counter.blend --python-exit-code 1 -P render.py -- front
blender -b --factory-startup 02_Wash.blend --python-exit-code 1 -P render.py -- clip
python clip.py
```

最后一步使用系统 Python 和 imageio-ffmpeg。
