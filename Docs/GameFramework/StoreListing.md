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
- GameFramework (YamYamCoding Edition): the core as a DLL with debug symbols, and the Unity layer as source with custom inspectors and a `Game Framework` menu
- Documentation (English and Korean): Getting Started, Architecture, Coding Standard
- The tutorial book, 11 chapters (Korean PDF), also readable online
- One consistent C# coding standard across every script

The framework core source is public (MIT) and can be fetched from the editor with **Game Framework → Download Core Source**.

**Requirements**: Unity 6000.6 or newer, Universal Render Pipeline. Import into an empty project — the package includes project settings.

**Third-party licensing** (guideline 1.2.a):
> Asset uses Game Framework and Unity Game Framework by Jiang Yin under the MIT License; Luckiest Guy font under the Apache License 2.0; and art and audio from Unity's Zombie Toys sample. See Third Party Notices.md file in package for details.

## Keywords

game framework, architecture, tutorial, education, entity, object pooling, event system, state machine, procedure, addressables, survival shooter, template

## Before submitting

- [x] Zombie Toys redistribution, Luckiest Guy font, other third-party licenses — checked by the publisher (2026-12)
- [x] Folder layout — kept as is (publisher decision, 2026-12)
- [ ] Wiki code updated to the coding standard, tutorial PDF re-exported into `Builds/Documentation/`
- [ ] Re-export packages (`Tools > Export Packages`) and import the Example package into a clean URP project: compile, Play MainScene, play one round
- [ ] Key images and screenshots in the sizes the Publisher Portal asks for (character select, combat with all four weapons, HUD, pause menu, game over)
- [ ] Version (`Player Settings > Version`), supported Unity version and render pipeline fields in the Portal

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
