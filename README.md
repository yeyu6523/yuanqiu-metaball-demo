# 元球系统 · Metaball Lab

基于用户提供的《元球系统》课件与 C++/MFC/OpenGL 示例，重新实现的 Windows 桌面演示程序（C# / .NET 10 WinForms），不是 Unity 工程、压缩包或 unitypackage。课件中的核心行为已保留：球形场源叠加、Marching Cubes 风格等值面、多元球运动与反弹、阈值调节、空格添加/删除球（本实现提供按钮）。

## 功能
- 实时合成势场并以 Marching Tetrahedra 提取三角网格
- 多个元球在边界内运动、反弹，表面随时间融合/分裂
- 调节等值阈值，添加/移除元球，拖拽旋转视角、重置视角
- 单文件 Windows x64 发布输出：`artifacts/MetaballDemo.exe`

## 构建与运行

需要 Windows x64 和 .NET 10 SDK：

```powershell
dotnet build MetaballDemo.csproj -c Release
dotnet publish MetaballDemo.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts
.\artifacts\MetaballDemo.exe
```

`artifacts/` 是生成的可执行文件目录；本仓库保留可读、未压缩的工程源码。

## 源码参考

原始材料：`元球系统.ppt` 与 `源码/anweihua`（MFC/OpenGL）。此仓库是独立重写，不复制原工程依赖。数值场参考原实现 `Σ(radius / distance)`；球场阈值与步进参数按此演示版本重新标定。
