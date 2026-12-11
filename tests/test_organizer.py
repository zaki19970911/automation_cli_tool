from pathlib import Path

from config import OrganizerConfig
from organizer import (
    build_operations,
    find_category,
    move_files,
    preview_operations,
    scan_files,
)


def make_config() -> OrganizerConfig:
    """创建多个测试共用的配置对象。"""
    return OrganizerConfig(
        categories={
            "documents": [".pdf", ".docx"],
            "images": [".jpg", ".png"],
        },
        unknown_category="others",
    )


def test_files_are_assigned_to_correct_categories() -> None:
    """已知和未知扩展名都能进入正确分类。"""
    config = make_config()

    assert find_category(Path("报告.pdf"), config) == "documents"
    assert find_category(Path("照片.png"), config) == "images"
    assert find_category(Path("临时文件.tmp"), config) == "others"


def test_special_file_names_and_uppercase_extensions() -> None:
    """支持大写扩展名、中文、空格和多个点的文件名。"""
    config = make_config()

    assert find_category(Path("年度 报告.V2.Final.PDF"), config) == "documents"
    assert find_category(Path("屏幕截图 01.PNG"), config) == "images"


## capsys 也是 pytest 内置参数，用于捕获程序通过 print() 输出的内容。
def test_preview_does_not_create_directories_or_move_files(
    tmp_path,
    capsys,
) -> None:
    """预览模式只输出计划，不修改文件系统。"""
    source_file = tmp_path / "报告.pdf"
    source_file.write_text("测试内容", encoding="utf-8")

    files = scan_files(tmp_path)
    operations = build_operations(files, make_config())
    preview_operations(operations, len(files))

    output = capsys.readouterr().out
    assert "[预览]" in output
    assert source_file.exists()
    assert not (tmp_path / "documents").exists()


def test_move_files_moves_file_and_returns_statistics(tmp_path) -> None:
    """执行模式能够创建目录、移动文件并统计成功数量。"""
    source_file = tmp_path / "报告.pdf"
    target_file = tmp_path / "documents" / "报告.pdf"
    source_file.write_text("测试内容", encoding="utf-8")

    result = move_files([(source_file, target_file)])

    assert not source_file.exists()
    assert target_file.exists()
    assert target_file.read_text(encoding="utf-8") == "测试内容"
    assert result == {"success": 1, "skipped": 0, "failed": 0}


def test_move_files_does_not_overwrite_existing_file(tmp_path) -> None:
    """目标文件已存在时跳过，并保留原有内容。"""
    source_file = tmp_path / "报告.pdf"
    target_file = tmp_path / "documents" / "报告.pdf"

    source_file.write_text("新内容", encoding="utf-8")
    target_file.parent.mkdir()
    target_file.write_text("原有内容", encoding="utf-8")

    result = move_files([(source_file, target_file)])

    assert source_file.exists()
    assert target_file.read_text(encoding="utf-8") == "原有内容"
    assert result == {"success": 0, "skipped": 1, "failed": 0}
