# TABBalance UI —— 数值管理器（配套工具）

给 [TABBalance](README.md) 做的图形化配置程序：**双击 exe 就能用**，拖滑块改数值、换预设、导入导出配置。

![主界面](ui/docs/screens/01-all.png)

## 下载

- **程序**：`TabBalanceUI_v1.3.5.zip`（仓库根目录）
- **源码**：`ui/` 目录（src / tools / docs / assets 都在）

## 它做什么

| 功能 | 说明 |
|---|---|
| 改数值 | 左侧分类，右侧滑块；按档位吸附（生命 10、造价 5），金色 = 与原版不同 |
| 预设 | 内置 4 套官方预设；自建预设放 `游戏目录\预设文件夹` |
| 导入/导出 | 支持 .cfg 导入导出，导入前比对规则数，告诉你缺哪几条 |
| 写回 | 改完点【写入游戏】，直接写入游戏目录的 `TABBalance.cfg` |
| 安装模组 | 【设置】→【安装 / 更新模组】写 dll 并注入启动项 |
| 双语 | 中文 / English，跟随系统或手动切换 |

## 和模组的关系

UI 是**独立程序**，不放进游戏目录。模组（TABBalanceMod.dll + TABBalance.cfg）才在游戏根目录，
UI 只负责去改那份 cfg。

## 构建

需要 .NET Framework 4.x 的 csc.exe（Windows 自带）：

```powershell
powershell -ExecutionPolicy Bypass -File tools\build.ps1
python tools\package.py
```

`build.ps1` 会从模组工程读 dll / cfg / 四套预设嵌进 exe，模组更新后重跑一次构建就同步。
