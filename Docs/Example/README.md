# ToyboxNightmare — a GameFramework learning project

**English** · [한국어](#한국어)

A complete top-down survival shooter built on **GameFramework (YamYamCoding Edition)**, made to teach how a modular framework keeps a game from tangling as it grows. You pick a character, fight waves of toy zombies with four weapons, summon an ally, and restart after game over — and every one of those steps goes through the framework's Procedure, Entity, Event, UI and Sound systems.

The art, models, animation and sound come from Unity's **Zombie Toys** sample. The code is new.

| Document | What it covers |
|---|---|
| `README.md` (this file) | Install, first run, controls, folder map, learning path, troubleshooting |
| `Architecture.md` | The three layers, the execution flow, and the patterns the game is built on |
| `CodingStandard.md` | The C# coding standard every script in this package follows |
| `Tutorial (Korean).pdf` | The book: 11 chapters that rebuild the game file by file (Korean) |
| `Assets/Scripts/README.md`, `LICENSE.md`, `Third Party Notices.md` | Framework reference and licenses |

## Who this is for

- You have made a few small games with MonoBehaviour, prefabs, Rigidbody and coroutines.
- You can read C# classes, inheritance and interfaces.
- You have not used a game framework before — that is fine.

It is not a first Unity course. Learn the editor and basic scripting first.

## Requirements

| Item | Version |
|---|---|
| Unity | **6000.6 or newer** (made and tested on 6000.6.0f1), Universal Render Pipeline |
| Packages | Addressables, Input System, AI Navigation, SharpZipLib — installed from the package manifest on import |

## Install

1. Create a **new, empty** Unity project (3D, URP). The example package overwrites Project Settings (layers, build scenes, render pipeline, log symbols), so do not import it into an existing game.
2. Import `GameFramework-Example-<version>.unitypackage` and accept the Package Manager dependencies.
3. Open **`Assets/Scenes/MainScene.unity`**.
4. Open **Window → Asset Management → Addressables → Groups** and set **Play Mode Script** to **Use Asset Database (fastest)**. This is stored per project and is not carried by the package — if you skip it, no character appears.
5. Press **Play**.

The console should show, in order: `Game Framework Version …`, `Addressables resource manager initialized.`, `ProcedureMain: Enter`. Two characters stand in a toy room.

> If the console shows nothing at all, the log symbols are missing: **Tools → Game Framework → Log Scripting Define Symbols → Enable All Logs**, then press Play again.

## Controls

| Input | Action |
|---|---|
| Mouse click | Pick a character (Girl / Boy) |
| W A S D / arrow keys | Move |
| Mouse | Aim — the character faces the cursor |
| Left mouse button | Fire (hold or release, depending on the weapon) |
| Tab | Switch weapon — lightning, frost, stink, slime |
| 1 | Summon an ally (every 30 points) |
| Esc | Pause menu |
| R | Restart (on the game over screen) |

## Folder map

| Folder | What is in it | Will you edit it? |
|---|---|---|
| `Assets/Plugins/GameFramework.dll` (+ `.pdb`) | **Game Framework core** — engine-independent C# library | No |
| `Assets/Scripts/` | **Unity Game Framework** — components, helpers, `EntityLogic`, `UIFormLogic`, inspectors, `Tools → Game Framework` menu. Namespace `UnityGameFramework.Runtime` | No |
| `Assets/Prefabs/GameFramework.prefab` | The prefab that turns the framework on. One per scene | Settings only |
| `Assets/GameMain/` | **The game.** All code you write while following the book | **Yes** |
| `Assets/GameMain/Procdure/` | Procedures: `ProcedureMain` (a round), `ProcedureGameOver` (the folder name typo is kept on purpose) | |
| `Assets/GameMain/Game/` | The round (`SurvivalGame`), spawner, tables, event args | |
| `Assets/GameMain/Entity/` | Entity data (`…Data`) and logic (`…Logic`), state classes | |
| `Assets/GameMain/Weapon/` | Loadout, weapon base, the four weapons | |
| `Assets/GameMain/UI/` | HUD and pause menu forms | |
| `Assets/Scenes/MainScene.unity` | The room, lighting, camera, NavMesh and the framework prefab | |
| `Assets/Art/` | Zombie Toys models, animations, effects, images | |
| `Assets/AddressableAssetsData/` | Addressables groups — every prefab and sound is loaded by a short address | |

## Learning path

Read `Architecture.md` first (15 minutes), then follow the book in order. Later chapters edit files made in earlier ones.

| Ch. | You build | You learn |
|---|---|---|
| 00 | — | Why a framework, the finished structure, how to read the book |
| 01 | The framework running in an empty room | The framework prefab, three settings that fail silently, the first procedure |
| 02 | The skeleton of "one round" | The life of a procedure, a game object created per round |
| 03 | Two characters you can click | Entities, addresses, entity data, the reference pool, events, the first FSM |
| 04 | A player that walks, aims and dies | Same prefab with different logic, a shared health base, three states |
| 05 | Five enemy types that chase and hit | Data tables, the spawner, NavMesh with pooled entities |
| 06 | Four weapons | Attaching entities, a shared weapon base with hooks, one-shot effects, projectiles, debuffs |
| 07 | HUD and pause menu | UI forms, a screen that only listens to events |
| 08 | Ally summon and sound | Cost of adding a feature, sound groups |
| 09 | Game over and restart | Procedure transitions, a pool reuse checklist |
| 10 | Your own extensions | DataTable, Setting and Localization |

The book is included as `Tutorial (Korean).pdf`. The same chapters are online, with the framework reference (C# core and Unity layer, one page per module): https://yamyamcoding-yamguri.notion.site/3f40b1ffa61e8105bc8bce605811b7e8

Two ways to follow it:
- **Write it yourself (recommended)** — copy the project, empty the scripts in `Assets/GameMain` (keep the `.meta` files so prefabs stay connected), and rewrite them chapter by chapter.
- **Read side by side** — keep the finished project open and read each chapter next to the real file.

The finished project goes one step further than the book. In the book, entity logic reads its numbers straight from the tables (`WeaponTable`, `EnemyTable`); in this project the spawner copies them into the entity's data and the logic reads only that data. Files with the same name therefore differ in places: do not mix them, except where the book tells you to copy one. Chapter 10 ends with the full list of differences.

## Get the core source (optional)

The core ships as a DLL with debug symbols. To step into it or change it, use **Tools → Game Framework → Download Core Source**. It clones https://github.com/eazuooz/GameFramework into `External/GameFramework` next to `Assets` (outside `Assets` on purpose — a second assembly with the DLL's name would break compilation). Build `GameFramework.sln` there and the new DLL is copied to `Assets/Plugins`.

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| Console is completely empty | Log symbols missing — **Tools → Game Framework → Log Scripting Define Symbols → Enable All Logs** |
| `ProcedureMain: Enter` appears but no character | Addressables Play Mode Script is not *Use Asset Database* (Install step 4) |
| `Game Framework is running (ProcedureStarter)` and nothing else | You opened a different scene. Open `Assets/Scenes/MainScene.unity` |
| Enemies do not move, `no valid NavMesh` | Same — the NavMesh belongs to MainScene |
| `CS0507` after editing a script | Override keyword mismatch: procedures and FSM states use `protected override`; `EntityLogic` and `UIFormLogic` use `protected internal override` |
| Pink materials | The project is not using URP. Create the project from a URP template |

## License

The framework is MIT-licensed (`Assets/Scripts/LICENSE.md`). Third-party components — Game Framework and Unity Game Framework by Jiang Yin (MIT), the Alpha Slab One font (SIL OFL 1.1) and the Zombie Toys assets — are listed in `Assets/Scripts/Third Party Notices.md`.

---

# 한국어

[English](#toyboxnightmare--a-gameframework-learning-project) · **한국어**

**GameFramework (YamYamCoding Edition)** 으로 만든 완성된 탑다운 서바이벌 슈터입니다. 게임이 커져도 코드가 엉키지 않게 만드는 방법을 보여 주려고 만들었습니다. 캐릭터를 고르고, 무기 넷으로 장난감 좀비 무리를 막고, 아군을 부르고, 게임오버 뒤 다시 시작합니다. 이 모든 단계가 프레임워크의 Procedure·Entity·Event·UI·Sound 를 거쳐 돌아갑니다.

그림·모델·애니메이션·소리는 Unity 공식 샘플 **Zombie Toys** 의 것이고, 코드는 새로 썼습니다.

| 문서 | 내용 |
|---|---|
| `README.md` (이 문서) | 설치, 첫 실행, 조작, 폴더 지도, 학습 순서, 문제 해결 |
| `Architecture.md` | 세 층의 구조, 실행 흐름, 게임이 따르는 패턴 |
| `CodingStandard.md` | 이 패키지의 모든 스크립트가 따르는 C# 코딩 표준 |
| `Tutorial (Korean).pdf` | 책 — 게임을 한 파일씩 다시 만드는 11장 |
| `Assets/Scripts/README.md`, `LICENSE.md`, `Third Party Notices.md` | 프레임워크 안내와 라이선스 |

## 이런 분께 맞습니다

- MonoBehaviour, 프리팹, Rigidbody, 코루틴으로 작은 게임을 만들어 본 적이 있다
- C# 의 클래스, 상속, 인터페이스를 읽을 수 있다
- 프레임워크는 처음이어도 된다

Unity 를 처음 배우는 분께는 어렵습니다. 에디터 조작과 기본 스크립팅을 먼저 익히세요.

## 요구 사항

| 항목 | 버전 |
|---|---|
| Unity | **6000.6 이상** (6000.6.0f1 에서 만들고 검증), URP |
| 패키지 | Addressables, Input System, AI Navigation, SharpZipLib — 임포트할 때 패키지 매니페스트로 설치된다 |

## 설치

1. **새 빈 프로젝트**(3D, URP)를 만듭니다. 예제 패키지는 프로젝트 설정(레이어, 빌드 씬, 렌더 파이프라인, 로그 심볼)을 덮어쓰므로 기존 게임에 넣지 마세요.
2. `GameFramework-Example-<버전>.unitypackage` 를 임포트하고 Package Manager 의존성 설치를 수락합니다.
3. **`Assets/Scenes/MainScene.unity`** 를 엽니다.
4. **Window → Asset Management → Addressables → Groups** 에서 **Play Mode Script** 를 **Use Asset Database (fastest)** 로 둡니다. 프로젝트마다 따로 저장되는 설정이라 패키지로 전달되지 않습니다. 빠뜨리면 캐릭터가 하나도 안 나옵니다.
5. **Play** 를 누릅니다.

콘솔에 `Game Framework Version …`, `Addressables resource manager initialized.`, `ProcedureMain: Enter` 가 차례로 찍히고, 장난감 방에 캐릭터 둘이 서 있으면 성공입니다.

> 콘솔에 아무것도 안 찍히면 로그 심볼이 없는 것입니다. **Tools → Game Framework → Log Scripting Define Symbols → Enable All Logs** 를 누르고 다시 Play 하세요.

## 조작

| 입력 | 동작 |
|---|---|
| 마우스 클릭 | 캐릭터 선택 (Girl / Boy) |
| W A S D / 방향키 | 이동 |
| 마우스 | 조준 — 캐릭터가 커서 쪽을 본다 |
| 마우스 왼쪽 버튼 | 발사 (무기에 따라 누르는 동안 / 뗄 때) |
| Tab | 무기 바꾸기 — 번개, 냉기, 악취, 슬라임 |
| 1 | 아군 소환 (30점마다) |
| Esc | 일시정지 메뉴 |
| R | 다시 시작 (게임오버 화면에서) |

## 폴더 지도

| 폴더 | 내용 | 고치나? |
|---|---|---|
| `Assets/Plugins/GameFramework.dll` (+ `.pdb`) | **Game Framework 코어** — 엔진과 무관한 C# 라이브러리 | 아니오 |
| `Assets/Scripts/` | **Unity Game Framework** — 컴포넌트, 헬퍼, `EntityLogic`, `UIFormLogic`, 인스펙터, `Tools → Game Framework` 메뉴. 네임스페이스 `UnityGameFramework.Runtime` | 아니오 |
| `Assets/Prefabs/GameFramework.prefab` | 프레임워크를 켜는 프리팹. 씬에 하나 | 설정만 |
| `Assets/GameMain/` | **게임.** 책을 따라 쓰는 코드는 전부 여기 | **예** |
| `Assets/GameMain/Procdure/` | 프로시저 `ProcedureMain`(한 판), `ProcedureGameOver` (폴더 이름 오타는 일부러 둔 것) | |
| `Assets/GameMain/Game/` | 한 판(`SurvivalGame`), 스포너, 표, 이벤트 인자 | |
| `Assets/GameMain/Entity/` | 엔티티 데이터(`…Data`)와 로직(`…Logic`), 상태 클래스 | |
| `Assets/GameMain/Weapon/` | 무기 묶음, 무기 공통 틀, 무기 넷 | |
| `Assets/GameMain/UI/` | HUD 와 일시정지 메뉴 폼 | |
| `Assets/Scenes/MainScene.unity` | 방, 조명, 카메라, NavMesh, 프레임워크 프리팹 | |
| `Assets/Art/` | Zombie Toys 모델·애니메이션·이펙트·이미지 | |
| `Assets/AddressableAssetsData/` | Addressables 그룹 — 프리팹과 소리는 전부 짧은 주소로 불러온다 | |

## 학습 순서

`Architecture.md` 를 먼저 읽고(15분), 책을 순서대로 따라갑니다. 뒤의 장은 앞 장에서 만든 파일을 고쳐 가며 진행합니다.

| 장 | 만드는 것 | 배우는 것 |
|---|---|---|
| 00 | — | 왜 프레임워크인가, 완성된 구조, 책 읽는 법 |
| 01 | 빈 방에서 프레임워크가 켜진다 | 프레임워크 프리팹, 조용히 실패하는 설정 셋, 첫 프로시저 |
| 02 | "한 판" 의 뼈대 | 프로시저의 일생, 판마다 새로 만드는 게임 객체 |
| 03 | 클릭으로 고르는 캐릭터 둘 | 엔티티, 주소, 엔티티 데이터, 참조 풀, 이벤트, 첫 FSM |
| 04 | 걷고, 조준하고, 죽는 플레이어 | 같은 프리팹에 다른 로직, 체력의 공통 부모, 상태 셋 |
| 05 | 쫓아와서 때리는 적 다섯 종 | 표로 정의하기, 스포너, NavMesh 와 풀 |
| 06 | 무기 넷 | 엔티티에 엔티티 붙이기, 공통 틀과 훅, 일회성 이펙트, 투사체, 상태 이상 |
| 07 | HUD 와 일시정지 메뉴 | UI 폼, 이벤트만 듣는 화면 |
| 08 | 아군 소환과 사운드 | 기능을 얹는 비용, 사운드 그룹 |
| 09 | 게임오버와 재시작 | 프로시저 전이, 풀 재사용 점검표 |
| 10 | 스스로 넓혀 보기 | DataTable, Setting, Localization |

책은 `Tutorial (Korean).pdf` 로 들어 있습니다. 같은 내용과 프레임워크 레퍼런스(코어·Unity 계층, 모듈마다 한 쪽)를 온라인으로도 볼 수 있습니다: https://yamyamcoding-yamguri.notion.site/3f40b1ffa61e8105bc8bce605811b7e8

따라 하는 방법은 둘입니다.
- **처음부터 쓰기 (권장)** — 프로젝트를 복사한 뒤 `Assets/GameMain` 의 스크립트를 비우고(`.meta` 는 남겨야 프리팹 연결이 살아 있습니다) 장마다 다시 씁니다.
- **나란히 읽기** — 완성된 프로젝트를 열어 두고 각 장의 코드를 실제 파일과 나란히 놓고 읽습니다.

완성된 프로젝트는 책보다 한 걸음 더 나가 있습니다. 책에서는 엔티티 로직이 표(`WeaponTable`, `EnemyTable`)의 숫자를 바로 읽고, 이 프로젝트에서는 스폰하는 쪽이 그 숫자를 엔티티 데이터에 옮겨 담아 로직은 데이터만 읽습니다. 그래서 이름이 같은 파일도 내용이 조금 다릅니다. 책이 복사하라고 한 파일 말고는 섞지 마세요. 다른 곳은 10장 끝에 모아 두었습니다.

## 코어 소스 받기 (선택)

코어는 디버그 심볼이 든 DLL 로 들어 있습니다. 안으로 스텝인하거나 고치고 싶으면 **Tools → Game Framework → Download Core Source** 를 누르세요. https://github.com/eazuooz/GameFramework 를 `Assets` 옆의 `External/GameFramework` 에 받습니다(`Assets` 안에 두면 DLL 과 같은 이름의 어셈블리가 둘이 되어 컴파일이 깨집니다). 그곳의 `GameFramework.sln` 을 빌드하면 새 DLL 이 `Assets/Plugins` 로 복사됩니다.

## 잘 안 될 때

| 증상 | 원인과 해결 |
|---|---|
| 콘솔이 완전히 비어 있다 | 로그 심볼이 없다 — **Tools → Game Framework → Log Scripting Define Symbols → Enable All Logs** |
| `ProcedureMain: Enter` 는 찍히는데 캐릭터가 없다 | Addressables Play Mode Script 가 *Use Asset Database* 가 아니다 (설치 4단계) |
| `Game Framework is running (ProcedureStarter)` 만 찍힌다 | 다른 씬을 열었다. `Assets/Scenes/MainScene.unity` 를 연다 |
| 적이 움직이지 않고 `no valid NavMesh` | 위와 같다 — NavMesh 는 MainScene 에 있다 |
| 스크립트를 고친 뒤 `CS0507` | 오버라이드 키워드가 안 맞는다. 프로시저·FSM 상태는 `protected override`, `EntityLogic`·`UIFormLogic` 은 `protected internal override` |
| 머티리얼이 분홍색 | URP 프로젝트가 아니다. URP 템플릿으로 만든다 |

## 라이선스

프레임워크는 MIT 입니다(`Assets/Scripts/LICENSE.md`). 제3자 구성 요소 — Jiang Yin 의 Game Framework·Unity Game Framework(MIT), Alpha Slab One 폰트(SIL OFL 1.1), Zombie Toys 에셋 — 는 `Assets/Scripts/Third Party Notices.md` 에 적혀 있습니다.
