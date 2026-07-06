# 디펜스 게임 세팅 가이드

스크립트는 `Assets/Scripts/` 아래에 모두 작성되어 있습니다. 아래 순서대로 씬을 구성하면 코어 루프(로봇 배치 → 적이 경로를 따라 이동 → 밀기/당기기로 구덩이에 빠뜨려 처치)가 동작합니다.

## 스크립트 구성
```
Assets/Scripts/
├─ Core/GameField.cs         # 필드 싱글턴: Grid/Tilemap/좌표변환/셀 점유
├─ Util/SpriteAnimator.cs    # 스프라이트 프레임 순환 재생
├─ Robots/Robot.cs           # HP3·코스트·쿨다운·타겟팅
├─ Robots/RobotAttack.cs     # 밀치기 거리(knockbackTiles)·정지(stopDuration)
├─ Enemies/EnemyPath.cs      # 디자이너가 지정하는 waypoint 경로 (Gizmo)
├─ Enemies/Enemy.cs          # 경로추종·걷기애니·넉백·정지·구덩이낙하·접촉뎀
├─ Enemies/RoundManager.cs   # 라운드/무리(3~5) 스폰·시작지연·자동진행
├─ Placement/RobotPlacer.cs  # 고스트·셀스냅·유효성 검사·설치
└─ UI/RobotButton.cs, UIPanelController.cs  # 버튼 드래그·키보드 1~4
```

---

## 0. 스프라이트 슬라이스 확인 (이미 되어 있으면 생략)
`push/stop/charge/pull`, `trash_small/big_walk` 는 4프레임 시트입니다. 각 png의 Import Settings에서
- Sprite Mode = **Multiple**, Sprite Editor로 프레임 분할(이미 `_0~_3` 로 슬라이스되어 있음)이 되어 있는지 확인.

## 1. Grid + Tilemap_Ground
1. Hierarchy 우클릭 → **2D Object > Tilemap > Rectangular**. 생성된 `Grid` 자식 Tilemap 이름을 `Tilemap_Ground` 로 변경.
2. `Grid` 컴포넌트의 **Cell Size = (1, 1, 0)** (floor 타일이 PPU 32 → 1 world unit).
3. **Window > 2D > Tile Palette** 열기 → 팔레트로 `Assets/sprites/tile/SPACEX.prefab` 사용(또는 `floor.asset` 타일을 새 팔레트에 드래그).
4. `Tilemap_Ground` 를 대상으로 바닥을 칠하되 **적 경로 중간중간에 빈 칸(구덩이)을 남깁니다.** 이 빈 칸이 함정입니다.

## 2. GameField
1. 빈 GameObject 생성 → 이름 `GameField`, `GameField.cs` 추가.
2. `Grid` = 1번의 Grid, `Ground` = `Tilemap_Ground` 할당. (비워두면 자식에서 자동 탐색)
3. `Enemy Direction` = (-1, 0) (오른쪽→왼쪽).

## 3. 로봇 프리팹 4개
각 로봇은 동일 구조, 값만 다릅니다. 한 개 만들고 복제해서 값·스프라이트만 바꾸세요.
1. 빈 GameObject → `SpriteRenderer` + `SpriteAnimator` + `Robot`(+ 자동으로 `RobotAttack` 추가됨).
2. SpriteRenderer의 Sprite = 해당 로봇 프레임 0, `SpriteAnimator.frames` = 4프레임 배열(idle/attack용). `Robot.idleFrames` 에도 같은 배열 넣으면 대기 애니메이션 재생.
3. Transform Scale = **(4,4,1)** 권장(스프라이트가 작음 — 기존 씬 로봇과 동일).
4. `Sorting Order` 를 타일맵보다 크게(예: 10).
5. 값 설정:

| 프리팹 | 스프라이트 | RobotAttack.knockbackTiles | RobotAttack.stopDuration | Robot.attackCooldown | Robot.cost | Robot.attackRange |
|--------|-----------|---------------------------:|-------------------------:|---------------------:|-----------:|------------------:|
| Robot_Push (밀치기) | push_* | **+1** | 0 | 1 | 1 | 1.2 |
| Robot_Charge (어깨빵) | charge_* | **+3** | 0 | 1 | 1 | 1.2 |
| Robot_Pull (일로와) | pull_* | **-2** | 0 | 1 | 1 | 1.2 |
| Robot_Stop (멈춰) | stop_* | 0 | **1** | 2 | 1 | 1.2 |

6. 각각을 `Assets/Prefabs/` 로 드래그해 프리팹화. (HP는 Robot.maxHp=3 고정)

> **밀치기 거리 조절:** `RobotAttack.knockbackTiles` 숫자만 바꾸면 됩니다. 단위=타일(칸).
> **미는 방향은 배치 시 WASD로 결정**됩니다(월드 상하좌우). `knockbackTiles` 양수=지정 방향으로, 음수=반대 방향으로 이동. `pushDirection`은 배치 때 자동으로 덮어써지므로 인스펙터 기본값은 건드리지 않아도 됩니다.

## 4. 적 프리팹
1. 빈 GameObject → `SpriteRenderer` + `SpriteAnimator` + `Enemy`.
2. **걷기 애니메이션**: `SpriteAnimator.frames` = `trash_small_walk_0~3` 배열, `fps`(예: 8), `loop` 체크. → 적이 걸어올 때 이 4프레임이 재생됩니다.
   - (`Enemy.walkFrames` 에도 같은 배열을 넣으면 정지→재이동 시 걷기 애니로 복귀. 비워두면 SpriteAnimator 자체 재생만 사용.)
3. `Enemy.surprisedSprite` = `trash_small_surprised` (정지/낙하 시 표정).
4. (선택) `flipByDirection` 체크 시 이동 방향으로 좌우 반전. 스프라이트가 왼쪽을 보면 `spriteFacesLeft` 체크.
5. Scale (4,4,1), Sorting Order 로봇과 비슷하게. `moveSpeed`(기본 1.5) 조절.
6. `Assets/Prefabs/` 로 프리팹화. (`trash_big` 버전도 동일 방식으로 하나 더)

## 5. 적 경로 지정 (핵심 — 내가 경로를 그림)
1. 빈 GameObject `Path0` → `EnemyPath.cs` 추가.
2. `Path0` 자식으로 빈 GameObject를 여러 개 만들어 **오른쪽 끝 → 왼쪽 기지 순서**로 배치. (Scene 뷰에 청록색 선/구가 경로로 표시됨)
3. 경로가 **구덩이(빈 칸) 옆이나 사이를 지나가도록** 배치하면, 로봇이 밀거나 당겼을 때 적이 구덩이 셀에 올라가 낙하합니다.
4. `EnemyPath.waypoints` 를 비워두면 자식 순서를 그대로 경로로 사용합니다(따로 안 채워도 됨). 여러 레인이면 `Path1`, `Path2`… 추가.

## 6. 라운드 매니저 (스폰 구조)
1. 빈 GameObject `RoundManager` → `RoundManager.cs`.
2. `Rounds` 리스트에 라운드를 추가하고, 각 라운드마다 `Groups`(스폰 그룹)를 채웁니다.

**필드 구조**
- **Round**
  - `Name` — 식별용 이름
  - `Start Delay` — **라운드 시작 후 첫 적이 나오기까지의 대기(초).** ← "몇 초 뒤 등장" 설정
  - `Groups` — 이 라운드의 무리들
- **SpawnGroup (무리)**
  - `Enemy Prefab` — 스폰할 적
  - `Path` — 어느 경로로 올지 (`Path0` 등)
  - `Count` — **무리 마리 수(3~5 권장)**
  - `Member Interval` — 무리 내 개체 간 스폰 간격(초). 0이면 동시에 우르르
  - `Start Delay` — 라운드 startDelay에 **더해지는** 이 무리만의 추가 지연
- **Round.Available Robots** — 이 라운드에 **사용 가능한 로봇 인덱스**(UI 버튼 0~3). 예: `[0,2]` 면 1번·3번 로봇만 사용 가능, 나머지는 회색+선택 불가. **비워두면 전부 사용 가능**.

**Flow 옵션**
- `Auto Start` — 씬 시작 시 첫 라운드 자동 시작
- `Auto Advance` — 라운드의 모든 적을 처치하면 다음 라운드로
- `Between Rounds Delay` — 라운드 간 대기(초)
- `Loop` — 마지막 라운드 후 반복

> 예) Round1: startDelay=3, Group A(밀치기 잘 통하는 small ×4, path=Path0, memberInterval=0.3, startDelay=0), Group B(big ×3, Path1, startDelay=2)
> → 라운드 시작 3초 뒤 small 4마리가 0.3초 간격으로 무리지어 등장, 그로부터 2초 뒤 big 3마리 등장.

> 여러 무리를 같은 경로로 시간차 스폰하려면 그룹을 여러 개 두고 `Start Delay` 를 다르게 주세요.
> 코드에서 제어하려면 `RoundManager.StartRound(i)` / `StartNextRound()`, 이벤트 `OnRoundStarted/OnRoundCleared/OnAllRoundsFinished` 를 사용하세요.

## 6.5 기지 (HomeBase)
1. 빈 GameObject `HomeBase` → `HomeBase.cs` 추가. **경로의 끝(왼쪽 기지 위치)** 에 둡니다.
2. `Reach Radius` — 적이 이 반경 안에 들어오면 기지 도달로 간주(Scene 뷰에 파란 원 Gizmo). 경로 끝에 도달해도 자동으로 도달 처리됩니다.
3. 적이 기지에 닿으면 그 적의 **`Enemy.trashValue`(기본 1)** 만큼 **쓰레기**가 누적됩니다. (`trash_big` 는 더 큰 값으로 두면 됨)
4. 쓰레기 총량은 **`GameState`(씬 전환에도 유지)** 에 쌓입니다. 읽기: `GameState.Instance.Trash`, 구독: `GameState.Instance.OnTrashChanged(더해진 양, 총량)`, 초기화: `ResetTrash()`. (HomeBase는 위치·감지만 담당하고 값은 GameState로 전달)

## 6.6 여러 맵(씬) 진행 — GameState + LevelFlow
맵을 씬 단위로 나눌 때 사용합니다. 쓰레기 총량은 씬이 바뀌어도 유지됩니다.

1. **씬 복제로 맵 제작:** 지금 씬(`SampleScene`)을 완성한 뒤 `Ctrl+D`(Project에서)로 복제해 `Map1`, `Map2`… 를 만들고, 각 씬의 타일맵/경로/구덩이/`RoundManager`(라운드 구성)/`HomeBase` 를 그 맵에 맞게 편집합니다. 각 씬은 자체 `GameField/HomeBase/RoundManager/RobotPlacer/UI` 를 그대로 가집니다(싱글턴이라 씬당 하나면 됨).
2. **Build Settings 등록:** `File > Build Profiles`(또는 Build Settings)에서 만든 맵 씬들을 **Scenes In Build** 에 모두 추가.
3. **LevelFlow 배치(첫 맵 씬에만):** 빈 GameObject `LevelFlow` → `LevelFlow.cs`.
   - `Level Scenes` 에 진행 순서대로 씬 이름 입력(예: Map1, Map2, Map3).
   - `Ending Scene` 에 엔딩 씬 이름(선택).
   - DontDestroyOnLoad 라 첫 씬에만 두면 됩니다(다른 씬에 중복 있어도 자동 제거, 진행도 유지).
4. **자동 진행:** 각 씬 `RoundManager` 의 **`Advance Level On Finish` 체크**(기본 켜짐). 그 씬의 모든 라운드를 클리어하면 `LevelFlow` 가 다음 씬을 로드합니다.
5. **(선택) GameState 오브젝트:** 인스펙터에서 쓰레기 값을 보고 싶으면 첫 씬에 빈 GameObject `GameState`+`GameState.cs` 를 둬도 됩니다. 없으면 처음 적립될 때 자동 생성되어 유지됩니다.

## 7. UI 패널 (배치)
1. **GameObject > UI > Canvas** 생성. 이때 함께 만들어지는 **EventSystem** 을 선택하고, Inspector에 `Standalone Input Module` 이 아니라 **`Input System UI Input Module`** 이 붙어 있는지 확인(버튼이 "Replace with InputSystemUIInputModule" 버튼을 보여주면 눌러 교체). ※ 이 프로젝트는 새 Input System 전용이라 필수.
2. Canvas 아래 Panel 생성, 그 안에 **Button 4개**(1/2/3/4).
3. 빈 GameObject `PanelController` (Canvas 아래) → `UIPanelController.cs` 추가.
   - `robotPrefabs` = [Robot_Push, Robot_Stop, Robot_Charge, Robot_Pull] 순서(원하는 매핑대로).
   - `placer` = 8번에서 만들 RobotPlacer.
   - `roundManager` = 6번 RoundManager (비우면 자동 탐색). **라운드별 사용 가능 로봇**을 여기서 읽어 버튼을 켜고 끕니다.
4. **버튼 4개의 부모**가 `UIPanelController` 오브젝트가 되도록 두거나(권장), 각 Button을 PanelController 자식으로 옮김. 각 Button에 `RobotButton.cs` 추가하고 `robotIndex` = 0/1/2/3.
   - (RobotButton은 `GetComponentInParent<UIPanelController>()` 로 패널을 찾으므로 버튼이 PanelController의 하위에 있어야 함)
   - **회색 처리**: RobotButton의 `Icon` 은 비우면 버튼 자신의 Image를 사용. 비활성 시 `Disabled Color`(기본 회색)로, 활성 시 `Available Color`(흰색)로 바뀌고 드래그/키보드 선택이 막힙니다. 아이콘이 별도 자식 Image면 그걸 `Icon` 에 연결.

## 8. RobotPlacer
1. 빈 GameObject `RobotPlacer` → `RobotPlacer.cs`.
2. `worldCamera` = Main Camera(비우면 `Camera.main` 자동).
3. **`Direction Arrow Sprite` = `dir_down`** 할당 — Project에서 `sprites/dir_down.png`의 ▶를 펼쳐 서브 스프라이트 `dir_down_0`을 드래그. (아래를 가리키는 이 화살표를 90°씩 회전해서 배치 미리보기 + 로봇 바닥에 표시합니다. 미할당 시 화살표만 안 보이고 나머지는 정상 동작.)
4. (선택) `Arrow World Size` 로 화살표 크기 조절.
5. 이 오브젝트를 `UIPanelController.placer` 에 연결.

## 9. 실행
- Play → 패널 버튼을 **누른 채 필드로 드래그**하면 셀에 스냅된 고스트(초록=설치가능/빨강=불가)가 따라오고, 놓으면 설치됩니다.
- **배치 직전 WASD로 "적을 밀 방향"을 선택**합니다(dir_down 화살표가 그 방향을 가리키며 로봇 바닥에 표시됨). W=위, A=왼쪽, S=아래, D=오른쪽. 마지막 선택 방향이 다음 배치까지 유지됩니다.
- 키보드 **1~4** 로도 배치 시작(마우스 추종, 좌클릭 설치, 우클릭/ESC 취소). 이 모드에서도 WASD로 방향 선택.
- 적이 경로를 따라 오면 로봇이 쿨다운마다 선택된 방향으로 밀기/정지. **밀려서 바닥 없는 칸(구덩이)에 올라간 적은 낙하·소멸**합니다. 구덩이에 안 빠지면 경로에 다시 붙어 계속 진행합니다.
- 팁: 경로 **옆(위/아래)에 구덩이**를 두고, 그 옆 칸에 로봇을 놓은 뒤 구덩이 쪽 방향(W/S)으로 밀면 적이 경로 밖 구덩이로 빠집니다.

---

## 10. 타이틀 / 엔딩 씬
전체 흐름: **Title → Map1 → Map2 → … → (마지막 맵 클리어) → Ending**. 쓰레기 총량은 `GameState`로 계속 유지됩니다.

### 10-1. Title 씬
1. 새 씬 `Title` 생성 → **Canvas + EventSystem**(EventSystem은 `InputSystemUIInputModule`).
2. 빈 GameObject `TitleController` → `TitleController.cs`. `First Level Scene = Map1`(= LevelFlow.levelScenes[0] 와 동일).
3. **Start 버튼** 만들고 OnClick → `TitleController.StartGame`. (Quit 버튼 → `QuitGame` 선택)

### 10-2. Ending 씬
1. 새 씬 `Ending` 생성 → Canvas + EventSystem.
2. **TMP 텍스트 3개** 배치: 엔딩 이름(label), 설명(description), 쓰레기 수치(trash). (TMP 처음 쓰면 상단 안내에서 **Import TMP Essentials** 한 번 클릭)
3. 빈 GameObject `EndingController` → `EndingController.cs`.
   - `Endings` 배열 구성. 각 항목: `Label`, `Description`, `Min Trash`(이 값 이상이면 후보), `Label Color`. **최소 하나는 Min Trash = 0**.
   - 예: `[깨끗한 기지 / minTrash 0]`, `[쓰레기 더미 / minTrash 10]`, `[쓰레기 행성 / minTrash 30]` → 쓰레기 총량이 조건을 만족하는 것 중 **가장 높은 등급**이 채택됨.
   - `Label Text`/`Description Text`/`Trash Text` 에 2번 TMP들 연결. `Title Scene = Title`.
4. **버튼**(선택): 타이틀로 → `EndingController.BackToTitle`, 다시하기 → `EndingController.Restart`.

### 10-3. 연결 정리
- **첫 레벨 씬(Map1)** 의 `LevelFlow`: `Level Scenes = [Map1, Map2, …]`, **`Ending Scene = Ending`** → 마지막 맵 클리어 시 엔딩으로.
- **Build Settings**(File > Build Profiles/Settings)에 `Title`, 모든 `Map*`, `Ending` 씬을 전부 추가. 첫 실행을 타이틀로 하려면 `Title` 을 맨 위로.
- 이름 일치 필수: `TitleController.firstLevelScene` == `LevelFlow.levelScenes[0]` == `"Map1"`.

## 기존 씬 정리
`SampleScene` 에 수동 배치된 `push_0 / stop_0 / charge_0 / pull_0` 스프라이트 오브젝트는 삭제해도 됩니다(테스트용 흔적).

## 동작 파라미터 요약 (인스펙터에서 조절)
- 밀치기 거리: `RobotAttack.knockbackTiles`
- 정지 시간: `RobotAttack.stopDuration`
- 공격 쿨다운/코스트/**준비 시간(attackDelay, 기본 0.3s)**: `Robot`
- **무리 공격 범위**: `Robot.attackRange` — 이 반경 안의 **모든 적**을 한 번에 밉니다(무리 낙하). 크게 할수록 더 많은 적을 동시에 밀어냄.
- 적 속도/넉백 트윈 시간/접촉 데미지 주기/걷기 반전: `Enemy`
- 라운드/무리 수/시작 지연/무리 간격: `RoundManager` (Round.startDelay, SpawnGroup.count·memberInterval·startDelay)
- 기지 도달 반경/쓰레기 누적: `HomeBase.reachRadius`, 적별 `Enemy.trashValue` (엔딩용 총량 = `GameState.Instance.Trash`, 씬 전환에도 유지)
- 맵(씬) 진행: `LevelFlow.levelScenes`(순서), `RoundManager.advanceLevelOnFinish`(클리어 시 다음 씬)
