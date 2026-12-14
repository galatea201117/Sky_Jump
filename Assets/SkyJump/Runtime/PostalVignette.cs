using UnityEngine;

namespace SkyJump
{
    // 地标装饰只切换贴图，不参与碰撞；使用游戏计时，读手记时画面也会定格。
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PostalVignette : MonoBehaviour
    {
        public Sprite still;
        public Sprite motion;

        SpriteRenderer view;

        void Awake()
        {
            view = GetComponent<SpriteRenderer>();
        }

        void LateUpdate()
        {
            var game = GameManager.Instance;
            if (game != null)
            {
                view.sprite = Mathf.Repeat(game.Elapsed, 1.5f) < .9f ? still : motion;
            }
        }
    }
}
