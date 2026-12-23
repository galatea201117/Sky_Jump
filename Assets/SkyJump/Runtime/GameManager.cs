using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyJump
{
    public enum GameState
    {
        Menu,
        Prologue,
        Playing,
        Journal,
        Won,
        Lost,
        Paused
    }

    public enum Traveler
    {
        Fox,
        Girl
    }

    [Serializable]
    public class CharacterFrames
    {
        public Sprite idle;
        public Sprite jump;
        public Sprite fall;
        public Sprite[] walk;
    }

    // 统一管理旅程状态、分数和复活点；UI 通过 Changed 刷新，不直接修改进度。
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameManager : MonoBehaviour
    {
        public const int MaxLives = 3;
        public const int FeatherPoints = 10;
        public const float Nightfall = 60f;

        public static GameManager Instance { get; private set; }

        public PlayerJumper player;
        public CloudPlatform firstCloud;
        public SkyCamera sky;
        public PostRoute route;
        public CharacterFrames fox;
        public CharacterFrames girl;

        public Sprite heart;
        public Sprite feather;
        public Sprite glowFeather;
        public Sprite dove;
        public Sprite doveFlap;

        public AudioClip bounceSound;
        public AudioClip collectSound;
        public AudioClip hurtSound;
        public AudioClip winSound;

        public GameState State { get; private set; }
        public Traveler Character { get; private set; }
        public int Lives { get; private set; }
        public int Score { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsNight => Elapsed >= Nightfall;
        public CharacterFrames Frames => Character == Traveler.Fox ? fox : girl;
        public event Action Changed;

        // 是否已经在山脚邮局读完并拿走两封信；没有信时白鸽不会触发结局。
        public bool HasLetter { get; private set; }

        CloudPlatform checkpoint;
        CloudPlatform[] clouds;
        SkyPickup[] pickups;
        AudioSource audioSource;
        InteractionController interaction;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            interaction = gameObject.AddComponent<InteractionController>();
        }

        void Start()
        {
            audioSource = GetComponent<AudioSource>();
            clouds = GetComponentsInChildren<CloudPlatform>(true);
            pickups = GetComponentsInChildren<SkyPickup>(true);
            route.Initialize(this);
            sky.Initialize();
            GetComponent<SkyUI>().Initialize(this);
            ResetWorld(GameState.Menu);

            if (V2Session.AutoStart && V2Session.StoryMode)
            {
                V2Session.AutoStart = false;
                SelectTraveler(V2Session.Character);
                ResetWorld(GameState.Playing);
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SelectTraveler(Traveler choice)
        {
            if (State != GameState.Menu)
            {
                return;
            }

            Character = choice;
            player.ShowIdle(Frames);
            Changed?.Invoke();
        }

        // 重新开始本局（保持当前角色与剧情模式），用于没拿信到达白鸽后的提示确认。
        public void RestartRun()
        {
            ResetWorld(GameState.Playing);
        }

        public void TakeLetter()
        {
            HasLetter = true;
        }

        public void OpenLetter()
        {
            if (State != GameState.Menu)
            {
                return;
            }

            State = GameState.Prologue;
            Changed?.Invoke();
        }

        public void BeginRun()
        {
            if (State == GameState.Prologue || State == GameState.Paused ||
                State == GameState.Won || State == GameState.Lost)
            {
                ResetWorld(GameState.Playing);
            }
        }

        public void ToggleJournal()
        {
            if (interaction != null && interaction.Busy)
            {
                return;
            }

            ToggleOverlay(GameState.Journal);
        }

        public void HandleEscape()
        {
            // 对话进行中不响应暂停/返回，避免半路打开菜单。
            if (interaction != null && interaction.Busy)
            {
                return;
            }

            // 选角与序章都直接回主菜单（合并版回外壳），不进入暂停。
            if (State == GameState.Menu || State == GameState.Prologue)
            {
                ReturnToMenu();
                return;
            }

            ToggleOverlay(State == GameState.Journal ? GameState.Journal : GameState.Paused);
        }

        void ToggleOverlay(GameState overlay)
        {
            // 两种界面都冻结角色与旅程计时，但只有暂停菜单会暂停音频。
            bool opening = State == GameState.Playing;
            if (!opening && State != overlay)
            {
                return;
            }

            if (opening)
            {
                player.Hold();
            }
            else
            {
                player.Release();
            }

            if (overlay == GameState.Paused)
            {
                if (opening)
                {
                    audioSource.Pause();
                }
                else
                {
                    audioSource.UnPause();
                }

                route.SetAudioPaused(opening);
            }

            State = opening ? overlay : GameState.Playing;
            Changed?.Invoke();
        }

        public bool RingBell(District station, Vector2 at)
        {
            if (!route.Ring(station, at))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        public void ReturnToMenu()
        {
            // 合并版：能回到外壳就回外壳，单独打开本场景时退回选角。
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                if (SceneUtility.GetScenePathByBuildIndex(i).EndsWith("/Shell.unity"))
                {
                    SceneManager.LoadScene("Shell");
                    return;
                }
            }

            if (State != GameState.Menu)
            {
                ResetWorld(GameState.Menu);
            }
        }

        // 重开旅程会清除进度但保留所选角色；掉落复活只走 Respawn。
        void ResetWorld(GameState state)
        {
            State = state;
            Lives = MaxLives;
            Score = 0;
            Elapsed = 0;
            HasLetter = false;
            checkpoint = firstCloud;
            audioSource.Stop();
            if (interaction != null)
            {
                interaction.ResetForNewRun();
            }

            route.ResetRoute();
            foreach (var item in pickups)
            {
                item.ResetPickup();
            }

            Respawn();
            Changed?.Invoke();
        }

        void Respawn()
        {
            // 恢复平台（包括碎云），让角色能从存档云重新通过这一段路。
            foreach (var cloud in clouds)
            {
                cloud.Restore(IsNight);
            }

            var origin = checkpoint.SpawnPoint;
            player.Place(origin, Frames, State == GameState.Playing);
            sky.Recenter(origin.y);
        }

        void Update()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            bool wasNight = IsNight;
            Elapsed += Time.deltaTime;
            if (wasNight != IsNight)
            {
                foreach (var cloud in clouds)
                {
                    cloud.SetNight(IsNight);
                }

                Changed?.Invoke();
            }
        }

        public void Land(CloudPlatform cloud)
        {
            if (State != GameState.Playing)
            {
                return;
            }

            // 复活点只向上推进，且必须是不会移动或碎裂的主路云。
            if (!cloud.detour && cloud.drift == 0 && cloud.kind != CloudKind.Fragile &&
                cloud.transform.position.y > checkpoint.transform.position.y)
            {
                checkpoint = cloud;
            }

            if (route.Arrive(cloud.district))
            {
                Changed?.Invoke();
            }

            route.Burst(
                (Vector2)player.transform.position + Vector2.down * .42f,
                Color.white,
                cloud.kind == CloudKind.Spring ? 8 : 4);
            cloud.OnLanding();
            cloud.Impact(player.transform.position);
        }

        internal void PlayJumpSound() => audioSource.PlayOneShot(bounceSound, .34f);

        public void CollectFeather()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            Score += FeatherPoints;
            audioSource.PlayOneShot(collectSound, .75f);
            Changed?.Invoke();
        }

        public void LoseLife()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            audioSource.PlayOneShot(hurtSound);
            if (--Lives == 0)
            {
                Finish(GameState.Lost);
            }
            else
            {
                Respawn();
                Changed?.Invoke();
            }
        }

        public void MeetDove()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            if (!HasLetter)
            {
                if (interaction != null)
                {
                    interaction.ShowHint("信还在山脚邮局，先回去取了再来。", "按空格或点击重新开始", RestartRun);
                }

                return;
            }

            audioSource.PlayOneShot(winSound);
            Finish(GameState.Won);
        }

        void Finish(GameState result)
        {
            State = result;
            player.Stop();
            Changed?.Invoke();
        }
    }
}
