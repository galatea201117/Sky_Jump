using UnityEngine;

namespace CloudClimb
{
    public sealed class Backdrop
    {
        readonly SpriteRenderer day;
        readonly SpriteRenderer night;
        readonly SpriteRenderer oldDay;
        readonly SpriteRenderer oldNight;
        readonly Sprite[] dayArt;
        readonly Sprite[] nightArt;

        int band = -1;
        float fade = 1f;

        public Backdrop(Transform cam)
        {
            dayArt = new[]
            {
                Resources.Load<Sprite>("PostDay"), Resources.Load<Sprite>("MillsDay"), Resources.Load<Sprite>("BeaconDay"),
            };
            nightArt = new[]
            {
                Resources.Load<Sprite>("PostNight"), Resources.Load<Sprite>("MillsNight"), Resources.Load<Sprite>("BeaconNight"),
            };

            day = Make(cam, "Sky day", -30);
            night = Make(cam, "Sky night", -29);
            oldDay = Make(cam, "Sky day old", -28);
            oldNight = Make(cam, "Sky night old", -27);
        }

        static SpriteRenderer Make(Transform cam, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(0f, 0f, 20f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        public void Apply(int newBand, float nightAmount, float dt)
        {
            if (newBand != band)
            {
                StartBand(newBand);
            }

            night.color = new Color(1f, 1f, 1f, nightAmount);
            Fit();

            if (fade < 1f)
            {
                fade = Mathf.MoveTowards(fade, 1f, dt / .8f);
                float left = 1f - fade;
                left = left * left * (3f - 2f * left);
                oldDay.color = new Color(1f, 1f, 1f, left * (1f - nightAmount));
                oldNight.color = new Color(1f, 1f, 1f, nightAmount * left);
                if (fade >= 1f)
                {
                    oldDay.enabled = false;
                    oldNight.enabled = false;
                }
            }
        }

        void StartBand(int index)
        {
            if (band >= 0 && day.enabled)
            {
                oldDay.sprite = day.sprite;
                oldNight.sprite = night.sprite;
                oldDay.transform.localScale = day.transform.localScale;
                oldNight.transform.localScale = night.transform.localScale;
                oldDay.color = Color.white;
                oldNight.color = new Color(1f, 1f, 1f, 1f);
                oldDay.enabled = true;
                oldNight.enabled = true;
                fade = 0f;
            }

            band = index;
            day.sprite = dayArt[index];
            night.sprite = nightArt[index];
            day.enabled = true;
            night.enabled = true;
            Fit();
        }

        void Fit()
        {
            var cam = Camera.main;
            if (cam == null || day.sprite == null)
            {
                return;
            }

            float height = cam.orthographicSize * 2f;
            float width = height * cam.aspect;
            var size = day.sprite.bounds.size;
            float zoom = Mathf.Max(width / size.x, height / size.y);
            day.transform.localScale = Vector3.one * zoom;
            night.transform.localScale = Vector3.one * zoom;
        }
    }
}
