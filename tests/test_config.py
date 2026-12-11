import json

import pytest

from config import OrganizerConfig, load_config


def test_load_valid_config(tmp_path) -> None:
    """正常的 JSON 配置可以加载为 OrganizerConfig 对象。"""
    config_path = tmp_path / "config.json"
    config_data = {
        "categories": {
            "documents": [".pdf", ".docx"],
            "images": [".jpg", ".png"],
        },
        "unknown_category": "others",
    }
    config_path.write_text(
        json.dumps(
            config_data, ensure_ascii=False
        ),  # json.dumps(...) 把字典转成 JSON 字符串
        encoding="utf-8",
    )

    config = load_config(config_path)

    ## isinstance用于判断一个对象是否属于指定类型，返回 True 或 False。
    assert isinstance(config, OrganizerConfig)
    assert config.categories["documents"] == [".pdf", ".docx"]
    assert config.unknown_category == "others"


def test_load_config_without_categories_fails(tmp_path) -> None:
    """缺少 categories 字段时应当校验失败。"""
    config_path = tmp_path / "config.json"
    config_path.write_text(
        json.dumps({"unknown_category": "others"}),
        encoding="utf-8",
    )

    ##表示预计下面的代码会抛出 ValueError：  它还会检查异常信息中是否包含“配置字段错误”。
    with pytest.raises(ValueError, match="配置字段错误"):
        load_config(config_path)


def test_load_config_with_invalid_extension_fails(tmp_path) -> None:
    """扩展名没有以点开头时应当校验失败。"""
    config_path = tmp_path / "config.json"
    config_data = {
        "categories": {"documents": ["pdf"]},
        "unknown_category": "others",
    }
    config_path.write_text(
        json.dumps(config_data),
        encoding="utf-8",
    )

    with pytest.raises(ValueError, match="必须以 '.' 开头"):
        load_config(config_path)
