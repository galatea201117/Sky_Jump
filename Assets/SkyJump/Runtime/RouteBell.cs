using UnityEngine;

namespace SkyJump
{
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class RouteBell : MonoBehaviour
    {
        public District station;

        SpriteRenderer view;
        CircleCollider2D sensor;

        void Awake()
        {
            view = GetComponent<SpriteRenderer>();
            sensor = GetComponent<CircleCollider2D>();
        }

        public void ResetBell(Sprite unlit)
        {
            view.sprite = unlit;
            sensor.enabled = true;
        }

        void Update()
        {
            var game = GameManager.Instance;
            if (game.State == GameState.Playing)
            {
                transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(game.Elapsed * 3.2f + (int)station) * 8f);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<PlayerJumper>(out _))
            {
                return;
            }

            var game = GameManager.Instance;
            if (!game.RingBell(station, transform.position))
            {
                return;
            }

            // 本局只响一次；坠落复活不会重新启用铃站触发器。
            view.sprite = game.route.litBell;
            sensor.enabled = false;
        }
    }
}
