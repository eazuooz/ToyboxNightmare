# Architecture

**English** · [한국어](#구조)

This page explains how ToyboxNightmare is put together, so the tutorial chapters have a map to hang on. Read it once before chapter 01 and again after chapter 09.

## Three layers

| Layer | Where | Assembly | Who changes it |
|---|---|---|---|
| **Game Framework (core)** | `Assets/Plugins/GameFramework.dll` | `GameFramework` | Nobody in this project. It is a separate .NET Standard 2.1 library that knows nothing about Unity |
| **Unity Game Framework** | `Assets/Scripts/` | `Assembly-CSharp` | Rarely. Components, helpers and the base classes `EntityLogic` / `UIFormLogic` |
| **The game** | `Assets/GameMain/` | `Assembly-CSharp` | You. Everything the book writes |

The core is a different assembly, so classes defined there (`ProcedureBase`, `FsmState<T>`) are overridden with `protected override`. The Unity layer is compiled together with the game, so `EntityLogic` and `UIFormLogic` hooks are overridden with `protected internal override`. The compiler reports `CS0507` if you mix them up.

The framework is turned on by one prefab, `Assets/Prefabs/GameFramework.prefab`, placed once in the scene. Each child object is one module (`Procedure`, `Entity`, `Event`, `UI`, `Sound`, `Resource`, …). Game code reaches a module with `GameEntry.GetComponentOrNull<EntityComponent>()` and so on.

## What happens when you press Play

```
BaseComponent (root of GameFramework.prefab)       drives every module each frame
 └ ProcedureComponent → entrance procedure "ToyBoxNightmare.ProcedureMain"  (set on the scene instance)
     └ ProcedureMain.OnEnter
         └ new SurvivalGame().Initialize()          one plain C# object per round
             ├ subscribes to events (character selected, enemy died, player died, entity shown …)
             └ shows two selectable characters as entities (Girl, Boy)
 [click]  PlayerSelectLogic fires CharacterSelectedEventArgs
         └ SurvivalGame spawns the player entity; WeaponLoadout shows four weapon entities
           and each weapon attaches itself to the player's "Antenna"
 [round]  EnemySpawner shows enemy entities from EnemyTable; HUDForm listens to score/health/cooldown events
 [death]  PlayerDiedEventArgs → SurvivalGame.IsGameOver → ProcedureMain changes to ProcedureGameOver
 [R]      ProcedureGameOver changes back to ProcedureMain → a fresh SurvivalGame, entities come back from the pool
```

Solid calls only go downwards (procedure → round → entities). Anything that goes upwards (an enemy died, the score changed) is an **event**. Two objects joined only by an event do not know each other's names — the rule the whole book repeats.

## The framework systems the game uses

| System | Used for | Chapter |
|---|---|---|
| **Procedure** | The big phases: a round (`ProcedureMain`), game over (`ProcedureGameOver`) | 1, 2, 9 |
| **Entity** | Everything that appears and disappears: characters, enemies, weapons, projectiles, effects, the ally. Pooled by default | 3–8 |
| **Resource** (Addressables) | Loading prefabs and sounds by short address (`"Girl"`, `"Zombunny"`) | 3 |
| **Event** | Telling others something happened, without knowing who listens | 3, 7 |
| **FSM** | A character's situation as one class per state (alive / dying / sinking …) | 3–5 |
| **ReferencePool** | Small C# objects created many times per second (entity data, event args) | 3 |
| **UI** | Screens: the HUD and the pause menu | 7 |
| **Sound** | Effects, loops and music through sound groups and one mixer | 8 |

## Patterns the game is built on

**Entity = Logic + Data.** Every entity is a pair: `PlayerLogic` + `PlayerData`, `EnemyLogic` + `EnemyData`, and so on. Stats and tuning values (health, range, cooldown, delays) live in the data. Whoever spawns the entity fills the data from a table (`EnemyTable`, `WeaponTable`, `AllyTable`). The logic never reads tables; it keeps only run-time state (timers, its FSM, cached components) and the prefab contract (child paths).

**Entities are pooled.** An instance is reused after it is hidden, so Unity's `Awake`/`Start` run only once. Use `OnInit` (once per instance), `OnShow` (every spawn) and `OnHide` (every despawn). Hide an entity exactly once — `EntityLogicBase.SafeHide()` guards against a second call. Never `Destroy` or `SetActive` an entity yourself. Entity data goes back to the reference pool on hide, so drop references to it in `OnHide`.

**Entity prefabs carry no logic; UI form prefabs must.** The framework adds `Entity` and the logic component to an entity at run time — putting them on the prefab doubles them. A UI form is found with `GetComponent`, so its `UIFormLogic` must already be on the prefab.

**Weapons are entities attached to the player.** `WeaponLoadout.Equip` shows a weapon entity, the weapon attaches itself to the player's `Antenna` child in `OnShow`, and when the player is hidden the framework hides the attached weapons first. Firing is driven by the player after it has computed the aim point.

**The game runs only inside the framework.** In `Assets/GameMain`:

| To … | do this | not this |
|---|---|---|
| put something on screen | an entity: `ShowEntity` + entity data | objects placed in the scene, `Instantiate` |
| play a sound | `GameSound.PlaySfx` / `PlayLoop` / `PlayMusic` (addresses in `SoundTable`) | calling `AudioSource.Play()` on a prefab |
| find another entity | `EntityFinder.FindPlayerOrNull()` / `FindAllyOrNull()`, or an entity ID → `EntityComponent.GetEntityOrNull` | static singletons |
| run every frame | the `OnUpdate` of an entity, a UI form, an FSM state or a procedure | `MonoBehaviour.Update`, coroutines |
| announce something | `EventComponent.Fire` with a `GameEventArgs` | C# `static event`, calling another object directly |
| show a screen | `UIComponent.OpenUIForm` + a `UIFormLogic` | a scene canvas that queries the game |
| end the game | `GameEntry.Shutdown(EShutdownType.Quit)` | `Application.Quit()` |

The exceptions are deliberate: physics callbacks (`FixedUpdate`, `OnTriggerEnter`), `Camera.main` and the Input System devices — the framework has no physics, camera or input module.

**Extending the framework.** A new framework module cannot be added (`GameFrameworkModule` is internal). A new global system is a `GameFrameworkComponent` added as a child of `GameFramework.prefab`. To change how the framework behaves, replace a helper (`EntityHelperBase`, `UIFormHelperBase`, `SoundHelperBase`, `ILogHelper`, …) in the inspector instead of editing framework code.

---

# 구조

[English](#architecture) · **한국어**

ToyboxNightmare 가 어떻게 짜여 있는지 설명합니다. 튜토리얼의 각 장을 읽을 때 길을 잃지 않게 하는 지도입니다. 1장 전에 한 번, 9장 뒤에 한 번 더 읽으세요.

## 세 층

| 층 | 위치 | 어셈블리 | 누가 고치나 |
|---|---|---|---|
| **Game Framework (코어)** | `Assets/Plugins/GameFramework.dll` | `GameFramework` | 이 프로젝트에서는 아무도. Unity 를 모르는 별도의 .NET Standard 2.1 라이브러리 |
| **Unity Game Framework** | `Assets/Scripts/` | `Assembly-CSharp` | 드물게. 컴포넌트, 헬퍼, 기반 클래스 `EntityLogic` / `UIFormLogic` |
| **게임** | `Assets/GameMain/` | `Assembly-CSharp` | 여러분. 책에서 쓰는 코드 전부 |

코어는 다른 어셈블리라서 거기 있는 클래스(`ProcedureBase`, `FsmState<T>`)는 `protected override` 로 오버라이드합니다. Unity 계층은 게임과 함께 컴파일되므로 `EntityLogic`·`UIFormLogic` 의 훅은 `protected internal override` 입니다. 섞어 쓰면 컴파일러가 `CS0507` 로 알려 줍니다.

프레임워크는 씬에 하나 놓는 프리팹 `Assets/Prefabs/GameFramework.prefab` 으로 켜집니다. 자식 오브젝트 하나가 모듈 하나(`Procedure`, `Entity`, `Event`, `UI`, `Sound`, `Resource` …)입니다. 게임 코드는 `GameEntry.GetComponentOrNull<EntityComponent>()` 처럼 모듈을 꺼내 씁니다.

## Play 를 누르면 일어나는 일

```
BaseComponent (GameFramework.prefab 의 루트)       매 프레임 모든 모듈을 돌린다
 └ ProcedureComponent → 진입 프로시저 "ToyBoxNightmare.ProcedureMain"  (씬의 인스턴스에 설정)
     └ ProcedureMain.OnEnter
         └ new SurvivalGame().Initialize()          판마다 새로 만드는 평범한 C# 객체
             ├ 이벤트 구독 (캐릭터 선택, 적 사망, 플레이어 사망, 엔티티 표시 …)
             └ 고를 수 있는 캐릭터 둘을 엔티티로 띄운다 (Girl, Boy)
 [클릭]  PlayerSelectLogic 이 CharacterSelectedEventArgs 를 보낸다
         └ SurvivalGame 이 플레이어 엔티티를 띄우고, WeaponLoadout 이 무기 엔티티 넷을 띄운다.
           무기는 스스로 플레이어의 "Antenna" 에 붙는다
 [판]    EnemySpawner 가 EnemyTable 대로 적 엔티티를 띄우고, HUDForm 은 점수·체력·쿨다운 이벤트를 듣는다
 [사망]  PlayerDiedEventArgs → SurvivalGame.IsGameOver → ProcedureMain 이 ProcedureGameOver 로 넘어간다
 [R]     ProcedureGameOver 가 ProcedureMain 으로 돌아간다 → 새 SurvivalGame, 엔티티는 풀에서 다시 나온다
```

직접 부르는 호출은 언제나 위에서 아래로만 갑니다(프로시저 → 판 → 엔티티). 아래에서 위로 가는 것(적이 죽었다, 점수가 올랐다)은 전부 **이벤트**입니다. 이벤트로만 이어진 둘은 서로의 이름을 모릅니다 — 책 전체에서 반복되는 규칙입니다.

## 게임이 쓰는 프레임워크 시스템

| 시스템 | 쓰는 곳 | 장 |
|---|---|---|
| **Procedure** | 큰 단계: 한 판(`ProcedureMain`), 게임오버(`ProcedureGameOver`) | 1, 2, 9 |
| **Entity** | 나타났다 사라지는 모든 것: 캐릭터, 적, 무기, 투사체, 이펙트, 아군. 기본으로 풀링된다 | 3–8 |
| **Resource** (Addressables) | 프리팹과 소리를 짧은 주소로 불러오기(`"Girl"`, `"Zombunny"`) | 3 |
| **Event** | 누가 듣는지 모른 채 "무슨 일이 일어났다" 알리기 | 3, 7 |
| **FSM** | 캐릭터의 상황을 상태마다 클래스 하나로 (살아 있음 / 죽는 중 / 가라앉는 중 …) | 3–5 |
| **ReferencePool** | 초당 여러 번 만드는 작은 C# 객체(엔티티 데이터, 이벤트 인자) | 3 |
| **UI** | 화면: HUD, 일시정지 메뉴 | 7 |
| **Sound** | 효과음·반복음·배경음악을 사운드 그룹과 믹서 하나로 | 8 |

## 게임이 따르는 패턴

**엔티티 = 로직 + 데이터.** 엔티티는 모두 짝입니다: `PlayerLogic` + `PlayerData`, `EnemyLogic` + `EnemyData` …. 능력치·튜닝값(체력, 사거리, 쿨다운, 지연 시간)은 데이터에 있고, 엔티티를 띄우는 쪽이 표(`EnemyTable`, `WeaponTable`, `AllyTable`)에서 채웁니다. 로직은 표를 읽지 않고, 실행 상태(타이머, FSM, 캐시한 컴포넌트)와 프리팹 계약(자식 경로)만 가집니다.

**엔티티는 풀링된다.** 숨긴 인스턴스를 다시 쓰므로 Unity 의 `Awake`/`Start` 는 한 번만 돕니다. `OnInit`(인스턴스당 한 번), `OnShow`(나타날 때마다), `OnHide`(사라질 때마다)를 쓰세요. 엔티티는 정확히 한 번만 숨깁니다 — `EntityLogicBase.SafeHide()` 가 두 번째 호출을 막습니다. 엔티티를 직접 `Destroy` 하거나 `SetActive` 하지 마세요. 엔티티 데이터는 숨길 때 참조 풀로 돌아가므로 `OnHide` 에서 참조를 놓아야 합니다.

**엔티티 프리팹에는 로직을 붙이지 않고, UI 폼 프리팹에는 반드시 붙인다.** 엔티티의 `Entity` 와 로직 컴포넌트는 프레임워크가 실행 중에 붙입니다 — 프리팹에 미리 붙이면 두 벌이 됩니다. UI 폼은 `GetComponent` 로 찾으므로 `UIFormLogic` 이 프리팹에 붙어 있어야 합니다.

**무기는 플레이어에 붙는 엔티티다.** `WeaponLoadout.Equip` 이 무기 엔티티를 띄우면 무기가 `OnShow` 에서 플레이어의 `Antenna` 자식에 붙고, 플레이어가 숨겨질 때 프레임워크가 붙어 있는 무기를 먼저 숨깁니다. 발사는 플레이어가 조준점을 계산한 뒤에 시킵니다.

**게임은 프레임워크 안에서만 돈다.** `Assets/GameMain` 에서는:

| 하려는 일 | 이렇게 | 이렇게 하지 않는다 |
|---|---|---|
| 화면에 무언가를 띄운다 | 엔티티: `ShowEntity` + 엔티티 데이터 | 씬에 미리 놓기, `Instantiate` |
| 소리를 낸다 | `GameSound.PlaySfx` / `PlayLoop` / `PlayMusic` (주소는 `SoundTable`) | 프리팹의 `AudioSource.Play()` 직접 호출 |
| 다른 엔티티를 찾는다 | `EntityFinder.FindPlayerOrNull()` / `FindAllyOrNull()`, 또는 엔티티 ID → `EntityComponent.GetEntityOrNull` | 정적 싱글턴 |
| 매 프레임 돈다 | 엔티티·UI 폼·FSM 상태·프로시저의 `OnUpdate` | `MonoBehaviour.Update`, 코루틴 |
| 소식을 알린다 | `EventComponent.Fire` + `GameEventArgs` | C# `static event`, 상대를 직접 호출 |
| 화면을 띄운다 | `UIComponent.OpenUIForm` + `UIFormLogic` | 게임을 직접 조회하는 씬 캔버스 |
| 게임을 끝낸다 | `GameEntry.Shutdown(EShutdownType.Quit)` | `Application.Quit()` |

예외는 이유가 있어서 둔 것입니다: 물리 콜백(`FixedUpdate`, `OnTriggerEnter`), `Camera.main`, Input System 장치 — 프레임워크에 물리·카메라·입력 모듈이 없습니다.

**프레임워크 넓히기.** 새 프레임워크 모듈은 만들 수 없습니다(`GameFrameworkModule` 이 internal). 새 전역 시스템은 `GameFrameworkComponent` 를 상속해 `GameFramework.prefab` 의 자식으로 붙입니다. 프레임워크의 동작을 바꾸고 싶으면 코드를 고치지 말고 인스펙터에서 헬퍼(`EntityHelperBase`, `UIFormHelperBase`, `SoundHelperBase`, `ILogHelper` …)를 바꿉니다.
