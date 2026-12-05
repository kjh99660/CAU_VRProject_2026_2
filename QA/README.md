# QA 결과 요약 (261202)

환경: Unity 6000.3.26f1, bundleVersion 1.0, git 010d5a6. 모든 검증은 에디터 Play Mode + Unity MCP 기준이며, 입력은 InputSystem 상태 주입 또는 메서드 직접 호출로 대체한 경우가 많다(각 이슈 파일 참고). 계획: [00_QA_Plan.md](00_QA_Plan.md)

## 테마별 표
| 테마 | 시나리오 수 | 이슈 수 | 재현하지 못한 시나리오 | 기존 테스트 |
|---|---|---|---|---|
| INPUT | 7 | 1 | 0 | 미실행 |
| PHYSICS | 7 | 2 | 1 (PHYSICS_03) | Edit 6/6, Play 2/2 |
| AIM | 9 | 2 | 1 (최대 거리 경계: 의도된 동작으로 판정되어 이슈 삭제) | Edit 13/13, Play 3/3 |
| ENDLESS | 8 | 0 | 0 (결함 미발견) | 미실행 |
| GIMMICK | 12 | 3 | 3 (MovingPlatform 위 착지, ToggleWall 몸 위 전환, 리바이브 페이드 중 원점 이동) | 미실행 |
| HUD | 6 | 1 | 1 (낙하 부활 직후 2차 사망, 테스트 방식 문제로 [추정]) | 미실행 |
| COMFORT | 8 | 3 | 1 (원점 이동 시 비네팅 튐) | Edit 4/4, Play 1/1 |
| AUDIO | 8 | 3 | 1 (AudioSource 누수: 400회에서 증가 없음) | 미실행 |
| RENDER | 5 | 2 | 0 | 미실행 |
| 합계 | 70 | 17 | 8 | |

2026-12-02 사용자 판정으로 PHYSICS_01(최대 거리 밖 조준 시 보정 연결)과 AUDIO_01(연결 실패 시 무음)은 의도된 동작이라 이슈에서 삭제했다. 번호는 재배정하지 않았다(PHYSICS_01, AUDIO_01 결번).

## 이슈 목록
| 파일 | 요약 |
|---|---|
| [261202_INPUT_01](Issues/261202_INPUT_01.md) | 게임오버/부활 연출 중 P로 일시정지 토글하면 모션이 풀려 계속 낙하 |
| [261202_PHYSICS_02](Issues/261202_PHYSICS_02.md) | 지면에서 낮은 벽에 연결 시 floorReel이 플레이어를 발판 아래로 끌어내림 (의도일 수 있음) |
| [261202_PHYSICS_03](Issues/261202_PHYSICS_03.md) | 비활성 WebRopeLR이 WebRope와 중복 구현 (미재현, 정적 추정) |
| [261202_AIM_01](Issues/261202_AIM_01.md) | 프리뷰 캐시(기본 66ms)로 마커가 사라지거나 발사 대상과 다른 표면을 가리킴 |
| [261202_AIM_02](Issues/261202_AIM_02.md) | 스윕 충돌체 16개 이상이면 보정 실패 (합성 상황만, 실제 코스에선 최대 2개) |
| [261202_GIMMICK_01](Issues/261202_GIMMICK_01.md) | Moving Anchor에 건 줄의 고정점이 앵커를 따라가지 않음 |
| [261202_GIMMICK_02](Issues/261202_GIMMICK_02.md) | 일시정지 중에도 ToggleWall/MovingPlatform이 계속 동작 |
| [261202_GIMMICK_03](Issues/261202_GIMMICK_03.md) | 씬에 직접 배치한 레이저에서 사망 시 레이저 위 부활 → 연속 사망 (GimmickTestScene) |
| [261202_HUD_01](Issues/261202_HUD_01.md) | VR 월드 HUD의 BEST/LAST 줄이 시야 중앙을 가로지름 (데스크톱 시뮬레이션) |
| [261202_COMFORT_01](Issues/261202_COMFORT_01.md) | 이동 중 M 전환 시 비네팅 강도가 한 프레임에 0으로 떨어짐 |
| [261202_COMFORT_02](Issues/261202_COMFORT_02.md) | F8 연타 시 CSV가 제한 없이 쌓이고 종료 세션 데이터가 재내보내짐 |
| [261202_COMFORT_03](Issues/261202_COMFORT_03.md) | enterRate/restoreRate가 NaN이면 비네팅 값이 NaN 고정 (낮은 심각도) |
| [261202_AUDIO_02](Issues/261202_AUDIO_02.md) | 웹 해제 사운드 없음 |
| [261202_AUDIO_03](Issues/261202_AUDIO_03.md) | 일시정지·사망·게임오버 중 wind 루프가 정지되지 않음(volume 0) |
| [261202_AUDIO_04](Issues/261202_AUDIO_04.md) | 같은 프레임 양손 attach가 사운드 1회로 합쳐짐 |
| [261202_RENDER_01](Issues/261202_RENDER_01.md) | 기믹 풀 프리웜 부족으로 주행 중 Instantiate 발생 (텔레포트로 유발) |
| [261202_RENDER_02](Issues/261202_RENDER_02.md) | Ultra 품질 URP 설정에 XRScreenEffects 렌더러가 없어 안개·비네트 미표시 |

테마별 상세 표: `Issues/_summary_[테마].md`. ENDLESS는 이슈 없음(`_summary_ENDLESS.md`).

## 수정 우선순위
판단 기준 (QA 리드 결정):
- **높음**: 실제 코스의 일반 플레이에서 재현되고, 핵심 조작·물리가 어긋나거나 진행/기록 흐름이 망가지는 이슈. 플레이어가 바로 체감한다.
- **중간**: 재현은 확실하지만 특정 상황·조작·설정에서만 발생하거나, 비주얼/편의/VR 가독성이 떨어지는 이슈. 또는 테스트 씬/특정 품질 설정 한정이라 출시 경로 영향이 제한적인 이슈.
- **낮음**: 연출 누락, 비정상 입력·설정값, 합성 상황에서만 재현되는 이슈, 미재현(정적 추정) 이슈. 게임 진행에 영향이 거의 없다.

| 우선순위 | 이슈 | 판단 근거 |
|---|---|---|
| 높음 | [INPUT_01](Issues/261202_INPUT_01.md) | 게임오버/부활 연출 중 P 한 번으로 낙하가 재개됨(3/3). 기본 코스에서 일반 키 입력으로 발생 |
| 높음 | [GIMMICK_01](Issues/261202_GIMMICK_01.md) | Moving Anchor 고정점이 따라가지 않음. 줄 물리가 기믹의 존재 이유와 어긋남(원인이 코드 구조) |
| 중간 | [RENDER_02](Issues/261202_RENDER_02.md) | Ultra 품질에서 안개·비네트 미표시. 품질 설정 선택에 따라 시각 경험이 달라짐 (단, 기기 기본 품질은 미확인) |
| 중간 | [HUD_01](Issues/261202_HUD_01.md) | VR HUD가 시야 중앙을 가림. 데스크톱 시뮬레이션이라 실제 HMD 확인 필요 |
| 중간 | [GIMMICK_02](Issues/261202_GIMMICK_02.md) | 일시정지 중 ToggleWall/MovingPlatform 계속 동작. 정책 불일치 |
| 중간 | [COMFORT_01](Issues/261202_COMFORT_01.md) | M 전환 시 비네팅이 한 프레임에 0으로 떨어짐. 멀미 완화 기능이 순간 해제됨 |
| 중간 | [RENDER_01](Issues/261202_RENDER_01.md) | 기믹 풀 부족으로 주행 중 Instantiate. 텔레포트로 유발했으므로 실제 영향은 장비 측정 필요 |
| 낮음 | [PHYSICS_02](Issues/261202_PHYSICS_02.md) | floorReel 끌어내림. 의도된 동작일 수 있음 (기획 확인 필요) |
| 낮음 | [AUDIO_03](Issues/261202_AUDIO_03.md) | 정지 중 wind 소스가 volume 0으로 재생됨. 들리지 않음 |
| 낮음 | [AIM_01](Issues/261202_AIM_01.md) | 프리뷰 마커가 최대 66ms 낡은 값을 보여 발사 대상과 어긋날 수 있음. 보정 반경 0.5m 안에 후보가 둘 이상인 드문 배치에서만 발생하고, 실제 발사는 항상 새로 계산되어 연결 결과 자체는 정상 (메서드 직접 호출로만 확인) |
| 낮음 | [GIMMICK_03](Issues/261202_GIMMICK_03.md) | 수동 배치 레이저(테스트 씬)에서만 발생. 레이저 높이를 인위로 맞춰 재현했고, 본 코스 풀 레이저는 정상 |
| 낮음 | [AUDIO_02](Issues/261202_AUDIO_02.md) | 웹 해제 사운드 없음 (연출 누락) |
| 낮음 | [AUDIO_04](Issues/261202_AUDIO_04.md) | 같은 프레임 양손 attach 사운드 합쳐짐 |
| 낮음 | [COMFORT_02](Issues/261202_COMFORT_02.md) | F8 연타로 CSV 누적. 연구용 기능이라 플레이에 영향 없음 |
| 낮음 | [COMFORT_03](Issues/261202_COMFORT_03.md) | 튜닝값이 NaN일 때만 발생. 잘못된 설정 입력 한정 |
| 낮음 | [AIM_02](Issues/261202_AIM_02.md) | 충돌체 16개 이상이어야 발생. 실제 코스는 최대 2개(합성 상황) |
| 낮음 | [PHYSICS_03](Issues/261202_PHYSICS_03.md) | 비활성 코드 중복. 미재현(정적 추정) |

우선순위는 에디터 측정과 코드 분석 기준이며, 실제 HMD·기기 검증 후 조정될 수 있다.

## 규칙 이탈 / 부작용 기록 (투명성)
- COMFORT: F8 CSV 내보내기를 직접 실행해 프로젝트 밖 `C:\Users\HOME2\AppData\LocalLow\DefaultCompany\My project\ComfortSessions`에 CSV 약 50개가 생성됨(113→163개). `QA/` 밖 쓰기이므로 필요 시 사용자가 삭제할 것.
- HUD: `manage_camera` 스크린샷이 `Assets/Screenshots`에 쓰여 `QA/Evidence/`로 이동하고 폴더·.meta를 삭제함(최종적으로 Assets에 잔존물 없음).
- `ProjectSettings/EditorSettings.asset`의 `m_EnterPlayModeOptions`가 0→1로 바뀐 것이 발견되어 `git checkout`으로 복구함. 원인은 에이전트 또는 에디터 [추정]. 현재 `git status`는 `QA/`만 변경으로 표시.
- 씬/프리팹은 저장하지 않음.

## 미검증 / 테스트하지 못한 영역
- **실제 HMD 착용감, 장비(Quest 등) FPS, 컨트롤러 매핑(OpenXR 프로필): 미검증.** 멀미 체감도 미검증.
- 실제 키보드/마우스 입력 경로: Esc, R/T, F1/M 등은 상태 주입 또는 메서드 호출로 대체.
- 포커스 손실, 해상도/DPI 변경(Game 뷰 844x442 고정), 실제 청취 품질.
- 실제 스윙으로 장시간 주행(텔레포트·자동조종으로 대체), 앵커 구간이 창 밖으로 나가는 실상황.
- MovingPlatform 위 탑승(프리팹에 탑승 가능한 발판 없음), ToggleWall이 몸 위에서 전환.
- `EndlessSceneBuilder` 메뉴(씬을 저장하므로 미실행), `WebSwingValidation`/`_Recovery/0` 외 회귀 전체.
- 기기 GC 측정(에디터 ProfilerRecorder만).
- `koseongboy/WebSwingCourse.unity`는 구버전 백업으로 확인됨(빌드 미포함, Sound/WebRopeLR/XRScreenEffects 등 없음).
