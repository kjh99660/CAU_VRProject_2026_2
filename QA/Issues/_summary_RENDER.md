# RENDER 요약 (261202, WebSwingCourse, Unity 6000.3.26f1, git 010d5a6)

에디터 한정 측정(장비 FPS 아님). ProfilerRecorder/EditorApplication.update 샘플링, Frame Debugger, 씬 validate(auto_repair 없음). Assets 수정·씬 저장 없음.

이슈: **2건** (`261202_RENDER_01.md`, `261202_RENDER_02.md`). 근거: `QA/Evidence/261202_RENDER_logs.md`

| # | 시나리오 | 기대 | 결과 | 횟수 |
|---|---|---|---|---|
| 1 | N: 프레임 타임/GC | 스크립트발 GC 적음 | 에디터 평균 약 10.7KB/프레임(대부분 에디터 몫, SwingHud 약 2KB), GC 8회/82k프레임, cpu 2.5ms/gpu 1.6ms(정지 1회) | 2 샘플링 |
| 2 | B: 주행 중 Instantiate/Destroy 없음 | 없음 | Instantiate 발생(풀 10→16, Transform 202→252/274), Destroy 없음 → RENDER_01 | 2/2 |
| 3 | B: 콘솔 경고/에러 누적 | 0 | 약 82k프레임(~175s) + 15k프레임 warn/err 0 | 2/2 정상 |
| 4 | 씬 비교 koseongboy vs 메인 | 누락 참조 없음 | validate 둘 다 clean, null script 0, GUID 누락 0. koseongboy는 구버전 백업(Sound/Aim/Laser/XRScreenEffects/Cloud 등 16개 오브젝트 없음), 빌드 미포함 | 1 |
| 5 | URP/XRScreenEffects | 안개·비네트 패스 | Low: 있음. Ultra(Quality 에셋): 없음 → RENDER_02 | 1/1 |
| 6 | 씬 validate (메인) | 이슈 0 | clean | 1 |

미검증: 장비 FPS/GPU, 기기 GC, 실제 스윙 주행(텔레포트로 대체), 전체 컴포넌트 단위 프로파일(딥 프로파일 미사용).
