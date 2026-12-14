using UnityEngine;

namespace SkyJump
{
    public enum CloudKind
    {
        Normal,
        Spring,
        Fragile
    }

    [RequireComponent(typeof(BoxCollider2D), typeof(PlatformEffector2D), typeof(SpriteRenderer))]
    public sealed class CloudPlatform : MonoBehaviour
    {
        public CloudKind kind;
        public District district;
        public bool detour;
        [Min(0)] public float drift;

        Vector2 anchor;
        Rigidbody2D mover;
        BoxCollider2D surface;
        SpriteRenderer view;
        Color tint;
        float crumbleAt = -1f;

        Material squishMaterial;
        float dentX = .5f;
        float squishValue;
        float squishVelocity;

        static readonly int DentXId = Shader.PropertyToID("_DentX");
        static readonly int DentDepthId = Shader.PropertyToID("_DentDepth");
        static readonly int SquashId = Shader.PropertyToID("_Squash");
        static readonly int HalfHeightId = Shader.PropertyToID("_HalfHeight");

        public float JumpMultiplier => kind == CloudKind.Spring ? 1.28f : 1f;

        // 供测试读取的当前形变量：正数为凹陷，负数为上拱。
        public float Squish => squishValue;
        public Vector2 SpawnPoint => new Vector2(transform.position.x, surface.bounds.max.y + .8f);

        void Awake()
        {
            surface = GetComponent<BoxCollider2D>();
            view = GetComponent<SpriteRenderer>();
            anchor = transform.position;
            mover = GetComponent<Rigidbody2D>();

            // 每朵云一份材质实例，参数各自独立。
            var shader = Resources.Load<Shader>("CloudSquish");
            if (shader != null)
            {
                squishMaterial = new Material(shader);
                squishMaterial.SetFloat(HalfHeightId, view.sprite ? view.sprite.bounds.extents.y : .375f);
                view.material = squishMaterial;
            }
        }

        Vector2 DriftPosition(float elapsed) => anchor + Vector2.right * (drift * Mathf.Sin(elapsed * 1.65f));

        // 角色和平台使用同一个目标位置，补偿这一物理步的横移量。
        internal float HorizontalStep(float elapsed) => drift > 0 ? DriftPosition(elapsed).x - mover.position.x : 0f;

        void FixedUpdate()
        {
            var game = GameManager.Instance;
            if (drift > 0 && game.State == GameState.Playing)
            {
                mover.MovePosition(DriftPosition(game.Elapsed));
            }
        }

        public void SetNight(bool night)
        {
            tint = night ? new Color(.64f, .70f, .87f) : Color.white;
            view.color = tint;
        }

        public void Restore(bool night)
        {
            crumbleAt = -1f;
            squishValue = squishVelocity = 0f;
            ApplySquish();
            if (mover)
            {
                mover.position = anchor;
            }

            surface.enabled = view.enabled = true;
            SetNight(night);
        }

        public void OnLanding()
        {
            // 第一次踩上碎云才开始倒计时；离开后踩回来也不会重置。
            if (kind == CloudKind.Fragile && crumbleAt < 0)
            {
                crumbleAt = GameManager.Instance.Elapsed + .5f;
            }
        }

        // 落地：在踩点压出一个软坑，随后由弹簧回弹。
        public void Impact(Vector2 worldPoint, float depth = .14f)
        {
            dentX = LocalX(worldPoint);
            squishValue = Mathf.Max(squishValue, depth);
            squishVelocity = 0f;
            ApplySquish();
        }

        // 起跳蹬地 / 离云：把刚才被踩的那一块向上顶起。
        public void Kick(Vector2 worldPoint, float depth = -.08f)
        {
            dentX = LocalX(worldPoint);
            squishValue = Mathf.Min(squishValue, depth);
            squishVelocity = -.6f;
            ApplySquish();
        }

        float LocalX(Vector2 worldPoint)
        {
            var b = view.bounds;
            return Mathf.Clamp01((worldPoint.x - b.min.x) / Mathf.Max(b.size.x, .0001f));
        }

        void StepSquish(float dt)
        {
            if (Mathf.Abs(squishValue) < .0005f && Mathf.Abs(squishVelocity) < .004f)
            {
                if (squishValue != 0f)
                {
                    squishValue = squishVelocity = 0f;
                    ApplySquish();
                }

                return;
            }

            // 欠阻尼弹簧：约半秒一个来回，落地先陷下去、回弹时越过后微微上拱，最后静止。
            dt = Mathf.Min(dt, .033f);
            float accel = -280f * squishValue - 11f * squishVelocity;
            squishVelocity += accel * dt;
            squishValue = Mathf.Clamp(squishValue + squishVelocity * dt, -.22f, .3f);
            ApplySquish();
        }

        void ApplySquish()
        {
            if (squishMaterial == null)
            {
                return;
            }

            squishMaterial.SetFloat(DentXId, dentX);
            squishMaterial.SetFloat(DentDepthId, squishValue * .8f);
            squishMaterial.SetFloat(SquashId, 1f - squishValue * .65f);
        }

        void OnDestroy()
        {
            if (squishMaterial)
            {
                Destroy(squishMaterial);
            }
        }

        void Update()
        {
            StepSquish(Time.deltaTime);

            if (crumbleAt < 0 || GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            // 用游戏计时而不是现实时间，暂停和读手记时不会让碎云提前消失。
            float left = crumbleAt - GameManager.Instance.Elapsed;
            if (left > 0)
            {
                view.color = Color.Lerp(tint, new Color(1f, .60f, .56f), Mathf.PingPong(left * 12, 1));
            }
            else
            {
                GameManager.Instance.route.Burst(transform.position, tint, 9);
                surface.enabled = view.enabled = false;
                crumbleAt = -1f;
            }
        }
    }
}
