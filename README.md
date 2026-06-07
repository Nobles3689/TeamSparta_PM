# 팀 스파르타 PM 지원 포트폴리오 코드 발췌

이 저장소는 팀 스파르타 PM 지원 자료로 제출하기 위해 정리한 포트폴리오 발췌본입니다.
전체 프로젝트를 그대로 포함하기보다, LLM 기반 서비스 구현 경험을 보여줄 수 있는
핵심 코드와 산출물만 선별했습니다.

포함된 자료는 두 가지입니다.

| 디렉터리 | 주제 | 요약 |
| --- | --- | --- |
| [`Strategic_Message`](./Strategic_Message) | Unity RTS 자연어 명령 시스템 | 사용자의 자연어 전략 명령을 LLM으로 해석하고, 정형 응답을 파싱해 스쿼드 명령 큐와 UnityEvent 기반 실행 흐름으로 연결한 구현 발췌입니다. |
| [`TraceExp`](./TraceExp) | 온체인 exploit 분석 LLM agent pipeline | EVM execution trace에서 생성한 deterministic artifact를 바탕으로 whitebox Foundry PoC, 공격 narrative, root-cause analysis를 생성하는 분석 파이프라인 발췌입니다. |

## 1. Strategic Message

[`Strategic_Message`](./Strategic_Message)는 Unity RTS 게임에서 자연어 명령을
게임 내부 명령으로 변환하는 서비스 파이프라인입니다.

핵심 흐름은 다음과 같습니다.

```text
자연어 입력
-> LLM 정형 응답
-> Command 객체 파싱
-> 스쿼드 명령 큐 등록
-> UnityEvent 기반 실행
-> UnitState 변경
```

이 발췌본은 단순히 ChatGPT API를 호출하는 코드가 아니라, LLM의 자유로운 출력을
게임 로직이 처리 가능한 중간 표현으로 제한하고 검증하는 구조에 초점을 둡니다.

주요 파일:

- `ChatGPTCommandServiceExcerpt.cs`: Unity UI 입력과 OpenAI API 호출, 응답 처리 연결
- `PromptDesignExcerpt.cs`: LLM 출력 스키마와 행동 코드 정의
- `CommandParserExcerpt.cs`: 정형 응답을 `Command` 객체로 변환
- `SquadCommandDispatcherExcerpt.cs`: 스쿼드별 명령 큐 등록과 이벤트 발생
- `SquadControllerExecutionExcerpt.cs`: 이동, 공격, 대기, 정비, 지원, 복귀 실행

## 2. TraceExp

[`TraceExp`](./TraceExp)는 온체인 exploit transaction을 분석하는 end-to-end
파이프라인 발췌본입니다. EVM execution trace를 구조화된 evidence로 변환한 뒤,
LLM agent를 사용해 whitebox Foundry PoC와 공격 narrative를 생성합니다.

핵심 설계는 LLM agent가 raw trace나 무제한 context를 직접 읽지 않도록 제한하는
것입니다. 앞단의 deterministic stage가 먼저 pseudocode, asset delta,
selector/address label, PoC context 같은 artifact를 만들고, LLM은 이 artifact만
읽어 작업합니다.

주요 파일:

- `stage_4_4_orchestrator_excerpt.py`: PoC synthesis와 Foundry 검증 orchestration
- `traceexp_output_poc_agent_spec_excerpt.md`: PoC 생성 agent contract와 제약 조건
- `stage_4_5_narrator_excerpt.py`: closed-world attack narrative 생성 stage
- `sample_run_summary_redacted.json`: machine-readable 실행 요약 예시
- `sample_report_redacted.md`: 사람이 읽는 report format 예시

## 공통적으로 보여주고자 한 역량

두 발췌본은 도메인은 다르지만 같은 문제의식을 공유합니다.

- LLM 출력을 서비스 도메인에 맞는 안정적인 중간 표현으로 변환
- 프롬프트, parser, validator, runtime workflow를 함께 설계
- 모델 응답을 그대로 신뢰하지 않고 후속 검증 단계로 연결
- 사람이 읽는 결과물과 기계가 판정할 수 있는 상태 파일을 함께 구성
- 실제 서비스 흐름 안에서 실패, blocker, 재시도, 검증 결과를 추적 가능하게 기록

## 참고

이 저장소의 코드는 공개 가능한 부분만 발췌한 자료입니다. 일부 파일은 단독 실행용
전체 프로젝트가 아니라 구현 방식과 설계를 설명하기 위한 excerpt입니다. 민감한
case data, API key, RPC endpoint, 전체 Unity project, 전체 TraceExp pipeline
repository는 포함하지 않았습니다.
