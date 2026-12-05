# GIMMICK 요약 (261202, WebSwingCourse + GimmickTestScene, Unity 6000.3.26f1, git 010d5a6)

방법: Play Mode에서 `execute_code`로 `TeleportTo`/`RefreshForPlayer`/`WebRope.TryAttach`/`Die`/리플렉션 호출, `EditorApplication.update`로 샘플링. 랜덤 구간 의존을 줄이려 `randomSeed=1234`를 런타임에서 사용. Assets/씬 수정·저장 없음. 기존 테스트는 실행하지 않음.

이슈: 3건 (`261202_GIMMICK_01.md`~`03.md`). 로그: `QA/Evidence/261202_GIMMICK_logs.md`

| # | 시나리오 | 기대 | 결과 | 횟수 |
|---|---|---|---|---|
| 1 | B: FragileAnchor 연결 중 파괴 | destroyDelay 후 줄 해제, 블록 비활성 | 5.02s(delay 5) 파괴, "Fragile anchor broke", 낙사 후 부활 | 3/3 정상 |
| 1b | FragileAnchor A→B 재연결 | A 파괴가 B 줄을 끊지 않음 | A 5.01s 파괴, B 유지 후 7.01s 파괴 | 1/1 정상 |
| 2 | B: MovingPlatform 연결 | 줄이 발판과 동반 | rope.Anchor 고정, 발판과 최대 11.5m 어긋남 | 1/1 이슈 01 |
| 3 | MovingPlatform 위 착지/탑승 | 플레이어 동반 | 프리팹에 서는 발판 없음(Moving Anchor는 y=22 머리 위 앵커), 미검증 | 0/0 |
| 4 | B: 레이저 사망 → 부활 위치 | 실행 시작 − 6m | 4개 복사본 모두 z=-4(2−6) | 4/4 정상 |
| 4b | 수동 배치 레이저 사망 | 동일 | 사망 위치 그대로 부활, 연속 사망 | 3/3 이슈 03 |
| 5 | B/A: R/T 기믹 위 | 상태 초기화 | T로 Fragile elapsed 3.0→0, 색 원복, 줄 해제 | 1/1 정상 |
| 5b | BackWall 접촉 | 즉시 GameOver | 3.6s에 GameOver(cause BackWall, lives 0) | 1/1 정상 |
| 5c | BackWall 근접 부활 | 벽을 부활점 −20m로 | front −8 → −20 | 1/1 정상 |
| 6 | A: repeatCount·풀 재사용 | OnEnable 초기화 | Break된 Fragile 4개 재사용 후 복구, Laser 5회 재사용 라인 1/1 유지·높이 재추첨 | 각 1/1, 5/5 정상 |
| 7 | 일시정지 중 기믹 | 모두 정지 | ToggleWall·MovingPlatform만 계속 진행 | 각 1/1 이슈 02 |
| 8 | HeightAdjuster(HighBarrier) | y 적용 | 런타임 값 = 설정 y (-5, -20), 이상 없음. 런타임 y 변경 시 재적용 없음(에디터 전용 OnValidate) | 1/1 정상 |

콘솔 error/warning 0건.

미재현/미검증: ToggleWall이 플레이어 위로 켜질 때 끼임(미시도), 실제 VR/마우스 클릭 경로의 R/T 입력(메서드 직접 호출), MovingPlatform 위 착지(해당 프리팹 없음), 부활 페이드 중 rebase, 스크린샷/영상. 참고: `ProjectSettings/EditorSettings.asset`이 git에서 수정 상태이나 이 테마에서 건드리지 않음.
