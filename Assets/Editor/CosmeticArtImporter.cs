using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SnakeWords.Editor
{
    /// <summary>Imports original style art without changing gameplay sizes or existing purchase IDs.</summary>
    public static class CosmeticArtImporter
    {
        public const string SourceFolder = "Assets/Art/Styles/v8";
        public const string ResourceFolder = "Assets/Resources/CosmeticArt";
        static readonly string[] SliceNames = { "Head", "Body", "Preview", "Floor", "Obstacle", "Particle" };

        public static bool SourceArtAvailable()
        {
            foreach (CosmeticDefinition definition in CosmeticCatalog.All)
                if (!File.Exists(SourcePath(definition.Id))) return false;
            return true;
        }

        public static int ImportIfAvailable() => SourceArtAvailable() ? ImportAll() : 0;

        public static int ImportAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before importing cosmetic art.");
            foreach (CosmeticDefinition definition in CosmeticCatalog.All)
                if (!File.Exists(SourcePath(definition.Id)))
                    throw new FileNotFoundException("The complete eight-style art set is required.", SourcePath(definition.Id));

            Directory.CreateDirectory(ResourceFolder);
            foreach (CosmeticDefinition definition in CosmeticCatalog.All) Import(definition.Id);
            AssetDatabase.SaveAssets();
            Debug.Log("Imported " + CosmeticCatalog.All.Count + " original styles with six sprites and calibrated head/body connections each.");
            return CosmeticCatalog.All.Count;
        }

        static string SourcePath(string id) => SourceFolder + "/" + id + ".png";

        static void Import(string id)
        {
            string path = SourcePath(id);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("No texture importer for " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.sRGBTexture = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.crunchedCompression = false;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(textureSettings);

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidOperationException("Sprite Editor cannot slice " + path);
            provider.InitSpriteEditorDataProvider();
            ISpriteFrameEditCapability edit = provider.GetDataProvider<ISpriteFrameEditCapability>();
            EEditCapability required = EEditCapability.CreateAndDeleteSprite | EEditCapability.EditSpriteName |
                EEditCapability.EditSpriteRect | EEditCapability.EditPivot | EEditCapability.EditBorder;
            if (edit == null || !edit.GetEditCapability().HasCapability(required))
                throw new InvalidOperationException("Sprite Editor does not support the required slicing capabilities for " + path);
            ITextureDataProvider textureData = provider.GetDataProvider<ITextureDataProvider>();
            ISpriteNameFileIdDataProvider nameData = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (textureData == null || nameData == null)
                throw new InvalidOperationException("Sprite Editor lacks texture or stable slice ID support for " + path);
            textureData.GetTextureActualWidthAndHeight(out int width, out int height);
            if (width < 48 || height < 32)
                throw new InvalidDataException("Cosmetic atlas needs a readable three-column, two-row layout: " + path);

            var previousIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            foreach (SpriteRect old in provider.GetSpriteRects()) previousIds[old.name] = old.spriteID;
            var rects = new SpriteRect[SliceNames.Length];
            var pairs = new List<SpriteNameFileIdPair>(SliceNames.Length);
            for (int index = 0; index < SliceNames.Length; index++)
            {
                int column = index % 3;
                int rowFromTop = index / 3;
                int left = width * column / 3;
                int right = width * (column + 1) / 3;
                int bottom = height * (1 - rowFromTop) / 2;
                int top = height * (2 - rowFromTop) / 2;
                GUID sliceId = previousIds.TryGetValue(SliceNames[index], out GUID oldId) ? oldId : GUID.Generate();
                rects[index] = new SpriteRect
                {
                    name = SliceNames[index], spriteID = sliceId,
                    rect = new Rect(left, bottom, right - left, top - bottom),
                    pivot = new Vector2(0.5f, 0.5f), alignment = SpriteAlignment.Center, border = Vector4.zero
                };
                pairs.Add(new SpriteNameFileIdPair(SliceNames[index], sliceId));
            }
            provider.SetSpriteRects(rects);
            nameData.SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.spritePixelsPerUnit = width / 3f;
            importer.SaveAndReimport();

            var sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite) sprites[sprite.name] = sprite;
            foreach (string name in SliceNames)
                if (!sprites.ContainsKey(name)) throw new InvalidOperationException("Missing " + name + " slice in " + path);

            string resourcePath = ResourceFolder + "/" + id + ".asset";
            CosmeticArt art = AssetDatabase.LoadAssetAtPath<CosmeticArt>(resourcePath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<CosmeticArt>();
                AssetDatabase.CreateAsset(art, resourcePath);
            }
            art.Configure(AssetDatabase.LoadAssetAtPath<Texture2D>(path), sprites["Head"], sprites["Body"],
                sprites["Preview"], sprites["Floor"], sprites["Obstacle"], sprites["Particle"]);
            ConfigureGeometry(art, path);
            EditorUtility.SetDirty(art);
        }

        // Source pixels are only read to measure alpha. No image pixels are changed by the importer.
        static void ConfigureGeometry(CosmeticArt art, string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
                    throw new InvalidDataException("Could not decode cosmetic atlas " + path);
                Color32[] pixels = texture.GetPixels32();
                RectInt bodyCell = Cell(art.Body.rect);
                RectInt bodyPaint = PaintBounds(pixels, texture.width, bodyCell);
                int middleX = bodyPaint.xMin + bodyPaint.width / 2;
                RectInt band = VerticalBand(pixels, texture.width, bodyCell, middleX);
                if (band.height < 4 || bodyPaint.width < 8)
                    throw new InvalidDataException("No continuous central body paint band in " + path);
                float left = bodyPaint.xMin + bodyPaint.width * 0.20f;
                float right = bodyPaint.xMin + bodyPaint.width * 0.80f;
                Rect uv = Rect.MinMaxRect(left / texture.width, (band.yMin + 0.5f) / texture.height,
                    right / texture.width, (band.yMax - 0.5f) / texture.height);
                AnalyzeHead(pixels, texture.width, art.Head, out Vector2 neck, out Vector2 scale);
                art.ConfigureGeometry(uv, neck, scale);
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        static RectInt Cell(Rect rect) => new RectInt(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y),
            Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height));

        static RectInt PaintBounds(Color32[] pixels, int width, RectInt cell)
        {
            int minX = cell.xMax, minY = cell.yMax, maxX = cell.xMin - 1, maxY = cell.yMin - 1;
            for (int y = cell.yMin; y < cell.yMax; y++)
                for (int x = cell.xMin; x < cell.xMax; x++)
                    if (pixels[y * width + x].a >= 128)
                    {
                        minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y);
                        maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y);
                    }
            if (maxX < minX || maxY < minY) throw new InvalidDataException("A cosmetic sprite has no opaque paint.");
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        static RectInt VerticalBand(Color32[] pixels, int width, RectInt cell, int x)
        {
            int middleY = cell.y + cell.height / 2;
            int startBest = 0, heightBest = 0;
            float scoreBest = float.NegativeInfinity;
            int y = cell.yMin;
            while (y < cell.yMax)
            {
                if (pixels[y * width + x].a < 128) { y++; continue; }
                int start = y;
                while (y < cell.yMax && pixels[y * width + x].a >= 128) y++;
                int height = y - start;
                float score = height - Mathf.Abs(start + height * 0.5f - middleY) * 0.35f;
                if (score > scoreBest) { scoreBest = score; startBest = start; heightBest = height; }
            }
            return new RectInt(x, startBest, 1, heightBest);
        }

        static void AnalyzeHead(Color32[] pixels, int width, Sprite sprite, out Vector2 neck, out Vector2 scale)
        {
            RectInt cell = Cell(sprite.rect);
            RectInt paint = PaintBounds(pixels, width, cell);
            // The cut edge may be rounded or antialiased. Sample inside it so a two-pixel
            // alpha sliver cannot inflate the whole head to several cells in height.
            int inset = Mathf.Max(3, Mathf.RoundToInt(paint.width * 0.03f));
            int neckX = Mathf.Min(paint.xMin + inset, paint.xMax - 1);
            RectInt band = VerticalBand(pixels, width, cell, neckX);
            int limitX = Mathf.Min(paint.xMin + Mathf.RoundToInt(paint.width * 0.28f), paint.xMax - 1);
            while (band.height < paint.height * 0.40f && neckX < limitX)
                band = VerticalBand(pixels, width, cell, ++neckX);
            if (band.height < 4) throw new InvalidDataException("Could not find the open left neck in " + sprite.name);
            float ppu = sprite.pixelsPerUnit;
            neck = new Vector2((neckX + 0.5f - cell.x - sprite.pivot.x) / ppu,
                (band.yMin + band.height * 0.5f - cell.y - sprite.pivot.y) / ppu);
            scale = new Vector2(0.90f * ppu / paint.width, 0.56f * ppu / band.height);
        }
    }
}
