# GIMMICK 실측 로그 (261202, Unity 6000.3.26f1, git 010d5a6)

## 01 MovingPlatform 줄 앵커 (WebSwingCourse, Play, execute_code로 TryAttach 후 EditorApplication.update 샘플링)
t=0.3 att=True platZ=24.12 ropeAnchor=(0.00, 21.50, 22.56) len=20.3 player=(0.00, 10.06, 5.20)
t=2.0 att=True platZ=27.44 ropeAnchor=(0.00, 21.50, 22.56) len=15.3
t=4.0 att=True platZ=31.44 ropeAnchor=(0.00, 21.50, 22.56) len=10.1
t=6.0 att=True platZ=34.08 ropeAnchor=(0.00, 21.50, 22.56) len=10.1   <- 발판 최대 이동 근처, 앵커는 그대로
t=8.0 att=True platZ=30.08 ropeAnchor=(0.00, 21.50, 22.56) len=10.1
=> rope.Anchor 고정. 발판 Z는 22.56 -> 34.08 -> 30.08 왕복, 최대 11.5m 어긋남. AnchorSurface=Moving Anchor 유지.

## 02 일시정지 중 기믹 진행 (motor.SetPaused(true) 8초 / 4초)
ToggleWall(active 1s / inactive 1.5s): wallActive True(0.3) False(1.0) False(2.0) True(2.5) False(3.5) True(5.5) False(6.5) True(8.0) 계속 토글, paused=True 유지.
MovingPlatform: paused=True, z 9.88(0.3s) 11.24(1.0) 13.24(2.0) 15.24(3.0) 17.24(4.0) 계속 이동(2m/s).
대조: FragileAnchor/BackWall은 motor.Paused면 코드상 정지(BackWall은 별도 확인 못 함, 코드만).

## 03 GimmickTestScene 손배치 레이저 (EndlessCity.gimmicks 0개, LaserGimmick이 gimmickObjects 목록에 없음)
레이저 y를 10.7로 맞추고(런타임 값 변경) 플레이어를 레이저 X로 돌진:
t=0.33 Reviving|lives2 cause=Laser pos=(-4.84,10.34,-20.79) revPlat=(0,9.5,-20.79)   <- 레이저 z(-20.67) 바로 위에 부활
t=0.48 부활(Paused=False)  t=0.49 Reviving|lives1 (즉시 재사망)  t=0.74 부활  t=0.75 GameOver|lives0
추가 시도: laserY=10.2 -> GameOver lives=0 (3사망), laserY=11.5 -> GameOver lives=0 (3사망)
풀 기믹(WebSwingCourse) 대조: 4개 복사본 모두 부활 z=-4(= 실행 시작 2 - reviveGimmickMargin 6).

## 정상 확인 항목
FragileAnchor: attach 후 5.02s(destroyDelay=5)에 Break, rope.Detach("Fragile anchor broke"), 렌더러/콜라이더 꺼짐. A->B 줄 이동 시 A 파괴가 B 줄을 끊지 않음(B는 시작 +5s=t7.01에 파괴).
T(Restart): 3.0s 진행(elapsed 3.00, 붉은 색) -> Restart 후 elapsed 0, isTriggered False, 색 원복, rope 해제.
풀 재사용(seed 1234): Break된 Fragile 4개 -> 멀리 갔다 복귀 후 mr/col True, broken False.
LaserGenerator 5회 재사용: LaserLine 1/1 유지, 높이 매번 재추첨(-5.14~11.67).
BackWall: 플레이어 정지, 속도 8 -> 3.6s에 GameOver(cause BackWall, lives 0). Fall 사망 시 벽 front -8 -> -20(backWallReviveDistance 20)으로 밀림.
콘솔 error/warning 0건.
