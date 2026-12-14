using UnityEngine;

namespace SkyJump
{
    public sealed class PostRoute : MonoBehaviour
    {
        // Inspector 中的昼景、夜景和配乐数组都按 District 的顺序配置。
        public Sprite[] daylight;
        public Sprite[] starlight;
        public AudioClip[] themes;
        public Sprite bell;
        public Sprite litBell;
        public Sprite glimmer;

        public District Current { get; private set; }
        public int BellCount { get; private set; }
        public bool Chiming { get; private set; }
        public District Notice { get; private set; }
        public float NoticeUntil { get; private set; }
        public bool MusicOn => !music.mute;

        static readonly float[] BellPitch = { .84f, 1.06f, 1.26f };
        int bells;
        AudioSource music;
        AudioSource chime;
        RouteBell[] stations;
        GameManager game;

        struct Mote
        {
            public SpriteRenderer view;
            public Vector2 velocity;
            public float life;
        }

        readonly Mote[] motes = new Mote[42];
        int cursor;

        public void Initialize(GameManager owner)
        {
            game = owner;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.volume = .42f;
            chime = gameObject.AddComponent<AudioSource>();
            chime.playOnAwake = false;
            stations = GetComponentsInChildren<RouteBell>(true);

            var pool = new GameObject("Cloud dust").transform;
            pool.SetParent(transform, false);
            for (int i = 0; i < motes.Length; i++)
            {
                var particle = new GameObject("Spark").AddComponent<SpriteRenderer>();
                particle.transform.SetParent(pool, false);
                particle.sortingOrder = 9;
                particle.sprite = glimmer;
                particle.enabled = false;
                motes[i].view = particle;
            }
        }

        // 每个铃站对应一位，已敲响的铃不会重复计数。
        public bool Heard(District station) => (bells & (1 << (int)station)) != 0;

        public void ResetRoute()
        {
            Current = Notice = District.Post;
            bells = BellCount = 0;
            Chiming = false;
            NoticeUntil = 4;
            foreach (var station in stations)
            {
                station.ResetBell(bell);
            }

            for (int i = 0; i < motes.Length; i++)
            {
                motes[i].view.enabled = false;
                motes[i].life = 0;
            }

            chime.Stop();
            SetMusic();
        }

        public void ToggleMusic() => music.mute = !music.mute;

        internal void SetAudioPaused(bool paused)
        {
            if (paused)
            {
                music.Pause();
                chime.Pause();
            }
            else
            {
                music.UnPause();
                chime.UnPause();
            }
        }

        void SetMusic()
        {
            var clip = themes[(int)Current];
            if (music.clip == clip && music.isPlaying)
            {
                return;
            }

            music.clip = clip;
            music.Play();
        }

        public bool Arrive(District district)
        {
            // 章节进度只增不减，回到低处不会锁回手记或切回旧配乐。
            if (district <= Current)
            {
                return false;
            }

            Current = Notice = district;
            Chiming = false;
            NoticeUntil = game.Elapsed + 4f;
            SetMusic();
            return true;
        }

        public bool Ring(District station, Vector2 at)
        {
            if (game.State != GameState.Playing || Heard(station))
            {
                return false;
            }

            bells |= 1 << (int)station;
            BellCount++;
            Notice = station;
            Chiming = true;
            NoticeUntil = game.Elapsed + 4f;
            chime.pitch = BellPitch[(int)station];
            chime.PlayOneShot(game.winSound, .72f);
            Burst(at, new Color(1, .84f, .42f), 12);
            return true;
        }

        public void Burst(Vector2 at, Color color, int count)
        {
            // 循环复用固定数量的粒子，避免在落脚或拾取时反复创建对象。
            for (int i = 0; i < count; i++)
            {
                ref var mote = ref motes[cursor];
                cursor = (cursor + 1) % motes.Length;
                float angle = Mathf.PI * (i + .5f) / count;
                mote.velocity = new Vector2(Mathf.Cos(angle) * 1.8f, Mathf.Sin(angle) * 2.1f);
                mote.life = .48f;
                mote.view.enabled = true;
                mote.view.color = color;
                mote.view.transform.position = at;
            }
        }

        void Update()
        {
            if (game == null || game.State != GameState.Playing)
            {
                return;
            }

            for (int i = 0; i < motes.Length; i++)
            {
                ref var mote = ref motes[i];
                if (mote.life <= 0)
                {
                    continue;
                }

                float dt = Time.deltaTime;
                mote.life -= dt;
                mote.velocity.y -= dt * 4;
                mote.view.transform.position += (Vector3)(dt * mote.velocity);
                mote.view.transform.localScale = Vector3.one * Mathf.Clamp01(mote.life * 2);
                if (mote.life <= 0)
                {
                    mote.view.enabled = false;
                }
            }
        }
    }
}
