# Asset Store 등록 문구 (초안)

패키지에는 들어가지 않는다. Publisher Portal 의 설명란에 옮겨 쓴다.

---

## A. 무료 — ToyboxNightmare: GameFramework 학습 프로젝트

**카테고리:** Templates › Tutorials
**대상:** 중급 Unity 개발자, 팀/회사 사내 교육

GameFramework 로 만든 완성된 서바이벌 슈터 예제 프로젝트다. Procedure / FSM, Entity(Logic + Data), UI, Event, Sound, ReferencePool 을 실제 게임 흐름 안에서 단계별로 따라가며 배운다.

- 캐릭터 선택 → 전투 → 게임오버까지 동작하는 전체 루프
- 엔티티 풀링, 이벤트 기반 HUD, 데이터 테이블로 분리한 능력치
- 코어는 컴파일된 `GameFramework.dll` 로 포함된다

**Third-party licensing (필수 문구, 가이드라인 1.2.a):**
> Asset uses Game Framework and Unity Game Framework by Jiang Yin under the MIT License; see Third Party Notices.md file in package for details.

---

## B. 유료 — GameFramework (YamYamCoding Edition) Pro

**카테고리:** Tools › Integration (또는 Tools › Utilities)
**대상:** 실무 개발자, 스튜디오

모듈형 게임 프레임워크의 전체 소스 에디션. Unity 6 + Addressables 에 맞춰 다시 작성한 리소스 계층과 에디터 도구를 포함한다.

- **코어 전체 소스** (DLL 대신 수정·디버깅 가능한 C# 소스)
- **Addressables 리소스 계층** — 핸들 1:1 추적·해제, 실패 경로 해제 (자체 개발)
- 모든 컴포넌트의 커스텀 인스펙터, `Game Framework` 메뉴, Addressables 도구
- Unity 6 대응 수정 (로그 리다이렉션, 숫자 파싱, 사운드 경고 등 — CHANGELOG 참고)
- 업데이트 및 지원

**Third-party licensing (필수 문구):**
> Asset uses Game Framework and Unity Game Framework by Jiang Yin under the MIT License; see Third Party Notices.md file in package for details. Original YamYamCoding Edition code is licensed under the Asset Store EULA.

---

## 비교표 (가이드라인 3.1.c)

| | 무료 학습 프로젝트 | Pro |
|---|---|---|
| 코어 | DLL | 전체 소스 |
| Unity 계층 (`Assets/Scripts`) | ✅ | ✅ |
| 예제 게임 + 튜토리얼 | ✅ | — |
| 업데이트·지원 | — | ✅ |

> 무료판의 DLL 과 Pro 의 코어 소스를 한 프로젝트에 같이 두면 같은 이름의 어셈블리가 둘이 되어 CS1704 로 컴파일이 깨진다. Pro 를 넣을 때는 `Assets/Plugins/GameFramework.dll` 을 지운다.

## 제출 전 확인

- [ ] Unity 퍼블리셔 지원: MIT 기반 코드 판매(1.2.c), Zombie Toys 에셋 사용 가능 여부
- [ ] Luckiest Guy 폰트(Apache 2.0) 교체 — 1.2.b
- [ ] 루트 폴더 하나 규칙(2.1.a) — 폴더 배치 결정
- [ ] GitHub 저장소 비공개 전환 + `Download Core Source` 메뉴 처리
