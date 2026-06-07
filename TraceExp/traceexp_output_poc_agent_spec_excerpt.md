---
name: traceexp-output-poc-agent
description: TraceExp stage 4.4에서 사용하는 Codex skill contract의 포트폴리오 발췌본.
---

# TraceExp Output To Foundry PoC 발췌본

이 문서는 TraceExp stage artifact를 whitebox Foundry PoC로 변환하는 agent
specification 중 공개 가능한 부분을 발췌한 것입니다.

## Write Location

공식 stage output은 절대 덮어쓰지 않습니다.

```text
pipeline/4_1/
pipeline/4_2/
pipeline/4_3/
pipeline/4_4/
```

agent가 새로 생성하는 artifact는 모두 아래 경로에 작성합니다.

```text
<output_root>/pipeline/agent_poc/
```

권장 output:

- `pipeline/agent_poc/attack_flow.md`
- `pipeline/agent_poc/foundry/`
- `pipeline/agent_poc/run_log.md`
- `pipeline/agent_poc/notes.md`
- `pipeline/agent_poc/result.json`

## Read Order: Hard Constraint

lifter stage는 self-sufficient pseudocode를 생성하는 책임을 가집니다.
agent의 역할은 이 pseudocode를 Solidity로 옮기는 것이며, lifter를 다시
실행하거나 내부 IR을 직접 읽는 것이 아닙니다. pseudocode를 우회해 내부 IR을
읽으면 upstream defect가 숨겨지고 workflow가 unconstrained generation으로
흐르게 됩니다.

허용된 read:

1. `pipeline/4_3/pseudocode.txt` - primary scaffolding
2. `pipeline/4_4/poc_sketch.sol` - Figure-5 sketch
3. `pipeline/4_4/poc_context.json` - fork block, attacker address, oracle
4. `pipeline/4_4/asset_deltas.json` - ground-truth profit table
5. `pipeline/4_3/selector_db.json` - selector to signature lookup
6. `pipeline/4_3/address_db.json` - address label lookup
7. `pipeline/4_1/tx_metadata.json` - chain, block, value
8. `pipeline/router/summary.md` - high-level overview

금지된 read:

- `pipeline/4_3/semantic_ir.json`
- `pipeline/4_3/dual_ir.json`
- `pipeline/4_2/localized_call_graph.json`
- `pipeline/4_2/function_instruction_streams.json`
- `pipeline/4_1/trace_facts.json`
- `pipeline/4_1/full_cefg.json`
- `pipeline/4_1/cast_run_trace_printer.txt`

pseudocode가 불완전한 경우 올바른 response는 다음과 같습니다.

```json
{
  "status": "blocked",
  "blocker_reason": "pseudocode line N for frame X is incomplete: <one short sentence>"
}
```

Python orchestrator는 agent 종료 후 `codex_events.jsonl`을 스캔하고,
금지된 파일 read가 감지되면 `status=blocked`로 강제 전환합니다.

## Persistent Best-Effort

`status=blocked`는 마지막 수단입니다. 이를 작성하기 전에 agent는 다음을
수행해야 합니다.

1. pseudocode로부터 완전한 `OurAttack` / `OurChild` harness를 작성합니다.
2. `forge build`를 최소 1회 실행합니다.
3. `forge test`를 최소 1회 실행합니다.
4. test가 실패하면 concrete revert message 또는 compile error 기반으로
   최소 3회 이상 반복 수정합니다.
5. grounded iteration 이후에도 해결되지 않을 때만, 누락된 semantics와
   iteration history를 포함해 `blocked`를 작성합니다.

build/test 시도 없이 blocked로 끝난 결과는 실제 pipeline blocker가 아니라
agent failure로 간주합니다.

## Workflow

1. `pipeline/agent_poc/attack_flow.md`를 작성합니다.
2. issue를 manual-review 항목과 LLM-safe 항목으로 나누어 `notes.md`에
   기록합니다.
3. Foundry workspace를 생성합니다.

```text
<output_root>/pipeline/agent_poc/foundry/
  foundry.toml
  test/AttackTest.t.sol
```

4. `pipeline/4_4/poc_sketch.sol`을 starting point로 우선 사용합니다.
5. sketch의 callback dispatch order를 그대로 보존합니다.
6. traced transaction replay나 deployed attacker implementation 호출 대신,
   attacker logic을 Solidity harness로 재구성합니다.

## Foundry Test Rules

- 새 harness 안에서 exploit logic을 재구성하는 것을 기본값으로 둡니다.
- `vm.transact`를 사용하지 않습니다.
- on-chain attacker contract로 blackbox call을 보내지 않습니다.
- external PoC lookup을 하지 않습니다.
- Foundry RPC fork call을 제외한 outbound HTTP request를 하지 않습니다.
- 다른 run directory, research corpus, public PoC, 외부 exploit reference를
  읽지 않습니다.
- on-chain bytecode를 verbatim replay하지 않습니다.
- blob file, `vm.readFileBinary`, `vm.etch`, `extcodecopy`, 긴 opaque `hex`
  calldata를 이용한 raw calldata smuggling을 금지합니다.

목표는 원본 transaction byte가 여전히 실행된다는 사실을 보이는 것이 아니라,
TraceExp가 lift한 artifact만으로 attack semantics를 재구성할 수 있음을
검증하는 것입니다.

## Final Result Output

agent는 최종 build/test 시도를 log에 남긴 뒤 마지막으로
`pipeline/agent_poc/result.json`을 작성합니다.

대표 schema:

```json
{
  "status": "pass",
  "forge_test_passed": true,
  "profit_token": "0x0000000000000000000000000000000000000000",
  "profit_delta_raw": "1234567890000000000",
  "blocker_reason": null
}
```

blocked case:

```json
{
  "status": "blocked",
  "forge_test_passed": false,
  "blocker_kind": "missing_protocol_semantics",
  "blocker_reason": "selector 0x12345678 at victim contract is unresolved after 4 forge-test iterations"
}
```
