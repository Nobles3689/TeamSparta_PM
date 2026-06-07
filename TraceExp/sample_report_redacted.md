# TraceExp Run Report 예시

## Transaction

| Field | Value |
| --- | --- |
| Chain | bsc |
| Tx | `0xREDACTED` |
| Block | `12345678` |
| Attacker | `0xATTACKER_REDACTED` |

## Pipeline Timing

| Stage | Duration |
| --- | ---: |
| 4.1 trace processing | 7.1s |
| 4.2 scope localization | 0.2s |
| 4.3 semantic lifting | 31.1s |
| 4.4 PoC synthesis + verification | 7m31s |
| 4.5 attack narrative | 1m51s |
| 5.1 root-cause analysis | 4m37s |

## PoC Reproduction

`pipeline/agent_poc/result.json`은 `status=pass`,
`forge_test_passed=true`를 보고합니다. 생성된 Foundry harness는 forked chain
state 위에서 profit oracle을 재현했습니다.

| Field | Value |
| --- | --- |
| Profit token | `0xTOKEN_REDACTED` |
| Profit delta raw | `17999880000` |
| Blocker | none |

## Attack Narrative

attack narrative는 TraceExp artifact만 사용해 생성됩니다.

- `pipeline/4_4/asset_deltas.json`
- `pipeline/agent_poc/attack_flow.md`
- `pipeline/4_3/fund_flows.json`
- `pipeline/4_3/pseudocode.txt`

외부 postmortem이나 public PoC는 사용하지 않습니다.

## Root-Cause Analysis

`pipeline/vuln_analysis/report.json`은 `analysis_status=complete`를
보고합니다. RCA는 취약한 contract/function path, 깨진 invariant, trigger
condition, 관측된 asset effect, patch direction을 식별합니다.

## Deliverables

- `final/run_summary.json`
- `final/REPORT.md`
- `final/PoC.sol`
- `final/asset_deltas.json`
- `final/fund_flows.json`
- `final/REASONING.md`
