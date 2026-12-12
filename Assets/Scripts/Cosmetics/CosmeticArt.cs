using UnityEngine;

namespace SnakeWords
{
    /// <summary>Imported original art and alpha-calibrated connections for one visual style.</summary>
    public sealed class CosmeticArt : ScriptableObject
    {
        [SerializeField] Texture2D atlas;
        [SerializeField] Sprite head;
        [SerializeField] Sprite body;
        [SerializeField] Sprite preview;
        [SerializeField] Sprite floor;
        [SerializeField] Sprite obstacle;
        [SerializeField] Sprite particle;
        [SerializeField] Rect bodyTextureRect;
        [SerializeField] Vector2 headNeck;
        [SerializeField] Vector2 headScale = Vector2.one;

        public Texture2D Atlas => atlas;
        public Sprite Head => head;
        public Sprite Body => body;
        public Sprite Preview => preview;
        public Sprite Floor => floor;
        public Sprite Obstacle => obstacle;
        public Sprite Particle => particle;
        public Rect BodyTextureRect => bodyTextureRect;
        public Vector2 HeadNeck => headNeck;
        public Vector2 HeadScale => headScale;

        public static CosmeticArt Load(string id)
        {
            return CosmeticCatalog.Get(id) == null ? null : Resources.Load<CosmeticArt>("CosmeticArt/" + id);
        }

        public void Configure(Texture2D texture, Sprite headSprite, Sprite bodySprite, Sprite previewSprite,
            Sprite floorSprite, Sprite obstacleSprite, Sprite particleSprite)
        {
            atlas = texture;
            head = headSprite;
            body = bodySprite;
            preview = previewSprite;
            floor = floorSprite;
            obstacle = obstacleSprite;
            particle = particleSprite;
        }

        /// <summary>Head scale is measured for a .56-unit body; styles scale it by BodyDiameter / .56.</summary>
        public void ConfigureGeometry(Rect bodyUV, Vector2 neck, Vector2 scale)
        {
            bodyTextureRect = bodyUV;
            headNeck = neck;
            headScale = scale;
        }
    }
}
