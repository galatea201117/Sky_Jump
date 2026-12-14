using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CloudClimb
{
    public enum Phase { Menu, Playing, Paused, Over }

    public sealed class ClimbGame : MonoBehaviour
    {
        public const float BounceSpeed = 13.4f;
        public const float Gravity = 26f;
        public const float HalfWidth = 4.3f;
        public const float MaxReach = 3.2f;
        public const int StartLives = 3;

        // 可见半宽（随窗口宽高比变化）；云心边界再内缩一片云半宽，让云铺满屏幕又不半截出画。
        public float PlayHalf => Cam != null ? Cam.orthographicSize * Cam.aspect : HalfWidth;
        float CloudBound => PlayHalf - 0.8f;

        public static ClimbGame Instance { get; private set; }

        public Phase State { get; private set; } = Phase.Menu;
        public int Lives { get; private set; } = StartLives;
        public int Score { get; private set; }
        public int Feathers { get; private set; }
        public float Height { get; private set; }
        public float NightAmount => nightAmount;
        public bool IsNight => nightAmount > .5f;
        public Camera Cam { get; private set; }
        public Climber Player { get; private set; }
        public ClimbUI Ui { get; private set; }
        public int Best => PlayerPrefs.GetInt("cloudclimb.best", 0);
        public bool Demo { get; private set; }
        public bool IsGirl { get; private set; }

        readonly List<Cloud> clouds = new List<Cloud>();
        readonly List<Pickup> pickups = new List<Pickup>();
        readonly List<Dove> doves = new List<Dove>();
        Transform cloudsRoot;
        Transform pickupsRoot;
        Transform dovesRoot;
        Backdrop backdrop;
        AudioSource sfx;
        AudioSource music;
        AudioClip bounceClip;
        AudioClip collectClip;
        AudioClip hurtClip;
        AudioClip doveClip;
        System.Random rng = new System.Random(20261202);
        float rowY;
        readonly List<float> lastRowXs = new List<float>();
        float featherScore;
        float runStart;
        float nightAmount;
        float camTargetY;
        string shotPath;
        float shotTime;
        bool shotDone;
        bool shotMenu;
        float pauseTestAt = -1f;

        void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ParseArgs();
            BuildWorld();
            Ui = gameObject.AddComponent<ClimbUI>();
            Ui.Build(this);
            Ui.Show(Phase.Menu);

            if (SkyJump.V2Session.AutoStart && !SkyJump.V2Session.StoryMode)
            {
                SkyJump.V2Session.AutoStart = false;
                SetCharacter(SkyJump.V2Session.IsGirl);
                StartRun();
            }
        }

        void ParseArgs()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-shotmenu" && i + 1 < args.Length)
                {
                    shotPath = args[i + 1];
                    shotMenu = true;
                }
                else if (args[i] == "-pausetest")
                {
                    pauseTestAt = 1.6f;
                    Debug.Log("PAUSETEST armed");
                }
                else if (args[i] == "-shot" && i + 1 < args.Length)
                {
                    shotPath = args[i + 1];
                    Demo = true;
                }
            }

            if (shotPath != null)
            {
                Screen.SetResolution(1280, 720, false);
            }
        }

        void BuildWorld()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Cam = camGo.AddComponent<Camera>();
            Cam.orthographic = true;
            Cam.orthographicSize = 5.8f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(.83f, .92f, .96f);
            Cam.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            backdrop = new Backdrop(Cam.transform);

            cloudsRoot = new GameObject("Clouds").transform;
            pickupsRoot = new GameObject("Pickups").transform;
            dovesRoot = new GameObject("Doves").transform;

            var fox = new GameObject("Fox");
            var view = fox.AddComponent<SpriteRenderer>();
            view.sprite = Resources.Load<Sprite>("FoxIdle");
            view.sortingOrder = 10;
            var body = fox.AddComponent<Rigidbody2D>();
            body.gravityScale = Gravity / 9.81f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = fox.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(.6f, .95f);
            Player = fox.AddComponent<Climber>();
            Player.Init(this);

            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = .28f;
            bounceClip = Resources.Load<AudioClip>("Bounce");
            collectClip = Resources.Load<AudioClip>("Collect");
            hurtClip = Resources.Load<AudioClip>("LoseHeart");
            doveClip = Resources.Load<AudioClip>("MeetDove");
            music.clip = Resources.Load<AudioClip>("PostTheme");
        }

        public void SetCharacter(bool girl)
        {
            IsGirl = girl;
            if (Player != null)
            {
                Player.SetCharacter(girl);
            }
        }

        public void StartRun()
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                if (clouds[i])
                {
                    Destroy(clouds[i].gameObject);
                }
            }

            clouds.Clear();
            for (int i = 0; i < pickups.Count; i++)
            {
                if (pickups[i])
                {
                    Destroy(pickups[i].gameObject);
                }
            }

            pickups.Clear();
            for (int i = 0; i < doves.Count; i++)
            {
                if (doves[i])
                {
                    Destroy(doves[i].gameObject);
                }
            }

            doves.Clear();

            Lives = StartLives;
            Score = 0;
            Feathers = 0;
            featherScore = 0f;
            Height = 0f;
            nightAmount = 0f;
            runStart = Time.time;

            camTargetY = 1.4f;
            Cam.transform.position = new Vector3(0f, camTargetY, -10f);
            SpawnCloud(0f, -1.4f, CloudKind.Normal, 0f);
            lastRowXs.Clear();
            lastRowXs.Add(0f);
            rowY = .6f;
            Player.SetCharacter(IsGirl);
            Player.Respawn(new Vector2(0f, 1.4f));

            for (int i = 0; i < 8; i++)
            {
                SpawnRow();
            }

            Time.timeScale = 1f;
            State = Phase.Playing;
            music.Play();
            Ui.Show(Phase.Playing);
        }

        public void ToMenu()
        {
            Time.timeScale = 1f;
            State = Phase.Menu;
            music.Stop();
            Player.Hide();
            Ui.Show(Phase.Menu);
        }

        public void GameOver()
        {
            Time.timeScale = 1f;
            State = Phase.Over;
            music.Stop();
            SaveBest();
            Ui.Show(Phase.Over);
        }

        public void Pause()
        {
            if (State != Phase.Playing)
            {
                return;
            }

            Debug.Log("PAUSE called");
            State = Phase.Paused;
            Time.timeScale = 0f;
            Ui.Show(Phase.Paused);
        }

        public void ReturnToShell()
        {
            SkyJump.V2Session.StartStage = 1;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Shell");
        }

        public void Resume()
        {
            if (State != Phase.Paused)
            {
                return;
            }

            State = Phase.Playing;
            Time.timeScale = 1f;
            Ui.Show(Phase.Playing);
        }

        void SaveBest()
        {
            if (Score > Best)
            {
                PlayerPrefs.SetInt("cloudclimb.best", Score);
                PlayerPrefs.Save();
            }
        }

        public void OnBounce(Cloud cloud)
        {
            sfx.PlayOneShot(bounceClip, .45f);
            if (Player)
            {
                Player.LastSafe = new Vector2(cloud.transform.position.x, cloud.Y + 1.3f);
            }

            // 相机只在落到更高的云时上移一格，死亡线跟着这一格走。
            camTargetY = Mathf.Max(camTargetY, cloud.Y + 2.8f);
        }

        public void OnFeather(Pickup pickup)
        {
            Feathers++;
            int value = IsNight ? 20 : 10;
            featherScore += value;
            Score = Mathf.FloorToInt(Height) * 10 + Mathf.FloorToInt(featherScore);
            sfx.PlayOneShot(collectClip, .6f);
            Spark.Burst(pickup.transform.position, IsNight ? new Color(1f, .86f, .5f) : Color.white, 6);
            pickups.Remove(pickup);
            Destroy(pickup.gameObject);
        }

        public void OnDoveHit(Dove dove, bool stomp)
        {
            dove.Defeat();
            doves.Remove(dove);
            Destroy(dove.gameObject);
            if (stomp)
            {
                sfx.PlayOneShot(doveClip, .6f);
            }
        }

        public void LoseLife()
        {
            if (State != Phase.Playing)
            {
                return;
            }

            Lives--;
            sfx.PlayOneShot(hurtClip, .8f);
            if (Lives <= 0)
            {
                Player.Hide();
                GameOver();
                return;
            }

            Player.Respawn(Player.LastSafe);
            Ui.FlashDamage();
        }

        void Update()
        {
            if (pauseTestAt > 0f)
            {
                pauseTestAt -= Time.unscaledDeltaTime;
                if (pauseTestAt <= 0f && State == Phase.Playing)
                {
                    Pause();
                }
            }

            if (shotPath != null)
            {
                shotTime += Time.deltaTime;
                if (!shotMenu && shotTime > .35f && State == Phase.Menu)
                {
                    StartRun();
                }

                if (shotTime > (shotMenu ? 1.2f : 15.0f) && !shotDone)
                {
                    shotDone = true;
                    ScreenCapture.CaptureScreenshot(shotPath);
                }

                if (shotTime > (shotMenu ? 2.2f : 16.0f))
                {
                    Application.Quit();
                }
            }

            if (State != Phase.Playing)
            {
                backdrop.Apply(Band(), nightAmount, Time.deltaTime);
                if ((State == Phase.Menu || State == Phase.Over) &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R)))
                {
                    StartRun();
                }
                else if (Input.GetKeyDown(KeyCode.Escape))
                {
                    Application.Quit();
                }

                return;
            }

            if (State == Phase.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    ReturnToShell();
                }

                return;
            }

            float elapsed = Time.time - runStart;
            Height = Mathf.Max(Height, Player.Y);
            Score = Mathf.FloorToInt(Height) * 10 + Mathf.FloorToInt(featherScore);

            float target = Mathf.Repeat(elapsed, 80f) > 42f ? 1f : 0f;
            nightAmount = Mathf.MoveTowards(nightAmount, target, Time.deltaTime / 1.6f);

            UpdateSpawn();
            Cull();

            for (int i = 0; i < clouds.Count; i++)
            {
                if (clouds[i])
                {
                    clouds[i].SetNight(nightAmount);
                }
            }

            backdrop.Apply(Band(), nightAmount, Time.deltaTime);
            Ui.UpdateHud();

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Pause();
            }
        }

        int Band() => Height < 38f ? 0 : Height < 74f ? 1 : 2;

        void LateUpdate()
        {
            if (Cam == null)
            {
                return;
            }

            float y = Mathf.Lerp(Cam.transform.position.y, camTargetY, 1f - Mathf.Exp(-12f * Time.deltaTime));
            Cam.transform.position = new Vector3(0f, y, -10f);
        }

        // 演示模式：朝上方最近的云靠过去，用于截图和自动演示。
        public float AutoSteer(Vector3 position)
        {
            Cloud best = null;
            float bestGap = 6.5f;
            for (int i = 0; i < clouds.Count; i++)
            {
                var cloud = clouds[i];
                if (!cloud || cloud.Broken)
                {
                    continue;
                }

                float gap = cloud.Y - position.y;
                if (gap > .4f && gap < 6.5f)
                {
                    float cost = gap * .8f + Mathf.Abs(cloud.transform.position.x - position.x);
                    if (cost < bestGap)
                    {
                        bestGap = cost;
                        best = cloud;
                    }
                }
            }

            if (best == null)
            {
                return 0f;
            }

            float dx = best.transform.position.x - position.x;
            return Mathf.Abs(dx) < .25f ? 0f : Mathf.Sign(dx);
        }

        void UpdateSpawn()
        {
            float top = Cam.transform.position.y + 14f;
            int guard = 0;
            while (rowY < top && guard++ < 30)
            {
                SpawnRow();
            }
        }

        public const float MaxJumpDistance = 4.6f;

        // 环形（穿屏）水平距离：左右边界连通，取绕过去更近的一侧。
        float WrapWidth => PlayHalf * 2f + .7f;

        float RingDistance(float a, float b)
        {
            float w = WrapWidth;
            float d = Mathf.Abs(a - b);
            return Mathf.Min(d, w - d);
        }

        void SpawnRow()
        {
            float t = Mathf.Clamp01(rowY / 100f);
            float gLo = Mathf.Lerp(1.8f, 2.1f, t);
            float gHi = Mathf.Lerp(2.8f, 3.0f, t);
            float gap = gLo + (float)rng.NextDouble() * (gHi - gLo);
            float bound = CloudBound;
            int want = rng.NextDouble() < .45 ? 1 : 2;

            var xs = new List<float>(3);
            int guard = 0;
            while (xs.Count < want && guard++ < 80)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * bound;
                if (FarEnough(xs, x))
                {
                    xs.Add(x);
                }
            }

            // 只给上一行“确实够不到”的平台补垫脚石，整行封顶 3 块。
            int stones = 0;
            if (lastRowXs.Count > 0)
            {
                for (int i = 0; i < lastRowXs.Count; i++)
                {
                    float from = lastRowXs[i];
                    if (NearestRing(xs, from) <= MaxJumpDistance)
                    {
                        continue;
                    }

                    if (xs.Count >= 3 && !DropUnneeded(xs))
                    {
                        break;
                    }

                    if (PlaceStone(xs, from, bound))
                    {
                        stones++;
                    }
                    else
                    {
                        MoveNearest(xs, from, bound);
                    }
                }
            }

            int randomCount = xs.Count - stones;
            for (int i = 0; i < xs.Count; i++)
            {
                CloudKind kind = i < randomCount ? RollKind(t) : CloudKind.Normal;
                if (i < randomCount && xs.Count == 1 && kind == CloudKind.Fragile)
                {
                    kind = CloudKind.Normal;
                }

                float drift = kind == CloudKind.Moving ? Mathf.Lerp(.6f, 1.4f, t) : 0f;
                SpawnCloud(xs[i], rowY, kind, drift);
            }

            if (rng.NextDouble() < .35)
            {
                SpawnPickup(xs[rng.Next(xs.Count)], rowY + 1.5f);
            }

            lastRowXs.Clear();
            for (int i = 0; i < randomCount; i++)
            {
                lastRowXs.Add(xs[i]);
            }

            rowY += gap;
        }

        bool FarEnough(List<float> xs, float x)
        {
            for (int i = 0; i < xs.Count; i++)
            {
                if (RingDistance(xs[i], x) < 2.2f)
                {
                    return false;
                }
            }

            return true;
        }

        float NearestRing(List<float> xs, float from)
        {
            float best = float.MaxValue;
            for (int i = 0; i < xs.Count; i++)
            {
                best = Mathf.Min(best, RingDistance(from, xs[i]));
            }

            return best;
        }

        float NearestX(List<float> xs, float from)
        {
            float best = float.MaxValue;
            float pick = from;
            for (int i = 0; i < xs.Count; i++)
            {
                float d = RingDistance(from, xs[i]);
                if (d < best)
                {
                    best = d;
                    pick = xs[i];
                }
            }

            return pick;
        }

        bool PlaceStone(List<float> xs, float from, float bound)
        {
            float target = NearestX(xs, from);
            float w = WrapWidth;
            float delta = Mathf.Repeat(target - from + w * .5f, w) - w * .5f;
            float dist = Mathf.Abs(delta);
            float limit = MaxJumpDistance - .3f;
            if (dist < .6f)
            {
                return false;
            }

            float lo = Mathf.Clamp01((dist - limit) / dist);
            float hi = Mathf.Clamp01(limit / dist);
            if (lo > hi)
            {
                lo = .35f;
                hi = .65f;
            }

            for (int i = 0; i < 64; i++)
            {
                float k = Mathf.Lerp(lo, hi, (float)rng.NextDouble());
                float q = Mathf.Repeat(from + delta * k + w * .5f, w) - w * .5f;
                q = Mathf.Clamp(q, -bound, bound);

                if (!FarEnough(xs, q))
                {
                    continue;
                }

                if (RingDistance(from, q) > limit || RingDistance(q, target) > limit)
                {
                    continue;
                }

                xs.Add(q);
                return true;
            }

            return false;
        }

        void MoveNearest(List<float> xs, float from, float bound)
        {
            if (xs.Count == 0)
            {
                return;
            }

            float target = NearestX(xs, from);
            int index = xs.IndexOf(target);
            float w = WrapWidth;
            float limit = MaxJumpDistance - .3f;
            for (int dir = -1; dir <= 1; dir += 2)
            {
                for (float d = limit; d >= limit - 1.2f; d -= .3f)
                {
                    float q = Mathf.Repeat(from + dir * d + w * .5f, w) - w * .5f;
                    q = Mathf.Clamp(q, -bound, bound);
                    if (RingDistance(from, q) > limit)
                    {
                        continue;
                    }

                    bool far = true;
                    for (int i = 0; i < xs.Count; i++)
                    {
                        if (i != index && RingDistance(xs[i], q) < 2.2f)
                        {
                            far = false;
                            break;
                        }
                    }

                    if (far)
                    {
                        xs[index] = q;
                        return;
                    }
                }
            }
        }

        bool DropUnneeded(List<float> xs)
        {
            int worst = -1;
            float farthest = -1f;
            for (int i = 0; i < xs.Count; i++)
            {
                float nearest = float.MaxValue;
                for (int j = 0; j < lastRowXs.Count; j++)
                {
                    nearest = Mathf.Min(nearest, RingDistance(xs[i], lastRowXs[j]));
                }

                if (nearest > farthest)
                {
                    farthest = nearest;
                    worst = i;
                }
            }

            if (worst < 0)
            {
                return false;
            }

            xs.RemoveAt(worst);
            return true;
        }

        CloudKind RollKind(float t)
        {
            double roll = rng.NextDouble();
            float spring = .10f;
            float fragile = .06f + .26f * t;
            float moving = .04f + .20f * t;
            if (roll < spring)
            {
                return CloudKind.Spring;
            }

            if (roll < spring + fragile)
            {
                return CloudKind.Fragile;
            }

            if (roll < spring + fragile + moving)
            {
                return CloudKind.Moving;
            }

            return CloudKind.Normal;
        }

        float Jitter(float amount) => (float)(rng.NextDouble() * 2.0 - 1.0) * amount;
        void SpawnCloud(float x, float y, CloudKind kind, float drift)
        {
            var go = new GameObject("Cloud");
            go.transform.SetParent(cloudsRoot, false);
            go.transform.position = new Vector3(Mathf.Clamp(x, -CloudBound, CloudBound), y, 0f);
            var cloud = go.AddComponent<Cloud>();
            cloud.Init(kind, drift, (float)rng.NextDouble() * 6f);
            clouds.Add(cloud);
        }

        void SpawnPickup(float x, float y)
        {
            var go = new GameObject("Feather");
            go.transform.SetParent(pickupsRoot, false);
            go.transform.position = new Vector3(Mathf.Clamp(x, -CloudBound, CloudBound), y, 0f);
            var pickup = go.AddComponent<Pickup>();
            pickup.Init(this);
            pickups.Add(pickup);
        }

        void Cull()
        {
            float bottom = Cam.transform.position.y - Cam.orthographicSize - 1f;
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var c = clouds[i];
                if (!c)
                {
                    clouds.RemoveAt(i);
                    continue;
                }

                if (c.Y < bottom)
                {
                    Destroy(c.gameObject);
                    clouds.RemoveAt(i);
                }
            }

            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var p = pickups[i];
                if (!p)
                {
                    pickups.RemoveAt(i);
                    continue;
                }

                if (p.transform.position.y < bottom)
                {
                    Destroy(p.gameObject);
                    pickups.RemoveAt(i);
                }
            }
        }
    }
}
