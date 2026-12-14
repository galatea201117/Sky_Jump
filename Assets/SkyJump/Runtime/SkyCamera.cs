using UnityEngine;

namespace SkyJump
{
    [RequireComponent(typeof(Camera))]
    public sealed class SkyCamera : MonoBehaviour
    {
        public SpriteRenderer day;
        public SpriteRenderer night;

        Camera lens;

        // 换章时旧背景留在这一对临时图层上淡出，新背景已经在下面就位。
        SpriteRenderer oldDay;
        SpriteRenderer oldNight;
        float backdropFade = 1f;

        public float Bottom => transform.position.y - lens.orthographicSize;

        // 1 表示没有过渡，小于 1 表示旧背景还在淡出；测试用。
        public float BackdropFade => backdropFade;

        public void Initialize()
        {
            lens = GetComponent<Camera>();
            oldDay = CloneBackdrop(day, "Backdrop (fading day)", night.sortingOrder + 1);
            oldNight = CloneBackdrop(night, "Backdrop (fading night)", night.sortingOrder + 2);
            Fit();
        }

        static SpriteRenderer CloneBackdrop(SpriteRenderer source, string name, int order)
        {
            var copy = new GameObject(name).AddComponent<SpriteRenderer>();
            copy.transform.SetParent(source.transform.parent, false);
            copy.transform.localPosition = source.transform.localPosition;
            copy.transform.localScale = source.transform.localScale;
            copy.sprite = source.sprite;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = order;
            copy.sharedMaterial = source.sharedMaterial;
            copy.color = new Color(1, 1, 1, 0);
            copy.enabled = false;
            return copy;
        }

        public void Recenter(float playerY)
        {
            transform.position = new Vector3(0, playerY + 2.35f, -10);
            SetSky();
        }

        void Fit()
        {
            // 窄画面也要容纳整条航道，背景则按覆盖视口所需的较大比例缩放。
            lens.orthographicSize = Mathf.Max(5.25f, 5.15f / lens.aspect);
            if (day == null || day.sprite == null)
            {
                return;
            }

            var size = day.sprite.bounds.size;
            float zoom = Mathf.Max(lens.orthographicSize * 2 * lens.aspect / size.x, lens.orthographicSize * 2 / size.y);
            day.transform.localScale = night.transform.localScale = Vector3.one * (zoom * 1.08f);
        }

        void SetSky()
        {
            var game = GameManager.Instance;
            int region = (int)game.route.Current;
            if (day.sprite != game.route.daylight[region])
            {
                // 旧图交给临时图层，新的直接换上，再用 0.55 秒把旧图淡掉。
                oldDay.sprite = day.sprite;
                oldNight.sprite = night.sprite;
                oldDay.transform.localScale = day.transform.localScale;
                oldNight.transform.localScale = night.transform.localScale;
                oldDay.enabled = oldNight.enabled = true;
                backdropFade = 0f;

                day.sprite = game.route.daylight[region];
                night.sprite = game.route.starlight[region];
                Fit();
            }

            // 入夜后的两秒内，逐步把夜景叠到白昼背景上。
            float dusk = Mathf.Clamp01((game.Elapsed - GameManager.Nightfall) / 2f);
            night.color = new Color(1, 1, 1, dusk);

            if (backdropFade < 1f)
            {
                backdropFade = Mathf.MoveTowards(backdropFade, 1f, Time.deltaTime / .55f);
                float left = 1f - backdropFade;
                left = left * left * (3f - 2f * left);
                oldDay.color = new Color(1, 1, 1, left * (1f - dusk));
                oldNight.color = new Color(1, 1, 1, dusk * left);
                if (backdropFade >= 1f)
                {
                    oldDay.enabled = oldNight.enabled = false;
                }
            }

            float drift = Mathf.Clamp(transform.position.y * .012f, 0, .3f);
            var offset = new Vector3(0, -drift, 14);
            day.transform.localPosition = night.transform.localPosition = offset;
            oldDay.transform.localPosition = oldNight.transform.localPosition = offset;
        }

        void LateUpdate()
        {
            var game = GameManager.Instance;
            if (lens == null || game == null)
            {
                return;
            }

            SetSky();
            Fit();
            if (game.State == GameState.Playing)
            {
                // 镜头只追随上升，坠落越过下边缘时由角色扣命，复活时再重定位。
                float y = Mathf.Max(transform.position.y, game.player.transform.position.y + 1.1f);
                transform.position = new Vector3(0, y, -10);
            }

            SetSky();
        }
    }
}
