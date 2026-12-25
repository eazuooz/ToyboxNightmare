// 코딩 표준을 Roslyn 으로 일괄 적용한다 (Docs/CodingStandard/README.md 참고).
//   check                         현재 소스의 컴파일 오류만 본다
//   apirename <table.tsv> --write 프레임워크 공개 API 이름 변경을 게임 코드(--targets)에 적용 (프레임워크를 덮어쓰기 전에!)
//   plan  <out.tsv>               --targets 안의 선언 중 표준에 어긋나는 이름 목록을 만든다(손으로 고쳐도 된다)
//   apply <plan.tsv>              목록대로 참조까지 바꾼다. 결과에 컴파일 오류가 있으면 쓰지 않는다
//   syntax [--write]              중괄호·var·??·switch default. 손으로 고칠 목록은 %TEMP%/cstool_syntax_report.tsv
//   readonly [--write]            생성 뒤 안 바뀌는 private 필드에 readonly
//   api <out.tsv>                 --targets 의 공개 API 목록(변경표를 만들 때 썼다)
using System.Text;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Text;

// 옵션: --root=<Unity 프로젝트 루트(Assembly-CSharp.csproj 가 있는 곳)>
//       --src=<소스 루트, 기본은 root>          --core=<코어 소스 폴더 | none(코어는 DLL 참조)>
//       --targets=<이름을 바꿀 폴더들, ; 로 구분, src 기준>   --write  --force
var OPTS = args.Where(a => a.StartsWith("--")).Select(a => a[2..].Split('=', 2))
    .ToDictionary(kv => kv[0], kv => kv.Length > 1 ? kv[1] : "true");
args = args.Where(a => !a.StartsWith("--")).ToArray();
string ROOT = OPTS.GetValueOrDefault("root", @"D:\Github\ToyboxNightmare");
string SRC = OPTS.GetValueOrDefault("src", ROOT);
string CORE = OPTS.TryGetValue("core", out var coreOpt)
    ? (coreOpt == "none" ? null : Path.GetFullPath(coreOpt))
    : Path.Combine(ROOT, @"External\GameFramework\GameFramework");
string[] UNITY_DIRS = OPTS.GetValueOrDefault("targets", @"Assets\Scripts;Assets\GameMain;Assets\Editor")
    .Split(';', StringSplitOptions.RemoveEmptyEntries).Select(d => Path.GetFullPath(Path.Combine(SRC, d))).ToArray();
string[] TARGET_DIRS = UNITY_DIRS.Concat(CORE != null ? new[] { CORE } : Array.Empty<string>())
    .Select(d => d.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar).ToArray();

var mode = args.Length > 0 ? args[0] : "plan";
var ws = new AdhocWorkspace();
var encodings = new Dictionary<string, Encoding>(StringComparer.OrdinalIgnoreCase);
var solution = LoadSolution(ws);
Console.Error.WriteLine("loaded");

foreach (var p in solution.Projects)
{
    var comp = await p.GetCompilationAsync();
    var errs = comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
    Console.Error.WriteLine($"[{p.Name}] errors={errs.Count}");
    foreach (var e in errs.Take(15)) Console.Error.WriteLine("   " + e);
}
if (mode == "check") return;

if (mode == "plan")
{
    var plan = await BuildPlan(solution);
    using var w = new StreamWriter(args[1], false, new UTF8Encoding(false));
    foreach (var r in plan) w.WriteLine(string.Join('\t', r.Kind, r.Rules, r.Old, r.New, r.File, r.Line, r.Col));
    Console.Error.WriteLine($"plan rows={plan.Count}");
    return;
}

if (mode == "readonly")
{
    await ReadonlyPass(solution, OPTS.ContainsKey("write"));
    return;
}

if (mode == "syntax")
{
    await SyntaxPass(solution, OPTS.ContainsKey("write"));
    return;
}

if (mode == "refs")
{
    var doc = solution.Projects.SelectMany(p => p.Documents).First(d => string.Equals(d.FilePath, args[1], StringComparison.OrdinalIgnoreCase));
    var text = await doc.GetTextAsync();
    var pos = text.Lines[int.Parse(args[2]) - 1].Start + int.Parse(args[3]) - 1;
    var model = await doc.GetSemanticModelAsync();
    var tok = (await doc.GetSyntaxRootAsync()).FindToken(pos);
    ISymbol s = null;
    for (var n = tok.Parent; n != null && s == null; n = n.Parent) s = model.GetDeclaredSymbol(n);
    Console.WriteLine($"symbol {s?.ToDisplayString()} kind={s?.Kind}");
    foreach (var rs in await SymbolFinder.FindReferencesAsync(s, solution))
        Console.WriteLine($"  def {rs.Definition.ToDisplayString()} name={rs.Definition.Name} refs={rs.Locations.Count()}");
    return;
}

if (mode == "api")
{
    // 대상 폴더에 선언된 공개 API(public/protected) 목록: 타입 \t 종류 \t 이름 \t 문서 ID
    using var w = new StreamWriter(args[1], false, new UTF8Encoding(false));
    foreach (var d in solution.Projects.SelectMany(p => p.Documents).Where(d => IsTarget(d.FilePath)))
    {
        var model = await d.GetSemanticModelAsync();
        foreach (var td in (await d.GetSyntaxRootAsync()).DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
        {
            var t = model.GetDeclaredSymbol(td) as INamedTypeSymbol;
            if (t == null) continue;
            bool visible = true;
            for (var x = t; x != null; x = x.ContainingType)
                if (x.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal)) visible = false;
            if (!visible) continue;
            w.WriteLine($"{t.ToDisplayString()}\tType\t{t.Name}\t{t.GetDocumentationCommentId()}");
            foreach (var m in t.GetMembers().Where(m => !m.IsImplicitlyDeclared && m.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            {
                if (m is IMethodSymbol ms && ms.MethodKind is not (MethodKind.Ordinary)) continue;
                w.WriteLine($"{t.ToDisplayString()}\t{m.Kind}\t{m.Name}\t{m.GetDocumentationCommentId()}");
            }
        }
    }
    return;
}

if (mode == "apirename")
{
    // 프레임워크를 덮어쓰기 전에 돌린다. 옛 프레임워크 멤버(문서 ID)를 가리키는 참조 중
    // 대상 폴더(게임 코드) 안의 것만 새 이름으로 바꾼다. 게임 코드의 override 선언도 같이 바뀐다.
    var table = File.ReadAllLines(args[1]).Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => l.Split('\t')).ToList();
    var edits = new Dictionary<DocumentId, Dictionary<TextSpan, string>>();
    int found = 0, missing = 0;
    foreach (var row in table)
    {
        string docId = row[0], oldName = row[1], newName = row[2];
        ISymbol sym = null;
        foreach (var p in solution.Projects)
        {
            var comp = await p.GetCompilationAsync();
            sym = DocumentationCommentId.GetSymbolsForDeclarationId(docId, comp).FirstOrDefault();
            if (sym != null) break;
        }
        if (sym == null) { missing++; continue; }
        found++;
        foreach (var rs in await SymbolFinder.FindReferencesAsync(sym, solution))
        {
            var locs = rs.Locations.Select(l => l.Location).ToList();
            if (rs.Definition.Name == oldName) locs.AddRange(rs.Definition.Locations.Where(l => l.IsInSource));
            if (rs.Definition is INamedTypeSymbol nt0)
                foreach (var c in nt0.InstanceConstructors.Concat(nt0.StaticConstructors).Where(c => !c.IsImplicitlyDeclared)) locs.AddRange(c.Locations.Where(l => l.IsInSource));
            foreach (var loc in locs.Where(l => l.IsInSource && UNITY_DIRS.Any(u => l.SourceTree.FilePath.StartsWith(u + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))))
            {
                var d = solution.GetDocument(loc.SourceTree);
                if (d == null || (await d.GetTextAsync()).ToString(loc.SourceSpan) != oldName) continue;
                if (!edits.TryGetValue(d.Id, out var map)) edits[d.Id] = map = new Dictionary<TextSpan, string>();
                map[loc.SourceSpan] = newName;
            }
        }
    }
    Console.Error.WriteLine($"table rows={table.Count} found={found} not-in-this-project={missing} files={edits.Count} edits={edits.Values.Sum(m => m.Count)}");
    foreach (var kv in edits)
    {
        var d = solution.GetDocument(kv.Key);
        var t = (await d.GetTextAsync()).WithChanges(kv.Value.Select(e => new TextChange(e.Key, e.Value)));
        Console.Error.WriteLine($"  {kv.Value.Count,4}  {d.FilePath}");
        if (OPTS.ContainsKey("write")) File.WriteAllText(d.FilePath, t.ToString(), encodings[d.FilePath]);
    }
    if (!OPTS.ContainsKey("write")) Console.Error.WriteLine("dry run — add --write to save");
    return;
}

if (mode == "apply")
{
    await Apply(solution, args[1]);
    return;
}

// ───────────────────────── loading ─────────────────────────

Solution LoadSolution(AdhocWorkspace w)
{
    var sol = w.CurrentSolution;
    var unityCs = XDocument.Load(Path.Combine(ROOT, "Assembly-CSharp.csproj"));
    var edPath = Path.Combine(ROOT, "Assembly-CSharp-Editor.csproj");
    var unityEd = File.Exists(edPath) ? XDocument.Load(edPath) : null;

    var refsRuntime = HintPaths(unityCs);
    var netstd = refsRuntime.First(r => r.EndsWith(@"ref\2.1.0\netstandard.dll", StringComparison.OrdinalIgnoreCase));

    // core (소스가 있을 때만. 없으면 Unity 프로젝트가 GameFramework.dll 을 참조한다)
    ProjectId coreId = null;
    if (CORE != null)
    {
        coreId = ProjectId.CreateNewId();
        var coreParse = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: new[] { "DEBUG", "TRACE", "NETSTANDARD", "NETSTANDARD2_1" });
        sol = sol.AddProject(ProjectInfo.Create(coreId, VersionStamp.Default, "GameFramework", "GameFramework", LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: coreParse,
            metadataReferences: new[] { MetadataReference.CreateFromFile(netstd) }));
        foreach (var f in Directory.GetFiles(CORE, "*.cs", SearchOption.AllDirectories))
        {
            if (f.Contains(@"\obj\") || f.Contains(@"\bin\")) continue;
            sol = AddDoc(sol, coreId, f, coreParse);
        }
    }
    var coreRefs = coreId != null ? new[] { coreId } : Array.Empty<ProjectId>();

    var rtId = AddUnityProject(ref sol, "Assembly-CSharp", unityCs, coreRefs);
    ProjectId edId = unityEd != null ? AddUnityProject(ref sol, "Assembly-CSharp-Editor", unityEd, coreRefs.Append(rtId).ToArray()) : rtId;
    var known = new HashSet<string>(sol.Projects.SelectMany(p => p.Documents).Select(d => d.FilePath), StringComparer.OrdinalIgnoreCase);
    foreach (var dir in UNITY_DIRS.Where(Directory.Exists))
        foreach (var f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
        {
            if (known.Contains(f)) continue;
            bool editor = f.Contains(@"\Editor\");
            var pid = editor ? edId : rtId;
            sol = AddDoc(sol, pid, f, (CSharpParseOptions)sol.GetProject(pid).ParseOptions);
        }
    return sol;
}

ProjectId AddUnityProject(ref Solution sol, string name, XDocument csproj, ProjectId[] projRefs)
{
    var id = ProjectId.CreateNewId();
    var defines = csproj.Descendants().Where(e => e.Name.LocalName == "DefineConstants").Select(e => e.Value).FirstOrDefault() ?? "";
    var parse = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: defines.Split(';', StringSplitOptions.RemoveEmptyEntries));
    var refs = HintPaths(csproj)
        .Where(r => CORE == null || !r.EndsWith("GameFramework.dll", StringComparison.OrdinalIgnoreCase))
        .Where(r => !r.Contains(@"Library\ScriptAssemblies\Assembly-CSharp.dll", StringComparison.OrdinalIgnoreCase))
        .Where(File.Exists)
        .Select(r => (MetadataReference)MetadataReference.CreateFromFile(r)).ToList();
    sol = sol.AddProject(ProjectInfo.Create(id, VersionStamp.Default, name, name, LanguageNames.CSharp,
        compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true),
        parseOptions: parse, metadataReferences: refs,
        projectReferences: projRefs.Select(p => new ProjectReference(p))));
    foreach (var c in csproj.Descendants().Where(e => e.Name.LocalName == "Compile"))
    {
        var inc = c.Attribute("Include")?.Value;
        if (inc == null) continue;
        sol = AddDoc(sol, id, Path.GetFullPath(Path.Combine(SRC, inc)), parse);
    }
    return id;
}

List<string> HintPaths(XDocument x) => x.Descendants().Where(e => e.Name.LocalName == "HintPath")
    .Select(e => Path.IsPathRooted(e.Value) ? e.Value : Path.GetFullPath(Path.Combine(ROOT, e.Value))).Distinct().ToList();

Solution AddDoc(Solution sol, ProjectId pid, string path, CSharpParseOptions parse)
{
    if (!File.Exists(path)) return sol;
    using var fs = File.OpenRead(path);
    var text = SourceText.From(fs, Encoding.UTF8, throwIfBinaryDetected: false);
    var bytes = File.ReadAllBytes(path);
    encodings[path] = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? new UTF8Encoding(true) : new UTF8Encoding(false);
    var did = DocumentId.CreateNewId(pid);
    return sol.AddDocument(DocumentInfo.Create(did, Path.GetFileName(path), filePath: path,
        loader: TextLoader.From(TextAndVersion.Create(text, VersionStamp.Default, path))));
}

bool IsTarget(string path) => path != null && TARGET_DIRS.Any(d => path.StartsWith(d, StringComparison.OrdinalIgnoreCase));

// ───────────────────────── naming rules ─────────────────────────

async Task<List<Row>> BuildPlan(Solution sol)
{
    var unityMessages = new HashSet<string>(UNITY_MESSAGES);
    var stringLits = new HashSet<string>();
    foreach (var d in sol.Projects.SelectMany(p => p.Documents))
    {
        var root = await d.GetSyntaxRootAsync();
        // 이름을 문자열로 부르는 곳(SendMessage/Invoke/StartCoroutine/리플렉션)만 이름 변경에서 뺀다.
        foreach (var inv in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var callee = inv.Expression switch { MemberAccessExpressionSyntax ma => ma.Name.Identifier.Text, IdentifierNameSyntax id => id.Identifier.Text, _ => "" };
            if (callee is not ("SendMessage" or "SendMessageUpwards" or "BroadcastMessage" or "Invoke" or "InvokeRepeating" or "CancelInvoke"
                or "IsInvoking" or "StartCoroutine" or "StopCoroutine" or "GetMethod" or "GetField" or "GetProperty")) continue;
            foreach (var a in inv.ArgumentList.Arguments)
                if (a.Expression is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression)) stringLits.Add(l.Token.ValueText);
        }
    }
    foreach (var f in Directory.GetFiles(Path.Combine(ROOT, "Assets"), "*.*", SearchOption.AllDirectories)
                 .Where(f => f.EndsWith(".prefab") || f.EndsWith(".unity") || f.EndsWith(".asset") || f.EndsWith(".anim") || f.EndsWith(".meta")))
    {
        foreach (var line in File.ReadLines(f))
        {
            // 버튼 등 UnityEvent 의 대상 메서드, 그리고 애니메이션 이벤트(.anim 과 모델의 .meta)가 부르는 메서드
            foreach (var key in new[] { "m_MethodName: ", "functionName: " })
            {
                var i = line.IndexOf(key, StringComparison.Ordinal);
                if (i >= 0) stringLits.Add(line[(i + key.Length)..].Trim());
            }
        }
    }

    var rows = new List<Row>();
    var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    var returnsNullRoots = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    recursive.Clear();

    // 1) null 을 돌려주는 메서드의 뿌리(인터페이스/기반 메서드)를 먼저 모은다.
    foreach (var d in sol.Projects.SelectMany(p => p.Documents).Where(d => IsTarget(d.FilePath)))
    {
        var model = await d.GetSemanticModelAsync();
        var root = await d.GetSyntaxRootAsync();
        foreach (var m in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (!ReturnsNullLiteral(m)) continue;
            var sym = model.GetDeclaredSymbol(m) as IMethodSymbol;
            if (sym == null || sym.Name.StartsWith("Try") || sym.Name.EndsWith("OrNull")) continue;
            foreach (var r in Roots(sym)) returnsNullRoots.Add(r);
        }
    }

    foreach (var d in sol.Projects.SelectMany(p => p.Documents).Where(d => IsTarget(d.FilePath)))
    {
        var model = await d.GetSemanticModelAsync();
        var root = await d.GetSyntaxRootAsync();
        foreach (var m in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            var ms = model.GetDeclaredSymbol(m);
            if (ms == null || ms.IsVirtual || ms.IsAbstract || ms.IsOverride || IsSecondaryOfRoot(ms) || ms.Name.Contains("Recursive")) continue;
            if (m.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(i).Symbol?.OriginalDefinition, ms.OriginalDefinition)))
                recursive.Add(ms);
        }
    }

    foreach (var d in sol.Projects.SelectMany(p => p.Documents).Where(d => IsTarget(d.FilePath)))
    {
        var model = await d.GetSemanticModelAsync();
        var root = await d.GetSyntaxRootAsync();
        foreach (var node in root.DescendantNodes())
        {
            ISymbol sym = node switch
            {
                MethodDeclarationSyntax or LocalFunctionStatementSyntax or PropertyDeclarationSyntax or EnumDeclarationSyntax
                    or StructDeclarationSyntax or ClassDeclarationSyntax or InterfaceDeclarationSyntax or VariableDeclaratorSyntax
                    or ParameterSyntax or SingleVariableDesignationSyntax or ForEachStatementSyntax or CatchDeclarationSyntax
                    or DelegateDeclarationSyntax or EventDeclarationSyntax => model.GetDeclaredSymbol(node),
                _ => null,
            };
            if (sym == null || sym.IsImplicitlyDeclared || !seen.Add(sym)) continue;
            if (sym.Locations.Length == 0 || !sym.Locations[0].IsInSource) continue;
            var (nn, rules) = NewName(sym, unityMessages, stringLits, returnsNullRoots);
            if (nn == null || nn == sym.Name) continue;
            var loc = sym.Locations[0].GetLineSpan();
            rows.Add(new Row(KindOf(sym), string.Join(',', rules), sym.Name, nn, loc.Path, loc.StartLinePosition.Line + 1, loc.StartLinePosition.Character + 1));
        }
    }
    return rows;
}

static string KindOf(ISymbol s) => s switch
{
    INamedTypeSymbol t => t.TypeKind.ToString(),
    IMethodSymbol m => m.MethodKind == MethodKind.LocalFunction ? "LocalFunction" : "Method",
    IFieldSymbol f => f.IsConst ? "Const" : "Field",
    ILocalSymbol l => l.IsConst ? "ConstLocal" : "Local",
    _ => s.Kind.ToString(),
};

static IEnumerable<ISymbol> Roots(ISymbol s)
{
    var result = new List<ISymbol>();
    if (s is IMethodSymbol m)
    {
        while (m.OverriddenMethod != null) m = m.OverriddenMethod;
        result.Add(m);
        foreach (var iface in m.ContainingType.AllInterfaces)
            foreach (var im in iface.GetMembers().OfType<IMethodSymbol>())
                if (SymbolEqualityComparer.Default.Equals(m.ContainingType.FindImplementationForInterfaceMember(im), m)) result.Add(im);
    }
    else if (s is IPropertySymbol p)
    {
        while (p.OverriddenProperty != null) p = p.OverriddenProperty;
        result.Add(p);
        foreach (var iface in p.ContainingType.AllInterfaces)
            foreach (var ip in iface.GetMembers().OfType<IPropertySymbol>())
                if (SymbolEqualityComparer.Default.Equals(p.ContainingType.FindImplementationForInterfaceMember(ip), p)) result.Add(ip);
    }
    else result.Add(s);
    return result;
}

bool RootsAllInSource(ISymbol s) => Roots(s).All(r => r.Locations.Any(l => l.IsInSource && IsTarget(l.SourceTree?.FilePath)));

bool IsSecondaryOfRoot(ISymbol s) => Roots(s).Any(r => !SymbolEqualityComparer.Default.Equals(r, s));

static bool ReturnsNullLiteral(MethodDeclarationSyntax m)
{
    var exprs = new List<ExpressionSyntax>();
    if (m.ExpressionBody != null) exprs.Add(m.ExpressionBody.Expression);
    if (m.Body != null)
        exprs.AddRange(m.Body.DescendantNodes(n => n is not LocalFunctionStatementSyntax && n is not AnonymousFunctionExpressionSyntax)
            .OfType<ReturnStatementSyntax>().Where(r => r.Expression != null).Select(r => r.Expression));
    foreach (var e0 in exprs)
    {
        var e = e0;
        while (true)
        {
            if (e is ParenthesizedExpressionSyntax pe) { e = pe.Expression; continue; }
            if (e is CastExpressionSyntax ce) { e = ce.Expression; continue; }
            break;
        }
        if (e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.NullLiteralExpression)) return true;
        // null 을 돌려줄 수 있는 메서드(…OrNull)의 결과를 그대로 넘기는 래퍼
        if (e is InvocationExpressionSyntax inv)
        {
            var name = inv.Expression switch { MemberAccessExpressionSyntax ma => ma.Name.Identifier.Text, IdentifierNameSyntax id => id.Identifier.Text, GenericNameSyntax g => g.Identifier.Text, _ => "" };
            if (inv.Expression is MemberAccessExpressionSyntax ma2 && ma2.Name is GenericNameSyntax gn) name = gn.Identifier.Text;
            if (name.EndsWith("OrNull")) return true;
        }
    }
    return false;
}

(string, List<string>) NewName(ISymbol s, HashSet<string> unityMessages, HashSet<string> stringLits, HashSet<ISymbol> returnsNullRoots)
{
    var rules = new List<string>();
    var n = s.Name;
    if (n.StartsWith("@") || n == "_" || n == "value") return (null, rules);

    switch (s)
    {
        case INamedTypeSymbol t:
            if (t.TypeKind == TypeKind.Enum && !HasPrefix(n, 'E')) { n = "E" + n; rules.Add("enum-E"); }
            if (t.TypeKind == TypeKind.Struct && !t.IsReadOnly && !t.IsRecord && !HasPrefix(n, 'S')) { n = "S" + n; rules.Add("struct-S"); }
            break;

        case IMethodSymbol m:
            if (m.MethodKind != MethodKind.Ordinary && m.MethodKind != MethodKind.LocalFunction) return (null, rules);
            if (m.IsOverride || m.IsExtern || m.ExplicitInterfaceImplementations.Length > 0 || IsSecondaryOfRoot(m)) return (null, rules);
            if (recursive.Contains(m)) { n = n.EndsWith("OrNull") ? n[..^6] + "RecursiveOrNull" : n + "Recursive"; rules.Add("recursive"); }
            if (returnsNullRoots.Contains(m) && !n.EndsWith("OrNull")) { n += "OrNull"; rules.Add("return-null"); }
            bool isPrivate = m.MethodKind == MethodKind.LocalFunction || m.DeclaredAccessibility == Accessibility.Private;
            if (isPrivate && !unityMessages.Contains(m.Name) && !stringLits.Contains(m.Name) && char.IsUpper(n[0]))
            {
                n = char.ToLowerInvariant(n[0]) + n[1..]; rules.Add("private-camel");
            }
            break;

        case IFieldSymbol f:
            if (f.ContainingType.TypeKind == TypeKind.Enum) return (null, rules);
            if (f.IsConst || (f.IsStatic && f.IsReadOnly && IsConstLike(f.Type)))
            {
                var up = UpperSnake(StripPrefix(n)); if (up != n) { n = up; rules.Add("const-UPPER"); }
                return (n, rules);
            }
            if (f.DeclaredAccessibility == Accessibility.Private)
            {
                var core = Pascal(StripPrefix(n));
                var want = (f.Type.SpecialType == SpecialType.System_Boolean ? "mb" : "m") + core;
                if (want != n) { n = want; rules.Add(f.Type.SpecialType == SpecialType.System_Boolean ? "bool-mb" : "private-m"); }
            }
            else if (f.Type.SpecialType == SpecialType.System_Boolean && !HasPrefix(n, 'b'))
            {
                n = "b" + Pascal(n); rules.Add("bool-b");
            }
            break;

        case IPropertySymbol p:
            if (p.IsOverride || p.ExplicitInterfaceImplementations.Length > 0 || IsSecondaryOfRoot(p) || p.IsIndexer) return (null, rules);
            if (p.Type.SpecialType == SpecialType.System_Boolean && !StartsWithAny(n, "Is", "Has", "Can", "Should"))
            {
                n = "Is" + n; rules.Add("boolprop-Is(REVIEW)");
            }
            break;

        case ILocalSymbol l:
            if (l.IsConst) { var up = UpperSnake(n); if (up != n) { n = up; rules.Add("const-UPPER"); } return (n, rules); }
            if (l.Type.SpecialType == SpecialType.System_Boolean && !HasPrefix(n, 'b')) { n = "b" + Pascal(StripIs(n)); rules.Add("bool-b"); }
            break;

        case IParameterSymbol pa:
            if (pa.ContainingSymbol is IMethodSymbol cm && cm.MethodKind == MethodKind.PropertySet) return (null, rules);
            if (pa.Type.SpecialType == SpecialType.System_Boolean && !HasPrefix(n, 'b')) { n = "b" + Pascal(StripIs(n)); rules.Add("bool-b"); }
            break;

        default:
            break;
    }

    // 줄임말이 맨 끝이면 모두 대문자 (EntityId → EntityID)
    var acr = Acronym(n);
    if (acr != n) { n = acr; rules.Add("acronym"); }

    if (s is INamedTypeSymbol or IMethodSymbol or IPropertySymbol or IFieldSymbol)
    {
        if (!RootsAllInSource(s)) return (null, rules);
    }
    return (n, rules);
}

static bool HasPrefix(string n, char c) => n.Length > 1 && n[0] == c && char.IsUpper(n[1]);
static bool StartsWithAny(string n, params string[] ps) => ps.Any(p => n.StartsWith(p) && n.Length > p.Length && char.IsUpper(n[p.Length]));
static string StripIs(string n) => n.Length > 2 && n.StartsWith("is") && char.IsUpper(n[2]) ? n[2..] : n;
static string Pascal(string n) => n.Length == 0 ? n : char.ToUpperInvariant(n[0]) + n[1..];

static string StripPrefix(string n)
{
    foreach (var p in new[] { "m_", "s_", "k_" }) if (n.StartsWith(p) && n.Length > p.Length) return n[p.Length..];
    if (n.Length > 2 && n.StartsWith("mb") && char.IsUpper(n[2])) return n[2..];
    if (n.Length > 1 && (n[0] == 'm' || n[0] == 's') && char.IsUpper(n[1])) return n[1..];
    return n;
}

static string UpperSnake(string n)
{
    if (n.All(c => !char.IsLetter(c) || char.IsUpper(c))) return n;
    var sb = new StringBuilder();
    for (int i = 0; i < n.Length; i++)
    {
        char c = n[i];
        if (c == '_') { sb.Append('_'); continue; }
        if (i > 0 && n[i - 1] != '_')
        {
            bool upper = char.IsUpper(c), prevLower = char.IsLower(n[i - 1]) || char.IsDigit(n[i - 1]);
            bool nextLower = i + 1 < n.Length && char.IsLower(n[i + 1]);
            if (upper && (prevLower || (char.IsUpper(n[i - 1]) && nextLower))) sb.Append('_');
            else if (char.IsDigit(c) && char.IsLetter(n[i - 1])) sb.Append('_');
        }
        sb.Append(char.ToUpperInvariant(c));
    }
    return sb.ToString();
}

static string Acronym(string n)
{
    foreach (var (from, to) in new[] { ("Id", "ID"), ("Url", "URL"), ("Uri", "URI") })
    {
        if (n.Length > from.Length && n.EndsWith(from) && char.IsLower(n[n.Length - from.Length - 1])) return n[..^from.Length] + to;
        if (n == from) return to;
    }
    return n;
}

static bool IsConstLike(ITypeSymbol t)
{
    if (t.SpecialType != SpecialType.None) return true;          // string, int, float ...
    if (t.TypeKind == TypeKind.Enum) return true;
    if (t.TypeKind == TypeKind.Struct) return true;              // Color, Vector3, TimeSpan ...
    if (t.ToDisplayString() is "System.Type" or "System.Text.Encoding") return true;
    if (t is IArrayTypeSymbol a) return IsConstLike(a.ElementType);   // 상수 표로 쓰는 배열(빈 배열, 표시 문자열 목록 …)
    return false;
}

// ───────────────────────── apply ─────────────────────────

async Task Apply(Solution sol, string planPath)
{
    var rows = File.ReadAllLines(planPath).Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => l.Split('\t'))
        .Select(c => new Row(c[0], c[1], c[2], c[3], c[4], int.Parse(c[5]), int.Parse(c[6]))).ToList();
    var edits = new Dictionary<DocumentId, Dictionary<TextSpan, string>>();
    var inserts = new Dictionary<DocumentId, List<(int pos, string text)>>();
    var serializedRenames = new Dictionary<string, string>();
    var typeFileRenames = new List<(string oldName, string newName, string[] files)>();
    int done = 0, missing = 0;

    var docByPath = sol.Projects.SelectMany(p => p.Documents).Where(d => d.FilePath != null)
        .GroupBy(d => d.FilePath, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

    foreach (var r in rows)
    {
        if (!docByPath.TryGetValue(r.File, out var doc)) { missing++; Console.Error.WriteLine("no doc " + r.File); continue; }
        var text = await doc.GetTextAsync();
        var pos = text.Lines[r.Line - 1].Start + r.Col - 1;
        var model = await doc.GetSemanticModelAsync();
        var root = await doc.GetSyntaxRootAsync();
        var token = root.FindToken(pos);
        ISymbol sym = null;
        for (var n = token.Parent; n != null && sym == null; n = n.Parent) { sym = model.GetDeclaredSymbol(n); if (sym != null && sym.Name != r.Old) sym = null; }
        if (sym == null) { missing++; Console.Error.WriteLine($"no symbol {r.Old} @ {r.File}:{r.Line}"); continue; }

        IEnumerable<Document> scope = sym is ILocalSymbol ? ImmutableSetOf(doc) : null;
        var refs = await SymbolFinder.FindReferencesAsync(sym, sol, scope == null ? null : System.Collections.Immutable.ImmutableHashSet.CreateRange(scope));
        var spans = new List<Location>();
        foreach (var rs in refs)
        {
            bool isCtorOfType = rs.Definition is IMethodSymbol ctorSym && ctorSym.MethodKind is MethodKind.Constructor or MethodKind.StaticConstructor && ctorSym.ContainingType.Name == r.Old && sym is INamedTypeSymbol;
            if (rs.Definition.Name != r.Old && !isCtorOfType) continue;
            spans.AddRange(rs.Definition.Locations.Where(l => l.IsInSource));
            spans.AddRange(rs.Locations.Select(l => l.Location));
            if (rs.Definition is INamedTypeSymbol nt)
                foreach (var ctor in nt.InstanceConstructors.Concat(nt.StaticConstructors).Where(c => !c.IsImplicitlyDeclared))
                    spans.AddRange(ctor.Locations.Where(l => l.IsInSource));
        }
        foreach (var loc in spans.Where(l => l.IsInSource))
        {
            var d = sol.GetDocument(loc.SourceTree);
            if (d == null) continue;
            var t = await d.GetTextAsync();
            if (t.ToString(loc.SourceSpan) != r.Old) continue;
            if (!edits.TryGetValue(d.Id, out var map)) edits[d.Id] = map = new Dictionary<TextSpan, string>();
            if (map.TryGetValue(loc.SourceSpan, out var prev) && prev != r.New) Console.Error.WriteLine($"CONFLICT {r.Old}: {prev} vs {r.New} in {d.FilePath}");
            map[loc.SourceSpan] = r.New;
        }

        if (sym is IFieldSymbol fs && IsUnitySerialized(fs))
        {
            serializedRenames[r.Old] = r.New;
            var decl = fs.DeclaringSyntaxReferences.First().GetSyntax().FirstAncestorOrSelf<FieldDeclarationSyntax>();
            var d = sol.GetDocument(decl.SyntaxTree);
            var t = await d.GetTextAsync();
            var line = t.Lines.GetLineFromPosition(decl.SpanStart);
            var indent = t.ToString(TextSpan.FromBounds(line.Start, decl.SpanStart));
            var nl = t.ToString().Contains("\r\n") ? "\r\n" : "\n";
            if (!inserts.TryGetValue(d.Id, out var list)) inserts[d.Id] = list = new List<(int, string)>();
            list.Add((decl.SpanStart, $"[UnityEngine.Serialization.FormerlySerializedAs(\"{r.Old}\")]{nl}{indent}"));
        }
        if (sym is INamedTypeSymbol)
            typeFileRenames.Add((r.Old, r.New, sym.Locations.Select(l => l.SourceTree.FilePath).ToArray()));
        if (++done % 200 == 0) Console.Error.WriteLine($"  {done}/{rows.Count}");
    }

    // 직렬화 필드 이름은 에디터 코드의 FindProperty("…") 문자열로도 쓰인다.
    foreach (var d in sol.Projects.SelectMany(p => p.Documents).Where(d => IsTarget(d.FilePath)))
    {
        var root = await d.GetSyntaxRootAsync();
        foreach (var tok in root.DescendantTokens().Where(t => t.IsKind(SyntaxKind.StringLiteralToken) && serializedRenames.ContainsKey(t.ValueText)))
        {
            if (tok.Parent?.Parent?.Parent?.Parent is InvocationExpressionSyntax inv &&
                inv.Expression.ToString().Contains("FindProperty"))
            {
                if (!edits.TryGetValue(d.Id, out var map)) edits[d.Id] = map = new Dictionary<TextSpan, string>();
                map[tok.Span] = "\"" + serializedRenames[tok.ValueText] + "\"";
            }
        }
    }

    var newSol = sol;
    var changed = new HashSet<DocumentId>(edits.Keys.Concat(inserts.Keys));
    foreach (var id in changed)
    {
        var d = sol.GetDocument(id);
        var t = await d.GetTextAsync();
        var changes = new List<TextChange>();
        if (edits.TryGetValue(id, out var map)) changes.AddRange(map.Select(kv => new TextChange(kv.Key, kv.Value)));
        if (inserts.TryGetValue(id, out var ins)) changes.AddRange(ins.Select(i => new TextChange(new TextSpan(i.pos, 0), i.text)));
        var nt = t.WithChanges(changes.OrderBy(c => c.Span.Start));
        newSol = newSol.WithDocumentText(id, nt);
    }

    Console.Error.WriteLine($"rows={rows.Count} resolved={done} missing={missing} docs changed={changed.Count}");
    int totalErrors = 0;
    foreach (var p in newSol.Projects)
    {
        var comp = await p.GetCompilationAsync();
        var errs = comp.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).ToList();
        totalErrors += errs.Count;
        Console.Error.WriteLine($"[after {p.Name}] errors={errs.Count}");
        foreach (var e in errs.Take(60)) Console.Error.WriteLine("   " + e);
    }
    if (totalErrors > 0 && !OPTS.ContainsKey("force")) { Console.Error.WriteLine("NOT WRITTEN (errors). use --force"); return; }

    foreach (var id in changed)
    {
        var d = newSol.GetDocument(id);
        var t = await d.GetTextAsync();
        File.WriteAllText(d.FilePath, t.ToString(), encodings[d.FilePath]);
    }

    // 파일 이름 = 타입 이름 (Unity 는 .meta 도 같이 옮겨 GUID 를 지킨다)
    foreach (var (oldName, newName, files) in typeFileRenames)
    {
        foreach (var f in files.Distinct())
        {
            var fn = Path.GetFileNameWithoutExtension(f);
            if (fn != oldName && !fn.StartsWith(oldName + ".")) continue;
            var dst = Path.Combine(Path.GetDirectoryName(f), newName + fn[oldName.Length..] + ".cs");
            File.Move(f, dst);
            if (File.Exists(f + ".meta")) File.Move(f + ".meta", dst + ".meta");
            Console.Error.WriteLine($"mv {Path.GetFileName(f)} -> {Path.GetFileName(dst)}");
        }
    }
}

static IEnumerable<Document> ImmutableSetOf(Document d) => new[] { d };

// ───────────────────────── readonly ─────────────────────────

async Task ReadonlyPass(Solution sol, bool write)
{
    var inserts = new Dictionary<DocumentId, SortedSet<int>>();
    int objInit = 0, defaultParams = 0;
    foreach (var d in sol.Projects.SelectMany(p => p.Documents).Where(d => IsTarget(d.FilePath)))
    {
        var model = await d.GetSemanticModelAsync();
        var root = await d.GetSyntaxRootAsync();
        objInit += root.DescendantNodes().OfType<InitializerExpressionSyntax>().Count(i => i.IsKind(SyntaxKind.ObjectInitializerExpression));
        defaultParams += root.DescendantNodes().OfType<ParameterSyntax>().Count(p => p.Default != null);
        foreach (var fd in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
        {
            if (fd.Modifiers.Any(m => m.IsKind(SyntaxKind.ConstKeyword) || m.IsKind(SyntaxKind.ReadOnlyKeyword) || m.IsKind(SyntaxKind.VolatileKeyword))) continue;
            if (fd.Declaration.Variables.Count != 1) continue;
            var f = model.GetDeclaredSymbol(fd.Declaration.Variables[0]) as IFieldSymbol;
            if (f == null || f.DeclaredAccessibility != Accessibility.Private) continue;
            if (IsUnitySerialized(f) || f.GetAttributes().Any(a => a.AttributeClass?.Name == "SerializeField")) continue;
            if (f.Type.IsValueType && f.Type.SpecialType == SpecialType.None && f.Type.TypeKind != TypeKind.Enum) continue;
            if (f.ContainingType.TypeKind == TypeKind.Struct) continue;
            bool ok = true;
            foreach (var rs in await SymbolFinder.FindReferencesAsync(f, sol))
            {
                foreach (var loc in rs.Locations)
                {
                    var tree = loc.Location.SourceTree;
                    var node = (await tree.GetRootAsync()).FindNode(loc.Location.SourceSpan, getInnermostNodeForTie: true);
                    ExpressionSyntax e = node as ExpressionSyntax;
                    while (e?.Parent is MemberAccessExpressionSyntax ma && ma.Name == e) e = ma;
                    if (e == null) { ok = false; break; }
                    bool written = e.Parent switch
                    {
                        AssignmentExpressionSyntax a => a.Left == e,
                        PrefixUnaryExpressionSyntax pu => pu.IsKind(SyntaxKind.PreIncrementExpression) || pu.IsKind(SyntaxKind.PreDecrementExpression),
                        PostfixUnaryExpressionSyntax po => po.IsKind(SyntaxKind.PostIncrementExpression) || po.IsKind(SyntaxKind.PostDecrementExpression),
                        ArgumentSyntax arg => !arg.RefKindKeyword.IsKind(SyntaxKind.None),
                        RefExpressionSyntax => true,
                        _ => false,
                    };
                    if (!written) continue;
                    var member = e.FirstAncestorOrSelf<MemberDeclarationSyntax>();
                    bool inCtor = member is ConstructorDeclarationSyntax cd && cd.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)) == f.IsStatic
                        && e.Ancestors().TakeWhile(a => a != member).All(a => a is not AnonymousFunctionExpressionSyntax && a is not LocalFunctionStatementSyntax)
                        && SymbolEqualityComparer.Default.Equals(model.Compilation.GetSemanticModel(tree).GetDeclaredSymbol(member)?.ContainingType, f.ContainingType);
                    if (!inCtor) { ok = false; break; }
                }
                if (!ok) break;
            }
            if (!ok) continue;
            var pos = fd.Declaration.Type.SpanStart;
            if (!inserts.TryGetValue(d.Id, out var set)) inserts[d.Id] = set = new SortedSet<int>();
            set.Add(pos);
            Console.WriteLine($"readonly\t{f.ContainingType.Name}.{f.Name}\t{Program.Loc(fd.GetLocation())}");
        }
    }
    Console.Error.WriteLine($"readonly candidates={inserts.Values.Sum(s => s.Count)} objectInitializers={objInit} defaultParams={defaultParams}");
    var newSol = sol;
    foreach (var kv in inserts)
    {
        var t = await sol.GetDocument(kv.Key).GetTextAsync();
        newSol = newSol.WithDocumentText(kv.Key, t.WithChanges(kv.Value.Select(p => new TextChange(new TextSpan(p, 0), "readonly "))));
    }
    int errors = 0;
    foreach (var p in newSol.Projects)
    {
        var errs = (await p.GetCompilationAsync()).GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).ToList();
        errors += errs.Count;
        Console.Error.WriteLine($"[after {p.Name}] errors={errs.Count}");
        foreach (var e in errs.Take(20)) Console.Error.WriteLine("   " + e);
    }
    if (!write || errors > 0) { Console.Error.WriteLine("not written"); return; }
    foreach (var id in inserts.Keys)
    {
        var d = newSol.GetDocument(id);
        File.WriteAllText(d.FilePath, (await d.GetTextAsync()).ToString(), encodings[d.FilePath]);
    }
    Console.Error.WriteLine("written");
}

// ───────────────────────── syntax rules ─────────────────────────

async Task SyntaxPass(Solution sol, bool write)
{
    var report = new List<string>();
    var newSol = sol;
    var changedIds = new List<DocumentId>();
    var totals = new Dictionary<string, int>();
    foreach (var d in sol.Projects.SelectMany(p => p.Documents).Where(d => IsTarget(d.FilePath)))
    {
        var model = await d.GetSemanticModelAsync();
        var root = await d.GetSyntaxRootAsync();
        var text = await d.GetTextAsync();
        var rw = new StyleRewriter(model, report, d.FilePath);
        var newRoot = rw.Visit(root);
        foreach (var kv in rw.Counts) totals[kv.Key] = totals.GetValueOrDefault(kv.Key) + kv.Value;

        // 재귀 함수 / out 선언 / 여러 변수 선언 / 복잡한 ?? 는 목록으로만 낸다.
        foreach (var m in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            var ms = model.GetDeclaredSymbol(m);
            if (ms == null || ms.Name.EndsWith("Recursive")) continue;
            bool self = m.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Any(i => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(i).Symbol?.OriginalDefinition, ms.OriginalDefinition));
            if (self) report.Add($"RECURSIVE\t{ms.Name}\t{Loc(m.Identifier.GetLocation())}");
        }
        foreach (var de in root.DescendantNodes().OfType<DeclarationExpressionSyntax>())
            report.Add($"OUTDECL\t{de.Parent?.Parent?.Parent}\t{Loc(de.GetLocation())}");
        foreach (var vd in root.DescendantNodes().OfType<VariableDeclarationSyntax>().Where(v => v.Variables.Count > 1))
            report.Add($"MULTIDECL\t{vd}\t{Loc(vd.GetLocation())}");

        if (newRoot != root)
        {
            var nl = text.ToString().Split("\r\n").Length * 2 > text.ToString().Split('\n').Length ? "\r\n" : "\n";
            var opts = ws.Options.WithChangedOption(Microsoft.CodeAnalysis.Formatting.FormattingOptions.NewLine, LanguageNames.CSharp, nl)
                                 .WithChangedOption(Microsoft.CodeAnalysis.Formatting.FormattingOptions.UseTabs, LanguageNames.CSharp, false);
#pragma warning disable CS0618
            newRoot = Microsoft.CodeAnalysis.Formatting.Formatter.Format(newRoot, Microsoft.CodeAnalysis.Formatting.Formatter.Annotation, ws, opts);
#pragma warning restore CS0618
            newSol = newSol.WithDocumentSyntaxRoot(d.Id, newRoot);
            changedIds.Add(d.Id);
        }
    }
    File.WriteAllLines(Path.Combine(Path.GetTempPath(), "cstool_syntax_report.tsv"), report);
    foreach (var kv in totals) Console.Error.WriteLine($"{kv.Key}: {kv.Value}");
    Console.Error.WriteLine($"docs changed={changedIds.Count}  report={Path.Combine(Path.GetTempPath(), "cstool_syntax_report.tsv")} ({report.Count} rows)");

    int totalErrors = 0;
    foreach (var p in newSol.Projects)
    {
        var comp = await p.GetCompilationAsync();
        var errs = comp.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).ToList();
        totalErrors += errs.Count;
        Console.Error.WriteLine($"[after {p.Name}] errors={errs.Count}");
        foreach (var e in errs.Take(40)) Console.Error.WriteLine("   " + e);
    }
    if (!write || totalErrors > 0) { Console.Error.WriteLine("not written"); return; }
    foreach (var id in changedIds)
    {
        var d = newSol.GetDocument(id);
        File.WriteAllText(d.FilePath, (await d.GetTextAsync()).ToString(), encodings[d.FilePath]);
    }
    Console.Error.WriteLine("written");
}


static bool IsUnitySerialized(IFieldSymbol f)
{
    if (f.IsStatic || f.IsConst || f.IsReadOnly) return false;
    bool attr = f.GetAttributes().Any(a => a.AttributeClass?.Name == "SerializeField");
    if (!attr && f.DeclaredAccessibility != Accessibility.Public) return false;
    var t = f.ContainingType;
    if (t.GetAttributes().Any(a => a.AttributeClass?.Name == "SerializableAttribute")) return true;
    for (var b = t; b != null; b = b.BaseType) if (b.ToDisplayString() == "UnityEngine.Object") return true;
    return false;
}

record Row(string Kind, string Rules, string Old, string New, string File, int Line, int Col);

partial class Program
{
    public static readonly HashSet<ISymbol> recursive = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    public static string Loc(Location l) { var s = l.GetLineSpan(); return $"{s.Path}:{s.StartLinePosition.Line + 1}"; }

    public static readonly string[] UNITY_MESSAGES =
    {
        "Awake", "Start", "Update", "FixedUpdate", "LateUpdate", "OnEnable", "OnDisable", "OnDestroy", "OnValidate", "Reset",
        "OnGUI", "OnTriggerEnter", "OnTriggerExit", "OnTriggerStay", "OnTriggerEnter2D", "OnTriggerExit2D", "OnTriggerStay2D",
        "OnCollisionEnter", "OnCollisionExit", "OnCollisionStay", "OnCollisionEnter2D", "OnCollisionExit2D", "OnCollisionStay2D",
        "OnControllerColliderHit", "OnApplicationFocus", "OnApplicationPause", "OnApplicationQuit", "OnDrawGizmos", "OnDrawGizmosSelected",
        "OnBecameVisible", "OnBecameInvisible", "OnAnimatorMove", "OnAnimatorIK", "OnRenderObject", "OnPreRender", "OnPostRender",
        "OnRenderImage", "OnWillRenderObject", "OnPreCull", "OnMouseDown", "OnMouseUp", "OnMouseEnter", "OnMouseExit", "OnMouseOver",
        "OnMouseDrag", "OnMouseUpAsButton", "OnParticleCollision", "OnParticleTrigger", "OnParticleSystemStopped",
        "OnTransformParentChanged", "OnTransformChildrenChanged", "OnRectTransformDimensionsChange", "OnCanvasGroupChanged",
        "OnBeforeTransformParentChanged", "OnJointBreak", "OnJointBreak2D", "OnAudioFilterRead", "OnLevelWasLoaded",
        "OnInspectorGUI", "OnSceneGUI", "OnFocus", "OnLostFocus", "OnHierarchyChange", "OnProjectChange", "OnSelectionChange",
        "OnInspectorUpdate", "OnWizardCreate", "OnWizardUpdate", "OnWizardOtherButton", "OnPreprocessBuild", "OnPostprocessBuild",
        "OnPostprocessAllAssets", "OnPreprocessAsset", "OnPostprocessPrefab", "OnPreprocessTexture", "OnPostprocessTexture",
        "OnPreprocessModel", "OnPostprocessModel", "OnPreprocessAudio", "OnPostprocessAudio", "OnWillCreateAsset", "OnWillDeleteAsset",
        "OnWillMoveAsset", "OnWillSaveAssets", "OnBeforeSerialize", "OnAfterDeserialize", "OnDidApplyAnimationProperties",
        "CreateInspectorGUI", "HasPreviewGUI", "OnPreviewGUI", "OnInteractivePreviewGUI", "OnPreviewSettings", "OnHeaderGUI",
    };
}

class StyleRewriter : CSharpSyntaxRewriter
{
    private readonly SemanticModel mModel;
    private readonly List<string> mReport;
    private readonly string mPath;
    public readonly Dictionary<string, int> Counts = new Dictionary<string, int>();

    public StyleRewriter(SemanticModel model, List<string> report, string path) { mModel = model; mReport = report; mPath = path; }

    private void count(string k) => Counts[k] = Counts.GetValueOrDefault(k) + 1;

    private StatementSyntax wrap(StatementSyntax s)
    {
        if (s is BlockSyntax) return s;
        count("braces");
        return SyntaxFactory.Block(s).WithAdditionalAnnotations(Microsoft.CodeAnalysis.Formatting.Formatter.Annotation);
    }

    public override SyntaxNode VisitIfStatement(IfStatementSyntax n)
    {
        var node = (IfStatementSyntax)base.VisitIfStatement(n);
        node = node.WithStatement(wrap(node.Statement));
        if (node.Else != null && node.Else.Statement is not IfStatementSyntax) node = node.WithElse(node.Else.WithStatement(wrap(node.Else.Statement)));
        return node;
    }
    public override SyntaxNode VisitForStatement(ForStatementSyntax n) { var x = (ForStatementSyntax)base.VisitForStatement(n); return x.WithStatement(wrap(x.Statement)); }
    public override SyntaxNode VisitForEachStatement(ForEachStatementSyntax n)
    {
        var x = (ForEachStatementSyntax)base.VisitForEachStatement(n);
        x = x.WithStatement(wrap(x.Statement));
        if (n.Type.IsVar)
        {
            var t = mModel.GetTypeInfo(n.Type).Type;
            if (t != null && !t.IsAnonymousType && t.TypeKind != TypeKind.Error)
            {
                count("var");
                x = x.WithType(SyntaxFactory.ParseTypeName(t.ToMinimalDisplayString(mModel, n.Type.SpanStart)).WithTriviaFrom(n.Type));
            }
        }
        return x;
    }
    public override SyntaxNode VisitWhileStatement(WhileStatementSyntax n) { var x = (WhileStatementSyntax)base.VisitWhileStatement(n); return x.WithStatement(wrap(x.Statement)); }
    public override SyntaxNode VisitDoStatement(DoStatementSyntax n) { var x = (DoStatementSyntax)base.VisitDoStatement(n); return x.WithStatement(wrap(x.Statement)); }
    public override SyntaxNode VisitLockStatement(LockStatementSyntax n) { var x = (LockStatementSyntax)base.VisitLockStatement(n); return x.WithStatement(wrap(x.Statement)); }
    public override SyntaxNode VisitUsingStatement(UsingStatementSyntax n)
    {
        var x = (UsingStatementSyntax)base.VisitUsingStatement(n);
        return x.Statement is UsingStatementSyntax ? x : x.WithStatement(wrap(x.Statement));
    }

    public override SyntaxNode VisitVariableDeclaration(VariableDeclarationSyntax n)
    {
        var x = (VariableDeclarationSyntax)base.VisitVariableDeclaration(n);
        if (!n.Type.IsVar || n.Variables.Count != 1) return x;
        var init = n.Variables[0].Initializer?.Value;
        if (init is ObjectCreationExpressionSyntax or ArrayCreationExpressionSyntax or CastExpressionSyntax or LiteralExpressionSyntax or DefaultExpressionSyntax
            || (init is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AsExpression))) return x;
        var t = mModel.GetTypeInfo(n.Type).Type;
        if (t == null || t.IsAnonymousType || t.TypeKind == TypeKind.Error) return x;
        count("var");
        return x.WithType(SyntaxFactory.ParseTypeName(t.ToMinimalDisplayString(mModel, n.Type.SpanStart)).WithTriviaFrom(n.Type));
    }

    public override SyntaxNode VisitBinaryExpression(BinaryExpressionSyntax n)
    {
        var x = (BinaryExpressionSyntax)base.VisitBinaryExpression(n);
        if (!n.IsKind(SyntaxKind.CoalesceExpression)) return x;
        bool simple = n.Left is IdentifierNameSyntax || n.Left is ThisExpressionSyntax
            || (n.Left is MemberAccessExpressionSyntax ma && ma.DescendantNodesAndSelf().All(d => d is MemberAccessExpressionSyntax or IdentifierNameSyntax or ThisExpressionSyntax));
        if (!simple) { mReport.Add($"COALESCE\t{n}\t{Program.Loc(n.GetLocation())}"); return x; }
        var lt = mModel.GetTypeInfo(n.Left).Type;
        count("coalesce");
        ExpressionSyntax cond, whenTrue;
        if (lt is INamedTypeSymbol nt && nt.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            cond = SyntaxFactory.ParseExpression($"{x.Left.WithoutTrivia()}.HasValue");
            whenTrue = SyntaxFactory.ParseExpression($"{x.Left.WithoutTrivia()}.Value");
        }
        else
        {
            cond = SyntaxFactory.ParseExpression($"{x.Left.WithoutTrivia()} != null");
            whenTrue = x.Left.WithoutTrivia();
        }
        var ternary = SyntaxFactory.ParseExpression($"({cond} ? {whenTrue} : {x.Right.WithoutTrivia()})");
        return ternary.WithTriviaFrom(x);
    }

    public override SyntaxNode VisitSwitchStatement(SwitchStatementSyntax n)
    {
        var x = (SwitchStatementSyntax)base.VisitSwitchStatement(n);
        if (x.Sections.Any(s => s.Labels.Any(l => l is DefaultSwitchLabelSyntax))) return x;
        count("switch-default");
        var section = SyntaxFactory.SwitchSection(
            SyntaxFactory.SingletonList<SwitchLabelSyntax>(SyntaxFactory.DefaultSwitchLabel()),
            SyntaxFactory.SingletonList<StatementSyntax>(SyntaxFactory.BreakStatement()))
            .WithAdditionalAnnotations(Microsoft.CodeAnalysis.Formatting.Formatter.Annotation);
        return x.AddSections(section);
    }
}
