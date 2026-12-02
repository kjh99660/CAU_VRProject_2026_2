# RENDER 측정 로그 (에디터, 장비 FPS 아님)

## 1차 샘플러 (EditorApplication.update, 15,300프레임)
- 텔레포트 751회(40m/20프레임, 프레임 300부터). Transform 수 202→274 (최소/최대), 콘솔 warning 0 / error 0, GC.CollectionCount(0) 541→543.
- `GC.GetAllocatedBytesForCurrentThread()`는 이 Mono 런타임에서 항상 0 → 사용 불가(무효). 이후 ProfilerRecorder 사용.

## 2차 샘플러 (ProfilerRecorder "GC Allocated In Frame", 약 82,600프레임 ≈ 175초)
| 구간 | 프레임 | 평균 GC Alloc/프레임 | 최대 | Alloc>0 프레임 |
|---|---|---|---|---|
| 정지(프레임 6~600) | 595 | 10,663 B | 20,879 B | 595 (100%) |
| 주행(텔레포트 10m/20f 후 유휴 포함) | 81,990 | 10,816 B | 471,806 B | 81,990 (100%) |
- GC.CollectionCount(0) 증가: 8회 / 82,590프레임. 콘솔 warning 0, error 0 (logMessageReceived 훅 + read_console 0건).
- Transform 수 시계열: 202(0f) → 209(780f) → 216(840f) → 227(1260f) → 238(1320f) → 245(6510f) → 252(6570f). 런타임 Instantiate 확인.
- 평균 약 10.7KB/프레임은 에디터(MCP/에디터 업데이트/UGUI) 몫이 대부분. 컴포넌트별 비활성 비교(200프레임 평균): BASE 11,849 B, SwingHud 비활성 9,781 B(약 -2.1KB, 10Hz 텍스트 갱신), WebRope 11,060, SwingMotor 11,578, 나머지 10.7~10.9KB(노이즈 수준). 게임 스크립트의 프레임당 GC는 SwingHud 외 눈에 띄지 않음. 기기 GC는 미검증.
- manage_profiler get_frame_timing(정지 상태 1회): cpu_frame 2.49ms, main 1.42ms, render 1.10ms, gpu 1.64ms. Render 카운터: batches 53, setpass 32, draw calls 57, tris 2,264.
- 최대 프레임 간격 1.65s는 MCP 호출/컴파일 지연과 겹친 에디터 히치 [추정].

## 기믹 풀 (리플렉션)
gimmickObjects=16 (프리웜 5종×2=10 + 런타임 6): DisappearPlatform 6, HighBarrier 2, LaserGimmick 4, MovingPlatform 2, Toggle_wall 2, active 6. 단건 Instantiate: 0.06~0.47ms (프리팹별).

## Frame Debugger (XRScreenEffects)
- Low(Performance URP Config): 34 이벤트, `XR Distance Fog`(RP 2:0), `XR Independent Vignette`(RP 2:2) 있음.
- Ultra(Quality URP Config): 30 이벤트, 두 패스 없음.

## 씬 비교 (koseongboy vs 메인)
- manage_scene validate: 메인 clean(missingScripts 0, brokenPrefabs 0, 이슈 0), koseongboy 로드 후 clean(0). 두 씬 모두 YAML `m_Script: {fileID: 0}` 0건, 해석 불가 GUID는 Unity 내장(`0000000000000000e/f000...`)뿐.
- 구조 차이: 메인 47개 GameObject vs koseongboy 31개. koseongboy에 없음: Sound Manager(SwingSoundManager), WebRopeLR, XRScreenEffects(카메라), Left/Right Aim, Aim Valid MarkerL/R, LaserL/R, pointer, Bottom Cloud. 에디터 로드 확인: koseongboy 카메라에 XRScreenEffects 없음. EndlessCity 참조(segmentPrefab, gimmicks 5, backWall, startArea) 모두 할당.
- koseongboy 씬은 빌드 설정에 없음(빌드: WebSwingCourse(메인) enabled, SampleScene disabled). 같은 씬 이름 `WebSwingCourse`라 이름 기반 로드 시 혼동 여지 [추정, 현재 빌드에는 없어 영향 없음].
- 저장 없음. 최종 활성 씬 메인 WebSwingCourse 재로드.

## 참고
- 작업 중 `ProjectSettings/EditorSettings.asset`의 `m_EnterPlayModeOptions` 0→1 변경이 git diff에 보임(본 에이전트 미조작, 다른 에이전트/에디터 [추정]). 도메인 리로드 비활성 상태라 Play 후에도 정적/이벤트 핸들러가 유지됨.
