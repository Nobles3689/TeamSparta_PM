# TraceExp LLM Agent Pipeline 발췌본

이 포트폴리오는 TraceExp 전체 저장소 중 공개 가능한 일부만 발췌한
자료입니다. 전체 저장소에는 보안 분석 파이프라인 코드, case 데이터,
실험 산출물이 포함되어 있어 첨부하지 않았습니다.

TraceExp는 온체인 exploit transaction을 분석하는 end-to-end 파이프라인입니다.
EVM execution trace를 구조화된 evidence로 변환한 뒤, LLM agent를 사용해
whitebox Foundry PoC, 공격 narrative, root-cause analysis를 생성합니다.

핵심 설계는 LLM agent가 raw trace나 unconstrained context 위에서 직접
작동하지 않도록 한 것입니다. 앞단의 deterministic stage가 먼저
pseudocode, asset delta, selector/address label, PoC context 같은
trace-derived artifact를 만들고, LLM은 그 artifact만 읽어 작업합니다.
이후 산출물은 Foundry test와 구조화된 status file로 검증됩니다.

아래 첨부 파일은 LLM 기반 서비스 구축 경험과 직접 관련된 구현 및 산출물입니다.

## 첨부 파일

### 1. [stage_4_4_orchestrator_excerpt.py](./stage_4_4_orchestrator_excerpt.py)

Stage 4.4 PoC synthesis + verification 흐름을 보여주는 코드입니다.

주요 포인트:

- deterministic artifact를 Codex skill에 전달하는 orchestration
- prepared fork / RPC 처리
- 모델 호출, event logging, token accounting
- LLM 산출물을 `pass`, `partial`, `blocked`, `failed` 상태로 검증

### 2. [traceexp_output_poc_agent_spec_excerpt.md](./traceexp_output_poc_agent_spec_excerpt.md)

Foundry PoC 생성을 위한 agent contract 문서입니다.

주요 포인트:

- 허용/금지 input artifact 정의
- closed-world constraint와 replay 방지 규칙
- build/test 반복 요구사항
- blocker semantics 정의

### 3. [stage_4_5_narrator_excerpt.py](./stage_4_5_narrator_excerpt.py)

Closed-world attack narrative 생성 stage 코드입니다.

주요 포인트:

- trace-derived artifact만 사용하는 narrative 생성
- output validation
- token-usage parsing

### 4. [sample_run_summary_redacted.json](./sample_run_summary_redacted.json)

Machine-readable 서비스 산출물 예시입니다.

주요 포인트:

- pipeline 실행 결과 요약
- stage별 상태와 검증 결과 표현
- 민감 정보가 제거된 redacted output 예시

### 5. [sample_report_redacted.md](./sample_report_redacted.md)

사람이 읽는 report format 예시입니다.

주요 포인트:

- transaction, pipeline timing, PoC reproduction 요약
- attack narrative와 root-cause analysis 출력 형식
- 최종 deliverables 정리