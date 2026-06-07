"""
scripts/stage_4_5/run.py 발췌본.

목적:
  Stage 4.5는 비교적 작은 LLM stage입니다. Codex skill에 TraceExp artifact
  기반 closed-world attack narrative 생성을 요청하고, 기대한 파일이 실제로
  생성됐는지 검증한 뒤 runtime/token usage를 기록합니다.

이 파일은 단독 실행용이 아니라 포트폴리오 설명을 위한 발췌본입니다.
"""

from __future__ import annotations

import json
import subprocess
import time
from pathlib import Path
from typing import Any


SKILL_NAME = "traceexp-attack-narrator"
NARRATIVE_MIN_BYTES = 200


def build_skill_prompt() -> str:
    return (
        f"Use the {SKILL_NAME} skill to write a 3-section English attack "
        f"narrative for the TraceExp output root at this current working directory.\n\n"
        f"Write exactly one file: pipeline/4_5/attack_narrative.md\n\n"
        f"Inputs (read-only - never overwrite stage outputs):\n"
        f"  - pipeline/4_4/asset_deltas.json       (primary economic ground truth)\n"
        f"  - pipeline/4_5/usd_prices.json         (historical USD prices, if present)\n"
        f"  - pipeline/4_4/poc_context.json        (attacker address, profit oracles)\n"
        f"  - pipeline/4_3/address_db.json         (address labels)\n"
        f"  - pipeline/agent_poc/result.json       (verified profit token and amount)\n"
        f"  - pipeline/agent_poc/attack_flow.md    (call sequence)\n"
        f"  - pipeline/4_3/fund_flows.json         (fund-flow detail, if present)\n"
        f"  - pipeline/4_3/pseudocode.txt          (function-level narrative)\n\n"
        f"Hard constraints:\n"
        f"  - Closed-world: no web search, no external post-mortems, no recalled claims.\n"
        f"  - Exactly three top-level sections: Summary, Victims and losses, "
        f"Attacker route and profit destination.\n"
        f"  - Every quantity, address, and token symbol must come from a file read "
        f"in this session.\n"
    )


def run_codex_skill(output_root: Path, timeout_s: int) -> dict[str, Any]:
    stage_dir = output_root / "pipeline" / "4_5"
    stage_dir.mkdir(parents=True, exist_ok=True)
    narrative_path = stage_dir / "attack_narrative.md"
    events_log = stage_dir / "codex_events.jsonl"
    last_msg = stage_dir / "codex_last_message.txt"

    if narrative_path.exists():
        narrative_path.unlink()

    cmd = [
        "codex", "exec",
        "--cd", str(output_root),
        "--skip-git-repo-check",
        "--dangerously-bypass-approvals-and-sandbox",
        "--json",
        "-o", str(last_msg),
        "-c", 'model="gpt-5.4"',
        "-c", 'model_reasoning_effort="medium"',
        build_skill_prompt(),
    ]

    started = time.time()
    timed_out = False
    try:
        with events_log.open("w") as f:
            result = subprocess.run(
                cmd,
                stdout=f,
                stderr=subprocess.PIPE,
                text=True,
                timeout=timeout_s,
            )
        exit_code = result.returncode
    except subprocess.TimeoutExpired:
        timed_out = True
        exit_code = -1
    except FileNotFoundError:
        return {
            "status": "blocked",
            "blocker_reason": "codex CLI not found on PATH",
            "exit_code": 127,
            "runtime_seconds": 0,
            "narrative_path": None,
            "narrative_size_bytes": 0,
        }

    return resolve_status(
        narrative_path=narrative_path,
        events_log=events_log,
        exit_code=exit_code,
        elapsed=int(time.time() - started),
        timed_out=timed_out,
    )


def parse_codex_token_usage(events_log: Path) -> dict[str, int]:
    totals: dict[str, int] = {}
    if not events_log.exists():
        return totals

    for line in events_log.read_text().splitlines():
        try:
            event = json.loads(line)
        except json.JSONDecodeError:
            continue
        if event.get("type") != "turn.completed":
            continue
        for key, value in (event.get("usage") or {}).items():
            if isinstance(value, int):
                normalized = key[:-7] if key.endswith("_tokens") else key
                totals[normalized] = totals.get(normalized, 0) + value

    if totals:
        totals["total"] = totals.get("input", 0) + totals.get("output", 0)
    return totals


def resolve_status(
    narrative_path: Path,
    events_log: Path,
    exit_code: int,
    elapsed: int,
    timed_out: bool,
) -> dict[str, Any]:
    size = narrative_path.stat().st_size if narrative_path.exists() else 0
    token_usage = parse_codex_token_usage(events_log)

    if timed_out:
        status = "blocked"
        blocker = "codex timed out; no narrative produced"
    elif exit_code != 0:
        status = "blocked"
        blocker = f"codex exited with {exit_code}"
    elif not narrative_path.exists():
        status = "blocked"
        blocker = f"narrator returned 0 but {narrative_path.name} was not written"
    elif size < NARRATIVE_MIN_BYTES:
        status = "blocked"
        blocker = f"narrative file is {size}B, below threshold"
    else:
        status = "complete"
        blocker = None

    return {
        "status": status,
        "blocker_reason": blocker,
        "exit_code": exit_code,
        "runtime_seconds": elapsed,
        "narrative_path": str(narrative_path.resolve()) if narrative_path.exists() else None,
        "narrative_size_bytes": size,
        "token_usage": token_usage,
        "timed_out": timed_out,
    }
