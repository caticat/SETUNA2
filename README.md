# P-SETUNA

作者 pan。Windows 截图、标注与桌面贴图工具。P-SETUNA 在 [tylearymf/SETUNA2](https://github.com/tylearymf/SETUNA2) 的基础上修改，原始软件由 CLEARUP 开发。保留上游 [MIT 许可证](LICENSE)。

## 形象与许可

应用图标和界面沿用 [dsh-desk-pet 的 DeepSeek 静态预览图](https://github.com/caticat/dsh-desk-pet/blob/main/assets/skins/deepseek-live2d/preview.png)，图标经过缩放和 ICO 格式转换。原角色为上善无形的[溟月](https://b23.tv/Kn7yvnF)，女仆鲸鱼娘二次设计来自 [ZipZipPipe](https://www.bilibili.com/video/BV1tE9XBbErS/)。形象及图标遵循 [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans)，仅限非商业使用，需署名并以相同方式共享。代码的 MIT 许可不涵盖该形象。

## 使用

运行单文件 `P-SETUNA.exe`。默认框选后快速贴图，按住 Shift 松开鼠标可先标注。贴图按 E 或右键选择「标注图片」进入编辑。直接拖动标记、拉动四角或箭头端点调整大小，双击文字修改，按 Delete 删除。按住 Ctrl 可在已有标记上绘制。

[操作说明与快捷键](标注使用说明.txt) · [P-SETUNA 仓库](https://github.com/caticat/SETUNA2)

## 构建

使用 Visual Studio 的 .NET Framework 4.7 桌面开发环境，还原 SETUNA/packages.config 到根目录 packages，构建 SETUNA/SETUNA.csproj 的 Release 配置。单文件输出到 publish/AnyCPU/P-SETUNA.exe。可在仓库根目录使用 Windows PowerShell 运行 SETUNATests/AnnotationSmoke.ps1。

## 上游 SETUNA2 历史资料

以下截图和旧版下载链接来自上游项目。

![效果图1](壁纸示例图/示例1.png)
![效果图2](壁纸示例图/示例2.png)
![效果图3](壁纸示例图/示例3.png)

---

## 版本说明
- **SETUNA 3.x 版本的运行要求**（持续更新）([最新版 3.x 下载链接](https://github.com/tylearymf/SETUNA2/releases))
  
  - Windows 10 14393 及以上
  
    - ###### 查看Win10系统版本：设置 -> 系统 -> 关于 -> Windows 规格详情页里的 操作系统版本
  
  - 安装 .Net Framework 4.7 组件
- **SETUNA 2.x 版本的运行要求**（停止维护）([最后一版 2.x 下载链接](https://github.com/tylearymf/SETUNA2/releases/tag/2.6.0))
  
  - 安装 .Net Framework 2.0 组件

**注意：**

- 如果系统不达要求的，**可以尝试使用 3.x 版本**，如果出现 **截图时屏幕会被缩小** 问题，那只能用回 2.x 版本.
- 3.x 的版本缓存格式变更了，所以如果之前使用的时 2.x 截取了一些图片的，可以通过保存到本地，再通过 3.x 粘贴出来。
- 如遇 **截图模糊**，请尝试打开 **杂项设置** -> **截图背景** -> **穿透截图**

---

## 功能说明
- 支持多台不同DPI显示器

  - ###### 如果是 **2.x** 版本，请前往 选项 -> 显示器DPI设置 中手动设置显示器的 DPI。

- 支持电脑重启后继续显示之前未关闭的截图（保留截图信息：位置、样式、层级）

- 支持配置开机启动、支持配置截图始终置顶

  - ###### 配置方法：选项- > 常规 -> 其他

- 点击任务栏程序图标激活一次所有截图 ，让其置顶

- 支持快捷键隐藏、显示所有截图

  - ###### 配置方法：选项 -> 截图设置
  
- 支持显示全屏十字光标

  - ###### 配置方法：选项 -> 杂项设置 -> 全屏十字光标样式

- 支持在截图中保留鼠标的显示

  - ###### 配置方法：选项 -> 杂项设置 -> 其他 -> 在截图中保留鼠标

- 支持显示放大镜以更准确的截取图片

  - ###### 配置方法：选项 -> 杂项设置 -> 其他 -> 显示放大镜

- 支持从网站上图片拖拽创建截图

  - ###### 从网站拖拽图片到某个截图中会自动创建截图（该功能需要联网，因为需要下载对应的网站图片）
  
- 支持从图片格式 **JPEG**、**PNG**、**PSD** 、**GIF**、**BMP**、**ICO**、**TIFF**、**WEBP**、**SVG**、**TGA**、**SVG** 中创建截图

---

## 目前已知问题
- 前往 [Projects](https://github.com/tylearymf/SETUNA2/projects/1) 标签查看

---

## 后续要加的功能
- 前往 [Projects](https://github.com/tylearymf/SETUNA2/projects/1) 标签查看

---

## 引用
- [JosePineiro/WebP-wrapper](https://github.com/JosePineiro/WebP-wrapper)
