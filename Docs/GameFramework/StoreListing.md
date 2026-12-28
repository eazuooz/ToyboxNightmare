# Asset Store listing (draft)

Not packaged. Copy into the Publisher Portal. The listing must be in English; the Korean below is for reference.

---

## Title

**ToyboxNightmare — Learn GameFramework by Building a Survival Shooter**

## Summary (short description)

A complete survival shooter built on a modular game framework, with an 11-chapter tutorial that rebuilds it file by file. Learn procedures, pooled entities, events, UI forms and sound groups in a real game.

## Category / Price

Templates › Tutorials · **Free**

## Description

ToyboxNightmare is a finished top-down survival shooter made to teach **how to keep a game from tangling as it grows**. Pick a character, hold off toy zombies with four weapons, summon an ally, and restart after game over — every step runs through GameFramework's Procedure, Entity, Event, UI and Sound systems.

It is aimed at intermediate Unity developers and at teams that want a shared, readable architecture for in-house training. If you have made a few small games with MonoBehaviours and prefabs and started to feel the pain of a growing GameManager, this project shows one way out — and explains why each piece looks the way it does.

**What you learn**
- Procedures for the big phases of a game, with a fresh game object per round
- Entities with pooling built in: Logic + Data pairs, stats filled from tables
- Events instead of singletons — screens and systems that never call each other directly
- Finite state machines for characters and enemies
- Addressables addresses instead of inspector references
- Weapons, projectiles and effects as attachable, pooled entities
- UI forms that only listen to events; sound groups and one mixer
- A pool-reuse checklist for game over and restart

**What is included**
- The complete game: code, scene, NavMesh, Addressables setup and project settings
- GameFramework (YamYamCoding Edition): the core as a DLL with debug symbols, and the Unity layer as source with custom inspectors and a `Tools → Game Framework` menu
- Documentation (English and Korean): Getting Started, Architecture, Coding Standard
- The tutorial book, 11 chapters (Korean PDF), also readable online
- One consistent C# coding standard across every script

The framework core source is public (MIT) and can be fetched from the editor with **Tools → Game Framework → Download Core Source**.

**Requirements**: Unity 6000.6 or newer, Universal Render Pipeline. Import into an empty project — the package includes project settings.

**Third-party licensing** (guideline 1.2.a):
> Asset uses Game Framework and Unity Game Framework by Jiang Yin under the MIT License; Alpha Slab One font under the SIL Open Font License 1.1; and art and audio from Unity's Zombie Toys sample. See Third Party Notices.md file in package for details.

## Keywords

game framework, architecture, tutorial, education, entity, object pooling, event system, state machine, procedure, addressables, survival shooter, template

## Upload

Publisher sign-in, then **Tools › Asset Store › Uploader** → upload type **Pre-exported .unitypackage** → `Builds/StorePackages/GameFramework-Example-1.0.0.unitypackage`.

## Before submitting

- [x] Zombie Toys redistribution and the other third-party licenses — checked by the publisher (2026-12)
- [x] Font — Luckiest Guy is under Apache 2.0, which guideline 1.2.b names as not allowed. Replaced on 2026-12-25 by Alpha Slab One (SIL Open Font License 1.1); its license text ships as `Assets/Fonts/OFL.txt`. The title on the cover image is still drawn with the old font, because the rule is about files in the package
- [x] Folder layout — kept as is (publisher decision, 2026-12)
- [x] Framework name `UnityGameFramework` — kept (publisher decision, 2026-12-25). It is the one Validator failure left
- [x] Tutorial PDF — corrected against the current code and rebuilt on 2026-12-25 (`Builds/Documentation/`). Rebuilt on 2026-12-28 with the last known slips fixed (console output in chapters 4, 6 and 9, the brace rule in chapter 2, typos and names in chapter 9)
- [x] Online wiki — chapters 1, 3, 4, 5, 6, 8 and 10 corrected on 2026-12-25. Since 2026-12-27 all tutorial chapters use the same class names as the PDF and the project (`PlayerLogic`, `EnemyLogic`, `WeaponLogicBase`). Chapters 2 and 9 got the same fixes as the PDF on 2026-12-28. The packages offered on the wiki are still 0.1.0
- [x] Packages 1.0.0 — exported on 2026-12-25 and checked in empty projects (below). The Example package was exported again on 2026-12-28; only the tutorial PDF and one code comment differ, and the import and input checks passed again. Everything under `Assets/Scripts` goes into the packages, so keep test scripts out of that folder when exporting. After any further code change, export again (`Tools > Export Packages`) and repeat the checks
- [x] Key images and screenshots — `Builds/StoreImages/` (icon 160×160, card 420×280, cover 1950×1300, social 1200×630, ten 2400×1600 screenshots, eight of them taken again with the new font). Confirm the sizes against the Portal
- [x] Version 1.0.0, company name YamYamCoding (`Player Settings`); the packaged copy carries no Unity Cloud IDs
- [ ] Supported Unity version and render pipeline fields in the Portal. Only 6000.6.0f1 was tested
- [ ] AI description field (guideline 1.6.a) — required, draft below
- [ ] Rewrite the description in your own words (guideline 3.1.a: purely AI-generated descriptions can be rejected)

### Checks on the 1.0.0 packages (2026-12-25, Unity 6000.6.0f1, new empty projects)

| Check | Result |
|---|---|
| Import the Example and the Unity package, reopen both projects | No compile errors, no compiler or analyzer warnings |
| Example: three Play sessions in a row with Domain Reload disabled, one of them left while paused | 0 errors. Game over and restart work, and all five zombies sink after they die |
| Example: real mouse and keyboard input | Character pick, walking, four weapons with their effects, ally, pause and resume: 0 warnings, 0 errors. The very first Play in a new project stops once for 20 to 26 seconds while Unity compiles the URP Lit shader; later sessions do not |
| Example: Windows player build, from the select screen to game over | The build has 0 errors and 0 warnings (260 MB). The built game runs through with 0 warnings and 0 errors |
| Unity package alone: log menu, then the starter scene twice | 0 warnings, 0 errors |
| Characters, scene and room rendered before and after the asset fixes | Same pixels, except the Clown texture (JPG to PNG, at most 22 of 255 per channel) and the wall shadow blocker |

### Validator result (Asset Store Tools 12.0.0, category Templates, 2026-12-25)

32 pass, 1 warning, 1 failure. On 2026-12-23 it was 26 pass, 6 warnings, 2 failures.

| Result | Check | What it found |
|---|---|---|
| Fail | Type namespaces | `UnityGameFramework.*`: a namespace may not contain "Unity" (2.5.a). `BinaryExtension`, `StringExtension` and `UnityExtension` have no namespace. Kept on purpose; a reviewer can reject the package for it |
| Warning | Model orientation | `ZomBear.fbx`: the node of the skinned mesh is rotated inside the file. It has no visible effect, because the bones place the mesh |

Rules the Validator does not check:
- 2.1.a: the package uses several root folders. Kept on purpose
- 2.5.g: `LogRedirection.cs` reached the internal `UnityEditor.ConsoleWindow` through reflection. Removed. A double-click on a log line still opens the line that wrote the log: `Log` uses Unity's `[HideInCallstack]` and the core hides its forwarding lines from the debug symbols
- 2.5.h: with Domain Reload disabled the second Play session used to fail. Fixed in `GameEntry`
- 2.5.i: no deprecated calls and no analyzer warnings on 6000.6.0f1. The rule asks for the newest supported Unity version, which was not tested

### AI description field (draft — correct it before use)

> Claude Code (Anthropic) was used as a coding assistant. It helped refactor the Unity layer and the game code, write editor tools, and draft the documentation and the tutorial text. The publisher directed the work, reviewed the results and tested them in Unity. No art, audio or models were generated with AI.

---

## 한국어 (참고)

**제목**: ToyboxNightmare — 서바이벌 슈터를 만들며 배우는 GameFramework

**요약**: 모듈형 게임 프레임워크로 만든 완성된 서바이벌 슈터와, 그것을 한 파일씩 다시 만드는 11장짜리 튜토리얼. 프로시저, 풀링되는 엔티티, 이벤트, UI 폼, 사운드 그룹을 실제 게임 안에서 배운다.

**분류 / 가격**: Templates › Tutorials · 무료

**설명**: ToyboxNightmare 는 **게임이 커져도 엉키지 않게 만드는 법**을 가르치려고 만든 완성된 탑다운 서바이벌 슈터다. 캐릭터를 고르고, 무기 넷으로 장난감 좀비를 막고, 아군을 부르고, 게임오버 뒤 다시 시작한다 — 모든 단계가 GameFramework 의 Procedure·Entity·Event·UI·Sound 를 거친다. 중급 Unity 개발자와, 사내 교육용으로 읽기 쉬운 공통 구조가 필요한 팀을 위한 것이다.

**배우는 것**: 게임의 큰 단계를 나누는 프로시저 / 풀링이 기본인 엔티티(로직 + 데이터, 표에서 채우는 능력치) / 싱글턴 대신 이벤트 / 캐릭터·적의 상태 기계 / 인스펙터 참조 대신 Addressables 주소 / 붙였다 떼는 엔티티로서의 무기·투사체·이펙트 / 이벤트만 듣는 UI 폼, 사운드 그룹 / 게임오버와 재시작의 풀 재사용 점검표

**포함된 것**: 완성된 게임(코드·씬·NavMesh·Addressables 설정·프로젝트 설정), GameFramework(코어 DLL + 디버그 심볼, Unity 계층 소스와 커스텀 인스펙터·메뉴), 문서(영어·한국어: 시작하기, 구조, 코딩 표준), 튜토리얼 11장(한국어 PDF, 온라인으로도 공개), 모든 스크립트에 적용된 하나의 C# 코딩 표준

**요구 사항**: Unity 6000.6 이상, URP. 프로젝트 설정이 들어 있으므로 빈 프로젝트에 임포트한다.

**제3자 라이선스 문구**(가이드라인 1.2.a): 위 영어 문장을 그대로 쓴다.
