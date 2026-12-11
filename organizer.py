"""File scanning, classification, preview, and move functions."""

"""扫描文件和移动文件的函数"""

from pathlib import Path
import shutil


def scan_files(source: Path) -> list[Path]:
    """扫描源目录第一层的所有文件。"""
    ## iterdir 遍历目录中的内容
    if not source.exists():
        raise ValueError(f"源路径不存在：{source}")
    if not source.is_dir():
        raise ValueError(f"源路径必须是目录：{source}")
    return [path for path in source.iterdir() if path.is_file()]


def find_category(file: Path, config) -> str | None:
    """根据文件扩展名查找对应的分类。"""
    ##file.suffix 是 pathlib.Path 提供的属性，用来获取文件的最后一个扩展名
    extension = file.suffix.lower()
    for category, extensions in config.categories.items():
        if extension in extensions:
            return category
    return config.unknown_category


def build_operations(
    files: list[Path],
    config,
) -> list[tuple[Path, Path]]:
    """生成原路径和目标路径，但暂时不移动文件。"""
    operations = []

    for file in files:
        category = find_category(file, config)

        if category is not None:
            destination = file.parent / category / file.name
            operations.append((file, destination))

    return operations


def preview_operations(
    operations: list[tuple[Path, Path]],
    scanned_count: int,
) -> None:
    """打印计划执行的操作，不修改任何文件。"""
    print(f"扫描到 {scanned_count} 个文件。")
    if not operations:
        print("没有需要移动的文件。")
        return

    for source, destination in operations:
        print(f"[预览] MOVE {source} -> {destination}")

    print("-" * 60)
    print("当前为预览模式，未修改任何文件。")


def move_files(operations: list[tuple[Path, Path]]) -> dict[str, int]:
    """执行文件移动操作。"""
    result: dict[str, int] = {"success": 0, "skipped": 0, "failed": 0}
    for source, target in operations:
        if target.exists():  # exists() 判断源文件是否存在
            print(f"目标文件已存在，跳过：{target}")
            result["skipped"] += 1
            continue
        if not source.exists():
            print(f"源文件跳过（不存在）：{source}")
            result["skipped"] += 1
            continue
        else:
            print(f"MOVE {source} -> {target}")
            try:
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.move(
                    str(source), str(target)
                )  # str() 把 Path 转成字符串；shutil.move(...) 执行移动
                result["success"] += 1
                print(
                    f"已移动：{source} -> {target}"
                )  # print(...) 输出提示，f-string 用于格式化字符串
            except Exception as e:
                result["failed"] += 1
                print(f"移动文件时出错：{e}")
                continue
    return result
