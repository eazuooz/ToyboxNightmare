# Coding standard

**English** · [한국어](#코딩-표준)

Every script in this package — the core, the Unity layer and the game — follows one C# coding standard. It was applied to the whole code base with a Roslyn tool, so the names you see in the book are the names in the files. The first principle is **readability: the code itself should be the documentation.**

## Names

| What | Rule | Example | Why |
|---|---|---|---|
| Classes, structs, methods, properties, namespaces | PascalCase | `PlayerManager`, `GetAge()` | |
| Local variables, parameters | camelCase | `someNumber` | |
| **Private methods** and local functions | camelCase | `spawnPlayer()` | You can tell at the call site that a call never leaves the class |
| Constants and constant-like `static readonly` fields | `ALL_CAPS_SNAKE` | `BOLT_PATH`, `EMPTY_STRING_ARRAY` | Values that never change stand out |
| Private fields | `m` + PascalCase, `mb` for bool | `mGameTime`, `mbHidden` | Member state is visible at a glance |
| Bool locals and parameters | `b` + PascalCase | `bVisible` | |
| Bool properties | start with `Is` / `Has` / `Can` / `Should` | `IsGameOver`, `ShouldUseNativeDialog` | Reads as a question |
| Interfaces / enums / structs | `I` / `E` / `S` prefix (not on `readonly struct`) | `IEntityManager`, `EShutdownType`, `SWeaponSpec` | The kind of type is visible where it is used |
| An abbreviation at the end of a name | all capitals | `EntityID`, `DownloadURI` | |
| A method that can return `null` | ends in `OrNull` | `GameEntry.GetComponentOrNull<T>()`, `EntityFinder.FindPlayerOrNull()` | The caller knows it must check |
| A recursive method | ends in `Recursive` | `drawDataNodeRecursive()` | |
| File names | the type name; partial classes as `Type.Part.cs` | `EShutdownType.cs`, `DebuggerComponent.ConsoleWindow.cs` | |

## Layout

- Opening braces go on a new line.
- **Always use braces**, even for a one-line `if`/`for`/`while` body.
- One variable per line. Declare an `out` variable on the line before the call, not inside the argument list.
- No null-coalescing (`??`) — write the check out with a conditional or an `if`.
- No object initializers (`new X { A = 1 }`) — assign the members one by one. Collection initializers are fine.
- Every `switch` has a `default:`.
- Use `var` only when the type is obvious on the right (`new`, a literal, a cast).
- Fields that never change after construction are `readonly` (except Unity-serialized fields).
- Prefer overloads to default parameters; if you use a default, make it `null`, `false` or `0`.
- `float` literals end in `f`. No `async void` except event handlers.

## Unity-specific exceptions

- **Unity messages keep their names** even when private: `Awake`, `Start`, `Update`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnTriggerEnter`, `OnValidate`, `OnGUI`, `OnInspectorGUI` and the rest. Unity finds them by name.
- Methods called by name — an **animation event** in a clip or model (`StartSinking` and `DeathComplete` in this project), `SendMessage`, `Invoke`, `StartCoroutine("…")`, or a UnityEvent saved in a prefab (a button's On Click) — keep their names for the same reason. Renaming one still compiles; it only fails while playing.
- **Framework hooks keep PascalCase.** `OnInit`, `OnShow`, `OnUpdate`, `OnHide` and the other `protected` overrides are part of the framework's API.
- **Renaming a serialized field loses its value** unless you keep the old name: add `[UnityEngine.Serialization.FormerlySerializedAs("oldName")]`, and update any `FindProperty("oldName")` in custom inspectors.
- C# 10 and later syntax (file-scoped namespaces, `record struct`, `required`) is not used: Unity compiles C# 9.

## Left out on purpose

Some rules need a judgment call per case and are not applied yet: turning getter/setter pairs into properties, an `Assert` for every assumption, a fixed member order, renaming overloads that differ only by a general type (`GetEntityOrNull(int)` / `GetEntityOrNull(string)`), static classes instead of singletons, and a project-wide policy for `null` parameters. Try them as an exercise.

---

# 코딩 표준

[English](#coding-standard) · **한국어**

이 패키지의 모든 스크립트 — 코어, Unity 계층, 게임 — 가 하나의 C# 코딩 표준을 따릅니다. Roslyn 도구로 코드 전체에 일괄 적용했기 때문에, 책에 나오는 이름이 파일에 있는 이름과 같습니다. 첫째 원칙은 **가독성 — 코드 자체가 문서가 되게 한다** 입니다.

## 이름

| 대상 | 규칙 | 예 | 이유 |
|---|---|---|---|
| 클래스·구조체·메서드·프로퍼티·네임스페이스 | PascalCase | `PlayerManager`, `GetAge()` | |
| 지역 변수·매개변수 | camelCase | `someNumber` | |
| **private 메서드**·로컬 함수 | camelCase | `spawnPlayer()` | 호출하는 줄만 봐도 클래스 밖으로 나가지 않는 호출임을 안다 |
| 상수, 상수로 쓰는 `static readonly` | `ALL_CAPS_SNAKE` | `BOLT_PATH`, `EMPTY_STRING_ARRAY` | 바뀌지 않는 값이 눈에 띈다 |
| private 필드 | `m` + PascalCase, bool 이면 `mb` | `mGameTime`, `mbHidden` | 멤버 상태가 한눈에 보인다 |
| bool 지역 변수·매개변수 | `b` + PascalCase | `bVisible` | |
| bool 프로퍼티 | `Is` / `Has` / `Can` / `Should` 로 시작 | `IsGameOver`, `ShouldUseNativeDialog` | 질문처럼 읽힌다 |
| 인터페이스 / enum / struct | `I` / `E` / `S` 접두사 (`readonly struct` 는 제외) | `IEntityManager`, `EShutdownType`, `SWeaponSpec` | 쓰는 자리에서 타입의 종류가 보인다 |
| 이름 끝의 줄임말 | 모두 대문자 | `EntityID`, `DownloadURI` | |
| `null` 을 돌려줄 수 있는 메서드 | 끝에 `OrNull` | `GameEntry.GetComponentOrNull<T>()`, `EntityFinder.FindPlayerOrNull()` | 부르는 쪽이 검사해야 함을 안다 |
| 재귀 메서드 | 끝에 `Recursive` | `drawDataNodeRecursive()` | |
| 파일 이름 | 타입 이름. partial 은 `타입.부분.cs` | `EShutdownType.cs`, `DebuggerComponent.ConsoleWindow.cs` | |

## 형식

- 여는 중괄호는 새 줄에.
- 조건·반복문 본문이 한 줄이어도 **언제나 중괄호**.
- 한 줄에 변수 하나. `out` 변수는 인자 목록 안이 아니라 호출 앞 줄에 선언.
- `??` 금지 — 삼항이나 `if` 로 풀어 쓴다.
- 개체 초기자(`new X { A = 1 }`) 금지 — 멤버를 하나씩 대입한다. 컬렉션 초기자는 괜찮다.
- `switch` 에는 언제나 `default:`.
- `var` 는 오른쪽에서 타입이 보일 때만(`new`, 리터럴, 캐스트).
- 생성 뒤 바뀌지 않는 필드는 `readonly` (Unity 직렬화 필드는 제외).
- 기본 매개변수보다 오버로드. 쓴다면 기본값은 `null`, `false`, `0`.
- `float` 리터럴은 `f`. `async void` 는 이벤트 핸들러에만.

## Unity 에서의 예외

- **Unity 메시지는 이름을 바꾸지 않는다** — private 이어도: `Awake`, `Start`, `Update`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnTriggerEnter`, `OnValidate`, `OnGUI`, `OnInspectorGUI` 등. Unity 가 이름으로 찾는다.
- 이름으로 불리는 메서드 — 클립이나 모델에 심은 **애니메이션 이벤트**(이 프로젝트의 `StartSinking`, `DeathComplete`), `SendMessage`, `Invoke`, `StartCoroutine("…")`, 프리팹에 저장된 UnityEvent(버튼의 On Click) — 도 같은 이유로 그대로 둔다. 바꿔도 컴파일은 되고 실행 중에만 실패한다.
- **프레임워크 훅은 PascalCase 를 유지한다.** `OnInit`, `OnShow`, `OnUpdate`, `OnHide` 같은 `protected` 오버라이드는 프레임워크 API 의 일부다.
- **직렬화 필드의 이름을 바꾸면 값이 사라진다.** 옛 이름을 남겨야 한다: `[UnityEngine.Serialization.FormerlySerializedAs("옛이름")]` 을 붙이고, 커스텀 인스펙터의 `FindProperty("옛이름")` 도 바꾼다.
- C# 10 이상 문법(파일 범위 namespace, `record struct`, `required`)은 쓰지 않는다. Unity 는 C# 9 로 컴파일한다.

## 일부러 남겨 둔 것

경우마다 판단이 필요한 규칙은 아직 적용하지 않았습니다: getter/setter 쌍을 프로퍼티로 바꾸기, 가정마다 `Assert` 넣기, 멤버 순서 고정, 범용 타입만 다른 오버로드 이름 나누기(`GetEntityOrNull(int)` / `GetEntityOrNull(string)`), 싱글턴 대신 static 클래스, 프로젝트 전체의 `null` 매개변수 정책. 연습 과제로 직접 해 보세요.
