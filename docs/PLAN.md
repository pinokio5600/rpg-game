# RPG 게임 프로젝트 계획

> 이 문서는 Claude Code와 나눈 기획 대화를 정리한 것이다. 새 세션에서는 이 문서부터 읽고 이어서 진행한다.

## 게임 방향
- **장르**: 자동사냥 성장형 RPG (리니지M 같은 느낌, 단 독자적인 게임)
- **플랫폼**: 모바일 전용 (Android, iOS 동시 출시)
- **시점**: 3D 쿼터뷰, 고정 카메라
- **그래픽 스타일**: 반실사 판타지 (리니지풍. 사실적인 비율·재질, 차분한 색. 만화·애니메이션풍 X). 2026-12-10에 스타일라이즈드에서 변경
- **구조**: 혼자 하는 성장형 + 데이터는 서버 저장. 실시간 멀티플레이는 나중 단계.

## 확정된 결정 사항
- **아트 방향**: 중세 정통 판타지 (은색 판금, 금장식, 진홍색 천, 묵직하고 웅장한 분위기).
  밝은 판타지와 다크 판타지 중간. 다크 판타지 요소는 몬스터·보스 쪽에 사용.
- **장비와 외형 구조**: "장비 = 능력치, 겉모습 = 변신"
  - 갑옷·장신구는 능력치만 바뀌고 겉모습은 그대로
  - **무기**는 별도 모델을 손 뼈대에 부착해서 겉으로 보이게 함
  - **외형은 변신 시스템**으로 모델 통째 교체 (변신 형태 1개 = 모델 1개)
  - 몬스터 모델을 변신 형태로도 재활용 가능
  - 이유: Tripo는 캐릭터를 한 덩어리로 만들어서 부위별 교체(모듈식)에 맞지 않음
  - 주의: 시스템 구조만 참고, 리니지M의 변신 이름·디자인·아트는 쓰지 않음
- **기본 캐릭터**: 기본 옷 차림의 초보 모험가 (완전 맨몸 X)
- **종족** (2026-12-10 결정): 종족마다 **남녀** 모델 (스켈레톤은 예외: 남녀 구분 없음). 종족은 계속 추가하므로 데이터(units.json `races`)와 모델만 넣으면 늘어나게 만든다
  - 종족 = 기본 외형, 변신 = 잠시 모델 교체 (변신 구조는 그대로)
  - **인간**: 무난한 능력치. 기존 "초보 모험가"가 인간의 기본 외형이 됨
  - **스켈레톤**: 시작은 약함. 겉모습은 **옷 없이 뼈만** 있는 해골, **남녀 구분 없이 모델 1개** (가는 뼈는 Tripo에서 깨지기 쉬우니 굵은 뼈로). 특정 몬스터(네임드·필드 보스 등)가 **뼈**를 드랍하고, 뼈를 갈아 끼워서 강해짐 (스켈레톤 전용 성장)
    - 정할 것: 뼈 부위(칸) 수, 뼈를 바꾸면 겉모습도 바뀌는지, 인간이 주운 뼈는 어떻게 할지
  - **뱀파이어**: 보류 (설정 정리 중)
  - 스토리는 구상 중

## 컨셉 이미지 (art/concept/)
| 파일 | 용도 | 상태 |
|---|---|---|
| `character/human_male_s44.png` | 인간 남자 (반실사) | **후보 1순위**. 얼굴이 가장 마음에 듦. 흰 리넨 튜닉 + 갈색 어깨 + 가죽 벨트 |
| `character/human_female_s44.png` | 인간 여자 (반실사) | **후보 1순위**. 남자 s44와 같은 복장 계열이라 짝이 맞음 |
| `character/skeleton_s66.png` | 스켈레톤 (반실사, 남녀 공용) | **후보 1순위**. 오래되어 누렇게 바랜 뼈. 원본(`skeleton_pc` seed 66)은 배경이 검어서 → 밝기로 뼈만 분리해 인간 후보와 같은 회색 배경에 합성 → 전체를 약하게 덧그려(`inpaint.py --soft --denoise 0.4`, seed 3) 조명·가장자리 정리. 팔뚝·정강이·손가락이 가늘어 Tripo에서 깨질 수 있음 |
| `character/adventurer_s22.png` | 기본 모험가 (만화풍, 이전) | 3D 변환 완료 (`art/models/character/`). 반실사 인간으로 교체 예정 |
| `transform/knight_s22.png` | 기사 변신 형태 | 후보 (망토 없음, Tripo에 가장 적합) |
| `transform/knight_s44_face.png` | 기사 변신 형태 | 후보 (얼굴 보임, 망토 있어서 재생성 필요) |
| `boss/fallen_knight_s202.png` | 타락한 기사 보스 | 후보 (다크 판타지, A포즈 아님) |
| `monster/goblin_final.png` | 첫 몬스터: 고블린 | **확정 최종본**, 프로토타입 3D는 완료 (`art/models/goblin/`). 유료 Tripo로 다시 만들 때 이 이미지 사용 (s707_fix에서 뿔만 작은 마스크로 인페인팅 제거 + 정수리 윤곽 다듬기. 원래 피부색 유지) |
| (삭제됨) `monster/goblin_s707_fix.png` | 고블린 중간본 | 무료 Tripo 프로토타입 모델은 이 이미지로 만듦. 원본은 ComfyUI output의 `goblin_s707_fix_s2_00001_.png` |
| `monster/goblin_s707.png` | 고블린 원본 | 구부정·마른 체형, 이빨, 긴 팔. 포즈 고정 없이 생성 |
| `monster/goblin_s44.png`, `goblin_s33.png` | 고블린 (초기안) | 탈락: 근육질 성인 체형이라 사람 같음 |
| `monster/skeleton_s44.png` | 해골 전사 | 후보 (갑옷·천으로 몸이 덮임. 맨뼈 해골은 가는 뼈 때문에 3D 변환에서 깨지기 쉬움) |

알려진 문제: 모험가는 만화풍, 기사는 광택 있는 3D 렌더 풍으로 **화풍이 다름**. 반실사로 바꾸면서 모두 다시 만든다.
화풍 통일: 반실사 기준 캐릭터 1명이 확정되면 그 그림을 기준으로 IP-Adapter 또는 LoRA로 나머지를 맞춘다.
새 프리셋: `human_male`, `human_female`, `skeleton_pc` (`generate.py`)

## 기술 스택
- **엔진**: Unity 6 (LTS), C#
- **서버**: 기존 AWS 서버에 게임용 API 추가 (DB는 기존 앱과 분리)
- **빌드/배포**: 개발 중에는 로컬 빌드. 출시 단계에 Codemagic 또는 GameCI로 자동화
- **스토어 계정**: 구글, 애플 모두 보유 (기존 앱 출시 경험 있음)

## 개발 환경
- 노트북: i7-13650HX, RAM 24GB, RTX 4060 Laptop (VRAM 8GB)

### ComfyUI (로컬 이미지 생성)
- 설치 위치: `C:\workspace\ComfyUI` (v0.47.0 Windows NVIDIA 포터블, Python 내장)
- 실행: `C:\workspace\ComfyUI\run_nvidia_gpu.bat` → http://127.0.0.1:8188
- 모델
  - `models/checkpoints/sd_xl_base_1.0.safetensors` (Stability AI, 상업적 이용 가능)
  - `models/controlnet/openpose_sdxl_xinsir.safetensors` (xinsir OpenPose SDXL, Apache 2.0)
- 생성 속도: 832x1216 이미지 1장에 약 30초
- 결과 폴더: `C:\workspace\ComfyUI\ComfyUI\output`

### Blender 정리 스크립트 (tools/blender/)
- `prepare_model.py`: Tripo GLB → 게임용 FBX (텍스처 경계에서 갈라진 정점 붙이기, 삼각형 줄이기, 키·원점 맞추기, 텍스처 1024px, 미리보기 렌더)
  ```
  "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P tools/blender/prepare_model.py -- art/models/goblin/goblin.glb --height 1.0 --tris 10000 --clip-top 0.95 0.115
  ```
  - `--clip-top Z 폭`: 머리 위 튀어나온 것(뿔 등)을 둥근 정수리로 깎기. 고블린 머리 뿔 제거에 사용
- `fix_head_weights.py`: Mixamo 리깅 후 귀 등 머리 부분을 머리 뼈에만 붙이기 (팔 움직일 때 귀가 늘어나는 문제 해결)
  ```
  "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P tools/blender/fix_head_weights.py -- art/models/goblin/goblin_rigged.fbx
  ```

### 생성 스크립트 (tools/comfyui/)
- `generate.py`: ComfyUI API로 생성. 프리셋(종족 `human_male`·`human_female`·`skeleton_pc`, 이전 `adventurer`·`knight`·`goblin`·`skeleton`)과 시드 지정. 공통 문구가 반실사풍 + 만화풍 금지
  ```
  python tools/comfyui/generate.py adventurer --seeds 11 22 33 44
  ```
- `draw_pose.py`: A포즈 OpenPose 뼈대 이미지 생성 (ComfyUI 내장 Python으로 실행, PIL 필요)
  ```
  C:\workspace\ComfyUI\python_embeded\python.exe tools/comfyui/draw_pose.py C:\workspace\ComfyUI\ComfyUI\input\pose_apose_front.png
  ```
- `inpaint.py`: 이미지 일부(타원 영역)만 다시 그리기. `--soft --denoise 0.8`이면 원본을 지우지 않고 덧그림(머리 크기·손 위치 유지, 재질만 바꿀 때). 기본 방식(지우고 새로 그림)은 작은 영역에서 머리가 사라지는 일이 잦음. `--tag`로 결과 이름 지정. 컨셉 이미지의 일부만 고칠 때 사용 (ComfyUI 내장 Python으로 실행)
  ```
  C:\workspace\ComfyUI\python_embeded\python.exe tools/comfyui/inpaint.py art/concept/monster/goblin_s707.png --box 270 600 500 890 --prompt "..." --seeds 1 2 3 4
  ```
- `pose_apose_front.png`: 현재 쓰는 A포즈 뼈대 (ComfyUI `input` 폴더에도 같은 파일 있음)
- ComfyUI 콘솔 창(bat)을 닫으면 서버도 꺼진다. 생성 중에는 창을 열어 둘 것(최소화는 괜찮음)
- 프롬프트 요령: 정면, A포즈, **맨손**(무기는 따로 만듦), **망토·후드·긴 코트 금지**(3D 변환과 애니메이션에서 깨짐), 단색 배경

## 그래픽 제작 파이프라인
1. **컨셉 이미지**: Gemini / ChatGPT 또는 로컬 ComfyUI(SDXL)
   - 캐릭터는 정면, A포즈, 단색 배경으로 생성
2. **3D 변환**: Tripo (이미지 → 3D, 로우폴리 옵션, FBX 내보내기)
   - 목표: 삼각형 1만 개 안팎, 텍스처 1장(1024~2048px)
3. **다듬기**: Blender (크기·방향·원점 정리, 폴리곤 확인, FBX 재출력). 반복 작업은 Python 스크립트로 자동화
4. **리깅·모션**: Mixamo (대기, 달리기, 공격, 피격, 사망)
5. **Unity 적용**: Humanoid 설정, Animator 연결

보조 수단: 스타일라이즈드 판타지 에셋 팩(맵, 소품, 이펙트), 필요하면 핵심 원화만 외주.

## 첫 목표: 캐릭터 1 + 몬스터 1 프로토타입
- 주인공 캐릭터 1명: 기본 모험가 (`art/concept/character/adventurer_s22.png`)
- 몬스터 1종: 사람형(고블린, 해골 등)으로 시작해야 Mixamo 모션 재사용 가능
- 완성 기준: 쿼터뷰 화면에서 캐릭터가 **자동으로 몬스터를 찾아가 공격 → 몬스터 사망 → 리스폰** 반복

### 진행 상황 (2026-12-06 기준)
- [x] ComfyUI 설치, SDXL + OpenPose ControlNet 세팅
- [x] 아트 방향 결정 (중세 정통 판타지), 장비·외형 구조 결정 (변신 시스템)
- [x] 기본 모험가 컨셉 확정
- [x] 고블린 Tripo 3D 변환 (무료 플랜은 **HD Model H2.5**로 만든 것만 내보내기 가능, GLB로 받음)
  - ⚠️ 무료 플랜 결과물은 권리가 Tripo에 있음 → 프로토타입 전용. 출시용은 유료 구독 기간에 다시 생성
- [x] 모험가 Tripo 3D 변환 (H2.5) → `art/models/character/man.glb`
  - 얼굴이 뭉개짐 (원본 이미지에서 얼굴이 작아서). 출시용은 원본을 업스케일한 뒤 유료 버전으로 다시 생성
- [x] 모험가 정리: 삼각형 189,044 → 15,000 (주인공이라 고블린보다 여유), 키 1.75m → `art/models/character/man_game.fbx`
- [x] 모험가 Mixamo 리깅 (대기 동작 포함) → `art/models/character/man_rigged.fbx`
  - 고블린 걷기·공격·사망 동작으로 시험: 늘어짐 없음. 허리 주머니·손 가중치도 정상 → 수정 불필요
- [x] 모험가 모션 → `art/models/character/anim/` (idle, running(제자리), punch(제자리 연속 펀치), hit_reaction, dying). 모델에 입혀서 확인 완료
  - 공격이 맨손 펀치라 무기를 붙이면 어색함 → 무기 붙일 때 sword slash 계열로 교체
  - 고블린은 무릎을 굽힌 자세라 Mixamo 자동 리깅에서 다리 뼈대가 어긋날 수 있음. 어긋나면 손으로 수정
- [x] 몬스터 1종 컨셉 생성 (`generate.py goblin`, `skeleton` 프리셋 추가). **고블린 확정** (`monster/goblin_final.png`, 구부정하고 마른 야생 고블린, 머리 뿔 없음)
- [x] Blender 5.3 설치, 정리 스크립트 `tools/blender/prepare_model.py`
- [x] 고블린 정리: 삼각형 356,746 → 10,000, 키 1.0m, 머리 뿔 제거 → `art/models/goblin/goblin_game.fbx`
- [x] 고블린 Mixamo 리깅 + 웅크린 걷기(Crouched Walking) → `art/models/goblin/goblin_rigged.fbx`
  - 문제: 넓게 펼쳐진 귀가 어깨 뼈에 붙어서 움직일 때 늘어남 → `fix_head_weights.py`로 머리 위쪽을 머리 뼈 100%로 수정
  - 결과: `art/models/goblin/goblin_rigged_fixed.fbx` (Unity에는 이 파일 사용)
  - 이후 모션은 Mixamo에서 **Without Skin**으로 받아 Unity Humanoid로 입힘 (귀 수정은 한 번만)
- [x] 고블린 나머지 모션 → `art/models/goblin/anim/` (idle, attack, hit_reaction, dying). 귀 수정 모델에 입혀서 확인 완료
  - 모션 파일에 모델도 들어 있음(With Skin). Unity에서는 동작(애니메이션 클립)만 꺼내 쓰고 모델은 `goblin_rigged_fixed.fbx` 사용
  - attack은 앞으로 약 0.9m 전진, 걷기는 한 주기에 약 1m 전진 → Unity에서 루트 모션 끄고 제자리 재생
- [x] Unity 6.6 (6000.6.12f1, LTS 아님) 설치, `client/` 프로젝트 생성 (Universal 3D 템플릿). Input System 전용 설정
- [x] git 저장소 초기화 (`.gitignore`: Unity Library 등 제외, `.gitattributes`: FBX·GLB·PNG 등 Git LFS). 아직 커밋·원격 없음
- [x] 프로토타입 코드 작성 (`client/Assets/`)
  - `Resources/Data/units.json`: 능력치 데이터 (HP, 공격, 사거리, 연속 공격 타이밍 hitTimes, 속도, 키, 리스폰 시간)
  - `Scripts/Battle/`: Unit(공통), PlayerAutoHunt(자동사냥), MonsterAI(맞으면 반격), MonsterSpawner(리스폰)
  - `Scripts/View/`: QuarterViewCamera, DebugHud(임시 HP·처치 수·AUTO 버튼)
  - `Editor/PrototypeSetup.cs`: 메뉴 **RPG > 프로토타입 세팅** 한 번으로 Humanoid 설정·Animator·프리팹·씬(`Scenes/Prototype.unity`) 생성
  - 이동은 NavMesh(AI Navigation 2.0): 게임 시작 때 `NavMeshBakeOnStart`가 바닥+장애물 충돌체로 지도를 굽고, `Unit`이 NavMeshAgent로 길을 찾음 (지도 없으면 직선 이동)
  - 환경 팩(Polytope) 프리팹엔 충돌체가 없어 세팅 메뉴가 원기둥 충돌체를 붙임: 나무는 줄기만, 바위·덤불은 전체. 풀·꽃은 통과
  - 터치 이동: 바닥을 누르면 그곳까지 걸어감(자동사냥보다 우선, 도착하면 AUTO ON이면 사냥 재개). 임시로 `DebugHud`의 OnGUI에서 받음
  - 캐릭터를 가리거나 캐릭터가 아래에 있는 나무·바위는 반투명 (`View/OcclusionFader`, 가리는 동안만 URP Lit 투명 재질로 교체)
  - 경험치·레벨: `PlayerProgress` (수치는 units.json `progression`). 지금은 클라이언트가 계산, 2개월차에 서버가 경험치·레벨을 결정하고 클라이언트는 표시만 하도록 옮김
  - 저장: `Save/PlayerSave`가 바뀔 때마다 바로 저장(1초에 최대 1번) + 앱 백그라운드·종료 때 저장. `Save/SaveStore`가 `persistentDataPath/save.json`에 씀(임시 파일→교체). 서버 연동 때 SaveStore만 교체. 개발용 메뉴: RPG → 저장 데이터 지우기 / 저장 폴더 열기
  - 드랍·가방: 몬스터 드랍표(`units.json` goldMin/goldMax/drops) → `DropTable.Roll`(서버 연동 때 서버가 결정) → 자동 줍기로 `Items/PlayerInventory`(30칸, maxStack까지 쌓임). 아이템 정의는 `Resources/Data/items.json`. 가방 화면 `View/InventoryUI`. 아이콘은 `Resources/Icons/{아이템id}.png`를 넣으면 자동 사용(없으면 색 네모+이름 두 글자). 아이템 종류가 정해지면 ComfyUI로 같은 그림체로 한 번에 생성 예정. 저장 버전 2에 골드·아이템 포함
  - 장비: 아이템 `slot`(지금은 weapon만, `EquipSlots.All`에 추가해 확장). 착용하면 가방에서 빠지고 `Unit.AttackBonus`에 더해짐(최종 공격력 = 데이터+레벨 + 장비). 저장 버전 3에 착용 장비 포함. 무기 종류(`weaponType`)별 공격 동작·타이밍은 units.json `weaponAttacks`(sword: Mixamo 한손검 1.5초, 타격 0.6초). 손의 무기는 `View/WeaponVisual`: `Resources/Weapons/{아이템id}.prefab`(기준점=손잡이 가운데, 날=+Y, m 단위)이 있으면 그 모델, 없으면 상자로 만든 임시 칼. 무기 모델이 생기면 같은 모델을 찍어 가방 아이콘으로도 쓸 예정(모양 통일). 아이콘은 모두 Blender 로우폴리 렌더(같은 조명: `tools/blender/icon_common.py`): 아이템 `make_item_icons.py`(물약·고블린 귀), 무기 `make_<무기>.py`(모델+아이콘), 버튼 `make_ui_icons.py`(가방 → `Resources/UI/`)
  - 왼쪽 위 상태창 `View/PlayerStatusUI`: 레벨 동그라미 + [공격력·공속] / HP바 / MP바. MP는 `maxMp`·`mpRegen`(레벨당 `mpPerLevel`·`mpRegenPerLevel`), 스킬 생기면 `Unit.UseMp`로 사용
  - 물약: `Items/PotionAutoUse`(직접 마시기 + 자동 사용, 수치는 units.json `autoPotion`: HP 50% 이하, 1초 간격). 물약 칸 `View/PotionSlotUI`(AUTO 왼쪽, 누르면 마심, [A]로 자동 켜고 끔, 대기 시간 둥근 그림자). 자동 사용 여부는 저장 버전 4
  - 화면 버튼: 오른쪽 아래 [AUTO](`View/AutoHuntButton`, 켜지면 금색 + 빛 고리 회전, 그림은 `View/UiSprites`가 코드로 생성) + [가방]. 버튼 영역은 `View/UiBlockers`에 등록해 바닥 터치 이동과 겹치지 않게
  - 처치 수는 `Unit.AnyDied(죽은 쪽, 때린 쪽)` 정적 이벤트로 셈 (경험치도 여기에 붙일 예정)
- [ ] **다음**: Unity에서 메뉴 실행 → 플레이로 동작 확인 (모델 방향·크기·애니메이션 확인)

## 한 달 계획 (프로토타입 이후)
- **1주차**: Unity 익히기, Android 폰 빌드, 쿼터뷰 카메라, 터치 이동(NavMesh)
- **2주차**: 캐릭터·몬스터 모델과 애니메이션 적용
- **3주차**: 자동사냥 루프 (타겟 탐색, 공격, HP, 사망, 경험치, 레벨업, 드랍, 자동 ON/OFF)
- **4주차**: UI(HP·경험치바, 스킬 버튼), 인벤토리·장비, 로컬 저장, 폰 테스트

## 2개월차: 서버 연동
- 게스트 로그인 → 구글 로그인, iOS는 Sign in with Apple 필수
- 서버 저장 (레벨, 장비, 골드)
- 오프라인 보상은 **서버 시간 기준**으로 계산
- 인앱결제 영수증 서버 검증 (Unity IAP)

## 폴더 구조
```
rpg-game/
├── README.md            무엇으로 만드는지 (도구·기술 요약)
├── docs/PLAN.md         이 문서
├── art/concept/         확정·후보 컨셉 이미지
├── art/models/          3D 모델 (Tripo 원본 GLB, 정리된 FBX)
├── tools/comfyui/       이미지 생성 스크립트
├── tools/blender/       모델 정리 스크립트
├── client/              Unity 프로젝트 (생성 예정)
└── server/              게임 API 서버 (2개월차)
```

## 원칙
- 게임 시스템은 **리니지M을 참고**한다 (구조·흐름만. 이름·디자인·아트는 쓰지 않음)
  - 플레이어는 맞아도 비틀거리는 동작 없음 (`playHitReaction: false`). 피격은 데미지 숫자·HP 바로 표시 (`View/CombatUI`: 머리 위 HP바는 플레이어 초록·몬스터 빨강(맞은 뒤부터), 숫자는 준 피해 흰색·받은 피해 빨강)
  - 공격은 대기 없이 연속으로 이어짐 (공격 간격 = 공격 동작 길이)
  - 공격 속도 = 기본 `attackSpeed`(데이터) x `Unit.AttackSpeedBonus`(물약·스킬이 바꿈). 동작 재생 속도·간격·타격 시점에 모두 적용
- 중요한 수치(골드, 드랍, 강화 결과)는 **서버가 결정**한다.
- 몬스터·아이템·레벨 수치는 코드에 넣지 말고 **데이터 테이블(JSON 등)로 분리**한다.
- 그래픽보다 **"켜 두면 성장하는 게 재밌는지"**를 먼저 검증한다.

## 출시 전 체크
- 확률형 아이템 확률 공개 (국내 법적 의무)
- 게임 등급분류 (스토어 자체등급분류 여부 확인)
- 사용한 AI 도구·에셋의 상업적 이용 조건 확인 (특히 Tripo 무료 플랜)
