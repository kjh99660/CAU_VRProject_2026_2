# VR Web Swing 기술 데모

현재 기본 실행 씬은 **바닥 없는 무한 건물 맵**이다. 시작 플랫폼만 유지하고 기존 중간 플랫폼/체크포인트는 기본 씬에서 제거했다. 원래 유한 코스는 `Scenes/WebSwingValidation.unity`에 검증용으로 보존했다. 아래 과거 코스 설명은 이 검증 씬에 해당하며, 현재 플레이 방법은 다음 무한 맵 절을 기준으로 한다.

## 조준 마커 응답 개선 (2026-11-30)

중앙 Raycast와 직접 맞힌 표면의 마커 위치는 매 프레임 갱신하고, 주변 보정 후보를 찾는 SphereCast만 기본 15Hz로 제한했다. 후보 재사용 중에도 현재 각도·거리·벽 가림·콜라이더 상태를 다시 검사한다. 발사는 미리보기 캐시를 사용하지 않고 즉시 재검사한다. `Aim Preview Rate`는 이제 주변 보정 탐색 빈도를 뜻하며, 씬 재생성은 필요 없다.

최신 검증: Unity **6000.3.26f1**, **EditMode 23/23, PlayMode 6/6 통과**. 보정 후보보다 직접 조준 우선, 프레임별 마커 이동, 보정 탐색 주기 유지, 조준/가림 변화로 캐시 무효화, 표시 주기와 무관한 발사를 확인했다. 결과는 `Logs/AimMarker-EditMode.log/.xml`, `Logs/AimMarker-PlayMode.log/.xml`이다. 실제 HMD 조작감과 장비 프레임 성능은 별도 검증이 필요하다.

## 코드 정리 (2026-11-30)

- 현재 기믹 씬과 맞지 않아 실패하던 `EndlessCityRuntimeTests.cs`(테스트 1개)와 `.meta`를 사용자 요청으로 제거했다. 기존 활성 구간 수 불일치의 동작을 수정한 것은 아니며, 무한 맵 풀/원점 이동/장거리 배치 통합 검증은 현재 자동 테스트 범위에서 빠진다.
- 전체 Assets의 코드·씬·프리팹·설정에 참조가 없던 `AverageFPSLogger.cs`와 `.meta`를 제거했다.
- 사용하지 않던 `WebRopeLR.aimMode`, HID import, `EndlessCity.SlotKind`, 주석 처리된 옛 코드를 제거했다. 줄 거리 검증은 `WebAimQuery`에 모아 중복된 재검증 분기도 제거했다.
- `WebRopeLR`은 `Assets/_Recovery/0.unity`에서 활성 상태라 유지했다. `FogVolume`은 문서화된 수동 안개 설정용이며, 유한 코스와 생성 메뉴도 기존 검증/설정에 사용하므로 유지했다.

Unity **6000.3.26f1**에서 정리 후 **EditMode 17/17, PlayMode 5/5 통과**, 제거 스크립트의 남은 씬/프리팹/설정 GUID 참조 없음 확인. 로그·결과는 `Logs/Cleanup-EditMode.log/.xml`, `Logs/Cleanup-PlayMode.log/.xml`이다. 이전 절의 테스트 수와 실패 기록은 정리 전 이력이다. 실제 HMD 검증은 별도다.

## 무한 맵 기믹 배치 (2026-11-18)

`Endless City` Inspector의 **Gimmicks** 항목에 `Prefabs/Gimmick/` 프리팹을 등록하면 무한 통로에 기믹 구간이 섞인다. 목록이 비어 있으면 기존과 동일하게 도시 구간만 반복한다.

- 배치 규칙: 도시 구간 `City Segments Between Gimmicks`개(기본 1) → 기믹 1개를 반복한다. 처음에는 등록 순서대로 한 번씩, 이후에는 같은 규칙을 유지하며 랜덤으로 고른다(가능하면 직전과 같은 기믹은 피함). `Random Seed`가 0이면 매 시도마다 순서가 바뀐다.
- 기믹별 설정: `Length`(프리팹이 차지하는 전진 길이, 기본 24m), `Space Before`/`Space After`(앞뒤 빈 공간, m). 프리팹 루트는 통로 중앙(X=0, Y=0)에 놓이고 +Z가 진행 방향이다. 빈 공간에는 건물이 없으므로 줄 최대 길이(40m)를 고려해 정한다.
- 풀링: 기믹마다 `Gimmick Prewarm Count`개를 시작 시 만들어 재사용한다. 같은 기믹이 동시에 더 많이 보여야 할 때만 풀이 늘어난다. 원점 이동·줄이 걸린 구간 보호는 도시 구간과 동일하게 적용된다.
- 기믹 스크립트는 풀 재사용을 위해 `OnEnable`에서 상태를 초기화한다(이동 발판·레이저는 부모 기준 로컬 좌표, 깨지는 앵커는 Destroy 대신 비활성화).

검증: `dotnet build`로 컴파일만 확인했다. Play 실행·테스트는 미검증이다. 기믹 목록이 있는 현재 씬과 맞지 않던 균일 구간 테스트는 2026-11-30 사용자 요청으로 제거했다.

## 추격 벽과 위험 비네트 (2026-11-18)

- `Endless City > Back Wall Prefab`(루트에 `Gimmick/BackWall.cs`)을 지정하면, 등록 순서의 기믹을 모두 지나 랜덤 구간에 들어설 때 플레이어 뒤 `Back Wall Spawn Distance`(30m)에 벽이 생긴다. 벽은 `Speed`(8m/s)로 +Z 이동하고, 앞면이 몸 뒤쪽에 닿으면 `GameEvents.OnPlayerDeath("BackWall")` 후 낙사와 같이 재시작한다. 판정은 Z 좌표 비교라 충돌체가 필요 없다.
- 벽 생성 시 `EndlessCity.BackWallSpawned` 이벤트로 `DangerVignette`가 1.5~3초(기본 2초) 붉은 가장자리 비네트를 한 번 재생한다. XRI 반구 메시를 머리에 고정해 쓰며 최대 불투명도 0.45로 화면이 비쳐 보인다. 멀미 비교용 `SwingComfort` 비네트와는 별개다.
- 씬 연결: 메뉴 **VR Web Swing > Add Danger Vignette** (머리 아래 오브젝트·`Settings/DangerVignette.mat` 생성, 재실행해도 중복 생성 없음).

검증: `dotnet build`로 런타임·Editor 어셈블리 컴파일만 확인했다. 셰이더 컴파일, Play, HMD 표시는 미검증이다.

## 목숨과 부활 (2026-11-24)

- 무한 맵 한 판에 목숨 `Swing Course > Max Lives`(기본 3). 낙하와 레이저는 하나씩 깎고, 추격 벽에 닿으면 남은 목숨과 관계없이 게임 오버다.
- 부활: 화면이 `Revive Fade Time`(0.25초) 어두워지는 동안 발판 하나(시작 지점 `Start Platform` 복제본, 런타임에 1회 생성 후 재사용)를 놓고 그 위로 옮긴 뒤 다시 밝아진다.
  - 낙하: 사망한 지점의 Z(진행 방향)만 따른다. 좌우 X와 높이는 시작 발판·시작 위치와 같아서 항상 통로 위에서 부활한다.
  - 레이저: 그 기믹(연속 출현이면 첫 번째 사본) 구간 시작 `Revive Gimmick Margin`(6m) 앞.
  - 발판 위에서는 추격 벽이 멈추고, 줄을 걸면 다시 움직인다. 벽이 부활 지점에서 `Back Wall Revive Distance`(20m)보다 가까우면 그 거리까지 뒤로 민다. 벽이 아직 없으면 원래대로 랜덤 구간 진입 시 출현한다.
  - 발판에서 줄 없이 떨어지면 일반 낙하와 같이 목숨이 깎인다. 거리 기록은 부활해도 이어진다.
- 게임 오버: 플레이어를 정지시키고 시야를 0.7초에 걸쳐 75%까지 어둡게 한 뒤(완전 암전은 방향 감각을 잃게 해서 피함), 머리 정면 2m에 결과 패널을 띄운다. `Game Over Delay`(4초) 후 자동으로 새 판을 시작한다.
- UI(`SwingHud`): 거리 HUD에 `LIVES n / 3` 줄 추가, 부활 직후 정면 2m에 `LIFE LOST / n LIVES LEFT`를 1.5초 표시, 사망 시 양손 컨트롤러 진동. 알림·패널은 플레이어 몸에 붙어 위치는 따라가되 머리 회전은 따라가지 않는다. 헤드셋 폰트에 없는 기호를 피하려고 ASCII 문자만 쓴다.
- 페이드 셰이더 `Resources/ScreenFade.shader`는 Resources 아래에 있어 빌드에 자동 포함된다. 씬·머티리얼 추가 작업은 없다.
- 수동 재시작(R/Restart)과 멀미 메뉴의 STOP은 목숨과 무관하게 새 판을 시작한다. 유한 코스(`WebSwingValidation`)는 기존 체크포인트 리스폰 그대로다.

검증: `dotnet build`로 런타임·Editor·PlayMode 테스트 어셈블리 컴파일만 확인했다. 당시 무한 맵 테스트의 낙하 부분을 부활/게임 오버 기준으로 고쳤지만 실행하지 않았다. 해당 테스트는 이후 사용자 요청으로 제거했다. 셰이더 컴파일, Play, HMD 표시·진동은 미검증이다.

## 에디터 배치 미리보기 (2026-11-24)

- 씬을 열면(Edit 모드) `Endless City`의 순서 구간(도시 구간 + 기믹을 등록 순서·반복 횟수·앞뒤 간격대로)을 Play와 같은 생성 규칙으로 미리 배치해 보여 준다. 첫 랜덤 기믹 직전 도시 구간까지 놓고, 추격 벽이 시작되는 지점에 빨간 선을 그린다. 기믹 위에 번호·이름·길이 라벨이 뜬다.
- `Endless City` 값을 인스펙터에서 바꾸거나 Undo, 기믹 프리팹 저장 시 자동 갱신. 수동 갱신은 컴포넌트 ⋮ 메뉴 **Refresh Layout Preview**, 끄기는 **Clear Layout Preview**(다시 Refresh하면 켜짐).
- 미리보기 오브젝트는 `HideFlags.DontSave`라 씬 파일·빌드에 저장되지 않고 Play 진입 직전에 지워진다. 씬의 풀 구간 12개는 Scene 뷰에서만 숨긴다(씬 파일 변경 없음). 미리보기 사본을 직접 고친 내용은 저장되지 않으니 프리팹이나 `Endless City` 값을 고친다.
- 레이저는 Play 때 생성되므로 대신 기즈모로 그린다(선택하지 않아도 항상 표시). 높이 범위를 붉게 칠하고, 설정 개수를 최소 간격으로 고르게 놓은 예시 선과 `개수·범위·통과 간격` 라벨을 표시한다. 실제 높이는 Play마다 범위 안에서 무작위다.
- 이동 발판(`MovingPlatform`)도 항상 기즈모로 시작 위치(진하게)·끝 위치(옅게)를 실제 메시 크기로, 왕복하며 쓸고 지나가는 범위를 칠해서 보여 준다. 기즈모는 Scene 뷰의 Gizmos 버튼이 켜져 있어야 보인다.

검증: `dotnet build`로 Editor 어셈블리 컴파일만 확인했다. Unity 에디터에서의 표시는 미검증이다.

## 테스트 피드백 반영 (2026-11-29)

- **부활 발판 높이**: `Endless City > Revive Height Offset`(m). 시작 발판보다 이만큼 위에 부활 발판과 플레이어를 놓는다. Scene 뷰에서 시작 발판 위에 초록 박스로 부활 발판 위치를 그리고 `Revive platform top Y …(feet Y …)` 라벨로 실제 높이를 표시한다.
- **맵 끝 좌표 표시**: `Endless City` 기즈모가 낙사 높이(`failHeight`)에 검은 반투명 바닥을, 그 위로 도시 구간이 차지할 수 있는 전체 범위를 주황 박스로 그린다. 라벨에 X 범위(첫 풀 구간의 렌더러 경계), Z 범위, 원점 이동 지점(플레이어 Z 최대 = `rebaseDistance`)을 표시한다. 원점 이동 때 씬에 고정 배치한 오브젝트는 움직이지 않고 플레이어 Z는 `rebaseDistance`를 넘지 않으므로, 안개 바닥·양옆 벽은 이 박스를 덮도록 고정 배치하면 된다. 안개 바닥에는 콜라이더를 두지 않는다(밟으면 낙사 판정 전에 서게 됨).
- **초반 기믹 없는 구간**: `Endless City > Leading City Segments`. 첫 기믹 전까지 도시 구간만 이만큼 나온다. 이후 기믹 사이는 기존 `City Segments Between Gimmicks`. 배치 미리보기에도 그대로 반영된다.
- **`HeightAdjuster`**(`Scripts/Gimmick/`): 오브젝트 최대 3개를 연결해 부모 기준 Y 위치를 한곳에서 조절한다. 연결하는 순간 현재 Y를 가져오고, 값을 바꾸면 에디터에서 바로 움직인다(Undo 가능). 실행 중 풀에서 다시 켜질 때도 다시 적용한다. ⋮ 메뉴 **현재 Y 값 가져오기**.
- **`SwingSoundManager`**: 메인 씬 루트 `Sound Manager`에 배치(motor·rope 연결). 둘 다 2D(양쪽 귀) 소리다.
  - 바람: 속도 `Wind Min Speed`(10 m/s, 지상 이동 8 m/s보다 위)부터 `Wind Max Speed`(35 m/s = 최대 속도)까지 볼륨·피치가 오르고 로우패스 컷오프가 열려 "슈우웅" 하고 밝아진다. 일시정지(사망·부활) 중에는 잦아든다.
  - 줄 연결: 연결 성공(`WebRope.SuccessfulShots` 증가) 때 짧은 "촥" 한 번. 쏜 손 쪽 귀로 살짝 치우치고 피치를 조금씩 흔든다.
  - 클립 칸이 비어 있으면 시작할 때 절차적으로 만든 노이즈 클립을 쓴다. 실제 효과음 파일을 `Wind Clip`/`Attach Clip`에 넣으면 그것을 쓴다.
- **안개 바닥 머티리얼**: `Art/Fog/FogFloor.mat`(셰이더 `VRWebSwing/FogFloor`). 텍스처 없이 월드 XZ 노이즈로 회색 구름이 천천히 흘러가는 반투명 Unlit 머티리얼이다. 월드 좌표 기준이라 큐브 크기를 바꿔도 무늬가 늘어나지 않는다. 멀수록 균일한 연무가 되어 바닥 끝이 안 보이고, 눈 앞 몇 m에서는 옅어져 빠질 때 판이 보이지 않는다. `FogVolume` 컴포넌트를 큐브에 붙이면 메시가 같은 상자 안을 채우는 수평 판 여러 장(기본 6장)으로 바뀐다. 아래층은 빽빽하고 위층은 옅어져, 건물 아래가 위에서부터 서서히 묻히는 두께 있는 안개가 된다(깊이 텍스처 불필요). 큐브의 Position/Scale이 그대로 안개 상자이고 Scale Y가 두께다. 판 수만큼 반투명 겹침(overdraw)이 생기므로 Quest 성능은 실기에서 확인해야 한다.
- **추격 벽 경고 표시**: 벽이 나타나면(`EndlessCity.BackWallSpawned`) 시야 아래쪽(6시 방향)에 붉은 삼각형 + 흰 `!`를 머리 고정으로 띄운다. `SwingHud > Back Wall Warning`에서 표시 시간(3초)·각도(시선 아래 22°)·크기·페이드를 조절한다. 깜빡임 없이 부드럽게 나타났다 사라지고(VR 멀미 배려, `DangerVignette`와 같은 방식), 사망·재시작으로 벽이 사라지면 같이 꺼진다. 오브젝트·머티리얼은 실행 시 만들어서 씬 변경은 없다.

검증: `dotnet build`로 런타임 어셈블리 컴파일만 확인했다. Unity 에디터·Play·HMD 소리 확인은 미검증이다.

## 이미지 스카이박스 (2026-10-30)

`Art/Skybox/SKYBOX.jpg`는 제공된 원본 JPG를 바이트 변경 없이 복사한 파일이다. `CloudSkybox.mat`와 URP `ImageSkybox.shader`를 만들어 기본 씬의 RenderSettings.skybox에 연결했다. 카메라 Clear Flags는 Skybox를 사용하고 기존 조명·이동·충돌 설정은 유지했다. 새로 만든 씬에는 **VR Web Swing > Apply Image Skybox**로 적용할 수 있다.

일반 와이드 사진이므로 각도에 따라 같은 구름을 좌우 반전하여 4개 패널로 배치한다. 패널 경계의 색을 이어 붙이고, 상하 끝은 색상으로 전환해 극점의 심한 핀칭을 줄인다. 진짜 360도 촬영 데이터가 아니므로 반복/반전과 전환 부위가 보일 수 있다. 회색 하단도 배경 이미지다.

머티리얼 설정: Exposure=1, Heading=45도(정면을 원본 이미지 중앙으로 맞춤), Mirrored Image Panels=4(짝수로 반올림), Image Horizon=0.265(원본 하단 기준), Source Vertical View=60도, Pole Fade=0.2. Upper/Lower Sky 색으로 극점 색상을 조정한다. 텍스처는 sRGB·2D·mipmap·Trilinear·Clamp·최대 2048px로 임포트하며 픽셀 CPU 읽기는 비활성화했다. 원본 다운로드 폴더를 참조하지 않아 프로젝트를 옮겨도 동작한다.

런타임 업데이트 컴포넌트 없이 배경 패스로 표시한다. 셰이더에 stereo/instancing 매크로를 포함하며 VR에서도 추적 자세나 FOV를 수정하지 않는다. Unity 6000.3.24f1에서 실제 그래픽 장치를 사용하는 batch 실행으로 컴파일과 데스크톱 카메라 렌더를 확인했다. 미리보기는 `Logs/Skybox-Preview.png`, 실행 로그는 `Logs/Skybox-Setup.log`다. HMD 양안 표시·장비 성능은 별도 검증이 필요하다.

## 빌딩 외벽 4종 (2026-10-31)

원본과 편집 이미지 3개를 각각 별도 셰이더·머티리얼·프리팹에 연결했습니다. 아래 파일은 `Assets/VRWebSwing/Art/Buildings/`와 `Assets/VRWebSwing/Prefabs/`에 있습니다.

| 이미지 | 셰이더 파일 | 머티리얼 | 프리팹 / 크기(m) |
|---|---|---|---|
| BILUDING.png | BuildingFacade_Original.shader | BuildingFacade_Original.mat | Building_Original / 7×82×11 |
| BILUDING_Silver.png | BuildingFacade_Silver.shader | BuildingFacade_Small.mat | Building_Small / 6×72×10 |
| BILUDING_Warm.png | BuildingFacade_Warm.shader | BuildingFacade_Medium.mat | Building_Medium / 8×90×13 |
| BILUDING_Slate.png | BuildingFacade_Slate.shader | BuildingFacade_Tall.mat | Building_Tall / 10×110×16 |

각 셰이더는 `VRWebSwing/Building Facade Original|Silver|Warm|Slate`로 표시됩니다. 중복 계산 코드는 `BuildingFacadeCommon.hlsl`로 공유합니다. 원본 이미지는 보존하고 실버·브론즈·짙은 블루 계열 변형을 사용합니다. 불투명 Unlit, mipmap, Repeat, 압축 임포트를 사용하며 투명 반사나 실시간 그림자를 추가하지 않았습니다.

구간마다 6개 빌딩에 4종을 섞습니다. 밑면 Y=-50m, 옥상 Y=32/22/40/60m이며 중앙 스윙 통로와 머리 위 연결 타깃은 유지합니다. 전체 이미지 기본 8m 반복으로 건물 크기가 달라도 창문 크기를 유지합니다. 오브젝트 공간 UV를 위해 동적 배칭은 비활성화하며 실제 HMD 성능은 별도 측정해야 합니다. 런타임에 재질을 생성하지 않습니다.

**VR Web Swing > Apply Building Texture and Variants**로 다시 적용합니다. 기존 프리팹의 사용자 스케일/형상을 유지하고 고정 배치 슬롯을 재사용합니다. **Render Building Preview**는 `Logs/BuildingForest-Preview.png`를 생성합니다.

## 무한 건물 맵 (2026-10-22)

- 실행: `Scenes/WebSwingCourse.unity` → Play → Game 뷰 클릭. 이동·발사·멀미 완화 입력은 그대로다.
- 기존 복사본 변환: 메뉴 **VR Web Swing > Upgrade to Endless City**. 알려진 코스 건물/게이트/중간 바닥만 제거하고 시작 플랫폼, 리그 및 설정을 유지한다. 유한 코스 백업과 전용 프리팹은 최초 한 번만 만들고 재실행 시 중복 생성하지 않는다.
- R, T, 낙하(Y < -13m)는 시작점으로 돌아와 새 시도를 시작한다. 낙하 기준은 기존 -8m보다 5m 낮췄다. 체크포인트나 자동 완료는 없다. 중단 입력은 시작점에 복귀한 뒤 대기한다.
- 거리 단위는 m이며 출발점부터 +Z 방향 최대 전진 거리다. 수직 비행/왕복/머리 이동을 합산한 경로 길이가 아니다. `DISTANCE`는 이번 시도, `BEST`는 Play 세션 최고, `LAST`는 직전 시도의 거리다. 재시도 시 DISTANCE만 초기화하며 기록은 디스크에 영구 저장하지 않는다.
- 데스크톱은 우측 상단 GUI, VR은 카메라 아래 `Distance HUD` TextMesh에 표시한다. 화면 표시 문자열은 기존 HUD처럼 10Hz로 갱신한다. 실제 HMD 시야 내 위치·글자 크기는 장비에서 확인해야 한다.
- 중앙 카메라 부착 안내·디버그 텍스트와 상시 디버그 패널은 제거했다. 기본 씬의 `World HUD` 오브젝트를 삭제하고 이전 검증 씬의 구형 HUD도 런타임에 숨긴다. 우측 거리와 조준선, 사용자가 P/F1로 여는 메뉴는 유지한다. VR 거리 TextMesh는 VR에서만 활성화한다.
- `DefaultSwingSettings.asset > Max Rope Length` 기본값은 40m이다. 신체 pivot에서 연결점까지의 초기 길이를 제한하며 초과 발사는 기존 줄을 바꾸지 않는다. 목표 길이를 순간적으로 잘라 플레이어를 당기지 않는다. 별도 Max Attach Distance 범위도 만족해야 한다. 최대값을 실행 중 바꾸면 다음 연결부터 적용한다.

### 구성과 조절

| 파일/컴포넌트 | 역할 |
|---|---|
| `EndlessCity.cs` | 준비된 구간 풀의 앞/뒤 배치, 연결된 구간 보호, Z 원점 이동 |
| `EndlessSceneBuilder.cs` (Editor) | 기존 코스 백업/변환, 반복 건물 프리팹·풀·거리 HUD 생성 |
| `Prefabs/EndlessCitySegment.prefab` | 4종 중 빌딩 6개 + 머리 위 연결 타깃 1개, 단순 불투명 프리미티브 |
| `SwingCourse` 확장 | 무한/유한 진행 구분, 전진 거리·기록, 시작점 복귀 |
| `SwingMotor`, `WebRope`, `SwingInput` 확장 | 원점 이동 시 속도·줄·소유 손·입력 큐 Ray의 상대 관계 유지 |
| `SwingHud` 확장 | 화면 우측 상단/VR 거리 표시 |

`Endless City` Inspector에서 Segment Length=24m, Pool Size=12, Segments Behind=2, Rebase Distance=512m를 사용한다. Pool Size를 바꾸면 편집 상태에서 변환 메뉴를 다시 실행해 직렬화된 풀 크기를 맞춘다. 런타임은 준비된 풀을 우선 사용한다. 구간 길이는 프리팹의 건물 간격과 맞춰야 한다. 프리팹을 편집하면 모든 반복 구간의 모양이 바뀐다.

12개 구간 중 11개로 주변 범위를 채우고 1개는 예비로 둔다. 현재 줄의 AnchorSurface가 속한 구간은 뒤로 밀려나도 재배치하지 않으며 예비 구간으로 앞쪽을 채운다. 줄 해제 후에는 다시 풀에 반환한다. 런타임 매 프레임 생성·파괴/전체 씬 검색을 하지 않는다. 구간 경계나 연결 상태 변경 때만 고정 크기 배열을 순회해 배치하고 물리 Transform을 동기화한다.

주행이 길어지면 구간 길이의 배수만큼 Z 원점을 옮긴다. 리그 루트는 motor의 명시적 메서드만 이동시키며 속도와 추적 카메라 local pose는 유지한다. 시작 영역·건물·현재 연결점·대기 중인 발사 Ray도 함께 옮긴다. 논리적 거리는 double 오프셋을 더해 계산하므로 UI 기록은 끊기지 않는다. 예측 좌표/미분 기록만 초기화하며 비네트 강도를 원점 이동 때문에 껐다 켜지 않는다.

시작 플랫폼 외의 별도 바닥은 없다. 건물 벽과 옥상의 충돌은 유지하며 코스는 +Z 방향의 반복 통로다. 좌우 무제한 도시, 랜덤 생성, 이동 장애물은 이번 범위가 아니다. 바닥을 찾지 못하는 공중 연결에서는 이전에 추가한 바닥 기준 감기를 하지 않고 연결 길이를 유지한다.

### 검증과 제한

동일 Unity 버전 컴파일 및 실제 씬 변환을 수행했다. 2026-10-31 최신 검증은 EditMode 10/10, PlayMode 5/5 통과다. 별도 프로젝트 복사본에서 실행하고 생성 에셋을 반영했다. 최신 로그는 루트 `Logs/WebRecovery-*`다. 기존 3개 PlayMode 회귀는 `WebSwingValidation.unity`를 Editor에서 직접 로드하고, 새 테스트는 기본 무한 씬을 로드한다. 검증 씬은 일반 빌드 실행 목록에 추가하지 않는다.

새 통합 테스트는 거리의 수직/왕복 중복 방지, BEST/LAST 유지, 연결 구간 보호와 예비 활용, 연결 상태의 원점 이동 및 대기 입력 Ray 보정, 200구간(4,800m) 동안 동일 인스턴스 재사용, 바닥 미검출과 낙하 후 시작 영역 복원을 확인한다. 구간 이동을 강제로 진행한 스트레스 테스트이며 실제 4,800m 스윙 플레이나 성능 측정은 아니다. 로그는 `Logs/Endless-Configure.log`, `Endless-EditMode.xml`, `Endless-PlayMode.xml` 및 대응 `.log`에 있다.

렌더 거리 기본값은 180m다. 멀리 보이는 경계·VR 거리 HUD의 시인성·재배치 시 프레임 타이밍은 장비에서 검증하고 풀 크기/렌더 거리를 함께 조절해야 한다. VIVE Pro/Quest 3 FPS 목표 달성을 확인한 것은 아니다. 현재 최고 기록은 Play 종료 시 초기화된다.

## 프로젝트 확인과 변경 범위

- Unity **6000.3.24f1**, URP **17.3.0**, Input System **1.20.0** (`activeInputHandler = 1`).
- XRI **3.5.1**, XR Core Utils **2.6.0**, XR Management **4.6.1**, OpenXR **1.17.1**, XR Hands **1.8.1**, Meta OpenXR **2.5.1**, Android XR OpenXR **1.3.1**, AR Foundation **6.5.0**, Composition Layers **2.5.0**가 기존 설치되어 있다. 버전/manifest/lock 파일은 변경하지 않았다.
- 프로젝트 내 AGENTS.md 및 별도 작업 규칙은 발견되지 않았다. 기존 `Assets/Scenes/SampleScene.unity`, `BasicScene.unity` 및 Starter Assets의 `XRI Default Input Actions.inputactions`를 확인했다. 템플릿 입력은 많은 상호작용/이동 바인딩을 포함하므로 새 리그에는 스윙용으로 한정한 InputAction을 사용한다. XRI의 설치된 비네트 프리팹은 재사용한다.
- 기존 씬 파일은 원본 복구용으로 보존한다. 실행 씬은 **빈 씬에서 생성한 WebSwingCourse**로 교체하고 SampleScene 빌드 항목은 비활성화했다. 기존 템플릿의 오브젝트나 이동 Provider는 새 씬에 포함되지 않는다.
- 작업 시작 전에 변경되어 있던 `Assets/XR/Settings/OpenXRPackageSettings.asset`는 수정하지 않았다.

## 생성·실행

1. 같은 Unity 버전으로 프로젝트를 연다.
2. `Assets/VRWebSwing/Scenes/WebSwingCourse.unity`를 열고 Play한다.
3. 씬이 없으면 메뉴 **VR Web Swing > Create or Open Test Course**를 실행한다. 기존 작업 중인 씬의 저장 여부를 묻고, 코스가 이미 있으면 그대로 연다. 기존 코스·설정·프리팹을 덮어쓰거나 중복 생성하지 않는다.
4. 배치 생성 진입점은 `-executeMethod VRWebSwing.Editor.SwingSceneBuilder.Generate`이다. 이미 있는 씬은 생성 작업을 건너뛴다.

기존 검증 씬에서는 회색 시작 플랫폼 → 머리 위 타깃 → 금색 CP 1/2/3 순서다. 현재 기본 무한 씬에서는 시작 플랫폼 가장자리에서 위쪽 타깃에 연결하고 점프해 출발한 뒤, 반복 건물로 재연결하며 +Z 방향으로 진행한다. 낙하 판정은 motor의 높이 검사로 처리한다.

## 조작

| 기능 | 데스크톱 | VR 기본값 |
|---|---|---|
| 조준 | Play 시작 시 마우스 자동 잠금, 마우스로 시점 회전, 화면 중앙 십자 조준 | 각 컨트롤러 전방 |
| 왼손 연결/해제 | 왼쪽 마우스 클릭 연결 / 재클릭 해제 | 왼쪽 트리거 누름/놓음 |
| 오른손 연결/해제 | 오른쪽 마우스 클릭 연결 / 재클릭 해제 | 오른쪽 트리거 누름/놓음 |
| 수동 줄 감기 | 연결 상태에서 G 누르고 있기 | 현재 줄을 연결한 손의 그립 스위치를 누르고 있기 |
| 지상 이동/제한된 공중 조향 | WASD | 왼쪽 스틱/트랙패드 |
| 점프 | Space | 오른손 primaryButton (Quest A) |
| 최근 CP 복귀 | R | 왼손 secondaryButton (Quest Y) |
| 전체 재시작 | T | 왼손 menuButton; 완료 후에는 복귀 버튼도 전체 재시작 |
| 마우스 잠금 해제 | Esc | 해당 없음 |

Unity Editor의 Game 뷰에 포커스를 두고 테스트한다. Esc로 잠금을 풀었어도 좌/우 클릭하면 다시 잠그면서 즉시 발사한다(가운데 클릭으로도 잠금 가능). 마우스는 클릭하면 연결을 유지하고 같은 버튼을 다시 클릭하면 해제한다. `desktopToggleWeb=false`로 기존 누름/놓음 방식을 사용할 수 있다. 포커스 상실 정지는 Game 뷰 클릭으로 복귀하지만 명시적인 P/F1 메뉴와 중단은 유지한다. 십자는 연결 가능한 표면을 향할 때 녹색이다. 데스크톱 발사 Ray는 카메라 중앙을 따르고 줄 그림은 해당 손에서 시작한다. `SwingInput.mouseSensitivity`(도/픽셀)와 `captureMouseOnStart`로 감도·시작 시 잠금을 조정할 수 있다. VR에서는 계속 각 손의 추적 방향으로 발사한다.

마우스 조작과 스윙 코어는 2026-10-20 실제 Unity PlayMode 회귀 테스트에서도 통과했다. 화면 중앙 발사 Ray를 검증하며, 상세 멀미 완화 모드·중단 입력·튜닝은 [Comfort.md](Comfort.md)를 참고한다.

한 번에 줄 하나만 존재한다. 반대 손의 **성공한 발사**는 기존 줄을 교체하며 기존 속도를 유지한다. 실패한 발사는 기존 연결을 보존한다. 해제는 마우스에서는 현재 줄 소유 손의 재클릭, VR에서는 해당 손 트리거를 놓을 때 적용된다. 소유권을 넘긴 뒤 이전 손을 놓아도 새 줄은 유지된다. 금색 구체는 마지막 발사 손의 유효 조준점이다. 매우 가까운/범위 밖의 연결은 거부된다.

데스크톱 모드(강제 데스크톱 포함)에서는 연결된 줄을 감으려면 **G를 누르고 있는다**. VR에서는 **현재 줄을 연결한 손의 그립 스위치**를 누르고 있는 동안 감긴다. 반대 손의 그립 스위치는 현재 줄의 감기나 해제에 영향을 주지 않는다. 목표 길이에 도달하거나 입력을 놓으면 수동 감기가 멈춘다. 기본 목표 길이는 13.333m(기능 추가 전 최대 줄 길이 40m의 1/3), 수동 감기 속도는 3m/s이며 `DefaultSwingSettings.asset > Manual rope reeling`에서 조절한다. 기존 바닥 안전 감기는 별도로 계속 적용된다. 줄 제약에 따른 이동은 플레이어에만 적용한다.

## 거미줄 조준 보정 (2026-11-30)

중앙 Raycast가 연결 가능한 표면을 맞히면 그대로 사용합니다. 빗나가면 SphereCastNonAlloc으로 주변 후보를 찾고, 보정 각도가 가장 작은 표면을 우선합니다. 후보까지 다시 Raycast해 앞의 건물이나 연결 불가 벽을 통과하지 않도록 합니다. 트리거·플레이어 Ignore Raycast 레이어는 제외하며, 기존 최소/최대 줄 길이와 연결 거리 제한을 유지합니다. 반대 손 발사가 실패하면 기존 줄은 유지합니다.

`Assets/VRWebSwing/Settings/DefaultSwingSettings.asset`의 **Web aim assist**에서 조절합니다. 저장된 기본 설정에 이미 켜져 있어 씬 재생성은 필요하지 않습니다.

| 설정 | 기본값 / 역할 |
|---|---|
| Aim Assist | 켬. 끄면 중앙 Raycast만 사용 |
| Aim Assist Radius | 0.5m, 조준선에서 허용하는 최대 옆 방향 거리 |
| Aim Assist Angle | 3도, 가까운 건물로 과하게 꺾이지 않도록 제한 |
| Aim Preview Rate | 15Hz, 손마다 주변 보정 후보를 새로 탐색하는 빈도. 중앙 Raycast는 매 프레임 검사 |

`WebAimQuery.cs`가 판정을 담당하며 `WebRope`와 복구 씬용 `WebRopeLR`도 같은 판정을 사용합니다. 데스크톱 두 손은 같은 카메라 Ray이므로 미리보기 결과를 재사용합니다. 발사는 물리 단계에서 항상 새로 검사하고, 줄과 마커 표시는 LateUpdate에서 처리합니다. 중앙 Raycast는 매 프레임 검사하므로 직접 맞힌 표면의 마커는 즉시 갱신됩니다. 주변 SphereCast 탐색만 기본 15Hz로 제한합니다. 탐색 사이에는 보정 후보를 재사용하되 현재 조준 각도·거리·가림·콜라이더 활성 상태를 매 프레임 다시 확인하고, 벗어난 후보는 즉시 숨깁니다. 새로운 보정 후보 발견은 기본 최대 약 67ms 지연될 수 있고, 발사 순간에는 항상 새로 탐색하므로 그 사이의 입력·표면 변화에 따라 발사 결과가 달라질 수 있습니다. 원점 이동과 비활성화 시 손별 보정 캐시를 초기화합니다.

밑면/모서리를 포함해 sweep이 처음 찾은 접촉점을 후보로 사용하므로 건물 전체에서 최적 지점을 찾는 기능은 아닙니다. 보정 반경은 거리에 관계없이 고정이며 가까운 곳에서는 각도 제한이 먼저 적용됩니다. 원점이 표면과 겹치는 sweep 후보는 무시합니다. 후보 배열 16칸이 가득 차면 불완전한 목록에서 임의 선택하지 않고 보정 발사를 거부합니다. 정확히 조준한 연결은 이 제한과 무관합니다. 타깃 잠금/유지나 카메라 자동 회전은 추가하지 않았습니다.

중앙 조준 실패 때만 추가 sweep을 수행하고 결과 배열을 재사용합니다. 보정 탐색 한 번에 최대 16개 미만 후보의 가림 검사가 추가될 수 있으므로 연산 비용이 0은 아닙니다. 실제 HMD에서 FPS·조작감은 별도 검증해야 합니다.

검증: 현재 프로젝트 버전인 **Unity 6000.3.26f1**에서 컴파일 성공, **EditMode 17/17** 통과(새 보정 테스트 7개 포함). 전체 **PlayMode 6개 중 5개** 통과하며 새 보정 통합 테스트는 미리보기/발사 연결점 일치, 실패한 재연결의 기존 줄 보존, 소유 손 전환/해제를 확인했습니다. 기존 입력·스윙·충돌·멀미 완화·바닥 감기 테스트도 통과했습니다.

정리 전 이력: `EndlessPoolDistanceAnchorAndFloatingOrigin`은 활성 구간 11개를 예상하지만 현재 씬에서는 10개여서 실패했고, 변경 전 연결 코드에서도 같았습니다. 사용자 요청으로 이 테스트만 들어 있던 `EndlessCityRuntimeTests.cs`와 메타 파일을 제거했습니다. 맵/기믹 동작을 수정한 것은 아니며, 이전 무한 맵 통합 검증 항목은 현재 자동 테스트에 포함되지 않습니다. 결과는 `Logs/AimAssist-EditMode.xml`, `AimAssist-PlayMode.xml`, 비교 결과는 `AimAssist-Baseline-Endless.xml`과 각각의 로그에 있습니다. 데스크톱 물리 검증이며 실제 HMD 조준감·프레임 성능 검증은 아닙니다.


## 구성과 계산

| 파일/컴포넌트 | 책임 |
|---|---|
| SwingInput | Input System 콜백에서 입력 edge와 당시 조준 Ray를 FIFO에 저장; FixedUpdate에서 순서대로 소비. HMD 없는 경우 마우스 시점/손 배치 |
| SwingMotor | 루트 위치의 유일한 작성자. 중력, 속도, 지상 가속/공중 조향, CharacterController sweep, 착지, 줄 제약, 안전 복귀 |
| RopeMath | 느슨한 줄은 무보정; 초과 길이만 보정하고 바깥쪽 속도 성분만 제거 |
| WebRope | 표면 Raycast, 연결점/길이/소유 손, LateUpdate의 LineRenderer와 조준 표시 |
| SwingCourse | Ready → Playing → Complete, CP 순서와 swept segment 통과 검사, 최근 CP 및 전체 재시작 |
| SwingHud | 우측 상단 거리·최고·직전 기록과 조준선, 명시적으로 여는 비교 메뉴. 거리 문자열은 10Hz 갱신; 중앙 디버그 텍스트는 제거 |
| SwingVisualSmoothing | 50Hz 물리 위치 사이에서 추적 그룹의 시각 위치만 보간; 리그 루트/추적 카메라 로컬 자세를 수정하지 않음 |
| SwingComfort | 설치된 XRI TunnelingVignetteController에 빠른 VR 이동을 연결. 비활성화 시 provider 정리 |
| SwingSceneBuilder (Editor 전용 assembly) | 회색 박스 씬, 설정, 정적 건물 프리팹, 머리·양손 TrackedPoseDriver 및 XR Origin 생성 |

CharacterController + 직접 제약 계산을 선택했다. 학생 팀이 속도와 보정량을 추적하기 쉽고, Joint solver와 XR Origin 이동이 서로 위치를 수정하는 일을 피할 수 있다. 런타임 전역 이벤트/DI는 없으며 직접 호출로 진행을 연결한다.

초기 길이는 **고정된 신체 pivot과 Raycast 연결점 거리**다. 줄이 팽팽할 때만 최대 길이를 제한하고 접선/안쪽 속도는 보존한다. 해제·재연결은 속도를 초기화하지 않는다. 보정은 CharacterController.Move로 sweep하여 벽을 통과하지 않는다. 보정 예산 초과 또는 벽 때문에 길이를 만족하지 못하면 줄을 해제한다. 고속 이동은 속도 제한과 최대 0.2m 이동 substep으로 얇은 정적 벽의 통과를 줄인다. 체크포인트도 이동 구간을 검사한다. 정지·영벡터는 epsilon으로 처리한다.

## VR 리그와 수동 설정

- XR Origin 루트는 발 위치이며 높이 1.8m/반경 0.3m의 고정 capsule을 가진다. 카메라와 손은 별도 추적 그룹 아래에 있고 Input System TrackedPoseDriver가 실제 자세를 입력한다. Floor tracking을 기본값으로 요청하고 Device fallback 카메라 높이는 1.65m이다.
- **실제 HMD 이동으로 capsule 중심/크기와 물리 pivot은 변하지 않는다.** 줄 계산 pivot은 발 루트 + 0.9m이고 화면상 줄 시작점은 추적 손이다. 머리/손만 움직여도 물리 줄 길이와 속도는 변하지 않는다. 현재는 제자리 VR 기준이므로 실제로 capsule 바깥으로 걸으면 머리가 벽에 들어갈 수 있다. 룸스케일 신체 추종 및 머리 충돌 fade는 후속 작업이다.
- 자동 카메라 회전/롤/흔들림은 없다. 데스크톱 시점 회전은 HMD 미감지일 때만 수행한다. 렌더 보간은 추적 그룹의 부모만 움직인다.
- 유효한 XR Head 장치가 없으면 데스크톱 모드다. 강제 데스크톱은 SwingInput.forceDesktop으로 설정한다. 실행 중 모드를 바꿀 경우 입력 큐를 초기화한다.
- OpenXR 런타임과 해당 컨트롤러 interaction profile을 장비에 맞게 Project Settings > XR Plug-in Management > OpenXR에서 확인해야 한다. VIVE Pro는 SteamVR OpenXR 런타임과 해당 컨트롤러 프로필, Quest 3는 Android OpenXR/Meta 설정과 컨트롤러 프로필, 빌드 모듈과 장비 배포 설정을 확인한다. 기존 사용자 XR 설정은 유지했다.
- VIVE wand처럼 secondaryButton이 없는 장비에서는 SwingInput의 복귀 바인딩을 지원되는 버튼으로 바꾼다. menuButton이 런타임 시스템 메뉴에 예약된 장비에서는 전체 재시작 바인딩을 다른 사용 가능한 버튼으로 바꾼다.
- 장비 없이 OpenXR 자동 초기화하면 `XR_ERROR_RUNTIME_UNAVAILABLE` 진단이 나올 수 있다. 데스크톱 전용 검증 시 Standalone의 Initialize XR on Startup을 잠시 끌 수 있다. 이 프로젝트 설정은 자동으로 바꾸지 않는다.
- 비네트는 기존 XRI 제어기/메시와 전용 URP 머티리얼을 사용한다. SwingComfort의 A/B/C 모드와 Tuning에서 속도·예측 점수, 최대 강도·복원·시야 확보를 조정한다. M으로 모드 변경, P/F1로 메뉴·일시정지, Backspace로 안전 복귀 후 중단한다. 장비별 체감 검증이 필요하다.

## 연결 시 바닥 기준 자동 줄 감소 (2026-10-22)

줄을 반지름으로 하는 스윙 원의 최저점을 기준으로 연결 시 목표 길이를 한 번 정한다.

```text
목표 길이 = 연결점 Y - 샘플 바닥 Y - pivotHeight - floorClearance
목표 길이는 최소 줄 길이 이상, 현재 연결 길이 이하로 제한
```

연결 높이 바로 아래에서 아래 방향 Raycast를 최대 3회 수행한다. 건물 표면 바깥쪽으로 조금 띄운 연결점 아래, 플레이어의 수평 위치, 두 위치의 중간을 검사하고 가장 높은 유효 바닥을 쓴다. 천장을 바닥으로 잡지 않도록 연결 높이보다 0.05m 아래에서 시작한다. 트리거·플레이어 레이어는 제외하고 가파른 표면은 무시한다. 바닥 미검출/옵션 해제 시 초기 길이를 유지한다. 실패한 발사는 기존 연결의 목표를 변경하지 않는다. 재연결할 때 새로 계산하며 해제·복귀는 감기 상태를 초기화한다.

`DefaultSwingSettings.asset > One-shot floor clearance reel` 설정:

| 설정 | 기본값 / 의미 |
|---|---|
| Auto Shorten For Floor | true, A/B/C에 동일 적용. false로 기존 고정 길이 방식 비교 |
| Floor Clearance | 0.5m, 스윙 최저점에서 발과 바닥 사이 목표 여유 |
| Floor Reel Speed | 3m/s, 목표 길이까지 줄이는 최대 속도 |
| Floor Probe Distance | 80m, 연결점 아래 검사 거리 |
| Floor Probe Offset | 0.45m, 건물 벽 바깥 검사 오프셋 |
| Floor Mask / Normal Min Y | 기본 Raycast 레이어 / 0.6, 바닥 판정 대상과 경사 제한 |

예를 들어 연결점 Y=22m, 바닥 Y=10m이면 발 기준 pivotHeight=0.9m와 여유 0.5m를 제외한 허용 길이는 10.6m이다. 더 짧은 줄은 늘리지 않는다. 최소 길이로도 여유가 부족하면 `Floor clearance limited by minimum rope`를 표시한다.

실제 줄 길이는 연결 순간 바꾸지 않고 FixedUpdate에서 감는다. 초당 감소량 외에도 남은 제약 보정 예산의 25%로 감소량을 제한하며, CharacterController.Move의 capsule sweep을 통과한 경우에만 새 길이를 확정한다. 보정 예산이 부족하면 해당 step의 감기를 미루고, 벽이 감기를 막으면 기존 길이를 유지하고 감기를 중단한다. 일반 스윙의 충돌/과도한 보정 시 해제 규칙은 유지한다. HUD는 `현재 길이 -> 목표 길이`와 Reeling 상태를, 선택 Gizmo는 목표 반지름과 샘플 바닥을 표시한다.

예측 계산도 복사한 목표 길이에 같은 감소 속도·보정 예산 규칙을 적용하며 실제 줄 길이나 플레이어를 바꾸지 않는다. 현재 구현은 기존 거리 제약을 점진적으로 바꾸는 위치 보정 방식이며, 별도의 윈치 힘/토크 시뮬레이션은 아니다.

매 프레임 바닥을 다시 찾거나 원 전체를 샘플링하지 않는다. 연결당 최대 3회 Raycast와 감기 중의 추가 sweep/제약 계산 비용이 있다. 바닥이 없는 공간·다른 높이의 지형·움직이는 바닥·샘플 위치 사이의 장애물은 정확히 판단하지 못한다. 연결 후 바닥 높이가 바뀌어도 목표는 고정된다. 큰 여유가 필요한데 감을 시간이 부족하면 바닥에 먼저 닿을 수 있으므로 기존 충돌 검사를 유지한다. 실제 VR에서 조작감·멀미와 성능을 검증해야 한다.

2026-10-22 검증: Unity 6000.3.24f1에서 컴파일 성공, EditMode **10/10**, PlayMode **3/3** 통과. 추가 테스트는 발 여유/최소 길이/늘리지 않음, 감기 속도·보정 예산·0/NaN dt·옵션, 실제 물리 단계의 점진적 감소, 바닥 변경 뒤 목표 고정, 예측의 실제 줄 비변경과 다음 step 일치, 바닥 미검출·벽 차단·해제 정리를 확인한다. 로그는 `Logs/FloorReel-EditMode.xml`, `Logs/FloorReel-PlayMode.xml`과 같은 이름의 `.log`이다. HMD 실측은 미수행이다.

## 파라미터와 성능

`Settings/DefaultSwingSettings.asset`의 Inspector Tooltip에 단위와 역할을 기재했다.

| 항목 | 기본값 |
|---|---:|
| 중력 | 18 m/s² |
| 최대 속도 | 35 m/s |
| 지상 가속 / 지상 속도 | 24 m/s² / 8 m/s |
| 공중 조향 / 점프 | 4 m/s² / 8 m/s |
| 최대 연결 거리 / 최소 줄 길이 | 40m / 1m |
| 최대 줄 길이 | 40m (신규 연결의 신체 pivot 기준 상한) |
| 물리 step당 보정 예산 / 길이 허용 오차 | 1.5m / 0.08m |
| 충돌 이동 substep | 0.2m |
| 물리 pivot 높이 / 낙하 실패 높이 | 0.9m / Y -13m |

attachMask는 layer 8 `SwingSurface`(256)다. 메인 씬의 비어 있던 마스크(0)를 복구했고 무한 씬의 빈 마스크는 Awake에서도 복구한다. 플레이어 capsule은 Ignore Raycast layer 2이며 자기 몸은 조준/접지 검사에서 제외한다. 연결 Raycast는 모든 일반 충돌체의 첫 hit를 검사하므로 연결 불가 벽 뒤 타깃에 붙지 않는다. 타깃은 정적 물체만 지원한다.

기존 Fixed Timestep **0.02초(50Hz)**를 유지했다. XR 표시 주사율과 물리 주기는 별도다. 줄은 Rigidbody 체인 대신 LineRenderer 하나를 사용한다. 정적 프리미티브/불투명 Unlit 재질을 사용하고 새 코스의 실시간 그림자는 끈다. 런타임 전체 씬 탐색과 반복 GetComponent는 없다. HUD의 제한된 문자열 갱신을 제외하고 이동/줄 업데이트에서 프레임별 배열·컬렉션 생성을 하지 않는다. VIVE Pro 90FPS 및 Quest 3 지원 모드 120FPS는 **향후 실측 목표**이며 달성을 검증한 것이 아니다.

## 검증

Unity 6000.3.24f1 batch Editor로 컴파일 및 실제 씬/프리팹/재질/설정 생성에 성공했다. 제한 실행 환경에서 최초 Editor 프로세스가 소켓 초기화 중 충돌하여 일반 실행 환경으로 검증했다.

`Window > General > Test Runner`에서 EditMode의 `VRWebSwing.Tests`(10개)와 PlayMode의 `VRWebSwing.PlayModeTests`(통합 5개)를 각각 실행한다. 기존 스윙/입력/벽 충돌/복귀 회귀와 비교 모드/예측/중단/CSV, 바닥 기준 자동 줄 감소, 무한 맵을 검증한다. 이전 기록은 당시 코어 검증 이력이며 최신 검증은 위의 무한 맵 절과 루트 README를 참고한다.

배치 명령:
```text
Unity.exe -batchmode -nographics -projectPath <project> -runTests -testPlatform EditMode -testFilter VRWebSwing.Tests -testResults <project>/Logs/WebSwing-Tests.xml -logFile <project>/Logs/WebSwing-Tests.log
Unity.exe -batchmode -nographics -projectPath <project> -runTests -testPlatform PlayMode -testFilter VRWebSwing.Tests -testResults <project>/Logs/WebSwing-PlayMode.xml -logFile <project>/Logs/WebSwing-PlayMode.log
```

로그는 `Logs/WebSwing-Generate.log`, `Logs/WebSwing-Tests.log`, `Logs/WebSwing-PlayMode.log`이고 결과 XML도 Logs에 있다. Logs는 기존 gitignore 대상이다.

### 최종 검증 기록 (2026-10-14)

- 동일 버전 Unity Editor 씬 생성 및 스크립트 컴파일: 성공, 종료 코드 0. 새 코드의 컴파일 오류와 런타임 NullReference/ArgumentException 없음.
- EditMode: **4/4 통과** (느슨한 줄, 최대 길이 보정, 접선/안쪽 속도 보존, 일치하는 연결점의 영벡터 안전성).
- 실제 PlayMode: **1/1 통합 테스트 통과**. 물리 업데이트 사이에 두 번의 누름/놓음(총 4 edge)을 실제 Input System에 주입하여 모두 순서대로 보관됨을 확인했다. 성공/실패 연결, 소유 손 해제, 반대 손 재연결, 해제 관성, 근접 연결 거부, 30 물리 단계의 진자 길이 제약, 얇은 벽 충돌, 착지, 자동 낙하 복귀, 순차 CP 및 최근 CP 복귀, 완료·전체 재시작까지 확인했다.
- 생성 도구 재실행: 종료 코드 0, 씬 SHA-256 동일, 파일 수 **56 → 56**. 중복 생성 및 기존 씬 덮어쓰기 없음 (`Logs/WebSwing-Idempotence.log`).
- 기존 패키지/Unity 버전/물리 주기 유지. 템플릿 씬은 보존하되 빌드 실행 대상에서 제외했다.
- 장비의 OpenXR 런타임이 없어 XR 초기화 진단은 발생했다. 데스크톱 테스트는 계속 정상 진행했다. HMD/실제 컨트롤러 입력, 렌더 화면 시각 검수, 장비 빌드·배포, 비네트 체감, 실제 VR 프레임 성능은 미검증이다.

## 알려진 제한과 후속 작업

- 데스크톱 자동 검증은 실제 VR 추적·컨트롤러 바인딩·멀미·주사율 검증을 대체하지 않는다. HMD 실측, Android 빌드/장비 설치, 렌더 시각 품질 점검은 별도다.
- 정적 건물에 줄 하나만 지원한다. 움직이는 연결점, 줄 벽 감김, 두 줄 동시 연결, 전투/도시 콘텐츠는 없다. 줄이 벽에 가려지는 시각적 교차는 허용하며 신체 보정이 벽에 막힐 때 해제한다.
- 룸스케일 capsule 추종, 손 모델, snap turn, 장비별 재시작 버튼/입력 에셋 외부화는 후속 작업이다.
- 목표 프레임 성능, 보정 예산, 공중 조향, 비네트 강도, 코스 난이도를 실제 장비에서 조정해야 한다. 플랫폼과 CP 크기는 처음 연결하기 쉽게 넓게 잡았다.
- substep은 정적 회색 박스 코스용이다. 복잡한 모서리·이동 장애물·극단적인 프레임 정지까지 일반적인 CCD 보장을 하지 않는다.
