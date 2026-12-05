# INPUT 요약 (261202, WebSwingCourse 엔드리스, git 010d5a6)

방법: Play Mode에서 InputSystem.QueueStateEvent(+InputSystem.Update())로 Mouse/Keyboard 상태를 주입. 에디터가 포커스를 잃으면 디바이스 상태가 리셋되어 일부 입력이 유실되므로 같은 호출에서 Update()까지 실행. 에디터 프레임은 MCP 호출 사이에만 진행되어 시간 의존 결과가 호출 간격에 영향받음.

| # | 시나리오 | 기대 | 결과 | 횟수 |
|---|---|---|---|---|
| 1 | N: 좌/우클릭 발사·재클릭 해제, Space, WASD, T/R | 클릭 토글 attach/release | 정상 (attached → "Released"), T/R 재시작 정상 | 3/3 정상 |
| 2 | B: Esc 후 클릭 | 클릭이 잠금 복구 + 발사 동시 | `ReleaseDesktopCapture` 후 클릭 → Locked + Attached: Left. [제한] Esc 키는 에디터가 커서를 처리해 주입 불가, 같은 메서드 직접 호출로 대체 | 3/3 정상(대체) |
| 3 | B: P 일시정지 중 클릭/발사/Space/W | 무시, 속도 0 | 클릭·Space·W 모두 무시(pend 0, v=0). R은 재시작+메뉴 닫힘(설계) | 3/3 정상 |
| 4 | A: 좌우 동시/교대 연타 | 크래시 없음, FIFO | 동시 클릭: 큐 2개, 오른손 우선 attach. 20연타 교대: 20회 성공, 콘솔 에러 없음 | 3/3 정상 |
| 5 | A: R/T 연타, 사망 복귀 중 입력 | 안정 | R/T x10: RunVersion +1만 증가(첫 Restart의 TeleportTo가 큐 비움, 의도). 페이드 중 클릭은 `input.Clear()`로 삭제(재클릭 필요, 의도된 동작 [추정]) | 3/3 정상 |
| 5b | 사망 동결 중 P | 동결 유지 | **GameOver/Reviving에서 P가 동결을 풀음 → 이슈 01** | 3/3 (GameOver), 1/1 (Reviving) |
| 6 | B: Backspace 안전중단 중 입력 | 메뉴 유지, 입력 무시 | Backspace x3 안정(menu=True paused=True), 클릭/Space 무시, P로 재개 후 attach 정상 | 3/3 정상 |

이슈: 1건 (`Issues/261202_INPUT_01.md`).
미검증: 실제 XR 트리거·HMD 입력, 실제 Esc 키 이벤트(에디터 의존), 포커스 상실(HandleApplicationFocus) 경로 입력, run_tests 미실행.
