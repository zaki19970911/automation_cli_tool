"""文件整理工具的程序入口。"""

import argparse
from pathlib import Path

from config import load_config
from organizer import build_operations, move_files, preview_operations, scan_files


def parse_arguments() -> argparse.Namespace:
    """定义并解析命令行参数。"""
    parser = argparse.ArgumentParser(description="按配置整理文件")

    ##用于创建参数解析器。 python main.py --source .\downloads --config .\config.example.json --execute
    parser.add_argument(
        "--source",
        required=True,
        help="需要整理的源目录",
    )
    parser.add_argument(
        "--config",
        required=True,
        help="JSON 配置文件路径",
    )
    parser.add_argument(
        "--execute",
        action="store_true",
        help="真正执行文件移动（默认只预览）",
    )

    return parser.parse_args()


def main() -> None:
    """按照“读取参数、加载配置、扫描文件、生成操作”的顺序运行程序。"""
    args = parse_arguments()

    source_path = Path(args.source)
    config_path = Path(args.config)

    try:
        config = load_config(config_path)
        files = scan_files(source_path)
    except ValueError as error:
        print(f"错误：{error}")
        return

    operations = build_operations(files, config)

    if args.execute:
        print("执行模式第5步。开始执行文件移动")
        result = move_files(operations)
        print(
            f"成功 {result['success']} 个，"
            f"跳过 {result['skipped']} 个，"
            f"失败 {result['failed']} 个"
        )
        return

    preview_operations(operations, len(files))


if __name__ == "__main__":
    main()
