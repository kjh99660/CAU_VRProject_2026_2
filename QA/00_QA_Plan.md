# QA 계획 (261202)

## 0단계 점검 결과
- Unity MCP 연결됨 (manage_editor/scene, read_console, run_tests, manage_components 등 사용 가능). 활성 씬 `Assets/_Recovery/0.unity`.
- 콘솔 에러 0건 (컴파일 에러 없음).
- 버전: Unity 6000.3.26f1, bundleVersion 1.0, git 010d5a6
- [참고] 루트 README 본문은 인코딩이 깨져 보임(UTF-8 출력 이슈 가능). `Assets/VRWebSwing/README.md`는 아직 정독 전.
- 서브에이전트의 MCP 사용 가능 여부는 첫 호출에서 확인.

## 씬 확인
| 씬 | 크기 | 비고 |
|---|---|---|
| `Scenes/WebSwingCourse.unity` | 119KB | **빌드 설정 포함(유일)**. 기본 QA 대상 |
| `Scenes/koseongboy/WebSwingCourse.unity` | 86KB | 동명 사본, 빌드 미포함. 구버전/브랜치용 [추정]. 2단계에서 차이 확인 |
| `Scenes/koseongboy/GimmickTestScene.unity` | 84KB | 기믹 테스트 |
| `Scenes/WebSwingValidation.unity` | 121KB | 회귀용 (11/04 이후 미수정) |
| `_Recovery/0.unity` | 11KB | 복구 씬, WebRopeLR 활성 |

## 테마 (제안)
시나리오 규칙: N=정상, B=경계, A=악용/연타. 모든 시나리오 최소 3회 시도.

### 1. INPUT — 컨트롤/입력
- 파일: SwingInput.cs, SwingCourse.cs, SwingSettings.cs
- 씬: WebSwingCourse
1. N: 좌/우 클릭 발사·재클릭 해제, WASD·Space
2. B: 마우스 잠금 해제(Esc) 상태 클릭 / 재클릭 시 잠금+발사 동작
3. B: 일시정지(P/F1) 중 클릭·발사
4. A: 양손(좌우) 번갈아 연타, 같은 프레임 동시 발사
5. A: R/T 연타, 낙하 복귀 중 입력
6. B: Backspace 안전중단 중 입력

### 2. PHYSICS — 스윙·거미줄 물리
- 파일: SwingMotor, WebRope, WebRopeLR, RopeMath, SwingMotionMath, SwingSettings
- 씬: WebSwingCourse, WebSwingValidation; 기존 PlayMode 테스트
1. N: 연결→진자→해제→비행→재연결
2. B: 최대 길이(40m)/최소 길이(1m) 근처 발사
3. B: 바닥 근접 자동 단축(floorReel), 바닥 위 연결
4. B: maxSpeed(35) 초과 시 속도 제한, 벽 충돌 고속
5. A: 줄 연결 중 즉시 반대손 연결/해제 반복
6. B: failHeight(-13) 낙하 시 복귀 상태(줄·속도 초기화)

### 3. AIM — 조준 보정
- 파일: WebAimQuery, WebRope, WebRopeLR, SwingSettings
- 씬: WebSwingCourse; EditMode WebAimTests, PlayMode WebAimRuntimeTests
1. N: 직접 조준 / 보정 반경 0.5m 내 후보
2. B: 후보 사이 장애물·연결 불가 벽, 16칸 후보 배열 포화
3. B: 최대 거리 경계, Ignore Raycast 레이어/트리거
4. A: aimPreviewRate 변경·고속 시점 이동 시 프리뷰-발사 불일치
5. B: 원점 이동(512m) 직후 캐시 초기화

### 4. GIMMICK — 기믹
- 파일: Scripts/Gimmick/* (BackWall, FragileAnchor, HeightAdjuster, LaserGenerator, LaserTrigger, MovingPlatform, ToggleWall), Prefabs/Gimmick
- 씬: koseongboy/GimmickTestScene, WebSwingCourse
1. N: 각 기믹 기본 동작 (이동 발판, 토글 벽, 레이저, 높이조절, 깨지는 앵커, 추격 벽)
2. B: FragileAnchor에 연결 중 파괴 → 줄 해제 처리
3. B: MovingPlatform에 연결/착지 중 이동 (줄·플레이어 동반)
4. B: 레이저 사망 → 리바이브 위치(reviveGimmickMargin)
5. B/A: 기믹 위에서 R/T, 추격벽 근접 리바이브
6. A: 기믹 반복(repeatCount)·풀 재사용 시 상태 잔존

### 5. ENDLESS — 무한 맵/거리 기록
- 파일: EndlessCity.cs, SwingCourse.cs, Editor/EndlessSceneBuilder
- 씬: WebSwingCourse
1. N: 전진 시 구간 재배치, 거리/BEST/LAST 갱신
2. B: rebaseDistance(512m) 순간 연결 유지·속도 보존
3. B: 줄 연결 상태에서 원점 이동 / 연결 앵커 구간 풀 회수 방지
4. B: 낙하·R·T 후 거리 초기화, BEST/LAST 유지
5. A: 장거리(수 km) 부동소수 오차, 랜덤 시드 0/고정 시 배치
6. B: 기믹 슬롯과 도시 구간 경계

### 6. HUD — HUD/UI
- 파일: SwingHud.cs, DangerVignette.cs, ComfortTelemetry (표시부)
- 씬: WebSwingCourse
1. N: 거리/BEST/LAST 표시
2. B: 해상도/뷰 변경 시 배치, 데스크톱 vs VR 월드 HUD
3. B: 원점 이동·리스폰 시 값 점프
4. A: 일시정지·비교 메뉴(F1/M) 중 표시 상태
5. B: DangerVignette 임계 값 경계(낙하 직전)

### 7. COMFORT — 멀미 완화
- 파일: SwingComfort, ComfortTuning, ComfortTelemetry, SwingPrediction, SwingVisualSmoothing, XRScreenEffects*, Comfort.md
- 씬: WebSwingCourse; EditMode ComfortTests, PlayMode ComfortRuntimeTests
1. N: A/B/C 모드 순환(M), 비네팅 동작
2. B: 모드 전환 중 스윙, 일시정지 중 전환
3. B: 안전 중단(Backspace) → 복구
4. A: CSV 내보내기(F8) 연타/기록 중 R·T
5. B: 비네팅 값 최대/최소 경계, 원점 이동 시 튐

### 8. AUDIO — 사운드
- 파일: SwingSoundManager.cs
- 씬: WebSwingCourse
1. N: 발사/연결/해제/스윙 사운드 재생
2. B: 연타 시 AudioSource 중첩/누수
3. B: 일시정지·낙하 복귀 시 루프 사운드 정지
4. A: 연결 실패(범위 밖) 시 사운드

### 9. RENDER — 렌더/성능 (에디터 한정)
- 파일: FogVolume, XRScreenEffectsFeature, URP 에셋, EndlessCity 풀
- 씬: WebSwingCourse
1. N: 에디터 Play 프레임 타임/GC (manage_profiler) — 장비 FPS 아님
2. B: 주행 중 Instantiate/Destroy 없음, GC Alloc 확인
3. B: 콘솔 경고/에러 누적 (장시간 Play)
4. 씬 사본 비교: koseongboy/WebSwingCourse vs 메인 (누락 참조, 미할당 컴포넌트)

## 기존 자동 테스트
EditMode: ComfortTests, SwingTests, WebAimTests / PlayMode: ComfortRuntime, DesktopClickRuntime, FloorReelRuntime, SwingRuntime, WebAimRuntime. 테마 2·3·7에서 실행. (코드 수정 없음)

## 미검증 확정 영역
실제 HMD 착용감, 장비 FPS, 컨트롤러(OpenXR) 매핑, 실제 멀미.

## 실행 순서 (Play Mode 순차)
INPUT → PHYSICS → AIM → ENDLESS → GIMMICK → HUD → COMFORT → AUDIO → RENDER
