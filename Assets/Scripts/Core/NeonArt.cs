using UnityEngine;

namespace SnakeWords
{
    [CreateAssetMenu(menuName = "Snake Words/Neon Art")]
    public sealed class NeonArt : ScriptableObject
    {
        [SerializeField] private Sprite background, hero, snakeHead, snakeBody, snakeCorner, snakeTail;
        [SerializeField] private Sprite letterCorrect, letterDecoy, obstacle, floor, panel;
        [SerializeField] private Rect bodyTextureRect;
        [SerializeField] private Vector2 headNeck, tailNeck;
        [SerializeField] private Vector2 headScale = Vector2.one;
        [SerializeField] private Vector2 tailScale = Vector2.one;
        public Sprite Background => background;
        public Sprite Hero => hero;
        public Sprite SnakeHead => snakeHead;
        public Sprite SnakeBody => snakeBody;
        public Sprite SnakeCorner => snakeCorner;
        public Sprite SnakeTail => snakeTail;
        public Sprite LetterCorrect => letterCorrect;
        public Sprite LetterDecoy => letterDecoy;
        public Sprite Obstacle => obstacle;
        public Sprite Floor => floor;
        public Sprite Panel => panel;
        public Rect BodyTextureRect => bodyTextureRect;
        public Vector2 HeadNeck => headNeck;
        public Vector2 HeadScale => headScale;
        public Vector2 TailNeck => tailNeck;
        public Vector2 TailScale => tailScale;
        public void Configure(Sprite backdrop, Sprite mascot, Sprite head, Sprite body, Sprite corner,
            Sprite tail, Sprite correct, Sprite decoy, Sprite blocker, Sprite ground, Sprite frame)
        {
            background = backdrop; hero = mascot; snakeHead = head; snakeBody = body;
            snakeCorner = corner; snakeTail = tail; letterCorrect = correct; letterDecoy = decoy;
            obstacle = blocker; floor = ground; panel = frame;
        }

        public void ConfigureGeometry(Rect bodyUV, Vector2 headNeckPoint, Vector2 headSpriteScale,
            Vector2 tailNeckPoint, Vector2 tailSpriteScale)
        {
            bodyTextureRect = bodyUV;
            headNeck = headNeckPoint;
            headScale = headSpriteScale;
            tailNeck = tailNeckPoint;
            tailScale = tailSpriteScale;
        }
    }
}
