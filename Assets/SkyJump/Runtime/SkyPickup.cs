using UnityEngine;

namespace SkyJump
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class SkyPickup : MonoBehaviour
    {
        public bool isGoal;

        SpriteRenderer view;
        float phase;

        void Awake()
        {
            view = GetComponentInChildren<SpriteRenderer>();
            phase = transform.position.y * .73f;
        }

        public void ResetPickup()
        {
            gameObject.SetActive(true);
            view.sprite = isGoal ? GameManager.Instance.dove : GameManager.Instance.feather;
            view.transform.localPosition = Vector3.zero;
        }

        void Update()
        {
            var game = GameManager.Instance;
            if (game.State != GameState.Playing)
            {
                return;
            }

            // 只让子对象的贴图上下浮动，不移动拾取触发器。
            float t = game.Elapsed;
            view.transform.localPosition = Vector3.up * (Mathf.Sin(t * 3f + phase) * .09f);
            view.sprite = isGoal
                ? (Mathf.Repeat(t, .5f) < .25f ? game.dove : game.doveFlap)
                : (game.IsNight ? game.glowFeather : game.feather);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var game = GameManager.Instance;
            if (game.State != GameState.Playing || !other.TryGetComponent<PlayerJumper>(out _))
            {
                return;
            }

            // 鸽子是终点；羽毛拾取后隐藏，开新局才会重新出现。
            if (isGoal)
            {
                game.MeetDove();
            }
            else
            {
                game.route.Burst(transform.position, new Color(1, .9f, .68f), 6);
                game.CollectFeather();
                gameObject.SetActive(false);
            }
        }
    }
}
