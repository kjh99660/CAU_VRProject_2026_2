# COMFORT evidence (Play Mode, execute_code로 키 주입/샘플링)

- 모드 전환 시 강도 리셋 (이슈 01)
  - 시도1: `PRESS M at 1.41 str=0.2` → `t=1.413 mode=Predictive st=0.000 ap=1.00 fe=0.00 mask=0` → `t=1.422 st=0.017`
  - 시도2: `PRESS M at 1.72 str=0.7 ap=0.51` → `t=1.720 st=0.000 ap=1.00 mask=0` → `st=0.006, 0.010`
- F8 연타 (이슈 02): paused=True tele=False mode=Baseline, 50회 → files 113→163, 57ms, 마지막 `..._Predictive_50.csv` outcome=snapshot
- 기록 중 F8,R,F8,T,F8 → +3 snapshot(각 48행) + T 후 `restarted` 파일 1개
- CSV 위치: `C:\Users\HOME2\AppData\LocalLow\DefaultCompany\My project\ComfortSessions` (프로젝트 밖)
- 비네팅 경계 (이슈 03): enterRate=NaN → `st=NaN ap=NaN fe=0` 2초 지속. maxStrength=5/minAperture=-1/feather=100/restoreRate=-3 → `st=0.2 ap=0.85 fe=1`
- 정상: 최대 강도 0.700, aperture 0.51(씬 minimumAperture=0.3 이므로 maxStrength 0.7 에서 하한 미도달), 속도 35m/s 캡
- 원점 이동(ShiftOrigin 500m, 모드 C, st=0.69): score 1프레임 0 → 이후 1, st 0.691→0.695→0.700 (하락 0) → 튐 없음
- Backspace(비행 중): paused=True menu=True pos=(0,10.10,0) v=0 str=0 → BS 재입력 안전 → R로 재개(menu 닫힘, tele=True)
- 콘솔 error/warning 0건
