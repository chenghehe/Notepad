<div align="right">
  <b>🇨🇳 中文</b> | <a href="README.md">🌐 English</a>
</div>

<h1 align="center">Notepad</h1>

<p align="center">一个基于 <strong>.NET MAUI</strong> 构建的跨平台笔记应用，支持富媒体附件、分类管理和全文搜索。</p>

## ✨ 功能特性

- **笔记管理** — 创建、编辑、删除笔记，支持置顶
- **分类系统** — 自定义分类（默认/个人/工作/学习/生活/旅行），分类内笔记自动迁移
- **全文搜索** — 按标题和正文内容搜索笔记，支持按分类筛选
- **媒体附件** — 支持插入图片和视频，自动复制到应用沙盒目录管理
- **YAML 持久化** — 基于 YAML 文件存储，数据结构清晰，方便查看和备份
- **暗色模式** — 支持浅色/深色主题自适应
- **触摸优化** — 左滑删除、快捷菜单、FAB 新建按钮

## 🖥️ 支持平台

| 平台 | 支持情况 |
|------|---------|
| Windows | ✅ |
| Android | ✅ |
| iOS | ✅ |
| macOS (Mac Catalyst) | ✅ |

## 🚀 开始使用

### 前置条件

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- MAUI 工作负载

```bash
dotnet workload install maui
```

### 运行

```bash
# Windows
dotnet build -f net10.0-windows10.0.19041.0
dotnet run -f net10.0-windows10.0.19041.0

# Android
dotnet build -f net10.0-android
dotnet run -f net10.0-android
```

## 🏗️ 项目结构

```
Notepad/
├── Models/              # 数据模型
│   ├── Note.cs          # 笔记模型
│   └── MediaAttachment.cs  # 媒体附件模型
├── Services/            # 业务服务
│   └── YamlNoteService.cs  # YAML 存储服务（CRUD、搜索、分类管理）
├── ViewModels/          # MVVM ViewModel
│   ├── MainViewModel.cs           # 主页逻辑
│   ├── NoteEditorViewModel.cs     # 编辑页逻辑
│   └── CategoryManageViewModel.cs # 分类管理逻辑
├── Views/               # XAML 页面
│   ├── MainPage.xaml             # 笔记列表主页
│   ├── NoteEditorPage.xaml       # 笔记编辑器
│   └── CategoryManagePage.xaml   # 分类管理
├── Resources/           # 图标、字体、样式等资源
└── Platforms/           # 各平台特定代码
```

## 🛠️ 技术栈

- **.NET 10** — 最新 .NET 版本
- **MAUI** — 跨平台 UI 框架
- **CommunityToolkit.Mvvm** — MVVM 源生成器
- **YamlDotNet** — YAML 序列化/反序列化

## 📄 许可证

MIT
