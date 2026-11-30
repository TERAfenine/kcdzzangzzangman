# Changdae · Unity 애니메이션

`Assets/Changdae`에는 리깅된 캐릭터 FBX 한 개와 같은 뼈대에서 재생하는 애니메이션 FBX 세 개가 들어 있습니다. `Source/rig.blend`는 모델과 리깅을 수정할 수 있는 Blender 원본입니다.

## 프로젝트에 넣기

1. ZIP을 풀고, 안의 `Assets/Changdae` 폴더와 `Assets/Changdae.meta`를 Unity 프로젝트의 `Assets` 안으로 복사합니다. 폴더 안의 모든 `.meta` 파일도 함께 복사해야 프리팹과 클립의 연결이 유지됩니다.
2. Unity에서 임포트가 끝나면 `ChangdaeCharacter.prefab`을 씬에 놓고 Play를 누릅니다. 기본 상태는 걷기입니다.
3. 게임 코드에서 캐릭터의 `Animator`에 재생할 상태를 지정합니다. 예를 들어 `animator.Play("Base Layer.Jumpscare", 0, 0f);`는 점프스케어를 처음부터 재생합니다. 이동 상태로 돌아갈 때 같은 방식으로 `Walk` 또는 `Run`을 지정합니다.

| 상태 이름 | 애니메이션 FBX | 길이 | 재생 방식 |
|---|---|---|---|
| `Walk` | `Changdae@Walk.fbx` | 1.5초 · 24fps | 제자리 반복 |
| `Run` | `Changdae@Run.fbx` | 1초 · 24fps | 제자리 반복 |
| `Jumpscare` | `Changdae@Jumpscare.fbx` | 2.4초 · 30fps | 정면을 향해 돌진한 뒤 마지막 자세 유지 |

## 기존 Animator에서 사용하기

`Changdae.fbx`가 원본 모델이며 세 클립은 이 모델의 **Generic Avatar**를 공유합니다. 자신의 컨트롤러를 쓰려면 Project 창에서 각 `Changdae@…fbx`를 펼쳐 내부 Animation Clip을 Animator 상태에 연결합니다. 캐릭터의 Animator에는 `Changdae.fbx`의 Avatar를 지정합니다.

프리팹은 발바닥이 지면 높이에 오고 캐릭터가 로컬 +Z를 보도록 맞췄습니다. Unity에서 기본 키는 약 1.79m입니다. 걷기·뛰기의 게임 월드 이동은 게임 코드에서 처리합니다. 점프스케어의 돌진은 캐릭터의 루트 뼈에 들어 있으므로 프리팹의 **Apply Root Motion**은 꺼진 상태로 사용합니다. 실제 게임 카메라의 위치와 효과음 재생 시점은 씬에서 정할 수 있습니다.

원래 점프스케어 장면처럼 고정 카메라 앞으로 얼굴이 들어오는 구도를 재현하려면, 씬에서 카메라를 캐릭터 프리팹 바로 아래에 놓고 다음 로컬 값을 사용합니다.

| Unity Camera 설정 | 원본 장면에 맞춘 값 |
|---|---|
| Transform Position (X, Y, Z) | (1.001, 2.067, 1.708) |
| Transform Rotation (X, Y, Z) | (0, 180, 0) |
| 세로 Field of View | 29.47° |
| Near Clipping Plane | 0.018m |
| 원본 화면 비율 | 1408 × 720 |

눈 텍스처는 `Textures/Changdae_Eyes.png`에 있습니다. 점프스케어의 눈동자·눈꺼풀·입·치아와 뛰기의 옷자락 보정은 원본 모델에 포함된 블렌드셰이프를 사용합니다.

검증 버전은 Unity 6000.6.7f1입니다. 내보내기에는 [참고 영상](https://www.youtube.com/watch?v=5xB6__neiP8)의 단일 애니메이션 설정을 적용했고, 파일 이름은 [Unity의 개별 애니메이션 FBX 규칙](https://docs.unity.cn/6000.3/Documentation/Manual/Splittinganimations.html)을 따릅니다.
