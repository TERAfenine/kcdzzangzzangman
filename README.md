# 하수도 청소 / Forest Cleanup

Unity 6000.6.7f1 · URP · Windows x64

## 실행
- `Assets/Scenes/ForestCleanup.unity`를 열고 Play.
- 씬이 없다면 메뉴 `Forest Cleanup > Create or refresh game scene` 실행.
- Windows 빌드: `Builds/Windows/ForestCleanup.exe`.
- WASD 이동 / 마우스 시점 / Shift 달리기 / E 줍기·숨기·나오기 / Esc 일시정지.
- 2m 이내에서 쓰레기나 그 주변의 빛나는 바닥을 조준하고 E를 누르면 수거합니다. 10개를 모두 수거하고 하수도의 녹색 EXIT 표지 앞으로 가면 승리합니다.
- 첫 수집 10초 뒤 시야 밖의 통로에서 괴물이 등장합니다.
- 하수도 일곱 곳의 큰 쓰레기더미 근처에서 E를 누르면 뒤에 숨습니다. 숨은 동안에는 괴물에게 들키지 않고 화면 아래 검은 띠에서 남은 시간을 볼 수 있습니다. 마우스로 둘러보거나 E로 일찍 나올 수 있으며, 8초가 지나면 자동으로 나옵니다.

## 구성과 조정
씬에 배치된 Sewer Map이 하수도 모델입니다. 시작점, 출구, 수집물과 괴물의 등장 위치는 SewerLayout에 정의되어 있습니다.
PlayerMotor: 걷기 3, 달리기 5, 마우스 감도 0.09.
최대 6초 동안 달릴 수 있습니다. 스태미나가 남아 있으면 달리기를 멈추자마자 회복하고, 모두 소진하면 2초 후 회복을 시작합니다. 빈 상태에서 완충까지 회복에 4초가 걸리고, 완충 후 1.5초 뒤에 바가 사라집니다.
Shift를 누르면 화면 하단에 바가 나타나며, 이동하며 달릴 때만 소모됩니다. 완전히 소진되면 걷기로 전환되며, 회복 후 Shift를 놓았다 다시 눌러 달릴 수 있습니다.
스태미나 시간은 PlayerMotor의 Stamina 설정 필드에서 조정할 수 있습니다. 일시정지 중에는 소모·회복·숨김 타이머가 멈춥니다.
괴물은 배회할 때 4m/s, 추격할 때 플레이어 달리기 속도(기본 5m/s)로 이동합니다. 반경 12m, 360도 시야 안에서 플레이어를 발견하면 추격합니다. 장애물·거리로 플레이어가 보이지 않으면 즉시 추격을 멈추고 주변 14m 내 도달 가능한 무작위 지점으로 이동합니다. 도착 후 새 지점을 고르고, 다시 발견하면 추격합니다. Inspector에서 sightRange, fieldOfView, wanderRadius를 조정할 수 있습니다.
GameSession: 수집 수, 지연 스폰, 승패, 일시정지, 한국어 HUD.

## 친구의 괴물 모델 적용
1. FBX와 재질을 Assets 아래에 임포트하고 Prefab을 만듭니다.
2. Prefab은 발바닥이 원점, +Z가 정면, 높이 약 2m가 되도록 맞춥니다.
3. ForestCleanup 씬의 Forest Cleanup 오브젝트에서 Monster Visual Prefab에 지정합니다.
4. 모델에는 이동 스크립트/Collider/NavMeshAgent를 넣지 않습니다. Animator의 Apply Root Motion은 끕니다.
5. 외형만 Visual 자식으로 생성되므로 모델 없이도 게임은 동작합니다.
게임 씬을 새로 구성할 때에도 기존 괴물 모델 연결을 유지합니다.

## 에셋
배경은 프로젝트 루트의 Sewer_Map.blend에서 가져왔습니다. 원본의 면 조명 53개는 위치와 색을 가져와 Unity 실시간 점 조명으로 구성했습니다. Unity는 Assets/Resources/Sewer/SewerMap.fbx를 사용합니다.

## 빌드 및 자동 검증
Unity 배치 실행의 `-executeMethod ForestBuild.Build`로 씬 생성 및 Windows 개발 빌드.
실행 파일에 `-forestSmoke -batchmode`를 전달하면 자동 검증하고 성공 0/실패 1로 종료합니다.
로그에 `FOREST_SMOKE_PASS`가 있어야 통과입니다. 빌드 로그: Logs/ForestBuild.log.
자동 검증은 수동 플레이의 체감 난이도와 5~8분 플레이 시간을 보장하지 않습니다.

## 검증 결과 (2026-11-09)
- Unity 6000.0.50f1 Windows x64 빌드 성공.
- 최종 Windows 실행 파일 자동 검증 종료 코드 0 / FOREST_SMOKE_PASS.
- 10개 수집물 및 순찰 경로 접근성, 벽 시야 차단, 출구 잠금, 중복 수집 방지 확인.
- 10초 지연 스폰, 실제 출구 승리, 추격 진입/해제, 접촉 실패, 승리·실패 후 씬 재시작 초기화 확인.
- 숨김 창 ScreenCapture는 검은 화면을 반환하여 Camera.Render로 배경을 별도 확인했습니다.
- 배경 캡처: Builds/Windows/ForestPreview.png (HUD 미포함).
- 손으로 조작하는 전체 플레이, HUD의 시각 배치, 실제 소리의 체감 크기와 5~8분 난이도는 별도 확인이 필요합니다.
- 배포할 때는 exe 하나가 아니라 Builds/Windows 폴더 전체를 전달하세요.


## 괴물 시야·무작위 이동 변경 (2026-11-26)
- 시야는 표시하지 않으며, 주변 360도·12m 이내에서 벽 등으로 가려지지 않은 플레이어를 발견하면 추격합니다.
- 추격 중에도 동일한 시야 조건을 적용합니다. 시야에서 벗어나면 즉시 무작위 배회로 전환합니다.
- 주변 14m 내 NavMesh에서 도달 가능한 목적지를 선택하고, 도착하면 다시 선택합니다. 유효 지점이 없으면 1초 후 재시도합니다.
- Windows 빌드 갱신 및 실행 파일 자동 검증 통과(종료 코드 0, FOREST_SMOKE_PASS).
- 정면 감지, 후방·거리 초과 시 즉시 추격 해제, 벽 가림, 재발견 추격, 무작위 이동·목적지 재선택 확인. 기존 스태미나·수집·승패·재시작 검증도 통과했습니다.
