using UnityEngine;

namespace CloudClimb
{
    // 飞鸟障碍：高空出现，左右来回飞。从正上方踩中可击败得分，撞到侧面/下方扣一颗心。
    public sealed class Dove : MonoBehaviour
    {
        ClimbGame game;
        SpriteRenderer view;
        Sprite fold;
        Sprite flap;
        BoxCollider2D box;
        float baseY;
        float range;
        float speed;
        float phase;
        float flapT;
        bool dead;

        public float Y => transform.position.y;

        public void Init(ClimbGame owner, float y, float half)
        {
            game = owner;
            baseY = y;
            range = half * 0.7f;
            speed = 1.5f;
            phase = Random.value * 6f;

            fold = Resources.Load<Sprite>("Dove");
            flap = Resources.Load<Sprite>("DoveFlap");
            view = gameObject.AddComponent<SpriteRenderer>();
            view.sprite = fold;
            view.sortingOrder = 5;

            box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(.7f, .55f);

            transform.position = new Vector3(0f, y, 0f);
        }

        void Update()
        {
            if (dead)
            {
                return;
            }

            flapT += Time.deltaTime;
            view.sprite = Mathf.Repeat(flapT, .32f) < .16f ? fold : flap;

            float angle = Time.time * speed + phase;
            float x = Mathf.Sin(angle) * range;
            float y = baseY + Mathf.Cos(angle * .5f) * .2f;
            transform.position = new Vector3(x, y, 0f);
            view.flipX = Mathf.Cos(angle) < 0f;
        }

        public void Defeat()
        {
            if (dead)
            {
                return;
            }

            dead = true;
            if (box != null)
            {
                box.enabled = false;
            }

            view.enabled = false;
            Spark.Burst(transform.position, Color.white, 9);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (dead || game.State != Phase.Playing)
            {
                return;
            }

            var climber = other.GetComponent<Climber>();
            if (climber == null)
            {
                return;
            }

            var rb = climber.GetComponent<Rigidbody2D>();
            bool stomp = rb != null && rb.velocity.y < 0f && climber.transform.position.y > transform.position.y + .2f;
            if (stomp)
            {
                if (rb != null)
                {
                    rb.velocity = new Vector2(rb.velocity.x, ClimbGame.BounceSpeed);
                }
                game.OnDoveHit(this, true);
            }
            else
            {
                game.OnDoveHit(this, false);
                game.LoseLife();
            }
        }
    }
}
