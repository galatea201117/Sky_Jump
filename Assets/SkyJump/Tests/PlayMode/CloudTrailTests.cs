using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SkyJump.Tests
{
    public sealed class CloudTrailTests
    {
        GameManager game;
        Rigidbody2D body;
        readonly WaitForFixedUpdate tick = new WaitForFixedUpdate();
        float oldTimeScale;

        [UnitySetUp]
        public IEnumerator OpenTrail()
        {
            oldTimeScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            game = GameManager.Instance;
            body = game.player.GetComponent<Rigidbody2D>();

            // 由测试注入输入，避免键盘脚本每帧覆盖转向；物理系统仍正常运行。
            game.player.GetComponent<KeyboardSteering>().enabled = false;
            Time.timeScale = 4;
        }

        [TearDown]
        public void RestoreClock()
        {
            Time.timeScale = oldTimeScale;
        }

        Button Button(string name) => game.GetComponentsInChildren<Button>(true).Single(x => x.name == name);

        void Click(string name)
        {
            var b = Button(name);
            Assert.IsTrue(b.isActiveAndEnabled);
            b.onClick.Invoke();
        }

        void BeginFromMenu()
        {
            Click("Start");
            Assert.AreEqual(GameState.Prologue, game.State);
            Assert.IsFalse(body.simulated);
            Click("Depart");
            Assert.AreEqual(GameState.Playing, game.State);
        }

        [UnityTest]
        public IEnumerator InterfaceUsesSimplifiedChinese()
        {
            Assert.AreEqual("接下这封信", Button("Start").GetComponentInChildren<Text>().text);
            Click("Start");
            Assert.AreEqual("收好信，出发", Button("Depart").GetComponentInChildren<Text>().text);
            Click("Depart");
            Click("Journal");
            Assert.AreEqual("山脚邮局", Button("Page 0").GetComponentInChildren<Text>().text);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EscapeReturnsFromTheSealedLetter()
        {
            Click("Girl");
            Click("Start");
            Assert.AreEqual(GameState.Prologue, game.State);
            Assert.IsFalse(body.simulated);

            game.HandleEscape();
            Assert.AreEqual(GameState.Menu, game.State);
            Assert.AreEqual(Traveler.Girl, game.Character);
            Assert.IsTrue(Button("Start").isActiveAndEnabled);
            Assert.IsFalse(body.simulated);

            // 退回选角后仍可换人，再读信、出发一切照常。
            Click("Fox");
            BeginFromMenu();
            Assert.AreEqual(Traveler.Fox, game.Character);
            Assert.IsTrue(body.simulated);
            yield return tick;
        }

        [UnityTest]
        public IEnumerator ThreeDetoursDeliverTheBellEnding()
        {
            yield return Climb(Traveler.Girl, true);
        }

        [UnityTest]
        public IEnumerator FoxCanClimbTheWholeTrail()
        {
            yield return Climb(Traveler.Fox);
        }

        [UnityTest]
        public IEnumerator GirlCanClimbTheWholeTrail()
        {
            yield return Climb(Traveler.Girl);
        }

        IEnumerator Climb(Traveler traveler, bool detours = false)
        {
            Assert.AreEqual(GameState.Menu, game.State);
            Assert.IsFalse(body.simulated);
            Click(traveler.ToString());
            Assert.AreEqual(traveler, game.Character);
            Assert.AreSame(
                (traveler == Traveler.Fox ? game.fox : game.girl).idle,
                game.player.GetComponent<SpriteRenderer>().sprite);
            BeginFromMenu();

            var clouds = game.GetComponentsInChildren<CloudPlatform>()
                .Where(c => !c.detour)
                .OrderBy(c => c.transform.position.y)
                .ToArray();
            Assert.AreEqual(14, clouds.Length);
            if (detours)
            {
                // 用三个铃站平台替换对应的主路落点，其余跳跃仍走主路。
                var side = game.GetComponentsInChildren<CloudPlatform>()
                    .Where(c => c.detour)
                    .OrderBy(c => c.district)
                    .ToArray();
                Assert.AreEqual(3, side.Length);
                clouds[1] = side[0];
                clouds[7] = side[1];
                clouds[12] = side[2];
            }

            var surfaces = clouds.Select(c => c.GetComponent<Collider2D>()).ToArray();
            int target = 0;
            bool requested = false;

            // 只提供转向和起跳输入，不移动刚体；落脚、拾取和敲铃都靠真实碰撞。
            for (int step = 0; step < 1400 && game.State == GameState.Playing; step++)
            {
                if (requested && body.velocity.y > 5 && target < clouds.Length - 1)
                {
                    target++;
                    requested = false;
                }

                if (!requested && body.velocity.y <= .1f && body.IsTouching(surfaces[target]))
                {
                    game.player.RequestJump();
                    requested = true;
                }

                float dx = clouds[target].transform.position.x - body.position.x;
                game.player.Steer(Mathf.Abs(dx) < .07f ? 0 : Mathf.Sign(dx));
                yield return tick;
            }

            Assert.AreEqual(GameState.Won, game.State, $"Heading for cloud {target + 1}, body at {body.position}");
            Assert.AreEqual(GameManager.MaxLives, game.Lives);
            Assert.AreEqual(District.Beacon, game.route.Current);
            Assert.AreEqual(detours ? 3 : 0, game.route.BellCount);
            Assert.AreEqual((detours ? 9 : 12) * GameManager.FeatherPoints, game.Score);
            Assert.IsFalse(body.simulated);
            game.LoseLife();
            Assert.AreEqual(GameState.Won, game.State);

            Click("Retry");
            Assert.AreEqual(traveler, game.Character);
            Assert.AreEqual(0, game.Score);
            Assert.AreEqual(13, game.GetComponentsInChildren<SkyPickup>().Length);
            Assert.AreEqual(0, game.route.BellCount);
            Assert.AreEqual(District.Post, game.route.Current);
            Assert.IsTrue(game.GetComponentsInChildren<RouteBell>().All(b => b.GetComponent<CircleCollider2D>().enabled));
        }

        [UnityTest]
        public IEnumerator JumpRequiresNewInputOnACloud()
        {
            BeginFromMenu();
            var surface = game.firstCloud.GetComponent<Collider2D>();
            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(body.IsTouching(surface));
            Assert.AreEqual(0f, body.velocity.y, .05f);
            float groundY = body.position.y;

            game.player.RequestJump();
            yield return tick;
            Assert.Greater(body.velocity.y, 5f);
            yield return new WaitForSeconds(.7f);
            Assert.Less(body.velocity.y, -1f);
            game.player.RequestJump();
            yield return tick;
            Assert.Less(body.velocity.y, -1f, "A press in the air must not jump again");

            yield return new WaitForSeconds(.8f);
            Assert.IsTrue(body.IsTouching(surface));
            Assert.AreEqual(groundY, body.position.y, .05f, "Landing must not replay either press");
            Assert.AreEqual(0f, body.velocity.y, .05f);
        }

        [UnityTest]
        public IEnumerator SpringCloudBoostsOnlyARequestedJump()
        {
            BeginFromMenu();
            var spring = game.GetComponentsInChildren<CloudPlatform>()
                .First(c => c.kind == CloudKind.Spring && c.drift == 0);
            body.position = spring.SpawnPoint;
            yield return new WaitForSeconds(.35f);
            Assert.IsTrue(body.IsTouching(spring.GetComponent<Collider2D>()));
            Assert.AreEqual(0f, body.velocity.y, .05f);
            game.player.RequestJump();
            yield return tick;
            Assert.Greater(body.velocity.y, 11f);
        }

        [UnityTest]
        public IEnumerator DistrictChangeCrossFadesTheBackdrop()
        {
            BeginFromMenu();
            var sky = game.sky;
            Assert.AreEqual(1f, sky.BackdropFade, .01f);

            game.route.Arrive(District.Mills);
            yield return null;
            yield return null;
            Assert.Less(sky.BackdropFade, 1f, "换章应先保留旧背景再淡出");

            float started = Time.time;
            while (sky.BackdropFade < 1f && Time.time - started < 3f)
            {
                yield return null;
            }

            Assert.AreEqual(1f, sky.BackdropFade, .001f, "过渡结束后应回到新背景");
        }

        [UnityTest]
        public IEnumerator PlayerRendersThroughASkinChild()
        {
            BeginFromMenu();
            Assert.IsNotNull(game.player.transform.Find("Skin"), "角色应有一个负责渲染的子物体");
            Assert.IsFalse(game.player.GetComponent<SpriteRenderer>().enabled, "根节点贴图应关闭，交给子物体渲染");
            yield return tick;
        }

        [UnityTest]
        public IEnumerator LandingDentsTheCloudAndJumpPopsItBack()
        {
            BeginFromMenu();
            var cloud = game.firstCloud;

            float peak = 0f;
            for (int i = 0; i < 240 && peak <= 0f; i++)
            {
                yield return tick;
                peak = Mathf.Max(peak, cloud.Squish);
            }

            Assert.Greater(peak, .05f, "落地应在云上压出凹陷");

            for (int i = 0; i < 120; i++)
            {
                yield return tick;
            }

            Assert.Less(Mathf.Abs(cloud.Squish), .01f, "凹陷应回弹到静止");

            game.player.RequestJump();
            yield return tick;
            yield return tick;
            Assert.Less(cloud.Squish, -.02f, "起跳应把云顶起来，形成向上的回弹");
        }

        [UnityTest]
        public IEnumerator StandingPlayerMovesWithDriftingCloud()
        {
            BeginFromMenu();
            var cloud = game.GetComponentsInChildren<CloudPlatform>().First(c => !c.detour && c.drift > 0);
            var mover = cloud.GetComponent<Rigidbody2D>();
            body.position = cloud.SpawnPoint;
            yield return new WaitForSeconds(.45f);
            float cloudX = mover.position.x;
            float offset = body.position.x - cloudX;
            yield return new WaitForSeconds(1.55f);
            Assert.IsTrue(body.IsTouching(cloud.GetComponent<Collider2D>()));
            Assert.Greater(Mathf.Abs(mover.position.x - cloudX), .2f);
            Assert.AreEqual(offset, body.position.x - mover.position.x, .05f);
            Assert.AreSame(game.Frames.idle, game.player.GetComponent<SpriteRenderer>().sprite);
        }

        [UnityTest]
        public IEnumerator BothTravelersAnimateOnlyWhileWalkingOnACloud()
        {
            Time.timeScale = 1;
            var view = game.player.GetComponent<SpriteRenderer>();
            foreach (var traveler in new[] { Traveler.Fox, Traveler.Girl })
            {
                Click(traveler.ToString());
                BeginFromMenu();
                var frames = game.Frames;
                Assert.AreEqual(4, frames.walk.Length);
                Assert.IsTrue(frames.walk.All(frame => frame != null));
                yield return new WaitForSeconds(.35f);
                Assert.AreSame(frames.idle, view.sprite);

                var seen = new HashSet<Sprite>();
                game.player.Steer(.5f);
                float until = Time.time + .35f;
                while (Time.time < until)
                {
                    if (frames.walk.Contains(view.sprite))
                    {
                        seen.Add(view.sprite);
                    }

                    yield return null;
                }

                Assert.GreaterOrEqual(seen.Count, 2);
                Assert.IsFalse(view.flipX);

                game.player.Steer(-.5f);
                yield return new WaitForSeconds(.2f);
                Assert.IsTrue(view.flipX);
                CollectionAssert.Contains(frames.walk, view.sprite);
                game.player.Steer(0);
                yield return new WaitForSeconds(.08f);
                Assert.AreSame(frames.idle, view.sprite);

                game.player.Steer(.25f);
                game.player.RequestJump();
                yield return new WaitForSeconds(.12f);
                Assert.AreSame(frames.jump, view.sprite);
                game.ReturnToMenu();
            }
        }

        [UnityTest]
        public IEnumerator PauseFreezesAnAirborneTravelerAndRestoresMomentum()
        {
            BeginFromMenu();
            yield return new WaitForSeconds(.35f);
            game.player.RequestJump();
            yield return tick;
            Vector2 velocity = body.velocity;
            Assert.Greater(velocity.y, 5f);

            game.HandleEscape();
            Assert.AreEqual(GameState.Paused, game.State);
            Assert.IsFalse(body.simulated);
            Assert.IsTrue(Button("PauseContinue").isActiveAndEnabled);
            Assert.IsFalse(Button("Journal").isActiveAndEnabled);
            game.ToggleJournal();
            Assert.AreEqual(GameState.Paused, game.State);
            Vector2 position = body.position;
            float time = game.Elapsed;
            var view = game.player.GetComponent<SpriteRenderer>();
            var sprite = view.sprite;
            yield return new WaitForSeconds(.55f);
            Assert.AreEqual(time, game.Elapsed);
            Assert.AreEqual(position, body.position);
            Assert.AreSame(sprite, view.sprite);

            game.HandleEscape();
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.IsTrue(body.simulated);
            Assert.IsFalse(Button("PauseContinue").isActiveAndEnabled);
            Assert.AreEqual(velocity, body.velocity);
            game.HandleEscape();
            Click("PauseContinue");
            Assert.AreEqual(GameState.Playing, game.State);
        }

        [UnityTest]
        public IEnumerator PauseCanRestartOrReturnToSelection()
        {
            Click("Girl");
            BeginFromMenu();
            game.LoseLife();
            game.CollectFeather();
            yield return tick;
            game.HandleEscape();
            Click("PauseRestart");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(Traveler.Girl, game.Character);
            Assert.AreEqual(GameManager.MaxLives, game.Lives);
            Assert.AreEqual(0, game.Score);
            Assert.AreEqual(0f, game.Elapsed);

            game.HandleEscape();
            Click("PauseMenu");
            Assert.AreEqual(GameState.Menu, game.State);
            Assert.IsFalse(body.simulated);
            Assert.IsFalse(Button("PauseContinue").isActiveAndEnabled);
        }

        [UnityTest]
        public IEnumerator FallingCostsOneHeartAndLocksTheFinalScore()
        {
            Click("Girl");
            BeginFromMenu();
            var item = game.GetComponentsInChildren<SkyPickup>().First(p => !p.isGoal);
            body.position = item.transform.position;
            yield return tick;
            yield return tick;
            Assert.AreEqual(GameManager.FeatherPoints, game.Score);
            for (int remaining = 2; remaining >= 0; remaining--)
            {
                body.position = new Vector2(4.5f, game.sky.Bottom - 2f);
                yield return tick;
                yield return tick;
                Assert.AreEqual(remaining, game.Lives);
                Assert.AreEqual(remaining == 0, Button("DeathRetry").isActiveAndEnabled);
                if (remaining > 0)
                {
                    Assert.Less(Vector2.Distance(body.position, game.firstCloud.SpawnPoint), .25f);
                }

                Assert.IsFalse(item.gameObject.activeSelf);
            }

            Assert.AreEqual(GameState.Lost, game.State);
            Assert.IsFalse(Button("Retry").isActiveAndEnabled);
            game.MeetDove();
            game.CollectFeather();
            game.LoseLife();
            game.HandleEscape();
            Assert.AreEqual(GameState.Lost, game.State);
            Assert.AreEqual(0, game.Lives);
            Assert.AreEqual(GameManager.FeatherPoints, game.Score);

            Click("DeathRetry");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(Traveler.Girl, game.Character);
            Assert.AreEqual(GameManager.MaxLives, game.Lives);
            Assert.AreEqual(0, game.Score);
            Assert.IsFalse(Button("DeathMenu").isActiveAndEnabled);
            for (int i = 0; i < GameManager.MaxLives; i++)
            {
                game.LoseLife();
            }

            Click("DeathMenu");
            Click("Fox");
            BeginFromMenu();
            Assert.AreEqual(Traveler.Fox, game.Character);
            Assert.AreEqual(3, game.Lives);
            Assert.AreEqual(0, game.Score);
            Assert.IsTrue(item.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator JournalHoldsJumpTimersAndBellProgress()
        {
            BeginFromMenu();
            var bell = game.GetComponentsInChildren<RouteBell>().Single(b => b.station == District.Post);
            body.position = bell.transform.position;
            yield return tick;
            yield return tick;
            Assert.AreEqual(1, game.route.BellCount);
            Assert.IsFalse(game.RingBell(District.Post, body.position));

            var velocity = body.velocity;
            Click("Journal");
            var point = body.position;
            float elapsed = game.Elapsed;
            Assert.AreEqual(GameState.Journal, game.State);
            Assert.IsFalse(Button("Page 1").interactable);
            yield return new WaitForSeconds(.7f);
            Assert.AreEqual(elapsed, game.Elapsed);
            Assert.AreEqual(point, body.position);
            bool music = game.route.MusicOn;
            Click("Music");
            Assert.AreNotEqual(music, game.route.MusicOn);
            Click("Resume");
            Assert.AreEqual(velocity, body.velocity);

            game.LoseLife();
            Assert.AreEqual(1, game.route.BellCount);
            Assert.IsFalse(bell.GetComponent<CircleCollider2D>().enabled);
            game.MeetDove();
            Assert.AreEqual(GameState.Won, game.State);
            Assert.AreNotEqual(PostLetters.Ending(game.Character, 1), PostLetters.Ending(game.Character, 3));
        }

        [UnityTest]
        public IEnumerator CrumbledCloudReturnsAtSafeCheckpoint()
        {
            BeginFromMenu();
            var clouds = game.GetComponentsInChildren<CloudPlatform>()
                .Where(c => !c.detour)
                .OrderBy(c => c.transform.position.y)
                .ToArray();

            // 依次踩到安全云和更高的碎云，验证碎云不会替换复活点。
            foreach (var cloud in new[] { clouds[2], clouds[3] })
            {
                body.position = cloud.SpawnPoint;
                body.velocity = Vector2.down;
                yield return new WaitForSeconds(.3f);
                Assert.AreEqual(0f, body.velocity.y, .05f);
            }

            yield return new WaitForSeconds(.6f);
            Assert.IsFalse(clouds[3].GetComponent<BoxCollider2D>().enabled);
            game.LoseLife();
            Assert.Less(Vector2.Distance(body.position, clouds[2].SpawnPoint), .05f);
            Assert.IsTrue(clouds[3].GetComponent<BoxCollider2D>().enabled);
        }

        [UnityTest]
        public IEnumerator NightChangesFeathersAndNewRunRestoresDaylight()
        {
            BeginFromMenu();
            Time.timeScale = 14;
            yield return new WaitForSeconds(GameManager.Nightfall + 2.5f);
            Assert.IsTrue(game.IsNight);
            Assert.AreEqual(1f, game.sky.night.color.a, .01f);
            var item = game.GetComponentsInChildren<SkyPickup>().First(p => !p.isGoal);
            Assert.AreSame(game.glowFeather, item.GetComponentInChildren<SpriteRenderer>().sprite);
            game.ReturnToMenu();
            BeginFromMenu();
            Assert.IsFalse(game.IsNight);
            Assert.AreEqual(0f, game.sky.night.color.a);
            Assert.AreSame(game.feather, item.GetComponentInChildren<SpriteRenderer>().sprite);
        }
    }
}
