# 自动化文件整理工具

这是一个使用 Python 编写的命令行工具。程序读取 JSON 配置，根据文件扩展名整理指定目录中的文件。

程序默认处于预览模式，只显示计划执行的操作；传入 `--execute` 后才会真正创建分类目录并移动文件。

初学者特别注意
先在临时目录测试，不要直接整理真实下载目录。
第一次运行不要添加 --execute，先查看预览结果。
不要在扫描、分类阶段创建目录或移动文件。
mkdir() 和 shutil.move() 都应放在 try 中。
不要使用 except Exception 捕获所有错误，文件操作通常捕获 OSError。
函数类型注解必须与实际返回值一致。
修改代码后运行 python -m pytest -v。
capsys：捕获 print() 输出。tmp_path：pytest 自动提供的临时目录。
测试失败时先阅读最后几行，重点看失败文件、行号和 assert 对比结果。


## 功能

- 扫描源目录第一层的文件，不处理子目录。
- 根据扩展名把文件移动到对应的分类目录。
- 扩展名匹配不区分大小写。
- 未匹配的文件可以放入统一的其他分类。
- 默认只预览，不修改文件。
- 目标位置存在同名文件时跳过，不覆盖原文件。
- 输出成功、跳过和失败数量。

## 项目结构

```text
automation_cli_tool/
├── main.py                 # 命令行入口
├── config.py               # 配置模型、读取和校验
├── organizer.py            # 扫描、分类、预览和移动
├── config.example.json     # 配置示例
├── requirements.txt        # 项目依赖
├── tests/
│   ├── test_config.py
│   └── test_organizer.py
└── README.md
```

## 运行环境

- Python 3.10 或更高版本
- Windows PowerShell、命令提示符或其他终端

## 1. 创建虚拟环境

在项目目录中运行：

```powershell
python -m venv .venv
```

在 PowerShell 中激活虚拟环境：

```powershell
.\.venv\Scripts\Activate.ps1
```

如果使用命令提示符：

```bat
.venv\Scripts\activate.bat
```

## 2. 安装依赖

```powershell
python -m pip install -r requirements.txt
```

项目使用以下依赖：

- `pydantic`：校验 JSON 配置。
- `pytest`：运行自动化测试。

## 3. 准备配置

项目提供了 `config.example.json`：

```json
{
  "categories": {
    "documents": [".pdf", ".doc", ".docx", ".txt"],
    "spreadsheets": [".csv", ".xls", ".xlsx"],
    "images": [".jpg", ".jpeg", ".png", ".gif"]
  },
  "unknown_category": "others"
}
```

配置说明：

- `categories`：分类目录名称与扩展名列表。
- 扩展名必须以 `.` 开头。
- `unknown_category`：未匹配文件的目标目录。
- 将 `unknown_category` 设置为 `null` 时，跳过未匹配的文件。

## 4. 查看帮助

```powershell
python main.py --help
```

参数说明：

| 参数 | 作用 |
| --- | --- |
| `--source` | 指定需要整理的源目录 |
| `--config` | 指定 JSON 配置文件 |
| `--execute` | 真正执行移动；未提供时只预览 |

## 5. 预览整理结果

建议第一次运行时先使用预览模式：

```powershell
python main.py --source .\downloads --config .\config.example.json
```

预览模式只输出计划移动的原路径和目标路径，不会创建目录或移动文件。

## 6. 执行文件整理

确认预览结果无误后，增加 `--execute`：

```powershell
python main.py --source .\downloads --config .\config.example.json --execute
```

程序会创建需要的分类目录并移动文件。同名目标文件会被跳过，不会覆盖。

## 7. 运行测试

```powershell
python -m pytest -v
```

测试全部通过时会显示类似结果：

```text
8 passed
```

测试使用 pytest 的 `tmp_path` 创建临时文件，不会修改真实的 `downloads` 目录。

## 使用示例

整理前：

```text
downloads/
├── 报告.pdf
├── 表格.xlsx
├── 图片.PNG
└── temp.tmp
```

执行后：

```text
downloads/
├── documents/
│   └── 报告.pdf
├── spreadsheets/
│   └── 表格.xlsx
├── images/
│   └── 图片.PNG
└── others/
    └── temp.tmp
```

## 注意事项

- 执行前先使用预览模式确认目标路径。
- 程序只处理源目录第一层文件，不递归扫描子目录。
- 程序不会修改文件名。
- 程序不会覆盖已经存在的同名目标文件。
