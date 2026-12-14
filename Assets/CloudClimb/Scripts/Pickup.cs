using UnityEngine;

namespace CloudClimb
{
    public sealed class Pickup : MonoBehaviour
    {
        ClimbGame game;
        SpriteRenderer view;
        Sprite day;
        Sprite night;
        Vector2 anchor;
        float phase;
        bool nightState;

        public void Init(ClimbGame owner)
        {
            game = owner;
            anchor = transform.position;
            phase = Random.value * 6f;
            day = Resources.Load<Sprite>("Feather");
            night = Resources.Load<Sprite>("GlowFeather");
            view = gameObject.AddComponent<SpriteRenderer>();
            view.sprite = day;
            view.sortingOrder = 6;

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = .45f;
        }

        void Update()
        {
            float t = Time.time + phase;
            transform.position = new Vector3(anchor.x, anchor.y + Mathf.Sin(t * 2.2f) * .12f, 0f);

            bool nowNight = game.IsNight;
            if (nowNight != nightState)
            {
                nightState = nowNight;
                view.sprite = nowNight ? night : day;
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<Climber>() != null)
            {
                game.OnFeather(this);
            }
        }
    }

    public sealed class Spark : MonoBehaviour
    {
        SpriteRenderer view;
        Vector2 velocity;
        float life = .45f;

        public static void Burst(Vector3 at, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Spark");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Resources.Load<Sprite>("Glimmer");
                sr.color = color;
                sr.sortingOrder = 8;
                go.transform.position = at;
                var spark = go.AddComponent<Spark>();
                spark.view = sr;
                float angle = Mathf.PI * 2f * i / count + Random.value * .6f;
                spark.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.4f;
            }
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity.y -= 9f * Time.deltaTime;
            var c = view.color;
            c.a = Mathf.Clamp01(life / .45f);
            view.color = c;
        }
    }
}
