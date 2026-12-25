using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace ToyBoxNightmare.EditorTools
{
    /// <summary>
    /// 배포용 <c>.unitypackage</c> 세 개를 만든다.
    ///
    /// <list type="bullet">
    /// <item><b>코어</b> — 코어 DLL(<c>Assets/Plugins/GameFramework.dll</c>, 있으면 PDB 도)과 라이선스 문서뿐. Unity 를 모르는 순수 C# 라이브러리다.</item>
    /// <item><b>유니티</b> — 코어 DLL + Unity 계층(<c>Assets/Scripts</c>, 시작 예제 <c>Starter</c> 포함)
    /// + <c>GameFramework.prefab</c>. 아무 프로젝트에 넣고 시작 씬을 Play 하면 돈다.</item>
    /// <item><b>예제</b> — 유니티 패키지에 예제 게임이 실제로 쓰는 에셋과 프로젝트 설정을 더한 것. 빈 프로젝트용.</item>
    /// </list>
    ///
    /// <b>경로를 바꾸지 않는다.</b> 패키지를 열면 이 프로젝트와 똑같은 위치(<c>Assets/…</c>)에 풀린다.
    /// <c>.meta</c> 를 함께 담으므로 GUID 가 유지되어 프리팹·씬·Addressables 참조가 끊기지 않는다.
    ///
    /// 예제에 무엇이 들어갈지는 손으로 고르지 않는다. 빌드 씬 + Addressables 엔트리 + 게임 코드를
    /// 뿌리로 의존성 폐포를 구한다 — 게임이 실제로 쓰는 것만 들어가고, 프로젝트에 같이 있는
    /// 유료 에셋은 참조되지 않는 한 따라오지 않는다.
    /// </summary>
    public static class StorePackageExporter
    {
        /// <summary>프로젝트 루트 기준 출력 폴더. .gitignore 의 /Builds/ 에 걸린다.</summary>
        private const string OUTPUT_FOLDER = "Builds/StorePackages";

        private const string CORE_PACKAGE_NAME    = "GameFramework-Core";
        private const string UNITY_PACKAGE_NAME   = "GameFramework-Unity";
        private const string EXAMPLE_PACKAGE_NAME = "GameFramework-Example";

        /// <summary>Unity 계층(런타임 + Editor). 폴더 전체가 프레임워크다.</summary>
        private const string FRAMEWORK_FOLDER = "Assets/Scripts";

        /// <summary>코어 DLL. External/GameFramework 의 빌드 후 이벤트가 여기에 복사한다.</summary>
        private const string CORE_ASSEMBLY = "Assets/Plugins/GameFramework.dll";

        /// <summary>
        /// 코어 DLL 의 디버그 심볼. 있으면 DLL 과 함께 담는다 — 받은 쪽이 VS/Rider 를 붙였을 때 코어 안으로
        /// 스텝인하고, 예외 스택에 코어의 파일·줄 번호가 찍힌다. 소스는 들어 있지 않다(메뉴
        /// <c>Tools &gt; Game Framework &gt; Download Core Source</c> 로 받는다). git 에는 올리지 않으므로(.gitignore)
        /// External 을 빌드한 PC 에서만 생긴다. DLL 과 같은 빌드여야 하므로 External 을 빌드한 직후에 내보낼 것.
        /// </summary>
        private const string CORE_SYMBOLS = "Assets/Plugins/GameFramework.pdb";

        /// <summary>코어 패키지의 문서 자리. 코어 패키지에는 Assets/Scripts 가 없어서 DLL 옆에 이름을 붙여 둔다.</summary>
        private const string CORE_DOCS_FOLDER = "Assets/Plugins";
        private const string CORE_DOCS_PREFIX = "GameFramework-";

        /// <summary>프레임워크 컴포넌트가 모두 붙은 프리팹. 씬에 이것 하나를 놓고 시작한다.</summary>
        private const string FRAMEWORK_PREFAB = "Assets/Prefabs/GameFramework.prefab";

        /// <summary>게임 코드. 폴더 전체가 예제의 뿌리다.</summary>
        private const string GAME_CODE_FOLDER = "Assets/GameMain";

        private const string ADDRESSABLES_DATA_FOLDER = "Assets/AddressableAssetsData";

        /// <summary>
        /// Addressables 콘텐츠 빌드가 플랫폼 폴더에 남기는 파일(addressables_content_state.bin)의 확장자.
        /// 이 PC 의 빌드 결과라 받는 쪽에는 쓸모가 없어 담지 않는다. git 에도 올리지 않는다.
        /// </summary>
        private const string ADDRESSABLES_STATE_EXTENSION = ".bin";

        /// <summary>프로젝트 루트의 고지 문서 폴더. Assets 밖에 있어서 패키지에는 따로 넣어 준다.</summary>
        private const string DOCS_FOLDER = "Docs/GameFramework";

        /// <summary>
        /// 예제 패키지의 교육 문서(시작하기·구조·코딩 표준, 영어+한국어). 패키지 안에서만
        /// <see cref="EXAMPLE_DOCS_DESTINATION"/> 에 놓인다 — 개발 프로젝트의 폴더 구조는 그대로다.
        /// </summary>
        private const string EXAMPLE_DOCS_FOLDER = "Docs/Example";

        /// <summary>
        /// 큰 바이너리 문서(튜토리얼 PDF)는 git 에 올리지 않고 여기(git 미추적)에 둔다. 있으면 같이 담는다.
        /// </summary>
        private const string EXAMPLE_BINARY_DOCS_FOLDER = "Builds/Documentation";

        private const string EXAMPLE_DOCS_DESTINATION = "Assets/GameMain/Documentation";

        private const string NOTICES_DOC = "Third Party Notices.md";

        /// <summary>패키지에 넣는 문서. LICENSE 와 고지는 MIT 재배포 조건이라 빠지면 안 된다.</summary>
        private static readonly string[] PACKAGE_DOCS =
        {
            "LICENSE.md",
            NOTICES_DOC,
            "README.md",
        };

        /// <summary>
        /// 의존성 폐포에 잡히지 않지만 예제에 필요한 폴더.
        /// 에셋 참조가 아니라 ProjectSettings 나 코드가 가리키는 것들이다.
        /// </summary>
        private static readonly string[] EXTRA_FOLDERS =
        {
            "Assets/Settings",      // URP 파이프라인 에셋 — GraphicsSettings/QualitySettings 가 참조한다
            "Assets/Fonts",         // 폰트의 라이선스 전문(OFL.txt) — SIL OFL 은 사본을 함께 줘야 한다
        };

        /// <summary>
        /// 재배포할 수 없는 에셋. 폐포에 하나라도 섞이면 패키지를 만들지 않고 멈춘다.
        /// 누군가 예제에서 이 에셋을 참조하기 시작하면 여기서 걸린다.
        /// </summary>
        private static readonly string[] FORBIDDEN_FOLDERS =
        {
            "Assets/Art/Effect/Epic Toon FX",
            "Assets/Art/Effect/JMO Assets",
            "Assets/Art/Effect/118 sprite effects bundle",
        };

        /// <summary>프레임워크가 요구하는 Unity 패키지.</summary>
        private static readonly string[] FRAMEWORK_DEPENDENCIES =
        {
            "com.unity.addressables",
            "com.unity.sharp-zip-lib",
        };

        /// <summary>예제 코드가 using 으로 쓰는 Unity 패키지. 에셋 참조가 아니라 폐포에 안 잡힐 수 있다.</summary>
        private static readonly string[] EXAMPLE_DEPENDENCIES =
        {
            "com.unity.inputsystem",
            "com.unity.ugui",
        };

        /// <summary>임포트하는 쪽 Package Manager 에 의존성을 알리는 항목. Unity 가 정한 이름이다.</summary>
        private const string MANIFEST_ENTRY_NAME = "packagemanagermanifest";
        private const string MANIFEST_PATHNAME  = "Packages/manifest.json";

        private const string SETTINGS_FOLDER = "ProjectSettings";

        /// <summary>
        /// 넣지 않는 설정 파일. 예제가 도는 데 필요 없고, 넣으면 받는 쪽의 에디터 버전과
        /// 버전 관리 방식(.meta 숨김 여부)을 바꿔 버린다.
        /// </summary>
        private static readonly string[] EXCLUDED_SETTINGS_FILES =
        {
            "ProjectVersion.txt",
            "VersionControlSettings.asset",
        };

        /// <summary>
        /// Unity Cloud 연결 정보가 들어 있는 설정 파일. 그대로 내보내면 받는 쪽 프로젝트가
        /// 우리 클라우드 프로젝트·조직에 연결되므로 <see cref="clearCloudLink"/> 로 비워서 담는다.
        /// </summary>
        private const string PLAYER_SETTINGS_FILE = "ProjectSettings.asset";

        private const string SCRIPT_EXTENSION = ".cs";

        private const string UNITY_PACKAGE_PREFIX = "Packages/com.unity.";
        private const string MODULE_PREFIX       = "com.unity.modules.";

        /// <summary>Assets 밖에서 가져와 넣는 파일에 붙일 GUID 의 씨앗. 바꾸면 그 GUID 가 바뀐다.</summary>
        private const string GUID_SEED = "yamyamcoding.gameframework:";

        private const int TAR_BLOCK_SIZE = 512;

        /// <summary>항목 시각을 고정해 같은 입력이면 같은 파일이 나오게 한다(2025-01-01 UTC).</summary>
        private const long TAR_TIMESTAMP = 1735689600L;

        [MenuItem("Tools/Export Packages")]
        public static void Export()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;

            if (!File.Exists(Path.Combine(projectRoot, CORE_ASSEMBLY)))
            {
                Debug.LogError("StorePackage: 코어 DLL 이 없어 중단한다. External/GameFramework 를 먼저 빌드할 것 → " + CORE_ASSEMBLY);
                return;
            }

            if (!File.Exists(Path.Combine(projectRoot, CORE_SYMBOLS)))
            {
                Debug.LogWarning("StorePackage: 코어 PDB 가 없어 디버그 심볼 없이 내보낸다. External/GameFramework 를 빌드하면 생긴다 → " + CORE_SYMBOLS);
            }

            List<string> frameworkAssets = collectFrameworkAssets();
            List<string> exampleAssets   = collectExampleAssets(frameworkAssets);

            string forbidden = findForbiddenOrNull(exampleAssets);
            if (forbidden != null)
            {
                Debug.LogError("StorePackage: 재배포할 수 없는 에셋이 예제에 참조돼 있어 중단한다 → " + forbidden);
                return;
            }

            string outputDir = Path.Combine(projectRoot, OUTPUT_FOLDER);
            Directory.CreateDirectory(outputDir);

            string version = PlayerSettings.bundleVersion;

            // 코어는 Unity 패키지 의존성이 없어 manifest 항목을 넣지 않는다.
            string coreFile = Path.Combine(outputDir, CORE_PACKAGE_NAME + "-" + version + ".unitypackage");
            using (var tar = new TarWriter(coreFile))
            {
                addAssets(tar, projectRoot, coreAssets(projectRoot));
                addPackageDocs(tar, projectRoot, CORE_DOCS_FOLDER, CORE_DOCS_PREFIX, false);
            }

            string frameworkFile = Path.Combine(outputDir, UNITY_PACKAGE_NAME + "-" + version + ".unitypackage");
            using (var tar = new TarWriter(frameworkFile))
            {
                addAssets(tar, projectRoot, frameworkAssets);
                addPackageDocs(tar, projectRoot, FRAMEWORK_FOLDER, string.Empty, false);
                addManifest(tar, buildManifest(FRAMEWORK_DEPENDENCIES, null, false));
            }

            string exampleFile = Path.Combine(outputDir, EXAMPLE_PACKAGE_NAME + "-" + version + ".unitypackage");
            using (var tar = new TarWriter(exampleFile))
            {
                addAssets(tar, projectRoot, exampleAssets);
                addPackageDocs(tar, projectRoot, FRAMEWORK_FOLDER, string.Empty, true);
                addExampleDocs(tar, projectRoot);
                addProjectSettings(tar, projectRoot);
                addManifest(tar, buildManifest(FRAMEWORK_DEPENDENCIES, exampleAssets, true));
            }

            Debug.Log(string.Format("StorePackage: 완료 — 코어 → {0} / 유니티 {1}개 → {2} / 예제 {3}개 → {4}",
                coreFile, frameworkAssets.Count, frameworkFile, exampleAssets.Count, exampleFile));
        }

        // ─── 무엇을 넣을지 ───

        private static List<string> collectFrameworkAssets()
        {
            var result = new SortedSet<string>(StringComparer.Ordinal);
            result.UnionWith(collectFolderAssets(FRAMEWORK_FOLDER));
            result.UnionWith(coreAssets(Directory.GetParent(Application.dataPath).FullName));
            result.Add(FRAMEWORK_PREFAB);

            return new List<string>(result);
        }

        /// <summary>코어 DLL, 그리고 있으면 그 PDB.</summary>
        private static List<string> coreAssets(string projectRoot)
        {
            var result = new List<string> { CORE_ASSEMBLY };
            if (File.Exists(Path.Combine(projectRoot, CORE_SYMBOLS)))
            {
                result.Add(CORE_SYMBOLS);
            }

            return result;
        }

        /// <summary>프레임워크 + 예제가 실제로 쓰는 에셋 전부(프로젝트 상대 경로).</summary>
        private static List<string> collectExampleAssets(List<string> frameworkAssets)
        {
            var roots = new List<string>();

            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    roots.Add(scene.path);
                }
            }

            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings != null)
            {
                foreach (AddressableAssetGroup group in settings.groups)
                {
                    if (group == null)
                    {
                        continue;
                    }

                    foreach (AddressableAssetEntry entry in group.entries)
                    {
                        roots.Add(entry.AssetPath);
                    }
                }
            }

            roots.AddRange(collectFolderAssets(GAME_CODE_FOLDER));

            var result = new SortedSet<string>(StringComparer.Ordinal);
            result.UnionWith(frameworkAssets);

            foreach (string path in AssetDatabase.GetDependencies(roots.ToArray(), true))
            {
                if (isProjectAssetFile(path))
                {
                    result.Add(path);
                }
            }

            foreach (string path in roots)
            {
                if (isProjectAssetFile(path))
                {
                    result.Add(path);
                }
            }

            foreach (string folder in EXTRA_FOLDERS)
            {
                result.UnionWith(collectFolderAssets(folder));
            }

            foreach (string path in collectFolderAssets(ADDRESSABLES_DATA_FOLDER))
            {
                if (!path.EndsWith(ADDRESSABLES_STATE_EXTENSION, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(path);
                }
            }

            return new List<string>(result);
        }

        /// <summary>Assets 아래의 실제 파일인가. Unity 패키지 쪽 의존성은 manifest 로 해결한다.</summary>
        private static bool isProjectAssetFile(string path)
        {
            return path.StartsWith("Assets/") && File.Exists(path);
        }

        private static List<string> collectFolderAssets(string folder)
        {
            var result = new List<string>();
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return result;
            }

            foreach (string guid in AssetDatabase.FindAssets(string.Empty, new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (File.Exists(path))
                {
                    result.Add(path);
                }
            }

            return result;
        }

        private static string findForbiddenOrNull(List<string> paths)
        {
            foreach (string path in paths)
            {
                foreach (string folder in FORBIDDEN_FOLDERS)
                {
                    if (path.StartsWith(folder + "/"))
                    {
                        return path;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 임포트하는 쪽에 설치돼야 하는 Unity 패키지 목록(manifest.json 형식).
        /// 버전은 지금 이 프로젝트에 설치된 것을 적는다. 내장 모듈은 예제 쪽에만 넣는다 —
        /// 프레임워크만 받는 프로젝트에는 이미 켜져 있고, 넣으면 설치 목록만 길어진다.
        /// </summary>
        private static string buildManifest(string[] required, List<string> exampleAssets, bool bIncludeExample)
        {
            var wanted = new SortedSet<string>(StringComparer.Ordinal);
            wanted.UnionWith(required);

            if (bIncludeExample)
            {
                wanted.UnionWith(EXAMPLE_DEPENDENCIES);

                // 예제 에셋이 참조하는 Unity 패키지(URP 셰이더 등).
                foreach (string path in AssetDatabase.GetDependencies(exampleAssets.ToArray(), true))
                {
                    if (!path.StartsWith(UNITY_PACKAGE_PREFIX))
                    {
                        continue;
                    }

                    wanted.Add(path.Split('/')[1]);
                }
            }

            var lines = new List<string>();
            foreach (UnityEditor.PackageManager.PackageInfo info in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
            {
                if (!info.isDirectDependency)
                {
                    continue;
                }

                bool bModule = info.name.StartsWith(MODULE_PREFIX);
                if (bModule && !bIncludeExample)
                {
                    continue;
                }

                if (!bModule && !wanted.Contains(info.name))
                {
                    continue;
                }

                lines.Add(string.Format("    \"{0}\": \"{1}\"", info.name, info.version));
            }

            lines.Sort(StringComparer.Ordinal);

            var sb = new StringBuilder();
            sb.Append("{\n  \"dependencies\": {\n");
            sb.Append(string.Join(",\n", lines.ToArray()));
            sb.Append("\n  }\n}\n");

            return sb.ToString();
        }

        /// <summary>예제가 들고 오는 서드파티. 프레임워크만 내보낼 때는 적지 않는다 — 들어 있지 않기 때문이다.</summary>
        private static string buildExampleNotices()
        {
            var sb = new StringBuilder();
            sb.Append("\n---\n\nComponent Name: Alpha Slab One (font)\n\nLicense Type: SIL Open Font License 1.1\n\n");
            sb.Append("Copyright 2016 The Alfa Slab One Project Authors (http://www.jmsole.cl), with Reserved Font Name \"Alfa Slab\"\n\n");
            sb.Append("https://fonts.google.com/specimen/Alfa+Slab+One\n\n");
            sb.Append("Used in: `Assets/Fonts` (the renamed OpenType build from the TeX package alfaslabone). Full text: `Assets/Fonts/OFL.txt`\n");
            sb.Append("\n---\n\nComponent Name: Zombie Toys (art and audio)\n\n");
            sb.Append("License Type: Unity Asset Store EULA\n\nCopyright (c) Unity Technologies\n\nhttps://unity.com/legal/as-terms\n\n");
            sb.Append("Used in: `Assets/Art`, `Assets/Audio`. Included for demonstration purposes only.\n");

            return sb.ToString();
        }

        // ─── 패키지 항목 쓰기 ───

        /// <summary>에셋들과, 그 에셋이 놓인 폴더들(폴더 GUID 를 유지하려면 폴더의 .meta 도 가야 한다).</summary>
        private static void addAssets(TarWriter tar, string projectRoot, List<string> assets)
        {
            var folders = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string asset in assets)
            {
                string folder = getParentFolder(asset);
                while (folder != "Assets" && !string.IsNullOrEmpty(folder))
                {
                    folders.Add(folder);
                    folder = getParentFolder(folder);
                }
            }

            foreach (string folder in folders)
            {
                addAsset(tar, projectRoot, folder, true);
            }

            foreach (string asset in assets)
            {
                addAsset(tar, projectRoot, asset, false);
            }
        }

        private static string getParentFolder(string path)
        {
            int slash = path.LastIndexOf('/');

            return slash < 0 ? string.Empty : path.Substring(0, slash);
        }

        private static void addAsset(TarWriter tar, string projectRoot, string asset, bool bFolder)
        {
            string fullPath = Path.Combine(projectRoot, asset);
            string metaPath = fullPath + ".meta";

            string guid = readGuidOrNull(metaPath);
            if (guid == null)
            {
                throw new InvalidOperationException("StorePackage: .meta 에서 GUID 를 읽지 못했다 → " + asset);
            }

            tar.AddDirectory(guid);
            if (!bFolder)
            {
                byte[] content = File.ReadAllBytes(fullPath);
                if (asset.EndsWith(SCRIPT_EXTENSION, StringComparison.OrdinalIgnoreCase))
                {
                    content = unifyLineEndings(content);
                }

                tar.AddFile(guid + "/asset", content);
            }

            tar.AddFile(guid + "/asset.meta", File.ReadAllBytes(metaPath));
            tar.AddFile(guid + "/pathname", Encoding.UTF8.GetBytes(asset));
        }

        /// <summary>
        /// 스크립트의 줄 끝을 CRLF 하나로 맞춘다. 한 파일에 CRLF 와 LF 가 섞여 있으면 받는 쪽 에디터가
        /// 경고를 낸다. 바이트로 다뤄서 BOM 과 본문은 건드리지 않는다.
        /// </summary>
        private static byte[] unifyLineEndings(byte[] content)
        {
            var result = new List<byte>(content.Length);
            for (int i = 0; i < content.Length; i++)
            {
                bool bHasCarriageReturn = i > 0 && content[i - 1] == (byte)'\r';
                if (content[i] == (byte)'\n' && !bHasCarriageReturn)
                {
                    result.Add((byte)'\r');
                }

                result.Add(content[i]);
            }

            return result.ToArray();
        }

        private static string readGuidOrNull(string metaPath)
        {
            const string KEY = "guid: ";

            if (!File.Exists(metaPath))
            {
                return null;
            }

            foreach (string line in File.ReadAllLines(metaPath))
            {
                if (line.StartsWith(KEY))
                {
                    return line.Substring(KEY.Length).Trim();
                }
            }

            return null;
        }

        /// <summary>
        /// 문서는 Assets 밖(<see cref="DOCS_FOLDER"/>)에 있어 .meta 가 없다. 패키지마다 정한 폴더에
        /// 놓이도록 넣고(이름 앞에 prefix 를 붙인다), GUID 는 경로에서 계산해 다시 내보내도 같게 한다.
        /// </summary>
        private static void addPackageDocs(TarWriter tar, string projectRoot, string destinationFolder, string prefix, bool bIncludeExample)
        {
            foreach (string doc in PACKAGE_DOCS)
            {
                string source = Path.Combine(projectRoot, DOCS_FOLDER, doc);
                if (!File.Exists(source))
                {
                    throw new InvalidOperationException("StorePackage: 문서가 없다 → " + DOCS_FOLDER + "/" + doc);
                }

                string text = File.ReadAllText(source);
                if (bIncludeExample && doc == NOTICES_DOC)
                {
                    text += buildExampleNotices();
                }

                string pathname = destinationFolder + "/" + prefix + doc;
                string guid     = Hash128.Compute(GUID_SEED + pathname).ToString();
                string meta     = "fileFormatVersion: 2\nguid: " + guid + "\n";

                tar.AddDirectory(guid);
                tar.AddFile(guid + "/asset", new UTF8Encoding(false).GetBytes(text));
                tar.AddFile(guid + "/asset.meta", Encoding.UTF8.GetBytes(meta));
                tar.AddFile(guid + "/pathname", Encoding.UTF8.GetBytes(pathname));
            }
        }

        /// <summary>
        /// 예제 패키지의 교육 문서를 담는다. <see cref="EXAMPLE_DOCS_FOLDER"/> 의 문서는 반드시 있어야 하고,
        /// <see cref="EXAMPLE_BINARY_DOCS_FOLDER"/> 의 파일(튜토리얼 PDF)은 있으면 담고 없으면 경고만 한다.
        /// </summary>
        private static void addExampleDocs(TarWriter tar, string projectRoot)
        {
            List<string> sources = new List<string>();
            string textFolder = Path.Combine(projectRoot, EXAMPLE_DOCS_FOLDER);
            if (!Directory.Exists(textFolder))
            {
                throw new InvalidOperationException("StorePackage: 예제 문서 폴더가 없다 → " + EXAMPLE_DOCS_FOLDER);
            }

            sources.AddRange(Directory.GetFiles(textFolder));

            string binaryFolder = Path.Combine(projectRoot, EXAMPLE_BINARY_DOCS_FOLDER);
            if (Directory.Exists(binaryFolder) && Directory.GetFiles(binaryFolder).Length > 0)
            {
                sources.AddRange(Directory.GetFiles(binaryFolder));
            }
            else
            {
                Debug.LogWarning("StorePackage: 튜토리얼 PDF 가 없어 예제 문서에서 빠진다 → " + EXAMPLE_BINARY_DOCS_FOLDER);
            }

            sources.Sort(StringComparer.Ordinal);
            foreach (string source in sources)
            {
                string pathname = EXAMPLE_DOCS_DESTINATION + "/" + Path.GetFileName(source);
                string guid     = Hash128.Compute(GUID_SEED + pathname).ToString();
                string meta     = "fileFormatVersion: 2\nguid: " + guid + "\n";

                tar.AddDirectory(guid);
                tar.AddFile(guid + "/asset", File.ReadAllBytes(source));
                tar.AddFile(guid + "/asset.meta", Encoding.UTF8.GetBytes(meta));
                tar.AddFile(guid + "/pathname", Encoding.UTF8.GetBytes(pathname));
            }
        }

        /// <summary>
        /// 프로젝트 설정. 레이어 이름, 빌드 씬, 렌더 파이프라인, 로그 심볼이 여기 있어서
        /// 이것 없이는 예제가 돌지 않는다. 설정 파일은 .meta 가 없고 Unity 가 정한 고정 GUID 를 쓴다 —
        /// 그 GUID 를 에디터에 물어 얻고, 에디터가 모르는 파일(패키지가 직접 쓰는 설정)은 넣지 않는다.
        /// </summary>
        private static void addProjectSettings(TarWriter tar, string projectRoot)
        {
            string[] files = Directory.GetFiles(Path.Combine(projectRoot, SETTINGS_FOLDER));
            Array.Sort(files, StringComparer.Ordinal);

            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                if (Array.IndexOf(EXCLUDED_SETTINGS_FILES, name) >= 0)
                {
                    continue;
                }

                string pathname = SETTINGS_FOLDER + "/" + name;
                string guid     = AssetDatabase.AssetPathToGUID(pathname);
                if (string.IsNullOrEmpty(guid))
                {
                    continue;
                }

                byte[] content = File.ReadAllBytes(file);
                if (name == PLAYER_SETTINGS_FILE)
                {
                    content = clearCloudLink(content);
                }

                tar.AddDirectory(guid);
                tar.AddFile(guid + "/asset", content);
                tar.AddFile(guid + "/pathname", Encoding.UTF8.GetBytes(pathname));
            }
        }

        /// <summary>패키지에 담을 사본에서만 Unity Cloud 연결을 지운다. 이 프로젝트의 설정 파일은 그대로다.</summary>
        private static byte[] clearCloudLink(byte[] content)
        {
            string text = Encoding.UTF8.GetString(content);
            text = Regex.Replace(text, @"(?m)^(  (?:cloudProjectId|projectName|organizationId):)[^\r\n]*", "$1 ");
            text = Regex.Replace(text, @"(?m)^(  cloudEnabled:)[^\r\n]*", "$1 0");

            return new UTF8Encoding(false).GetBytes(text);
        }

        private static void addManifest(TarWriter tar, string json)
        {
            tar.AddDirectory(MANIFEST_ENTRY_NAME);
            tar.AddFile(MANIFEST_ENTRY_NAME + "/asset", new UTF8Encoding(false).GetBytes(json));
            tar.AddFile(MANIFEST_ENTRY_NAME + "/pathname", Encoding.UTF8.GetBytes(MANIFEST_PATHNAME));
        }

        // ─── tar.gz ───

        /// <summary>
        /// .unitypackage 는 에셋마다 "GUID/asset", "GUID/asset.meta", "GUID/pathname" 을 담은 tar.gz 다.
        /// ustar 형식으로 쓴다. 항목 이름이 전부 짧아서 긴 이름 확장(100바이트 초과)은 다루지 않는다.
        /// </summary>
        private sealed class TarWriter : IDisposable
        {
            private const int NAME_FIELD_LENGTH = 100;
            private const int CHECKSUM_OFFSET  = 148;
            private const int CHECKSUM_LENGTH  = 8;

            private const byte TYPE_FILE      = (byte)'0';
            private const byte TYPE_DIRECTORY = (byte)'5';

            private readonly FileStream mFile;
            private readonly GZipStream mGzip;

            public TarWriter(string path)
            {
                mFile = new FileStream(path, FileMode.Create, FileAccess.Write);
                mGzip = new GZipStream(mFile, System.IO.Compression.CompressionLevel.Optimal);
            }

            public void AddDirectory(string name)
            {
                writeHeader(name + "/", 0, TYPE_DIRECTORY, "0000755");
            }

            public void AddFile(string name, byte[] data)
            {
                writeHeader(name, data.Length, TYPE_FILE, "0000644");
                mGzip.Write(data, 0, data.Length);

                int remainder = data.Length % TAR_BLOCK_SIZE;
                if (remainder == 0)
                {
                    return;
                }

                byte[] padding = new byte[TAR_BLOCK_SIZE - remainder];
                mGzip.Write(padding, 0, padding.Length);
            }

            public void Dispose()
            {
                // tar 의 끝은 빈 블록 두 개다.
                byte[] end = new byte[TAR_BLOCK_SIZE * 2];
                mGzip.Write(end, 0, end.Length);

                mGzip.Dispose();
                mFile.Dispose();
            }

            private void writeHeader(string name, long size, byte type, string mode)
            {
                byte[] nameBytes = Encoding.ASCII.GetBytes(name);
                if (nameBytes.Length > NAME_FIELD_LENGTH)
                {
                    throw new InvalidOperationException("StorePackage: tar 항목 이름이 너무 길다 → " + name);
                }

                byte[] header = new byte[TAR_BLOCK_SIZE];
                Array.Copy(nameBytes, 0, header, 0, nameBytes.Length);

                putText(header, 100, mode);                 // mode
                putOctal(header, 108, 8, 0);                // uid
                putOctal(header, 116, 8, 0);                // gid
                putOctal(header, 124, 12, size);            // size
                putOctal(header, 136, 12, TAR_TIMESTAMP);    // mtime
                header[156] = type;
                putText(header, 257, "ustar");              // magic(끝에 NUL)
                putText(header, 263, "00");                 // version

                // 체크섬은 체크섬 칸을 공백으로 채운 상태의 헤더 바이트 합이다.
                for (int i = 0; i < CHECKSUM_LENGTH; i++)
                {
                    header[CHECKSUM_OFFSET + i] = (byte)' ';
                }

                long checksum = 0;
                for (int i = 0; i < header.Length; i++)
                {
                    checksum += header[i];
                }

                putOctal(header, CHECKSUM_OFFSET, 7, checksum);

                mGzip.Write(header, 0, header.Length);
            }

            private static void putText(byte[] header, int offset, string text)
            {
                byte[] bytes = Encoding.ASCII.GetBytes(text);
                Array.Copy(bytes, 0, header, offset, bytes.Length);
            }

            /// <summary>length 칸에 8진수를 0으로 채워 쓰고 마지막 한 칸은 NUL 로 둔다.</summary>
            private static void putOctal(byte[] header, int offset, int length, long value)
            {
                string text = Convert.ToString(value, 8).PadLeft(length - 1, '0');
                putText(header, offset, text);
                header[offset + length - 1] = 0;
            }
        }
    }
}
