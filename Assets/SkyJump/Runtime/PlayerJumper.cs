using UnityEngine;

namespace SkyJump
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(SpriteRenderer))]
    public sealed class PlayerJumper : MonoBehaviour
    {
        const float WalkFramesPerUnit = 1.7f;

        [SerializeField] float moveSpeed = 6.2f;
        [SerializeField] float jumpSpeed = 10.5f;
        [SerializeField] float halfLane = 4.5f;

        readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        Rigidbody2D body;
        SpriteRenderer view;
        SpriteRenderer skin;
        Transform skinRoot;
        CharacterFrames frames;
        CloudPlatform ground;
        CloudPlatform leaving;
        Vector2 heldVelocity;
        float input;
        float walkPhase;
        float walkSpeed;
        float walkTime;
        float squash;
        float squashVelocity;
        float skinHalfHeight;
        bool jumpRequested;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            view = GetComponent<SpriteRenderer>();

            // 贴图挂到子物体上，根节点只负责物理，这样才可以自由做挤压、倾斜和上下起伏。
            var rig = new GameObject("Skin");
            skinRoot = rig.transform;
            skinRoot.SetParent(transform, false);
            skin = rig.AddComponent<SpriteRenderer>();
            skin.sprite = view.sprite;
            skin.sortingLayerID = view.sortingLayerID;
            skin.sortingOrder = view.sortingOrder;
            skin.sharedMaterial = view.sharedMaterial;
            skinHalfHeight = view.sprite ? view.sprite.bounds.extents.y : .5f;
            view.enabled = false;
        }

        public void Place(Vector2 point, CharacterFrames skin, bool playing)
        {
            Stop();
            transform.position = point;
            body.position = point;
            view.flipX = false;
            ShowIdle(skin);
            body.simulated = playing;
        }

        public void ShowIdle(CharacterFrames skin)
        {
            frames = skin;
            view.sprite = frames.idle;
        }

        public void Stop()
        {
            body.simulated = false;
            body.velocity = Vector2.zero;
            ground = null;
            leaving = null;
            input = walkSpeed = walkPhase = walkTime = 0;
            squash = squashVelocity = 0f;
            jumpRequested = false;
        }

        // 暂停保留速度，以便恢复时接着跳；待处理的跳跃输入则丢弃。
        public void Hold()
        {
            heldVelocity = body.velocity;
            body.simulated = false;
            input = walkSpeed = 0;
            jumpRequested = false;
        }

        public void Release()
        {
            body.simulated = true;
            body.velocity = heldVelocity;
        }

        public void Steer(float direction) => input = Mathf.Clamp(direction, -1f, 1f);

        public void RequestJump()
        {
            if (body.simulated)
            {
                jumpRequested = true;
            }
        }

        void Update()
        {
            if (body.simulated)
            {
                UpdateFrames();
            }

            AnimateSkin(body.simulated ? Time.deltaTime : 0f);
        }

        void UpdateFrames()
        {
            if (input != 0)
            {
                view.flipX = input < 0;
            }

            float vy = body.velocity.y;
            if (ground && walkSpeed > .05f && frames.walk != null && frames.walk.Length > 0)
            {
                view.sprite = frames.walk[(int)walkPhase];
                walkPhase = Mathf.Repeat(
                    walkPhase + WalkFramesPerUnit * walkSpeed * Time.deltaTime, frames.walk.Length);
            }
            else
            {
                walkPhase = 0f;
                view.sprite = Mathf.Abs(vy) < .8f ? frames.idle : vy > 0 ? frames.jump : frames.fall;
            }
        }

        // 两帧的步行图太容易显得僵：叠加起伏、侧倾、挤压缩放和待机呼吸来补足节奏。
        void AnimateSkin(float dt)
        {
            skin.sprite = view.sprite;
            skin.flipX = view.flipX;
            skin.color = view.color;

            bool walking = ground != null && walkSpeed > .05f;
            if (walking && dt > 0f)
            {
                walkTime += dt * walkSpeed;
            }

            if (Mathf.Abs(squash) > .0005f || Mathf.Abs(squashVelocity) > .004f)
            {
                float step = Mathf.Min(dt, .033f);
                squashVelocity += (-320f * squash - 12f * squashVelocity) * step;
                squash = Mathf.Clamp(squash + squashVelocity * step, -.2f, .28f);
            }
            else
            {
                squash = squashVelocity = 0f;
            }

            float bob = walking ? Mathf.Abs(Mathf.Sin(walkTime * 2.4f)) * .035f : 0f;
            float tilt;
            if (walking)
            {
                tilt = -input * 3.5f + Mathf.Sin(walkTime * 2.4f) * 1.5f;
            }
            else if (ground == null && body.simulated)
            {
                tilt = -Mathf.Clamp(body.velocity.y * 1.1f, -8f, 8f);
            }
            else
            {
                tilt = 0f;
            }

            float breathe = ground != null && !walking ? Mathf.Sin(Time.time * 2.2f) * .012f : 0f;
            float scaleY = 1f - squash + breathe;

            // 缩放以脚底为锚点，压扁时是往地里压，而不是整只浮起来。
            float anchor = -(1f - scaleY) * skinHalfHeight;

            skinRoot.localPosition = new Vector3(0f, bob + anchor, 0f);
            skinRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);
            skinRoot.localScale = new Vector3(1f + squash * .55f, scaleY, 1f);
        }

        void FixedUpdate()
        {
            if (!body.simulated)
            {
                return;
            }

            var game = GameManager.Instance;
            if (body.position.y + .5f < game.sky.Bottom)
            {
                game.LoseLife();
                return;
            }

            var support = FindGround();
            if (support && support != ground)
            {
                game.Land(support);
                squash = Mathf.Max(squash, .17f);
                squashVelocity = 0f;
            }

            // 离开云的那一帧：把刚才蹬过的位置向上顶起，形成回弹。
            if (leaving != null)
            {
                if (support == null)
                {
                    leaving.Kick(transform.position, -.1f);
                    leaving = null;
                }
                else if (support != leaving)
                {
                    leaving = null;
                }
            }

            ground = support;

            // 站在移动云上时叠加平台位移，但最终位置仍受左右边界限制。
            float dt = Time.fixedDeltaTime;
            float drift = ground ? ground.HorizontalStep(game.Elapsed) : 0f;
            float x = Mathf.Clamp(body.position.x + input * moveSpeed * dt + drift, -halfLane, halfLane);
            float step = x - body.position.x;

            // 步行动画只跟随角色实际走出的位移，不计平台带动或顶住边界的输入。
            walkSpeed = ground && input != 0f ? Mathf.Max(0f, (step - drift) * Mathf.Sign(input) / dt) : 0f;
            float vy = body.velocity.y;
            if (jumpRequested && ground)
            {
                vy = jumpSpeed * ground.JumpMultiplier;
                walkSpeed = 0f;
                game.PlayJumpSound();
                ground.Impact(transform.position, .12f);
                leaving = ground;
                squash = Mathf.Min(squash, -.12f);
                squashVelocity = -.4f;
            }

            // 每个请求只在下一个物理步检查一次；空中按下不会留到落地后触发。
            jumpRequested = false;
            body.velocity = new Vector2(step / dt, vy);
        }

        CloudPlatform FindGround()
        {
            // 上升时不判定落地；只接受接触法线朝上、且碰撞体仍启用的云。
            if (body.velocity.y > .1f)
            {
                return null;
            }

            int count = body.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                var contact = contacts[i];
                if (contact.normal.y >= .65f && contact.collider.enabled &&
                    contact.collider.TryGetComponent<CloudPlatform>(out var cloud))
                {
                    return cloud;
                }
            }

            return null;
        }
    }
}
