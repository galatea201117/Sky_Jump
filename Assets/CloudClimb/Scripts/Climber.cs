using UnityEngine;

namespace CloudClimb
{
    public sealed class Climber : MonoBehaviour
    {
        ClimbGame game;
        Rigidbody2D body;
        SpriteRenderer view;
        SpriteRenderer skin;
        Transform skinRoot;
        Sprite idle;
        Sprite jump;
        Sprite fall;
        float squash;
        float squashVelocity;
        float invulnerableUntil;
        float halfHeight = .56f;
        const float Speed = 7.6f;

        public Vector2 LastSafe { get; set; } = new Vector2(0f, 1.4f);
        public float Y => transform.position.y;

        public void Init(ClimbGame owner)
        {
            game = owner;
            body = GetComponent<Rigidbody2D>();
            view = GetComponent<SpriteRenderer>();
            idle = Resources.Load<Sprite>("FoxIdle");
            jump = Resources.Load<Sprite>("FoxJump");
            fall = Resources.Load<Sprite>("FoxFall");

            // 贴图放到子物体上，根节点只负责物理，方便做挤压和闪烁。
            var rig = new GameObject("Skin");
            skinRoot = rig.transform;
            skinRoot.SetParent(transform, false);
            skin = rig.AddComponent<SpriteRenderer>();
            skin.sprite = idle;
            skin.sortingLayerID = view.sortingLayerID;
            skin.sortingOrder = view.sortingOrder;
            skin.sharedMaterial = view.sharedMaterial;
            halfHeight = idle ? idle.bounds.extents.y : .56f;
            view.enabled = false;
        }

        public void SetCharacter(bool girl)
        {
            string prefix = girl ? "Girl" : "Fox";
            idle = Resources.Load<Sprite>(prefix + "Idle");
            jump = Resources.Load<Sprite>(prefix + "Jump");
            fall = Resources.Load<Sprite>(prefix + "Fall");
            if (skin != null)
            {
                skin.sprite = idle;
            }
        }

        public void Hide()
        {
            body.simulated = false;
            skin.enabled = false;
        }

        public void Respawn(Vector2 point)
        {
            transform.position = new Vector3(point.x, point.y, 0f);
            body.position = point;
            body.velocity = Vector2.zero;
            body.simulated = true;
            skin.enabled = true;
            skin.color = Color.white;
            skinRoot.localScale = Vector3.one;
            skinRoot.localPosition = Vector3.zero;
            invulnerableUntil = Time.time + .9f;
            squash = 0f;
            squashVelocity = 0f;
        }

        void FixedUpdate()
        {
            if (game.State != Phase.Playing)
            {
                return;
            }

            float input = game.Demo ? game.AutoSteer(transform.position) : Input.GetAxisRaw("Horizontal");
            body.velocity = new Vector2(input * Speed, body.velocity.y);

            // 涂鸦跳跃式穿屏：完全滑出一侧后，从另一侧进入。边界跟可见宽度一致，
            // 配合云朵铺满全屏，穿屏才会落到对侧边缘的云上。
            float edge = game.PlayHalf + 0.35f;
            float x = transform.position.x;
            if (x > edge || x < -edge)
            {
                x = Mathf.Repeat(x + edge, edge * 2f) - edge;
                transform.position = new Vector3(x, transform.position.y, 0f);
                body.position = new Vector2(x, body.position.y);
            }
        }

        void Update()
        {
            if (game.State != Phase.Playing)
            {
                return;
            }

            float vy = body.velocity.y;
            skin.sprite = Mathf.Abs(vy) < .5f ? idle : vy > 0f ? jump : fall;

            float input = Input.GetAxisRaw("Horizontal");
            if (input < -.1f)
            {
                skin.flipX = true;
            }
            else if (input > .1f)
            {
                skin.flipX = false;
            }

            float dt = Mathf.Min(Time.deltaTime, .033f);
            squashVelocity += (-340f * squash - 13f * squashVelocity) * dt;
            squash = Mathf.Clamp(squash + squashVelocity * dt, -.22f, .3f);

            float scaleY = 1f - squash;
            skinRoot.localScale = new Vector3(1f + squash * .5f, scaleY, 1f);
            skinRoot.localPosition = new Vector3(0f, -(1f - scaleY) * halfHeight, 0f);

            skin.color = Time.time < invulnerableUntil && Mathf.Repeat(Time.time * 14f, 1f) < .5f
                ? new Color(1f, 1f, 1f, .45f)
                : Color.white;

            if (transform.position.y < game.Cam.transform.position.y - 6.2f)
            {
                game.LoseLife();
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (game.State != Phase.Playing)
            {
                return;
            }

            var cloud = other.GetComponent<Cloud>();
            if (cloud == null || cloud.Broken)
            {
                return;
            }

            if (body.velocity.y > .2f || transform.position.y < cloud.Y + .1f)
            {
                return;
            }

            float bounce = ClimbGame.BounceSpeed * cloud.Multiplier;
            body.velocity = new Vector2(body.velocity.x, bounce);
            squash = -.18f;
            squashVelocity = 0f;
            cloud.Bounce(transform.position);
            game.OnBounce(cloud);
        }
    }
}
