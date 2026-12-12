using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SnakeWords.Editor
{
    public static class NeonArtImporter
    {
        public const string CalmAtlasPath = "Assets/Art/Generated/CalmAtlas-v3.png";
        public const string CalmBackgroundPath = "Assets/Art/Generated/CalmBackground-v3.png";
        public const string CalmHeroPath = "Assets/Art/Generated/CalmHero-v3.png";
        public const string LegacyAtlasPath = "Assets/Art/Generated/NeonAtlas-v2.png";
        public const string LegacyBackgroundPath = "Assets/Art/Generated/NeonBackground-v2.png";
        public const string LegacyHeroPath = "Assets/Art/Generated/NeonHero-v2.png";
        public static string AtlasPath => CalmSourceAvailable() ? CalmAtlasPath : LegacyAtlasPath;
        public static string BackgroundPath => CalmSourceAvailable() ? CalmBackgroundPath : LegacyBackgroundPath;
        public static string HeroPath => CalmSourceAvailable() ? CalmHeroPath : LegacyHeroPath;
        public const string ArtAssetPath = "Assets/Resources/NeonArt.asset";
        static readonly string[] SpriteNames =
        {
            "SnakeHead", "SnakeBody", "SnakeCorner",
            "SnakeTail", "LetterCorrect", "LetterDecoy",
            "Obstacle", "Floor", "Panel"
        };

        [MenuItem("Tools/Snake Words/Upgrade Visuals")]
        public static void UpgradeVisuals()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before upgrading the Snake Words visuals.");
                return;
            }
            if (!SourceArtAvailable())
                throw new FileNotFoundException("The graphics upgrade requires a complete Calm*-v3 or Neon*-v2 atlas, background and hero set in Assets/Art/Generated.");
            SnakeWordsSetup.SetupProject();
        }

        public static NeonArt ImportIfAvailable()
        {
            if (!SourceArtAvailable()) return AssetDatabase.LoadAssetAtPath<NeonArt>(ArtAssetPath);
            bool calm = CalmSourceAvailable();
            string atlasPath = calm ? CalmAtlasPath : LegacyAtlasPath;
            string backgroundPath = calm ? CalmBackgroundPath : LegacyBackgroundPath;
            string heroPath = calm ? CalmHeroPath : LegacyHeroPath;
            Sprite background = ImportSingle(backgroundPath);
            Sprite hero = ImportSingle(heroPath);
            Dictionary<string, Sprite> atlas = ImportAtlas(atlasPath);
            NeonArt art = AssetDatabase.LoadAssetAtPath<NeonArt>(ArtAssetPath);
            if (art == null)
            {
                Directory.CreateDirectory("Assets/Resources");
                art = ScriptableObject.CreateInstance<NeonArt>();
                AssetDatabase.CreateAsset(art, ArtAssetPath);
            }
            art.Configure(background, hero, atlas["SnakeHead"], atlas["SnakeBody"], atlas["SnakeCorner"],
                atlas["SnakeTail"], atlas["LetterCorrect"], atlas["LetterDecoy"], atlas["Obstacle"], atlas["Floor"], atlas["Panel"]);
            ConfigureGeometry(art, atlasPath);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            VerifyArtIfAvailable();
            Debug.Log((calm ? "Calm v3" : "Neon v2") + " graphics imported: 9 atlas sprites, portrait background and menu hero. Existing asset references and slice IDs are preserved.");
            return art;
        }

        [MenuItem("Tools/Snake Words/Verify Neon Graphics")]
        public static void VerifyArtIfAvailable()
        {
            if (!SourceArtAvailable()) return;
            bool calm = CalmSourceAvailable();
            string atlasPath = calm ? CalmAtlasPath : LegacyAtlasPath;
            string backgroundPath = calm ? CalmBackgroundPath : LegacyBackgroundPath;
            string heroPath = calm ? CalmHeroPath : LegacyHeroPath;
            NeonArt art = AssetDatabase.LoadAssetAtPath<NeonArt>(ArtAssetPath);
            if (art == null) throw new InvalidOperationException("Resources/NeonArt.asset is missing.");
            Sprite[] required = { art.Background, art.Hero, art.SnakeHead, art.SnakeBody, art.SnakeCorner,
                art.SnakeTail, art.LetterCorrect, art.LetterDecoy, art.Obstacle, art.Floor, art.Panel };
            for (int i = 0; i < required.Length; i++)
                if (required[i] == null) throw new InvalidOperationException("NeonArt contains a missing sprite reference at index " + i);
            if (art.Background.rect.height <= art.Background.rect.width)
                throw new InvalidOperationException("The neon background must have a portrait aspect ratio.");
            if (AssetDatabase.GetAssetPath(art.Background) != backgroundPath || AssetDatabase.GetAssetPath(art.Hero) != heroPath)
                throw new InvalidOperationException("NeonArt background and hero do not match the preferred complete source set. Run Upgrade Visuals.");
            for (int i = 2; i < required.Length; i++)
                if (AssetDatabase.GetAssetPath(required[i]) != atlasPath)
                    throw new InvalidOperationException("NeonArt contains a sprite from a different source atlas. Run Upgrade Visuals.");
            var imported = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(atlasPath))
                if (asset is Sprite sprite) imported[sprite.name] = sprite;
            foreach (string name in SpriteNames)
                if (!imported.ContainsKey(name)) throw new InvalidOperationException("The neon atlas is missing its " + name + " slice.");
            var importer = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
            if (importer.spriteImportMode != SpriteImportMode.Multiple || importer.mipmapEnabled || !importer.alphaIsTransparency)
                throw new InvalidOperationException("The neon atlas requires multiple sprites, alpha transparency and no mipmaps.");
            Rect uv = art.BodyTextureRect;
            if (uv.width <= 0f || uv.height <= 0f || uv.xMin < 0f || uv.yMin < 0f || uv.xMax > 1f || uv.yMax > 1f)
                throw new InvalidOperationException("The snake body requires a valid cropped atlas UV rectangle.");
            if (art.HeadScale.x <= 0f || art.HeadScale.y <= 0f || art.TailScale.x <= 0f || art.TailScale.y <= 0f)
                throw new InvalidOperationException("Head and tail geometry require positive scales.");
        }

        static void ConfigureGeometry(NeonArt art, string atlasPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(atlasPath), false))
                    throw new InvalidDataException("Could not decode the source atlas alpha for snake geometry.");
                Color32[] pixels = texture.GetPixels32();
                int width = texture.width;
                RectInt bodyCell = CellBounds(art.SnakeBody.rect);
                int centerX = bodyCell.x + bodyCell.width / 2;
                RectInt band = VerticalBand(pixels, width, bodyCell, centerX);
                int centerY = band.y + band.height / 2;
                int searchRadius = Mathf.RoundToInt(bodyCell.height * 0.15f);
                int minX = bodyCell.xMax;
                int maxX = bodyCell.xMin;
                for (int y = Mathf.Max(band.yMin, centerY - searchRadius); y < Mathf.Min(band.yMax, centerY + searchRadius + 1); y++)
                    for (int x = bodyCell.xMin; x < bodyCell.xMax; x++)
                        if (pixels[y * width + x].a >= 128)
                        {
                            minX = Mathf.Min(minX, x);
                            maxX = Mathf.Max(maxX, x);
                        }
                if (maxX - minX < 14 || band.height < 4) throw new InvalidDataException("The body paint band is too small to crop.");
                Rect bodyUV = Rect.MinMaxRect((minX + 6f) / width, (band.yMin + 1f) / texture.height,
                    (maxX + 1f - 6f) / width, (band.yMax - 1f) / texture.height);
                AnalyzeNeck(pixels, width, art.SnakeHead, out Vector2 headNeck, out Vector2 headScale);
                AnalyzeNeck(pixels, width, art.SnakeTail, out Vector2 tailNeck, out Vector2 tailScale);
                art.ConfigureGeometry(bodyUV, headNeck, headScale, tailNeck, tailScale);
                Debug.Log("Snake geometry: body UV " + bodyUV + ", head neck " + headNeck + " scale " + headScale +
                    ", tail neck " + tailNeck + " scale " + tailScale);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        static RectInt CellBounds(Rect rect)
        {
            return new RectInt(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y), Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height));
        }

        static RectInt PaintBounds(Color32[] pixels, int width, RectInt cell)
        {
            int minX = cell.xMax, minY = cell.yMax, maxX = cell.xMin - 1, maxY = cell.yMin - 1;
            for (int y = cell.yMin; y < cell.yMax; y++)
                for (int x = cell.xMin; x < cell.xMax; x++)
                    if (pixels[y * width + x].a >= 128)
                    {
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                    }
            if (maxX < minX || maxY < minY) throw new InvalidDataException("The snake sprite has no opaque painted region.");
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        static RectInt VerticalBand(Color32[] pixels, int width, RectInt cell, int x)
        {
            int centerY = cell.y + cell.height / 2;
            int radius = Mathf.RoundToInt(cell.height * 0.15f);
            int bestStart = 0, bestHeight = 0;
            int y = cell.yMin;
            while (y < cell.yMax)
            {
                if (pixels[y * width + x].a < 128) { y++; continue; }
                int start = y;
                while (y < cell.yMax && pixels[y * width + x].a >= 128) y++;
                int height = y - start;
                if (height > bestHeight && start <= centerY + radius && y >= centerY - radius)
                {
                    bestStart = start;
                    bestHeight = height;
                }
            }
            return new RectInt(x, bestStart, 1, bestHeight);
        }

        static void AnalyzeNeck(Color32[] pixels, int width, Sprite sprite, out Vector2 neck, out Vector2 scale)
        {
            RectInt cell = CellBounds(sprite.rect);
            RectInt painted = PaintBounds(pixels, width, cell);
            int neckX = Mathf.Min(painted.xMin + 6, painted.xMax - 1);
            RectInt band = VerticalBand(pixels, width, cell, neckX);
            int limitX = Mathf.Min(painted.xMin + Mathf.RoundToInt(painted.width * 0.12f), painted.xMax - 1);
            while (band.height < painted.height * 0.4f && neckX < limitX)
                band = VerticalBand(pixels, width, cell, ++neckX);
            if (band.height < 4) throw new InvalidDataException("Could not find the open neck of " + sprite.name);
            float pixelsPerUnit = sprite.pixelsPerUnit;
            neck = new Vector2((neckX + 0.5f - cell.x - sprite.pivot.x) / pixelsPerUnit,
                (band.yMin + band.height * 0.5f - cell.y - sprite.pivot.y) / pixelsPerUnit);
            scale = new Vector2(0.90f * pixelsPerUnit / painted.width, 0.56f * pixelsPerUnit / band.height);
        }

        static bool SourceArtAvailable()
        {
            return CalmSourceAvailable() || (File.Exists(LegacyAtlasPath) && File.Exists(LegacyBackgroundPath) && File.Exists(LegacyHeroPath));
        }

        static bool CalmSourceAvailable()
        {
            return File.Exists(CalmAtlasPath) && File.Exists(CalmBackgroundPath) && File.Exists(CalmHeroPath);
        }

        static TextureImporter PrepareImporter(string path, SpriteImportMode mode)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.sRGBTexture = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.crunchedCompression = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            return importer;
        }

        static Sprite ImportSingle(string path)
        {
            TextureImporter importer = PrepareImporter(path, SpriteImportMode.Single);
            importer.spritePixelsPerUnit = 128f;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SaveAndReimport();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Could not import the sprite: " + path);
            return sprite;
        }

        static Dictionary<string, Sprite> ImportAtlas(string atlasPath)
        {
            TextureImporter importer = PrepareImporter(atlasPath, SpriteImportMode.Multiple);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidOperationException("The installed Sprite Editor cannot slice the neon atlas.");
            provider.InitSpriteEditorDataProvider();
            ITextureDataProvider textureData = provider.GetDataProvider<ITextureDataProvider>();
            textureData.GetTextureActualWidthAndHeight(out int width, out int height);
            if (width < 3 || height < 3) throw new InvalidDataException("The neon atlas must contain a 3 × 3 layout.");

            var previousIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            foreach (SpriteRect previous in provider.GetSpriteRects()) previousIds[previous.name] = previous.spriteID;
            var rects = new SpriteRect[SpriteNames.Length];
            var names = new List<SpriteNameFileIdPair>(SpriteNames.Length);
            for (int index = 0; index < SpriteNames.Length; index++)
            {
                int column = index % 3;
                int rowFromTop = index / 3;
                int left = width * column / 3;
                int right = width * (column + 1) / 3;
                int bottom = height * (2 - rowFromTop) / 3;
                int top = height * (3 - rowFromTop) / 3;
                GUID id = previousIds.TryGetValue(SpriteNames[index], out GUID previousId) ? previousId : GUID.Generate();
                Vector4 border = index == 8 ? new Vector4((right - left) * 0.26f, (top - bottom) * 0.26f,
                    (right - left) * 0.26f, (top - bottom) * 0.26f) : Vector4.zero;
                rects[index] = new SpriteRect
                {
                    name = SpriteNames[index],
                    spriteID = id,
                    rect = new Rect(left, bottom, right - left, top - bottom),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = SpriteAlignment.Center,
                    border = border
                };
                names.Add(new SpriteNameFileIdPair(SpriteNames[index], id));
            }
            provider.SetSpriteRects(rects);
            ISpriteNameFileIdDataProvider nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider?.SetNameFileIdPairs(names);
            provider.Apply();
            importer.spritePixelsPerUnit = width / 3f;
            importer.SaveAndReimport();

            var sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(atlasPath))
                if (asset is Sprite sprite) sprites[sprite.name] = sprite;
            foreach (string name in SpriteNames)
                if (!sprites.ContainsKey(name)) throw new InvalidOperationException("Atlas slice was not imported: " + name);
            return sprites;
        }
    }
}
