# GameFramework 를 쓰는 다른 프로젝트에 코딩 표준 옮기기

ToyboxNightmare 에서 GameFramework(코어 DLL + `Assets/Scripts`)와 게임 코드에 C# 코딩 표준을 적용했다(2026-12-12).
이 폴더는 **같은 프레임워크를 쓰는 다른 Unity 프로젝트**(예: 루나)를 같은 상태로 맞추기 위한 것이다.

| 파일 | 내용 |
|---|---|
| `README.md` | 이 문서. 아래 "프롬프트" 절을 Codex/Claude 에 그대로 붙여 넣는다 |
| `FrameworkApiRenames.tsv` | 프레임워크 공개 API 이름 변경표 338건. `옛 멤버 문서 ID → 새 이름` |
| `RoslynStyleTool/` | 이름·문법 규칙을 Roslyn 으로 참조까지 일괄 적용하는 도구(.NET 8 콘솔) |

프레임워크 쪽은 이미 끝났다. 대상 프로젝트에서 할 일은 **① 게임 코드가 부르는 프레임워크 이름을 새 이름으로 바꾸고 → ② 프레임워크를 덮어쓰고 → ③ 게임 코드 자체를 표준에 맞추는 것**이다. ①을 ②보다 먼저 해야 한다 — 옛 프레임워크가 있어야 Roslyn 이 "정확히 그 프레임워크 멤버를 가리키는 참조"만 골라낼 수 있다(이름만 보고 바꾸면 Unity 의 `GetComponent`·게임 자신의 `EventId` 까지 바뀐다).

---

## 프롬프트

> 아래를 통째로 붙여 넣고 `<…>` 두 곳만 채운다.

```
너는 Unity 프로젝트 <대상 프로젝트 경로, 예: D:\Github\Luna> 의 C# 코드를 GameFramework 코딩 표준에 맞춘다.
게임 코드 폴더는 <게임 코드 폴더, 예: Assets\GameMain> 이다. 기준 저장소는 D:\Github\ToyboxNightmare
(브랜치 framework-package-and-editor) 이고, 그 저장소의 Docs\CodingStandard\README.md 를 먼저 끝까지 읽어라.
그 문서의 "규칙"과 "결정 사항"이 이 작업의 기준이다.

순서를 반드시 지켜라.

0. 준비
   - 대상 프로젝트를 git 에서 새 브랜치로 따고 지금 상태를 커밋해 둔다.
   - Unity 에디터를 닫는다. 프로젝트 루트에 Assembly-CSharp.csproj 가 없으면 Unity 를 한 번 열어
     Preferences > External Tools > Regenerate project files 로 만든다(도구가 참조 DLL·define 을 여기서 읽는다).
   - .NET 8 SDK 로 도구를 빌드한다:
       dotnet build D:\Github\ToyboxNightmare\Docs\CodingStandard\RoslynStyleTool\cstool.csproj -c Release
     이후 TOOL = D:\Github\ToyboxNightmare\Docs\CodingStandard\RoslynStyleTool\bin\Release\net8.0\cstool.dll
   - 대상 프로젝트에 External\GameFramework(코어 소스)가 있으면 --core=<그 경로\GameFramework>, 없으면 --core=none
     (none 이면 Assets\Plugins\GameFramework.dll 을 참조로 쓴다).
   - 공통 옵션: --root=<대상 프로젝트 경로> --targets=<게임 코드 폴더>  (여러 개면 ; 로 구분)

1. 프레임워크 이름 변경을 게임 코드에 먼저 적용 (아직 옛 프레임워크 그대로)
     dotnet TOOL check  <공통 옵션> --core=...          ← 컴파일 오류 0 인지 먼저 본다
     dotnet TOOL apirename D:\Github\ToyboxNightmare\Docs\CodingStandard\FrameworkApiRenames.tsv <공통 옵션> --core=... --write
   게임 코드 폴더 안의 파일만 바뀐다. 프레임워크 폴더(Assets\Scripts 등)는 건드리지 않는다.

2. 프레임워크 덮어쓰기
   - 가장 안전한 방법: ToyboxNightmare 의 Builds\StorePackages\GameFramework-Unity-<버전>.unitypackage 를
     Unity 로 임포트한다(.meta GUID 가 같아서 이름이 바뀐 파일도 같은 에셋으로 옮겨진다).
       Unity.exe -batchmode -quit -projectPath <대상> -importPackage <패키지 경로> -logFile <로그>
   - 또는 ToyboxNightmare 의 Assets\Scripts 폴더(.meta 포함)와 Assets\Plugins\GameFramework.dll/.pdb 를 그대로 복사.
     이때는 대상의 옛 Assets\Scripts 를 먼저 지워라(옛 이름 파일이 남으면 타입이 두 벌이 된다).
   - 대상의 Assets\Scripts 를 따로 고친 적이 있으면 덮어쓰기 전에 diff 로 확인하고 사용자에게 알린다.
   - 코어 소스(External\GameFramework)를 쓰는 프로젝트면 https://github.com/eazuooz/GameFramework master 를 받아
     dotnet build ...\GameFramework.csproj -c Debug 로 DLL 을 다시 만든다.
   - 에디터 메뉴는 Tools > Game Framework 아래로 옮겨졌다. EditorApplication.ExecuteMenuItem 으로 부르는 곳이 있으면 고친다.
   - 덮어쓴 뒤 TOOL check 로 오류 0 을 확인한다. 남은 오류는 FrameworkApiRenames.tsv 의 "옛 이름 → 새 이름" 을 보고 고친다
     (주로 #if 로 꺼진 코드, 리플렉션/문자열로 부르는 이름).

3. 게임 코드를 표준에 맞추기
     dotnet TOOL plan  plan.tsv <공통 옵션> --core=...
   plan.tsv(종류·규칙·옛 이름·새 이름·파일·줄·칸)를 검토한다. 특히 규칙이 boolprop-Is 인 줄은 기계적으로 Is 만 붙인 것이니
   뜻에 맞게 Is/Has/Can/Should 로 고친다(예: RunInBackground→ShouldRunInBackground, Mute→IsMuted,
   EnableX→IsXEnabled, NeedX→ShouldX). 이름을 손으로 고쳐도 되고, 바꾸지 않을 줄은 지운다.
     dotnet TOOL apply plan.tsv <공통 옵션> --core=...        ← 결과 컴파일 오류가 0 일 때만 파일을 쓴다
   plan 을 다시 돌려 0 줄이 될 때까지 반복한다(OrNull 은 래퍼를 따라 한 번 더 번진다).
     dotnet TOOL syntax  <공통 옵션> --core=... --write       ← 중괄호, var, ??, switch default
     dotnet TOOL readonly <공통 옵션> --core=... --write
   syntax 가 낸 %TEMP%\cstool_syntax_report.tsv 의 항목은 손으로 고친다:
     COALESCE(복잡한 ??) → 임시 변수 + 삼항/if, OUTDECL(out 인라인 선언) → 앞 줄에 따로 선언,
     MULTIDECL → 한 줄에 하나씩. RECURSIVE 는 plan 이 이미 이름을 바꾼다.
   개체 초기자(new X { A = 1 })는 대입문으로 풀고, 기본 매개변수는 오버로드로 나눈다.
   마지막으로 #if 로 꺼진 블록(옛 Unity 버전·다른 플랫폼 분기) 안에 옛 이름이 남았는지 grep 으로 찾아 손으로 고친다.

4. 확인
   - TOOL check 오류 0, 그리고 Unity 배치 컴파일:
       Unity.exe -batchmode -quit -projectPath <대상> -logFile <로그>   → 로그에 "error CS" 가 없어야 한다
   - 직렬화 필드 이름이 바뀐 곳에는 도구가 [FormerlySerializedAs("옛이름")] 를 붙였다. 커스텀 인스펙터가 있으면
     FindProperty("…") 문자열이 새 필드 이름과 맞는지 확인한다.
   - 애니메이션 이벤트가 부르는 메서드가 코드에 그대로 있는지 본다. 아래가 내는 이름마다 같은 철자의 메서드가 있어야 한다:
       git grep -hoE "functionName: \w+" -- "*.meta" "*.anim"
     (2026-12-25 이전 판의 도구로 돌렸다면 StartSinking → startSinking 처럼 바뀌어 있을 수 있다. 원래 이름으로 되돌린다.)
   - 에디터를 열어 Play 하고, 주요 프리팹의 인스펙터 값이 그대로인지(초기화되지 않았는지), Missing Script 가 없는지 본다.
   - 판단이 필요한 규칙(아래 "적용하지 않은 것")은 바꾸지 말고 목록만 보고한다.

5. 커밋은 사용자에게 물어본 뒤에 한다. 무엇을 바꿨는지, 손으로 고친 곳, 남은 경고를 보고한다.
```

---

## 규칙 (요약)

원문: 사용자 C# 코딩 표준(언리얼 엔진 코딩 표준·IDesign 기반). 아래는 이 프로젝트에 적용한 형태다.

**이름**

| 대상 | 규칙 | 예 |
|---|---|---|
| 클래스·구조체·메서드·프로퍼티·네임스페이스 | PascalCase | `PlayerManager`, `GetAge()` |
| 지역 변수·매개변수 | camelCase | `someNumber` |
| **private 메서드·로컬 함수** | camelCase | `spawnPlayer()` |
| 상수, 상수로 쓰는 `static readonly`(빈 배열·표 포함) | `ALL_CAPS_SNAKE` | `BOLT_PATH`, `EMPTY_STRING_ARRAY` |
| private 필드 | `m` + Pascal, bool 이면 `mb` | `mGameTime`, `mbHidden` |
| bool 지역 변수·매개변수 | `b` + Pascal | `bVisible` |
| bool 프로퍼티 | `Is`/`Has`/`Can`/`Should` | `IsGameOver`, `ShouldUseNativeDialog` |
| 인터페이스 / enum / struct | `I` / `E` / `S` (readonly struct 는 S 없음) | `EShutdownType`, `SWeaponSpec` |
| 줄임말이 끝에 올 때 | 모두 대문자 | `EntityID`, `DownloadURI` |
| null 을 돌려줄 수 있는 메서드 | 끝에 `OrNull` (그 결과를 그대로 넘기는 래퍼도) | `GetEntityOrNull()` |
| 재귀 함수 | 끝에 `Recursive` | `drawDataNodeRecursive()` |
| 파일 이름 | 타입 이름과 같게, partial 은 `타입.부분.cs` | `EShutdownType.cs` |

**형식**

- 중괄호는 새 줄에 연다. 조건·반복문 본문이 한 줄이어도 **언제나 중괄호**.
- 한 줄에 변수 하나. `out` 변수는 인자 목록 안이 아니라 앞 줄에 선언.
- `??` 금지 → 삼항이나 `if`. 개체 초기자 금지(컬렉션 초기자는 괜찮다).
- `switch` 에는 언제나 `default:`.
- 오른쪽에 타입이 드러나지 않으면 `var` 대신 타입을 쓴다(`new`, 리터럴, 캐스트는 `var` 허용).
- 생성 뒤 바뀌지 않는 private 필드는 `readonly`(Unity 직렬화 필드와 구조체 필드는 제외).
- 기본 매개변수보다 오버로드. 쓴다면 기본값은 `null`/`false`/`0`.
- `float` 리터럴은 `f`. `async void` 금지(이벤트 핸들러 제외).

**프로젝트 설정(코어 csproj)**: Release 에서 경고를 오류로, `ImplicitUsings` 끔, `Nullable` 켬. nullable 경고는 주석 정리 전이라 `WarningsNotAsErrors` 로 경고에 남겨 둠.

## 결정 사항 (사용자가 정한 것)

- **public 이 아닌 메서드 camelCase 는 private 에만** 적용한다. 프레임워크 훅(`OnInit`·`OnShow`·`OnUpdate` 같은 protected override)은 PascalCase 그대로.
- **Unity 메시지**(`Awake`·`Start`·`Update`·`OnEnable`·`OnTriggerEnter`·`OnValidate`·`OnGUI`·`OnInspectorGUI` 등)는 Unity 가 이름으로 찾으므로 private 이어도 PascalCase. **애니메이션 이벤트**(`.anim`, 모델 `.meta` 의 `functionName`)·`SendMessage`/`Invoke`/`StartCoroutine("이름")`·UnityEvent(프리팹의 `m_MethodName`)로 부르는 메서드도 이름을 바꾸지 않는다. 바꿔도 컴파일은 되고 실행 중에만 `has no receiver` 오류가 난다.
- **E/S 접두사는 프레임워크 공개 API 까지** 바꿨다.
- **C# 10 이상 문법은 쓰지 않는다**: 파일 범위 namespace(58), `readonly record struct`(59), `required`(52). Unity 가 C# 9 이다.
- **직렬화 필드 이름을 바꾸면** `[UnityEngine.Serialization.FormerlySerializedAs("옛이름")]` 을 붙이고, 커스텀 인스펙터의 `FindProperty` 문자열도 바꾼다.

## 적용하지 않은 것 (판단이 필요해서 남겨 둠)

21(getter/setter → 프로퍼티), 26·34(가정마다 Assert), 28·29(멤버 순서·묶음), 30(범용 타입 오버로드 이름 분리 — 예: `GetEntityOrNull(int)` / `GetEntityOrNull(string)`), 41(싱글턴 → static 클래스), 44~49(외부 입력 검증 위치, null 매개변수에 `OrNull`), 22(지역 변수 선언 위치), 38(변수 가리기 점검).

## 자주 걸리는 프레임워크 이름 (FrameworkApiRenames.tsv 발췌)

| 옛 | 새 |
|---|---|
| `GameEntry.GetComponent<T>()` | `GameEntry.GetComponentOrNull<T>()` |
| `EntityComponent.GetEntity` / `UIComponent.GetUIForm` / `…GetEntityGroup` | `…OrNull` |
| `ShutdownType` / `ReferenceStrictCheckType` | `EShutdownType` / `EReferenceStrictCheckType` |
| `EntityLogic.Visible` / `Available` | `IsVisible` / `IsAvailable` |
| `BaseEventArgs.Id` (이벤트 인자의 `override int Id`) | `ID` |
| `…EventArgs.EntityId` / `SerialId` | `EntityID` / `SerialID` |
| `BaseComponent.EditorResourceMode` / `RunInBackground` / `NeverSleep` | `IsEditorResourceMode` / `ShouldRunInBackground` / `IsNeverSleep` |
| `ReferencePool.EnableStrictCheck` | `ReferencePool.IsStrictCheckEnabled` |
