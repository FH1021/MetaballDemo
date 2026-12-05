# MetaballDemo
# 元球系统 · Unity 演示程序

基于原 C++ / MFC + OpenGL 元球作业（`元球系统.rar`）复刻的 Unity 演示程序。使用 Marching Cubes 算法从元球的标量场中提取等值面，支持实时运动、参数调节和三种势函数切换。

## 运行

直接双击 `Build/MetaballDemo.exe` 即可运行。程序默认以全屏窗口启动。

> 注意：`Build` 目录下的 `MetaballDemo_Data`、`UnityPlayer.dll` 等文件必须与 exe 放在一起，不能只单独拷贝 exe。

`Build/MetaballDemo_Demo.mp4` 是一段约 20 秒的实机录屏演示。

## 操作说明

| 按键 | 功能 |
|---|---|
| ← / → | 调整等值面阈值（iso） |
| 空格 | 添加一个元球（最多 24 个） |
| Backspace / Delete | 删除最后一个元球 |
| 1 / 2 / 3 | 切换势函数：反距离 / 反平方 / 高斯 |
| R | 重置为初始 2 个元球 |
| F11 | 全屏 / 窗口切换 |
| H | 隐藏 / 显示操作说明 |
| 鼠标左键拖拽 | 旋转视角 |
| 鼠标滚轮 | 缩放距离 |

## 算法原理

1. **标量场**：在 20×20×20 的规则网格上采样，间距 0.1，世界坐标范围约为 -1 ~ 1。每个网格点的值是所有元球势能之和。
2. **势函数**：
   - 反距离（原版）：`f(r, d) = r / d`，默认 iso = 0.3
   - 反平方：`f(r, d) = r² / d²`，默认 iso = 0.35
   - 高斯：`f(r, d) = exp(-d² / 2r²)`，默认 iso = 0.45
3. **等值面提取**：对每个网格单元执行 Marching Cubes，使用 Paul Bourke 的 256 项边表与三角表（从原 C++ 源码 `MarchingCubes.cpp` 提取），在边上线性插值求交点，生成三角网格。
4. **运动**：元球以随机方向匀速运动，碰到边界镜像反弹；每帧重新采样场并重建网格。
5. **渲染**：半透明蓝色实体 + 蓝色线框 + 彩色包围盒，尽量还原原版 OpenGL 视图的观感。

## 文件结构

```
MetaballDemo/
├── Assets/
│   ├── Scripts/
│   │   ├── MetaballSystem.cs       核心算法：场采样、Marching Cubes、网格与渲染
│   │   ├── MetaballDemo.cs         演示控制：输入、相机、中文 HUD
│   │   └── MarchingCubesTables.cs  从原 C++ 源码提取的查表（勿手工修改）
│   ├── Editor/
│   │   └── BuildScript.cs          编辑器脚本：创建场景并构建 exe
│   └── Scenes/
│       └── MetaballDemo.unity      演示场景
├── Build/
│   ├── MetaballDemo.exe            可执行文件
│   └── MetaballDemo_Demo.mp4       20 秒演示视频
└── README.md
```

## 在 Unity 中重新构建

环境：Unity 2022.3.62f1c1（Built-in 渲染管线，无需额外包）。

1. 用 Unity Hub 打开 `MetaballDemo` 文件夹作为项目。
2. 打开菜单 `Tools → Build MetaballDemo`（对应 `BuildScript.Build()`），或命令行执行：

```
Unity.exe -batchmode -quit -projectPath <项目路径> -executeMethod BuildScript.Build
```

3. 构建结果输出到 `Build/MetaballDemo.exe`。

若只需修改参数，可直接编辑 `MetaballSystem.cs` 顶部的公开字段：`gridSize`、`spacing`、`isoLevel`、`speed`、`maxBalls`。
