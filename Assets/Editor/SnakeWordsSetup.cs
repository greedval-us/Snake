using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace SnakeWords.Editor
{
    public static class SnakeWordsSetup
    {
        const string FontPath = "Assets/Art/UI/WordSans SDF.asset";
        const string TilePath = "Assets/Art/UI/NeonTile.png";
        const string ConfigPath = "Assets/Resources/GameConfig.asset";
        const string DatabasePath = "Assets/Resources/WordDatabase.asset";
        const string SnakePrefabPath = "Assets/Prefabs/Snake/SnakeSegment.prefab";
        const string LetterPrefabPath = "Assets/Prefabs/Letters/LetterItem.prefab";
        const string CanvasPrefabPath = "Assets/Prefabs/UI/GameCanvas.prefab";
        static readonly string[] SceneNames = { "Boot", "MainMenu", "Game" };
        static bool importingTMPResources;
        static string tmpPackageName;

        [Serializable]
        sealed class WordJson { public List<WordData> entries; }

        [MenuItem("Tools/Snake Words/Setup Project")]
        public static void SetupProject()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before regenerating the Snake Words scenes.");
                return;
            }
            CreateFolders();
            if (!EnsureTMPResources()) return;
            Sprite tile = CreateTile();
            TMP_FontAsset font = EnsureFont();
            if (font == null) throw new InvalidOperationException("The Cyrillic UI font could not be created.");
            GameConfig config = GetOrCreate<GameConfig>(ConfigPath);
            ConfigureBoardDefaults(config);
            GetOrCreate<RewardedAdsConfig>("Assets/Resources/RewardedAdsConfig.asset");
            GetOrCreate<PurchaseConfig>("Assets/Resources/PurchaseConfig.asset");
            WordDatabase words = CreateWords();
            CreateEnglishWords();
            LocalizationSetup.Generate();
            NeonArtImporter.ImportIfAvailable();
            CosmeticArtImporter.ImportIfAvailable();
            SnakeSegment snakePrefab = CreateSnakePrefab(font, tile);
            LetterItem letterPrefab = CreateLetterPrefab(font, tile);
            ConfigureAndroid();
            CreateBootScene();
            CreateGameScene("MainMenu", false, config, words, snakePrefab, letterPrefab, tile, font);
            CreateGameScene("Game", true, config, words, snakePrefab, letterPrefab, tile, font);
            var scenes = new EditorBuildSettingsScene[SceneNames.Length];
            for (int i = 0; i < SceneNames.Length; i++)
                scenes[i] = new EditorBuildSettingsScene("Assets/Scenes/" + SceneNames[i] + ".unity", true);
            EditorBuildSettings.scenes = scenes;
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Selection.activeObject = config;
            VerifyProject();
            Debug.Log("Snake Words setup complete. Open MainMenu or Boot and press Play. All assets and scene references are saved.");
        }

        static void CreateFolders()
        {
            string[] folders = {
                "Art/Backgrounds", "Art/Characters", "Art/Letters", "Art/UI", "Art/Icons", "Art/Generated",
                "Audio/Music", "Audio/SFX", "Data/Words", "Data/Settings", "Prefabs/Snake",
                "Prefabs/Letters", "Prefabs/UI", "Scenes", "Scripts/Core", "Scripts/Snake",
                "Scripts/Words", "Scripts/Grid", "Scripts/Input", "Scripts/UI", "Scripts/Save",
                "Scripts/Modes", "Scripts/Progression", "Scripts/Monetization", "Resources", "Editor", "Plugins/Android"
            };
            for (int i = 0; i < folders.Length; i++) Directory.CreateDirectory("Assets/" + folders[i]);
            AssetDatabase.Refresh();
        }

        static bool TMPResourcesReady()
        {
            return AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf") != null &&
                   Shader.Find("TextMeshPro/Distance Field") != null;
        }

        static bool EnsureTMPResources()
        {
            if (TMPResourcesReady()) return true;
            if (importingTMPResources) return false;
            UnityEditor.PackageManager.PackageInfo package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
            string path = package == null ? null : Path.Combine(package.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new FileNotFoundException("TextMeshPro essential resources package was not found.", path);
            importingTMPResources = true;
            tmpPackageName = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.importPackageCompleted += TMPImportCompleted;
            AssetDatabase.importPackageFailed += TMPImportFailed;
            AssetDatabase.importPackageCancelled += TMPImportCancelled;
            try
            {
                AssetDatabase.ImportPackage(path, false);
            }
            catch
            {
                ClearTMPImportCallbacks();
                throw;
            }
            Debug.Log("Importing TextMeshPro essential resources. Snake Words setup will resume automatically when the import finishes.");
            return false;
        }

        static bool IsTMPImport(string packageName)
        {
            return string.Equals(Path.GetFileNameWithoutExtension(packageName), tmpPackageName, StringComparison.OrdinalIgnoreCase);
        }

        static void TMPImportCompleted(string packageName)
        {
            if (!IsTMPImport(packageName)) return;
            ClearTMPImportCallbacks();
            EditorApplication.delayCall += ResumeSetupAfterTMPImport;
        }

        static void ResumeSetupAfterTMPImport()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!TMPResourcesReady())
            {
                Debug.LogError("TextMeshPro import finished but its font or shader is unavailable. Check the import errors before running Setup Project again.");
                return;
            }
            SetupProject();
        }

        static void TMPImportFailed(string packageName, string error)
        {
            if (!IsTMPImport(packageName)) return;
            ClearTMPImportCallbacks();
            Debug.LogError("TextMeshPro essential resources import failed: " + error);
        }

        static void TMPImportCancelled(string packageName)
        {
            if (!IsTMPImport(packageName)) return;
            ClearTMPImportCallbacks();
            Debug.LogWarning("TextMeshPro essential resources import was cancelled. Run Setup Project to retry.");
        }

        static void ClearTMPImportCallbacks()
        {
            AssetDatabase.importPackageCompleted -= TMPImportCompleted;
            AssetDatabase.importPackageFailed -= TMPImportFailed;
            AssetDatabase.importPackageCancelled -= TMPImportCancelled;
            importingTMPResources = false;
            tmpPackageName = null;
        }

        [MenuItem("Tools/Snake Words/Repair Cyrillic Font")]
        public static void RepairFont()
        {
            TMP_FontAsset font = EnsureFont();
            Debug.Log("Cyrillic font repaired: " + font.characterTable.Count + " characters in a static atlas. Scene and prefab references are preserved.");
        }

        public static TMP_FontAsset EnsureFont()
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/WordSans.ttf");
            if (source == null) source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (source == null) throw new FileNotFoundException("Liberation Sans must be imported before font generation.");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic);
                font.name = "WordSans SDF";
                AssetDatabase.CreateAsset(font, FontPath);
            }
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.isMultiAtlasTexturesEnabled = true;
            var serializedFont = new SerializedObject(font);
            serializedFont.FindProperty("m_SourceFontFile").objectReferenceValue = source;
            serializedFont.FindProperty("m_SourceFontFileGUID").stringValue = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            serializedFont.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            serializedFont.ApplyModifiedPropertiesWithoutUndo();

            string required = RequiredFontCharacters();
            var pending = new StringBuilder(required.Length);
            font.ReadFontAssetDefinition();
            for (int i = 0; i < required.Length; i++)
                if (!font.HasCharacter(required[i])) pending.Append(required[i]);
            if (pending.Length > 0)
            {
                font.TryAddCharacters(pending.ToString(), out string missing);
                if (!string.IsNullOrEmpty(missing))
                    throw new InvalidOperationException("The font could not generate required glyphs: " + missing);
            }
            if (!font.HasCharacters(required)) throw new InvalidOperationException("The font atlas is missing required UI glyphs.");

            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.material.name = "WordSans SDF Material";
            if (!EditorUtility.IsPersistent(font.material)) AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font.material);
            for (int i = 0; i < font.atlasTextures.Length; i++)
            {
                if (font.atlasTextures[i] == null) continue;
                font.atlasTextures[i].name = "WordSans Atlas " + i;
                if (!EditorUtility.IsPersistent(font.atlasTextures[i])) AssetDatabase.AddObjectToAsset(font.atlasTextures[i], font);
                EditorUtility.SetDirty(font.atlasTextures[i]);
            }
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        static string RequiredFontCharacters()
        {
            var characters = new StringBuilder();
            for (int i = 32; i <= 126; i++) characters.Append((char)i);
            for (int i = 0xC0; i <= 0xFF; i++)
                if (char.IsLetter((char)i)) characters.Append((char)i);
            for (int i = 0x400; i <= 0x45F; i++) characters.Append((char)i);
            characters.Append("×·«»№–—•…←↑→↓▲▼‘’“”");
            return characters.ToString();
        }

        static Sprite CreateTile()
        {
            if (!File.Exists(TilePath))
            {
                const int size = 128;
                const float radius = 20f;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius - 1f), 0f);
                        float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius - 1f), 0f);
                        float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                texture.SetPixels(pixels);
                texture.Apply();
                File.WriteAllBytes(TilePath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(TilePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TilePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 128f;
            importer.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(textureSettings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(TilePath);
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static WordDatabase CreateWords()
        {
            const string path = "Assets/Data/Words/words.json";
            if (!File.Exists(path)) throw new FileNotFoundException("The Russian word database JSON was not found.", path);
            WordJson source = JsonUtility.FromJson<WordJson>(File.ReadAllText(path, Encoding.UTF8));
            if (source == null || source.entries == null || source.entries.Count < 100)
                throw new InvalidDataException("The database must contain at least 100 Russian words.");
            WordDatabase database = GetOrCreate<WordDatabase>(DatabasePath);
            database.SetEntries(source.entries);
            EditorUtility.SetDirty(database);
            return database;
        }

        static void CreateEnglishWords()
        {
            const string path = "Assets/Data/Words/words.en.json";
            if (!File.Exists(path)) throw new FileNotFoundException("The English word database JSON was not found.", path);
            WordJson source = JsonUtility.FromJson<WordJson>(File.ReadAllText(path, Encoding.UTF8));
            if (source == null || source.entries == null || source.entries.Count < 350)
                throw new InvalidDataException("The English database must contain at least 350 words.");
            WordDatabase database = GetOrCreate<WordDatabase>("Assets/Resources/WordDatabaseEnglish.asset");
            database.SetEntries(source.entries, GameLanguage.English);
            EditorUtility.SetDirty(database);
        }

        static void ConfigureBoardDefaults(GameConfig config)
        {
            var serializedConfig = new SerializedObject(config);
            serializedConfig.FindProperty("gridWidth").intValue = 12;
            serializedConfig.FindProperty("gridHeight").intValue = 16;
            serializedConfig.FindProperty("tickInterval").floatValue = 0.32f;
            serializedConfig.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        static SnakeSegment CreateSnakePrefab(TMP_FontAsset font, Sprite tile)
        {
            var instance = new GameObject("SnakeSegment");
            SnakeSegment component = instance.AddComponent<SnakeSegment>();
            component.Build(font, tile);
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(instance, SnakePrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            return asset.GetComponent<SnakeSegment>();
        }

        static LetterItem CreateLetterPrefab(TMP_FontAsset font, Sprite tile)
        {
            var instance = new GameObject("LetterItem");
            LetterItem component = instance.AddComponent<LetterItem>();
            component.Build(font, tile);
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(instance, LetterPrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            return asset.GetComponent<LetterItem>();
        }

        static void CreateBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateLight();
            new GameObject("BootLoader").AddComponent<BootLoader>();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Boot.unity");
        }

        static void CreateGameScene(string sceneName, bool startInGame, GameConfig config, WordDatabase words,
            SnakeSegment snakePrefab, LetterItem letterPrefab, Sprite tile, TMP_FontAsset font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateLight();
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var canvasObject = new GameObject("GameCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            GameUI ui = canvasObject.AddComponent<GameUI>();
            ui.BuildLayout(font, tile);
            PrefabUtility.SaveAsPrefabAssetAndConnect(canvasObject, CanvasPrefabPath, InteractionMode.AutomatedAction);
            var gameRoot = new GameObject("GameRoot");
            SnakeInput input = gameRoot.AddComponent<SnakeInput>();
            AudioManager audio = gameRoot.AddComponent<AudioManager>();
            GameManager manager = gameRoot.AddComponent<GameManager>();
            var boardObject = new GameObject("GameBoard");
            boardObject.transform.SetParent(gameRoot.transform, false);
            BoardView board = boardObject.AddComponent<BoardView>();
            board.Configure(snakePrefab, letterPrefab, tile, font, ui.BoardRect);
            manager.Configure(config, words, ui, board, input, audio);
            manager.StartInGame = startInGame;
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(board);
            EditorUtility.SetDirty(ui);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + sceneName + ".unity");
        }

        static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.045f, 0.10f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
        }

        static void CreateLight()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.7f;
        }

        static void ConfigureAndroid()
        {
            PlayerSettings.companyName = "AlexGreed";
            PlayerSettings.productName = "Змейка слов";
            PlayerSettings.bundleVersion = "1.11.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.alexgreed.snakewords");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1920;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel28;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.bundleVersionCode = 17;
            PlayerSettings.runInBackground = false;
        }

        [MenuItem("Tools/Snake Words/Verify Project")]
        public static void VerifyProject()
        {
            NeonArtImporter.VerifyArtIfAvailable();
            var errors = new List<string>();
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null || !font.HasCharacters(RequiredFontCharacters()))
                errors.Add("The Cyrillic font is missing required glyphs.");
            else if (font.atlasPopulationMode != AtlasPopulationMode.Static)
                errors.Add("The UI font atlas must be static so Android builds preserve its glyphs.");
            WordDatabase words = AssetDatabase.LoadAssetAtPath<WordDatabase>(DatabasePath);
            if (words == null || words.Entries.Count < 100) errors.Add("At least 100 valid words are required.");
            var gameConfig = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (gameConfig == null) errors.Add("GameConfig is missing.");
            else if (Mathf.Abs(gameConfig.TickInterval - 0.32f) > .001f) errors.Add("The starting tick must be 0.32 seconds.");
            if (AssetDatabase.LoadAssetAtPath<RewardedAdsConfig>("Assets/Resources/RewardedAdsConfig.asset") == null)
                errors.Add("Rewarded ads configuration is missing.");
            if (CampaignCatalog.TotalLevels != 60 || ProgressionService.EnergyCap != 10 ||
                ProgressionService.RegenIntervalSeconds != 1200 || ProgressionService.PassTiers != 20)
                errors.Add("Campaign and progression settings do not match the approved balance.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SnakePrefabPath) == null) errors.Add("SnakeSegment prefab is missing.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(LetterPrefabPath) == null) errors.Add("LetterItem prefab is missing.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath) == null) errors.Add("GameCanvas prefab is missing.");
            foreach (string scene in SceneNames)
                if (!File.Exists("Assets/Scenes/" + scene + ".unity")) errors.Add(scene + " scene is missing.");
            if (EditorBuildSettings.scenes.Length != 3 || EditorBuildSettings.scenes[0].path != "Assets/Scenes/Boot.unity")
                errors.Add("Build scenes must start with Boot and include MainMenu and Game.");
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            bool androidSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            Debug.Log("Snake Words verification passed: " + words.Entries.Count + " words, 3 scenes, Cyrillic font, prefabs. Android Build Support: " + androidSupported);
        }

        [MenuItem("Tools/Snake Words/Build Local Test APK")]
        public static void BuildLocalTestAPK()
        {
            bool previousSigning = PlayerSettings.Android.useCustomKeystore;
            try
            {
                PlayerSettings.Android.useCustomKeystore = false;
                BuildAndroidPlayer("Builds/Android/SnakeWords-local-test.apk", appBundle: false);
            }
            finally { PlayerSettings.Android.useCustomKeystore = previousSigning; }
        }
        [MenuItem("Tools/Snake Words/Build Android APK")]
        public static void BuildAndroidAPK()
        {
            BuildAndroidPlayer("Builds/Android/SnakeWords.apk", appBundle: false);
        }

        [MenuItem("Tools/Snake Words/Build Google Play App Bundle")]
        public static void BuildGooglePlayAppBundle()
        {
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
                throw new InvalidOperationException("Set the upload keystore and key alias in Android Publishing Settings before building for Google Play.");

            BuildAndroidPlayer("Builds/GooglePlay/SnakeWords.aab", appBundle: true);
        }

        static void BuildAndroidPlayer(string outputPath, bool appBundle)
        {
            VerifyProject();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("Install Android Build Support, Android SDK & NDK Tools and OpenJDK for this Unity version through Unity Hub, then build again.");
                return;
            }
            ConfigureAndroid();
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var scenePaths = new string[SceneNames.Length];
            for (int i = 0; i < SceneNames.Length; i++) scenePaths[i] = "Assets/Scenes/" + SceneNames[i] + ".unity";
            var priorLevel = UnityEditor.Android.UserBuildSettings.DebugSymbols.level;
            var priorFormat = UnityEditor.Android.UserBuildSettings.DebugSymbols.format;
            bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.Zip;
                if (appBundle) UnityEditor.Android.UserBuildSettings.DebugSymbols.format |= Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
                EditorUserBuildSettings.buildAppBundle = appBundle;
                BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenePaths,
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                if (result.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Android build failed: " + result.summary.result);
                Debug.Log("Android build created: " + Path.GetFullPath(outputPath));
            }
            finally
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = priorLevel;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = priorFormat;
                EditorUserBuildSettings.buildAppBundle = previousBundle;
            }
        }
    }
}
