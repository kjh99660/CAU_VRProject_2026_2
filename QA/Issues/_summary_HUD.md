# HUD 요약 (261202, WebSwingCourse 엔드리스, git 010d5a6)

방법: Play Mode에서 execute_code로 `TeleportTo`/`Restart`/`Die`/`SetMenuOpen` 호출, `EditorApplication.update` 콜백으로 HUD 라벨(리플렉션으로 distanceLabel 등)과 코스 값을 로그(콘솔 `HUDQA`). 에디터는 MCP 호출 사이에만 프레임이 진행되고 게임 시간(unscaledTime)은 실시간이라 호출 간격에 따라 revive/GameOver 타이머가 먼저 지나갈 수 있음.

| # | 시나리오 | 기대 | 결과 | 횟수 |
|---|---|---|---|---|
| 1 | N: 거리/BEST/LAST | 라벨 = RunDistance/BestDistance/LastRunDistance | z=300 → 300.0 m, z=520(리베이스, origin=504) → 520.0 m. Restart 후 LAST=이전 거리, BEST 유지 | 3/3 정상 |
| 2 | B: 해상도/데스크톱 vs VR | 데스크톱=OnGUI 박스, VR=월드 텍스트 | 844x442에서 박스·메뉴 버튼 겹침 없음(`HUD_02`). VR 월드 HUD가 시야 중앙을 가로지름 → **이슈 01**. VR 월드 HUD는 `GUI/Text Shader`라 벽 가림 없음 | 3/3 |
| 3 | B: 리베이스·리스폰 값 점프 | 거리 연속 | 리베이스 40프레임 동안 520.0 유지, 점프 없음. 낙하 사망 시 라벨 Lives가 최대 0.1 s 늦음(0.1 s 갱신 주기, 의도) | 3/3 정상 |
| 4 | A: 일시정지·메뉴 | HUD 유지, 값 고정 | SetMenuOpen(true) 시 HUD 유지 + 모드 버튼 표시(`HUD_02`). GameOver 패널은 데스크톱 HUD 박스와 일부 겹침(`HUD_04`, 경미) | 3/3 정상 |
| 5 | B: DangerVignette 경계 | failHeight 근처 임계 | DangerVignette는 BackWall 스폰 이벤트로만 재생(높이와 무관). 재생 중 intensity 0.45 plateau, 벽이 멈추면 Stop(Playing=False, mask off). failHeight(-13) 근접 경고는 없음 → 해당 시나리오는 설계상 비적용 | 2/2 |
| 6 | 낙하 후 revive 중복 사망 | 1회 사망=목숨 1 | 세션 초반 y=-14로 직접 이동 시 3회 연속 사망(GameOver), z=150/200에서 revive 직후 2번째 사망이 2회 관찰. 이후 z=0/150에서 재시도 시 단일 사망만. 호출 간 대기(수 초)와 `transform.position` 직접 이동의 영향 가능 | 0/3 재현 (미확정) |

이슈: 1건 (`Issues/261202_HUD_01.md`).
증거: `QA/Evidence/261202_HUD_01~04_*.png`.
미재현: #6 revive 직후 이중 사망(테스트 방식 유발 가능성, [추정]).
미검증: 실제 HMD, 해상도 변경(Game 뷰 크기 고정 844x442), 4K/DPI, 실제 F1/M 키 입력, run_tests 미실행. BEST는 세션 간 저장되지 않음(PlayerPrefs 없음, 설계 확인만).
