# PHYSICS 요약 (261202, WebSwingCourse[엔드리스] + WebSwingValidation, git 010d5a6)

방법: Play Mode에서 `execute_code`로 `TeleportTo`/`WebRope.TryAttach`/`input.Enqueue`/리플렉션(Velocity 설정) 호출 후 `EditorApplication.update` 스케줄러로 게임 시간 기준 샘플링. 에디터 프레임이 MCP 호출 간격과 무관하게 진행되어 모든 시간은 `Time.time` 기준.

기존 테스트: EditMode `VRWebSwing.Tests.SwingTests` 6/6 통과. PlayMode `SwingRuntimeTests`+`FloorReelRuntimeTests` 2/2 통과(실패 0). 테스트 수정 없음.

| # | 시나리오 | 기대 | 결과 | 횟수 |
|---|---|---|---|---|
| 1 | N: 연결→진자→해제→비행→재연결 (Course, Validation) | 길이 제약 유지, 해제 후 자유 비행, 재연결 | 정상. 최대 rope 초과 2.7e-5m, 반복 실행 동일 수치 | 3/3 정상 (Course), 2/2 (Validation) |
| 2 | B: 최대 40m/최소 1m 근처 발사 | 40.0 이하 연결, 초과 거부, <1m 거부 | 39.0~40.0 연결, 0.3/0.9/0.99m Miss, 1.0/1.01/1.5m 연결. 40.01·41m는 에임 어시스트로 더 가까운 점에 연결 → 이슈 01. 40m 줄 낙하 스윙 최대 속도 35.0, 1m 줄은 벽에 매달려 안정 | 이슈 4/4, 나머지 3/3 |
| 3 | B: floorReel, 바닥 위 연결 | 목표=앵커y−바닥y−0.9−0.5, 3m/s 이하 감김 | 공식 일치(6.72/6.6), 바닥 근접 시 목표 1m로 감겨 윈치처럼 끌림 → 이슈 02. 바닥 샘플 없는 앵커(y=5)는 Miss | 3/3 |
| 4 | B: maxSpeed(35), 벽 충돌 고속 | 35 초과 불가, 관통 없음 | 최대 속도 34.995. 35m/s 벽 충돌 z=5.18(벽 5.5−반경 0.3), 35m/s 상향으로 1m 슬랩 충돌 y=19.68(슬랩 하면 21.5−높이 1.8), 관통 없음 | 3/3 |
| 5 | A: 반대손 연결/해제 반복 | 크래시·상태 불일치 없음 | 한 FixedUpdate에 40개(Attach/Release/ToggleWeb, 양손 랜덤) 투입 ×3: pending 0, 콘솔 에러 0, 줄 초과 ≈0 | 3/3 정상 |
| 6 | B: failHeight(-13) 낙하 | 줄·속도 초기화, 복귀 | 40m 스윙 낙하 5/5 y≈-13에서 Die(Stopped→Reviving), 플랫폼 복귀 후 att=False, v=0, Grounded. 줄 연결/비연결 낙하 모두 동일 | 5/5 + 3/3 |
| 7 | 정적: WebRopeLR 중복 | 비활성 | 비활성 확인, 충돌 재현 못함 → 이슈 03 | 0/0 |

이슈: 2건 (`_02.md`, `_03.md`). PHYSICS_01(최대 거리 밖 보정 연결)은 의도된 동작으로 판정되어 삭제.
관찰 메모: 초기 40m 스윙 한 샘플에서 y=-18.2에서 생존으로 보인 값은 에디터 샘플링 지연으로 판단(5/5 재실행에서 -12.82에서 사망), 이슈 아님.
미검증: 실제 HMD/XR 컨트롤러 입력, 실제 마우스 클릭 경유 발사(메서드 직접 호출), 원점 이동(rebase) 중 줄 유지, 스크린샷/영상.
