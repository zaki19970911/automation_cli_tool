"""Configuration models and loading functions."""

import json
from pathlib import Path
from pydantic import BaseModel, ValidationError, field_validator


class OrganizerConfig(BaseModel):
    categories: dict[str, list[str]]
    unknown_category: str | None

    ##告诉 Pydantic，在处理 categories 时自动调用这个检查函数。
    @field_validator("categories")
    @classmethod
    def check_categories(cls, categories: dict[str, list[str]]) -> dict[str, list[str]]:
        """检查 categories 字段的有效性，确保每个类别的值是一个非空列表。"""
        if not categories:
            raise ValueError("categories 不能为空")

        for category, subcategories in categories.items():
            if not category.strip():
                raise ValueError("分类名称不能为空")

            if not subcategories:
                raise ValueError(f"分类 {category} 的扩展名列表不能为空")

            for extension in subcategories:
                if not extension.startswith("."):
                    raise ValueError(f"扩展名 {extension} 必须以 '.' 开头")
        return categories


def load_config(path: str | Path) -> OrganizerConfig:
    """读取并校验 JSON 配置文件。"""
    config_path = Path(path)

    # 第一步：读取配置文件文本。
    try:
        text = config_path.read_text(encoding="utf-8")
    except FileNotFoundError:
        raise ValueError(f"配置文件不存在：{config_path}")

    # 第二步：把 JSON 文本转换为 Python 数据。
    try:
        ##json.load是用来从文件对象中读取 JSON 数据并将其解析为 Python 对象的函数，
        # 而 json.loads 是用来从字符串中读取 JSON 数据并将其解析为 Python 对象的函数。
        data = json.loads(text)
    except json.JSONDecodeError as error:
        raise ValueError(f"JSON 格式错误：第 {error.lineno} 行")

    # 第三步：使用 Pydantic 检查字段和数据格式。
    try:
        ##OrganizerConfig.model_validate(data) 是 Pydantic 提供的一个方法，
        # 用于将普通的 Python 字典数据转换为 Pydantic 模型实例，并进行字段验证和类型检查。
        return OrganizerConfig.model_validate(data)
    except ValidationError as error:
        raise ValueError(f"配置字段错误：\n{error}")
