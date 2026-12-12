using UnityEngine;

namespace SnakeWords
{
    internal static class CosmeticMaterials
    {
        public static Material Create(Texture texture, CosmeticDefinition definition)
        {
            Shader shader = Resources.Load<Shader>("SnakeCosmetic");
            var material = new Material(shader != null ? shader : Shader.Find("Sprites/Default"))
            {
                name = "Snake cosmetic palette",
                mainTexture = texture
            };
            Apply(material, definition);
            return material;
        }

        public static void Apply(Material material, CosmeticDefinition definition)
        {
            if (material == null) return;
            if (material.HasProperty("_SkinColor")) material.SetColor("_SkinColor", definition.SnakeColor);
            else material.color = definition.SnakeColor;
        }
    }
}
