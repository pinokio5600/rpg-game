# RPG 게임

모바일(Android, iOS)용 3D 쿼터뷰 자동사냥 성장형 RPG. 중세 정통 판타지 분위기의 독자적인 게임이다. 그래픽은 반실사풍(리니지풍)이다.

자세한 기획과 진행 상황은 [docs/PLAN.md](docs/PLAN.md)에 있다.

## 무엇으로 만드나

### 게임
| 항목 | 사용 도구 |
|---|---|
| 게임 엔진 | Unity 6 (LTS) |
| 언어 | C# |
| 이동·길찾기 | Unity NavMesh |
| 결제 | Unity IAP (영수증은 서버에서 검증) |
| 로그인 | 게스트 → 구글 로그인, iOS는 Sign in with Apple |

### 서버 (2개월차)
| 항목 | 사용 도구 |
|---|---|
| 서버 | 기존 AWS 서버에 게임용 API 추가 |
| DB | 기존 앱과 분리된 게임 전용 DB |

### 그래픽
| 단계 | 사용 도구 | 하는 일 |
|---|---|---|
| 1. 컨셉 이미지 | ComfyUI + SDXL (로컬), Gemini / ChatGPT | 정면·A포즈·단색 배경 캐릭터 이미지 |
| 2. 3D 변환 | Tripo | 이미지 → 3D 모델 (로우폴리, FBX) |
| 3. 다듬기 | Blender | 크기·방향·원점 정리, 폴리곤 확인 |
| 4. 리깅·모션 | Mixamo | 뼈대 자동 생성, 대기·달리기·공격·피격·사망 모션 |
| 5. 게임 적용 | Unity | Humanoid 설정, Animator 연결 |

맵, 소품, 이펙트는 스타일라이즈드 판타지 에셋 팩을 쓴다.

### 로컬 이미지 생성 (ComfyUI)
- 위치: `C:\workspace\ComfyUI`
- 모델: SDXL Base 1.0 (상업적 이용 가능), xinsir OpenPose ControlNet SDXL (Apache 2.0)
- 스크립트: [tools/comfyui/](tools/comfyui/)
  - `generate.py`: 프리셋(모험가, 기사, 고블린, 해골)으로 컨셉 이미지 생성
  - `inpaint.py`: 이미지의 일부만 다시 그리기
  - `draw_pose.py`: A포즈 뼈대 이미지 생성

### 모델 정리 (Blender)
- Blender 5.3, 스크립트 [tools/blender/](tools/blender/)
  - `prepare_model.py`: Tripo GLB → 게임용 FBX
  - `fix_head_weights.py`: Mixamo 리깅 후 귀 등 머리 부분 가중치 수정

### 빌드·배포
- 개발 중: 로컬 빌드
- 출시 단계: Codemagic 또는 GameCI로 자동화

## 폴더 구조
```
rpg-game/
├── README.md        이 문서
├── docs/PLAN.md     기획·진행 상황
├── art/concept/     컨셉 이미지 (캐릭터, 변신, 몬스터, 보스)
├── art/models/      3D 모델
├── tools/comfyui/   이미지 생성 스크립트
├── tools/blender/   모델 정리 스크립트
├── client/          Unity 프로젝트 (생성 예정)
└── server/          게임 API 서버 (2개월차)
```
