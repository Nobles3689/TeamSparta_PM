# Strategic Message - LLM 기반 RTS 명령 시스템

Unity RTS 게임에서 사용자의 자연어 전략 명령을 LLM으로 해석하고, 게임 내부의 스쿼드 행동 명령으로 변환한 구현 발췌입니다.

이 포트폴리오의 핵심은 단순한 ChatGPT API 호출이 아니라, `자연어 입력 -> LLM 정형 응답 -> Command 객체 파싱 -> 스쿼드 명령 큐 등록 -> UnityEvent 기반 실행 -> UnitState 변경`으로 이어지는 서비스 파이프라인입니다.

## 첨부 코드

### 1. [ChatGPTCommandServiceExcerpt.cs](./ChatGPTCommandServiceExcerpt.cs)

Unity UI 입력값을 OpenAI Chat Completion API로 전달하고, LLM 응답을 받은 뒤 게임 명령 처리 흐름으로 연결하는 코드입니다.

주요 포인트:

- API 응답 대기 중 입력 UI 비활성화로 중복 요청 방지
- 첫 요청에 프롬프트를 함께 전달해 LLM 출력 형식 고정
- 응답 수신 후 파싱 및 스쿼드 명령 전달 흐름 호출

### 2. [PromptDesignExcerpt.cs](./PromptDesignExcerpt.cs)

LLM이 자유 문장이 아니라 게임 로직이 처리 가능한 형식으로 응답하도록 설계한 프롬프트 발췌입니다.

주요 포인트:

- `[명령 개수][좌표][방향][행동][스쿼드]` 출력 스키마 정의
- 정지, 이동, 대기, 공격, 정비, 지원, 복귀 등 행동 코드화
- "조금", "많이", "3시 방향" 같은 자연어 표현을 수치/좌표로 제한
- 다중 명령 예시를 넣어 출력 일관성 강화

### 3. [CommandParserExcerpt.cs](./CommandParserExcerpt.cs)

LLM 응답 문자열을 정규식으로 파싱해 `Command` 객체 리스트로 변환하는 코드입니다.

주요 포인트:

- LLM 응답에서 숫자 값 추출
- 좌표, 방향, 행동 코드, 스쿼드 번호를 도메인 객체로 변환
- 정의된 행동 코드만 실행 대상으로 등록해 안정성 확보

### 4. [SquadCommandDispatcherExcerpt.cs](./SquadCommandDispatcherExcerpt.cs)

파싱된 `Command`를 특정 스쿼드 또는 전체 스쿼드에 전달하는 코드입니다.

주요 포인트:

- `squad == 0`을 전체 스쿼드 명령으로 처리
- 각 스쿼드의 `receivedCommands` 큐에 명령 등록
- UnityEvent로 명령 수신 이벤트 발생

### 5. [SquadControllerExecutionExcerpt.cs](./SquadControllerExecutionExcerpt.cs)

스쿼드가 명령 큐를 읽고 이동, 공격, 대기, 정비, 지원, 복귀를 실행하는 코드입니다.

주요 포인트:

- `receivedCommands`와 `reservedCommands`를 분리한 큐 기반 처리
- 정지 명령 우선 처리
- 행동 코드별 코루틴 실행
- 명령 완료 이벤트를 기준으로 다음 명령 순차 실행

## 자기소개서와 연결되는 기술 경험

이 구현을 통해 LLM 기반 서비스에서 중요한 것은 모델을 호출하는 것 자체가 아니라, 모델 출력을 서비스 도메인에 맞는 안정적인 중간 표현으로 변환하는 것임을 경험했습니다. LLM의 자유로운 응답을 그대로 게임 로직에 연결하지 않고, 프롬프트 스키마, 정규식 파싱, `Command` 객체, 큐 기반 실행 구조를 통해 Unity RTS 시스템이 처리 가능한 명령 파이프라인으로 설계했습니다.
