using UnityEngine;

namespace CloudClimb
{
    public enum CloudKind { Normal, Spring, Fragile, Moving }

    public sealed class Cloud : MonoBehaviour
    {
        public CloudKind Kind { get; private set; }
        public bool Broken { get; private set; }
        public float Y => transform.position.y;
        public float Multiplier => Kind == CloudKind.Spring ? 1.25f : 1f;

        SpriteRenderer view;
        BoxCollider2D box;
        Material material;
        Vector2 anchor;
        float drift;
        float phase;
        float breakAt = -1f;
        float dent;
        float dentVelocity;
        Color tint = Color.white;

        static readonly int DentXId = Shader.PropertyToID("_DentX");
        static readonly int DentDepthId = Shader.PropertyToID("_DentDepth");
        static readonly int SquashId = Shader.PropertyToID("_Squash");
        static readonly int HalfHeightId = Shader.PropertyToID("_HalfHeight");

        public void Init(CloudKind kind, float drift, float phase)
        {
            Kind = kind;
            this.drift = drift;
            this.phase = phase;
            anchor = transform.position;

            view = gameObject.AddComponent<SpriteRenderer>();
            view.sprite = Resources.Load<Sprite>(SpriteName(kind));
            view.sortingOrder = 2;

            box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.9f, .55f);
            box.offset = new Vector2(0f, -.05f);

            var shader = Resources.Load<Shader>("CloudSquish");
            if (shader != null)
            {
                material = new Material(shader);
                material.SetFloat(HalfHeightId, view.sprite ? view.sprite.bounds.extents.y : .35f);
                view.material = material;
            }
        }

        static string SpriteName(CloudKind kind)
        {
            if (kind == CloudKind.Spring)
            {
                return "Spring";
            }

            if (kind == CloudKind.Fragile)
            {
                return "Fragile";
            }

            if (kind == CloudKind.Moving)
            {
                return "WindCloud";
            }

            return "Cloud";
        }

        public void Bounce(Vector2 point)
        {
            float width = Mathf.Max(box.bounds.size.x, .01f);
            float local = Mathf.Clamp01((point.x - box.bounds.min.x) / width);
            if (material != null)
            {
                material.SetFloat(DentXId, local);
                material.SetFloat(DentDepthId, .14f);
            }

            dent = .16f;
            dentVelocity = 0f;
            if (Kind == CloudKind.Fragile && breakAt < 0f)
            {
                breakAt = Time.time + .42f;
            }
        }

        public void SetNight(float amount)
        {
            tint = Color.Lerp(Color.white, new Color(.62f, .68f, .88f, 1f), amount);
            view.color = tint;
        }

        void Update()
        {
            if (drift > 0f && !Broken)
            {
                float x = anchor.x + Mathf.Sin(Time.time * 1.15f + phase) * drift;
                transform.position = new Vector3(x, transform.position.y, 0f);
            }

            if (dent != 0f || dentVelocity != 0f)
            {
                float dt = Mathf.Min(Time.deltaTime, .033f);
                dentVelocity += (-320f * dent - 12f * dentVelocity) * dt;
                dent = Mathf.Clamp(dent + dentVelocity * dt, -.2f, .28f);
                if (material != null)
                {
                    material.SetFloat(DentDepthId, dent * .8f);
                    material.SetFloat(SquashId, 1f - dent * .6f);
                }
            }

            if (!Broken && breakAt > 0f && Time.time >= breakAt)
            {
                Broken = true;
                box.enabled = false;
                view.enabled = false;
                Spark.Burst(transform.position, tint, 7);
            }
        }

        void OnDestroy()
        {
            if (material != null)
            {
                Destroy(material);
            }
        }
    }
}
