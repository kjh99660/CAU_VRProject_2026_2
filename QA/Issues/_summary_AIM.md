# AIM 요약 (261202, WebSwingCourse[엔드리스], git 010d5a6)

방법: Play Mode에서 `execute_code`로 `WebAimQuery.Find/FindPreview`(설정은 `Instantiate`한 복제본, 원본 에셋 미변경)를 5000m 떨어진 런타임 테스트 큐브(layer 8)로 호출. 실제 코스는 `TeleportTo`/`WebRope.TryAttach`/EditorApplication.update 샘플링. 씬 저장 없음, 테스트 오브젝트는 Play 종료 시 소멸.

기존 테스트: EditMode `WebAimTests` 13/13 통과. PlayMode `WebAimRuntimeTests`+`DesktopClickRuntimeTests` 3/3 통과(실패 0). 테스트 수정 없음.

| # | 시나리오 | 기대 | 결과 | 횟수 |
|---|---|---|---|---|
| 1 | N: 직접/0.5m 보정 | 큐브 가장자리에서 0.5m 이내 보정, 초과 Miss | 중심 0/0.2/0.4/0.6(가장자리 0.35) hit, 0.8(0.55)·1.2 miss | 1/1 (단일 스윕) |
| 2a | B: 전경 비-attachable 벽 | 가려진 후보 거부 | 직격·보정 모두 miss, 벽 제거 시 hit | 1/1 |
| 2b | B: 16칸 포화 | 가시 후보 있으면 보정 | 15개 hit, 16/17/25개 miss → 이슈 02(합성 한정) | 1/1, 실제 씬 0/720 |
| 3a | B: attachable 트리거·Ignore Raycast 레이어가 앞에 있음 | 무시하고 뒤 표면 연결 | 직격·보정(0.7) hit T | 1/1 |
| 3b | B: Ignore Raycast 레이어만 있음 | Miss | miss | 1/1 |
| 3c | B: 최대 거리 경계 | — | 의도된 동작으로 판정(PHYSICS_01 삭제), 중복 안 함 | - |
| 3d | B: 직격이 min(1m) 이내 attachable | 거부, 보정 없음 | miss | 1/1 |
| 4 | A: aimPreviewRate 15/5, 빠른 시점 이동 | 프리뷰 = 발사 | 프리뷰 none/A, 발사 B → 이슈 01 | (a) 6/6, (b) 3/3 |
| 5 | B: 원점 이동(512) | 캐시 초기화, 줄 일관 | 실제 rebase 시(t=0.88, origin 0→504) 앵커 z 520→16, 콜라이더 거리 0.000, 줄 유지. `ShiftOrigin` 후 `hasCachedHit` True→False | 1/1 (실제 rebase) + 1/1 (리플렉션) |

이슈: 2건 (`261202_AIM_01.md`, `_02.md`).
비이슈 관찰: `WebRope.ShiftOrigin`은 단일 `aimMarker`를 이동하지 않으나 매 LateUpdate에서 재배치되어 영향 없음.
미재현/미검증: 포화는 실제 코스 지오메트리에서 미재현. 실제 HMD/마우스 입력 경유 프리뷰 깜빡임 체감, 스크린샷/영상, 원점 이동 직후 1프레임 마커 위치 미검증.
