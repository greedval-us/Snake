using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    public enum CosmeticEffectStyle { Leaf, Bubble, Ember, Spark, Paper, Gear, Shard, Star }

    public sealed class CosmeticDefinition
    {
        public string Id { get; }
        readonly Func<string> title;
        readonly Func<string> description;
        public string Title => title();
        public string Description => description();
        public int RequiredStars { get; }
        public string ProductId { get; }
        public bool IsPremium => !string.IsNullOrEmpty(ProductId);
        public Color SnakeColor { get; }
        public Color BoardDark { get; }
        public Color BoardLight { get; }
        public Color FrameColor { get; }
        public Color EdgeColor { get; }
        public Color AccentColor { get; }
        public float BodyDiameter { get; }
        public float CornerRadius { get; }
        public float TailLength { get; }
        public float TailTipOffset { get; }
        public float HeadSize { get; }
        public CosmeticEffectStyle EffectStyle { get; }

        internal CosmeticDefinition(string id, Func<string> title, Func<string> description, int stars, string productId,
            Color snake, Color boardDark, Color boardLight, Color frame, Color edge, Color accent,
            float bodyDiameter, float cornerRadius, float tailLength, float tailTipOffset, float headSize,
            CosmeticEffectStyle effectStyle)
        {
            Id = id; this.title = title; this.description = description; RequiredStars = stars; ProductId = productId;
            SnakeColor = snake; BoardDark = boardDark; BoardLight = boardLight; FrameColor = frame;
            EdgeColor = edge; AccentColor = accent;
            BodyDiameter = bodyDiameter; CornerRadius = cornerRadius; TailLength = tailLength;
            TailTipOffset = tailTipOffset; HeadSize = headSize; EffectStyle = effectStyle;
        }
    }

    public static class CosmeticCatalog
    {
        public const string NeonProductId = "com.alexgreed.snakewords.skin_neon";
        static readonly IReadOnlyList<CosmeticDefinition> definitions = Array.AsReadOnly(new[]
        {
            new CosmeticDefinition("classic", () => L10n.Tr("Лесная", "Forest"), () => L10n.Tr("Мягкая чешуя, листья и мшистая каменная тропа.", "Soft scales, drifting leaves and a mossy stone path."), 0, null,
                new Color(0.59f, 0.67f, 0.56f), new Color(0.50f, 0.55f, 0.58f), new Color(0.58f, 0.62f, 0.64f),
                new Color(0.09f, 0.13f, 0.16f), new Color(0.55f, 0.64f, 0.60f, 0.24f), new Color(0.65f, 0.76f, 0.67f),
                0.56f, 0.37f, 1.18f, 0.42f, 1f, CosmeticEffectStyle.Leaf),
            new CosmeticDefinition("mint", () => L10n.Tr("Мятная", "Mint"), () => L10n.Tr("Глянцевое желе, пузырьки и рифлёное стекло морского поля.", "Glossy jelly, bubbles and a sea board of textured glass."), 10, null,
                new Color(0.31f, 0.79f, 0.69f), new Color(0.37f, 0.57f, 0.61f), new Color(0.48f, 0.70f, 0.71f),
                new Color(0.055f, 0.17f, 0.19f), new Color(0.38f, 0.85f, 0.78f, 0.38f), new Color(0.46f, 0.91f, 0.80f),
                0.66f, 0.43f, 0.9f, 0.3f, 1f, CosmeticEffectStyle.Bubble),
            new CosmeticDefinition("sunset", () => L10n.Tr("Дракон", "Dragon"), () => L10n.Tr("Медная броня, огненные искры и вулканический базальт.", "Copper armour, fiery sparks and volcanic basalt."), 30, null,
                new Color(0.95f, 0.57f, 0.31f), new Color(0.62f, 0.43f, 0.54f), new Color(0.75f, 0.53f, 0.61f),
                new Color(0.20f, 0.095f, 0.16f), new Color(1f, 0.65f, 0.40f, 0.38f), new Color(1f, 0.70f, 0.43f),
                0.58f, 0.22f, 1.5f, 0.5f, 1f, CosmeticEffectStyle.Ember),
            new CosmeticDefinition("neon", () => L10n.Tr("Неоновая", "Neon"), () => L10n.Tr("Светящиеся дорожки, электрические искры и цифровое поле.", "Glowing circuits, electric sparks and a digital board."), 0, NeonProductId,
                new Color(0.71f, 0.48f, 0.97f), new Color(0.43f, 0.40f, 0.67f), new Color(0.57f, 0.52f, 0.84f),
                new Color(0.11f, 0.065f, 0.20f), new Color(0.70f, 0.49f, 1f, 0.70f), new Color(0.77f, 0.59f, 1f),
                0.48f, 0.18f, 0.7f, 0.25f, 1f, CosmeticEffectStyle.Spark),
            new CosmeticDefinition("origami", () => L10n.Tr("Оригами", "Origami"), () => L10n.Tr("Острые бумажные складки, конфетти и поле из рисовой бумаги.", "Crisp paper folds, confetti and a rice paper board."), 18, null,
                new Color(0.94f, 0.72f, 0.48f), new Color(0.71f, 0.68f, 0.58f), new Color(0.86f, 0.82f, 0.71f),
                new Color(0.18f, 0.15f, 0.11f), new Color(0.93f, 0.79f, 0.55f, 0.40f), new Color(1f, 0.82f, 0.56f),
                0.48f, 0.08f, 0.85f, 0.32f, 1f, CosmeticEffectStyle.Paper),
            new CosmeticDefinition("robot", () => L10n.Tr("Робот", "Robot"), () => L10n.Tr("Металлические пластины, шестерёнки и заводская стальная сетка.", "Metal plates, gears and a steel factory grid."), 40, null,
                new Color(0.56f, 0.72f, 0.82f), new Color(0.39f, 0.46f, 0.51f), new Color(0.53f, 0.60f, 0.66f),
                new Color(0.08f, 0.12f, 0.16f), new Color(0.57f, 0.77f, 0.89f, 0.45f), new Color(0.78f, 0.91f, 1f),
                0.60f, 0.12f, 0.45f, 0.18f, 1f, CosmeticEffectStyle.Gear),
            new CosmeticDefinition("crystal", () => L10n.Tr("Кристалл", "Crystal"), () => L10n.Tr("Грани прозрачного самоцвета, осколки и ледяные плитки.", "Clear gemstone facets, shards and icy tiles."), 55, null,
                new Color(0.55f, 0.77f, 0.98f), new Color(0.46f, 0.57f, 0.73f), new Color(0.64f, 0.73f, 0.85f),
                new Color(0.09f, 0.13f, 0.23f), new Color(0.71f, 0.86f, 1f, 0.52f), new Color(0.78f, 0.91f, 1f),
                0.54f, 0.12f, 1.2f, 0.4f, 1f, CosmeticEffectStyle.Shard),
            new CosmeticDefinition("cosmic", () => L10n.Tr("Космос", "Cosmic"), () => L10n.Tr("Звёздная пыль, плавный силуэт и галактические плитки.", "Stardust, a flowing silhouette and galactic tiles."), 75, null,
                new Color(0.65f, 0.57f, 0.95f), new Color(0.34f, 0.36f, 0.57f), new Color(0.46f, 0.48f, 0.70f),
                new Color(0.055f, 0.06f, 0.16f), new Color(0.72f, 0.65f, 1f, 0.56f), new Color(0.86f, 0.77f, 1f),
                0.52f, 0.43f, 1.3f, 0.4f, 1f, CosmeticEffectStyle.Star)
        });
        public static IReadOnlyList<CosmeticDefinition> All => definitions;
        public static CosmeticDefinition Classic => definitions[0];
        public static CosmeticDefinition Get(string id)
        {
            foreach (CosmeticDefinition definition in definitions)
                if (string.Equals(id, definition.Id, StringComparison.Ordinal)) return definition;
            return null;
        }
    }
}
