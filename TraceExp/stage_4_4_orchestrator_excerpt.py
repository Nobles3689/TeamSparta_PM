"""
scripts/stage_4_4/run.py 발췌본.

목적:
  Stage 4.4는 deterministic TraceExp artifact를 Codex skill에 넘겨
  whitebox Foundry PoC를 생성합니다. 이 orchestrator는 prompt 구성,
  환경 변수 격리, event logging, token accounting, agent output의
  machine-readable status 변환을 담당합니다.

이 파일은 단독 실행용이 아니라 포트폴리오 설명을 위한 발췌본입니다.
"""

from __future__ import annotations

import json
import os
import re
import subprocess
import time
from pathlib import Path
from typing import Any


SKILL_NAME = "traceexp-output-poc-agent"
PRESTATE_MODE_UNAVAILABLE = "unavailable"
CODEX_DEFAULT_TIMEOUT_S = 2700


def build_skill_prompt(
    rpc_url: str,
    prestate_strategy: str = PRESTATE_MODE_UNAVAILABLE,
    prepared_prestate_rpc: bool = False,
) -> str:
    """Deterministic pipeline state로부터 Codex skill prompt를 구성합니다.

    prompt 문자열 자체는 원본과 동일한 의도를 유지합니다. agent가 raw trace
    내부 상태 대신 TraceExp가 lift한 pseudocode와 sketch를 사용하도록 제한해
    LLM workflow를 audit 가능하게 만들고, upstream lifter gap을 우회하지
    못하게 합니다.
    """
    fork_url_ref = "$RPC_URL" if not rpc_url.startswith("http://127.0.0.1:") else rpc_url
    if prepared_prestate_rpc:
        forge_command_hint = (
            f"forge test --match-test testExploit --fork-url {fork_url_ref}` passes "
            "(RPC_URL is already a prepared local prestate fork; do not add --fork-block-number)"
        )
    else:
        forge_command_hint = (
            f"forge test --match-test testExploit --fork-url {fork_url_ref} "
            "--fork-block-number <fork_block_from_poc_context>` passes"
        )

    return (
        f"Use the {SKILL_NAME} skill to build a whitebox Foundry PoC for the "
        f"TraceExp output root at this current working directory.\n\n"
        f"Inputs (read-only - never overwrite stage outputs):\n"
        f"  - pipeline/4_4/poc_sketch.sol            (preferred starting point)\n"
        f"  - pipeline/4_4/poc_context.json          (fork block, attacker, oracle)\n"
        f"  - pipeline/4_4/asset_deltas.json\n"
        f"  - pipeline/4_3/pseudocode.txt\n\n"
        f"Output: pipeline/agent_poc/foundry/ that compiles AND `{forge_command_hint}.\n\n"
        f"Hard constraints:\n"
        f"  - Whitebox only: no vm.transact, no transaction replay, no blackbox calls\n"
        f"    into the deployed attacker contract.\n"
        f"  - RPC_URL may contain credentials. Use it from the environment, but never\n"
        f"    print it, echo it, persist it, or include its literal value in artifacts.\n"
        f"  - Scaffold from pipeline/4_4/poc_sketch.sol and pipeline/4_3/pseudocode.txt.\n"
        f"    Never open semantic_ir.json, dual_ir.json, trace_facts.json,\n"
        f"    localized_*.json, full_cefg.json, or other lifter-internal artifacts\n"
        f"    to fill gaps.\n"
        f"  - Always finish by writing pipeline/agent_poc/result.json.\n"
    )


def run_codex_skill(
    output_root: Path,
    rpc_url: str,
    timeout_s: int = CODEX_DEFAULT_TIMEOUT_S,
    prestate_strategy: str = PRESTATE_MODE_UNAVAILABLE,
    prepared_prestate_rpc: bool = False,
) -> dict[str, Any]:
    """Codex를 호출하고 JSONL event stream과 result artifact를 파싱합니다."""
    agent_poc = output_root / "pipeline" / "agent_poc"
    agent_poc.mkdir(parents=True, exist_ok=True)
    events_log = agent_poc / "codex_events.jsonl"
    last_msg = agent_poc / "codex_last_message.txt"
    prompt = build_skill_prompt(rpc_url, prestate_strategy, prepared_prestate_rpc)

    cmd = [
        "codex", "exec",
        "--cd", str(output_root),
        "--skip-git-repo-check",
        "--dangerously-bypass-approvals-and-sandbox",
        "--json",
        "-o", str(last_msg),
        "-c", 'model="gpt-5.4"',
        "-c", 'model_reasoning_effort="xhigh"',
        prompt,
    ]

    started = time.time()
    timed_out = False
    try:
        env = os.environ.copy()
        env["RPC_URL"] = rpc_url
        if prestate_strategy != PRESTATE_MODE_UNAVAILABLE:
            env["TRACEEXP_PRESTATE_MODE"] = prestate_strategy
        if prepared_prestate_rpc:
            env["TRACEEXP_PREPARED_PRESTATE_RPC"] = "1"

        with events_log.open("w") as f:
            result = subprocess.run(
                cmd,
                stdout=f,
                stderr=subprocess.PIPE,
                text=True,
                timeout=timeout_s,
                env=env,
            )
        exit_code = result.returncode
    except subprocess.TimeoutExpired:
        timed_out = True
        exit_code = -1
    except FileNotFoundError as exc:
        raise SystemExit("codex CLI not found on PATH") from exc

    elapsed = int(time.time() - started)
    return parse_skill_result(agent_poc, exit_code, elapsed, timed_out)


def parse_codex_token_usage(events_log: Path) -> dict[str, int]:
    """Codex JSONL의 `turn.completed` event에서 token usage를 합산합니다."""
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


FORBIDDEN_IR_PATHS = (
    "pipeline/4_3/semantic_ir.json",
    "pipeline/4_3/dual_ir.json",
    "pipeline/4_2/localized_call_graph.json",
    "pipeline/4_2/function_instruction_streams.json",
    "pipeline/4_1/trace_facts.json",
    "pipeline/4_1/full_cefg.json",
)


def scan_forbidden_ir_reads(events_log: Path) -> list[dict[str, Any]]:
    """agent가 허용된 artifact contract를 우회했는지 검사합니다."""
    if not events_log.exists():
        return []

    counts: dict[str, int] = {path: 0 for path in FORBIDDEN_IR_PATHS}
    samples: dict[str, str] = {}
    for line in events_log.read_text(errors="replace").splitlines():
        try:
            event = json.loads(line)
        except json.JSONDecodeError:
            continue
        item = event.get("item") or {}
        if event.get("type") != "item.started" or item.get("type") != "command_execution":
            continue
        command = item.get("command") or ""
        for path in FORBIDDEN_IR_PATHS:
            if path in command:
                counts[path] += 1
                samples.setdefault(path, command[:140])

    return [
        {"file": path, "count": count, "sample_command": samples.get(path, "")}
        for path, count in counts.items()
        if count > 0
    ]


def parse_skill_result(
    agent_poc: Path,
    exit_code: int,
    elapsed: int,
    timed_out: bool,
) -> dict[str, Any]:
    """Codex artifact를 구조화된 stage result로 변환합니다.

    이 stage는 deterministic validator를 적용한 뒤에만 `result.json`을
    신뢰합니다. token usage는 JSONL log에서 병합하고, `forge test` output은
    fallback signal로 사용할 수 있으며, forbidden read가 감지되면 강제로
    blocked status로 전환합니다.
    """
    result_json_path = agent_poc / "result.json"
    events_log = agent_poc / "codex_events.jsonl"
    forge_output_path = agent_poc / "forge_test_output.txt"

    token_usage = parse_codex_token_usage(events_log)
    forbidden_reads = scan_forbidden_ir_reads(events_log)

    payload: dict[str, Any] = {}
    skill_status = "incomplete"
    attack_result: dict[str, Any] = {"verified": False}

    if result_json_path.exists():
        payload = json.loads(result_json_path.read_text())
        skill_status = payload.get("status", "incomplete")
        attack_result = {
            "verified": bool(payload.get("forge_test_passed")),
            "status": skill_status,
            "profit_token": payload.get("profit_token"),
            "profit_delta_raw": payload.get("profit_delta_raw"),
            "blocker_reason": payload.get("blocker_reason"),
        }

    payload["runtime_seconds"] = elapsed
    if token_usage:
        payload["tokens"] = token_usage

    if forge_output_path.exists() and "[PASS] testExploit" in forge_output_path.read_text(errors="replace"):
        payload["forge_test_passed"] = True
        attack_result["verified"] = True
        if payload.get("status") in (None, "incomplete"):
            payload["status"] = "partial"
            skill_status = "partial"

    if forbidden_reads:
        payload["forge_test_passed"] = False
        payload["status"] = "blocked"
        payload["blocker_kind"] = "forbidden_ir_read"
        payload["blocker_reason"] = (
            "Codex bypassed pseudocode by reading lifter-internal IR files. "
            "The design-correct response is to block on incomplete pseudocode, "
            "not reconstruct semantics from forbidden artifacts."
        )
        payload["forbidden_ir_reads"] = forbidden_reads
        skill_status = "blocked"
        attack_result = {
            "verified": False,
            "status": "blocked",
            "blocker_reason": payload["blocker_reason"],
        }

    result_json_path.write_text(json.dumps(payload, indent=2) + "\n")

    if timed_out:
        skill_status = "timeout"
    elif exit_code != 0 and skill_status == "incomplete":
        skill_status = "failed"

    return {
        "skill_status": skill_status,
        "exit_code": exit_code,
        "runtime_seconds": elapsed,
        "token_usage": token_usage,
        "attack_result": attack_result,
    }
