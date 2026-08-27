from __future__ import annotations

import json
import os
from functools import cache
from pathlib import Path
from typing import Any

from jsonschema import Draft202012Validator


def _find_schema_dir() -> Path:
    override = os.environ.get("CONTRACTS_DIR")
    if override:
        return Path(override)
    here = Path(__file__).resolve()
    for parent in here.parents:
        candidate = parent / "contracts" / "schemas"
        if candidate.is_dir():
            return candidate
    raise FileNotFoundError(
        "Could not locate the contracts/schemas directory by walking up from "
        f"{here}. Set the CONTRACTS_DIR environment variable to override."
    )


@cache
def _validator(schema_name: str) -> Draft202012Validator:
    schema_path = _find_schema_dir() / schema_name
    schema = json.loads(schema_path.read_text(encoding="utf-8"))
    Draft202012Validator.check_schema(schema)
    return Draft202012Validator(schema)


def validate_message(schema_name: str, payload: dict[str, Any]) -> None:
    """Validate payload against the named schema file in contracts/schemas.

    Raises jsonschema.exceptions.ValidationError on failure.
    """
    _validator(schema_name).validate(payload)
