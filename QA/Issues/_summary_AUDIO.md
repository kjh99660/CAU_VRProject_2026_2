# AUDIO 요약 (261202)

대상: SwingSoundManager.cs (Wind 루프 + Web Attach 원샷만 존재), 씬 WebSwingCourse(Endless). 가청 품질은 검증 불가, 상태값(isPlaying/volume/pan)만 확인.

| # | 시나리오 | 기대 | 결과 | 횟수 |
|---|---|---|---|---|
| 1 | N: attach 사운드 | 성공 시 Web Attach 재생, 손에 따라 pan ±0.35 | 재생 확인(isPlaying=True 40프레임 이상), L=-0.35 / R=0.35 | 3/3 정상 |
| 1b | N: 해제 사운드 | 해제 피드백 | 없음 → AUDIO_02 | 3/3 |
| 1c | N: 스윙(wind) | 속도 증가 시 볼륨/피치 상승 | 30m/s 유지 시 vol 0.021 이상 상승 확인, 정지 시 0 | 정상 |
| 2 | B: attach/release 400회 스팸 | AudioSource 증가 없음 | 최대 2개 유지, 자식 2개 | 누수 0/1 (이슈 아님) |
| 2b | B: 같은 프레임 이중 attach | 각각 재생 | 1회로 합쳐짐/pan 덮어씀 → AUDIO_04 | 1/1 |
| 3 | B: 일시정지 루프 정지 | 루프 정지 | vol 0 페이드 후 isPlaying=True 유지 → AUDIO_03 | 3/3 |
| 3b | B: 낙하 복귀/게임오버 | 루프 정지 | 동일(vol 0, isPlaying=True) → AUDIO_03 | 3/3 |
| 4 | A: 범위 밖 연결 실패 | 실패 피드백 | 무음 (의도된 동작으로 판정, AUDIO_01 삭제) | 3/3 |

미재현/제외: WebRopeLR은 같은 GameObject에 있으나 비활성(enabled=False)이라 사운드 영향 없음(정적+런타임 확인). 오디오 믹서/HMD 출력 장치 검증 불가.
