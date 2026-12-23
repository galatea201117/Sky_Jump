using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyJump
{
    // 玩家身边的交互处理：寻找最近的可交互物、显示「按 E 互动」、播放交互步骤。
    // 字幕条（Bar）只暂停角色，全屏页（Page）暂停整个游戏。
    public sealed class InteractionController : MonoBehaviour
    {
        public static InteractionController Instance { get; private set; }

        public bool Busy => active;

        GameManager game;
        InteractionUI ui;
        Interactable[] points = new Interactable[0];
        Interactable current;
        int stepIndex;
        bool active;
        bool usedNotice;
        Action hintDone;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            game = GameManager.Instance;
            Prepare();
            ui = InteractionUI.Create(transform, this);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // 重开一局时：中断正在进行的对话并恢复邮箱等交互点的“未拿取”状态。
        public void ResetForNewRun()
        {
            if (active)
            {
                Abort();
            }

            if (points == null || points.Length == 0)
            {
                Prepare();
            }

            foreach (var point in points)
            {
                if (point)
                {
                    point.ResetConsumed();
                }
            }
        }

        void Prepare()
        {
            // 起点的邮箱目前是场景里的纯装饰物体：运行时补上 Interactable 并填好内容。
            // 以后新增交互点可以直接在 Inspector 里挂 Interactable，这里会自动找到它们。
            var mailbox = GameObject.Find("MailBox");
            if (mailbox != null && mailbox.GetComponent<Interactable>() == null)
            {
                var box = mailbox.AddComponent<Interactable>();
                MailboxContent.Apply(box);
                if (box.onInteract == null)
                {
                    box.onInteract = new UnityEngine.Events.UnityEvent();
                }

                box.onInteract.AddListener(() =>
                {
                    if (game != null)
                    {
                        game.TakeLetter();
                    }
                });
            }

            points = FindObjectsOfType<Interactable>(true);
        }

        void Update()
        {
            if (game == null)
            {
                return;
            }

            if (game.State != GameState.Playing)
            {
                if (active)
                {
                    Abort();
                }

                if (ui != null)
                {
                    ui.HidePrompt();
                }

                return;
            }

            if (active)
            {
                Tick();
                return;
            }

            var target = FindTarget();
            if (target != null)
            {
                ui.ShowPrompt(target.prompt, target.transform);
                if (Input.GetKeyDown(KeyCode.E))
                {
                    Begin(target);
                }
            }
            else
            {
                ui.HidePrompt();
            }
        }

        Interactable FindTarget()
        {
            if (game.player == null)
            {
                return null;
            }

            Vector2 p = game.player.transform.position;
            Interactable best = null;
            float bestDist = float.MaxValue;
            foreach (var point in points)
            {
                if (point == null || !point.isActiveAndEnabled)
                {
                    continue;
                }

                float d = ((Vector2)point.transform.position - p).sqrMagnitude;
                float r = point.radius;
                if (d <= r * r && d < bestDist)
                {
                    bestDist = d;
                    best = point;
                }
            }

            return best;
        }

        void Begin(Interactable target)
        {
            if (target == null || active || game.player == null)
            {
                return;
            }

            active = true;
            current = target;
            stepIndex = 0;
            usedNotice = target.once && target.Consumed;

            ui.HidePrompt();
            // 整个对话期间角色保持暂停，只在字幕条/全屏页之间切换时间是否流动。
            game.player.Hold();
            Time.timeScale = 1f;

            if (usedNotice)
            {
                ui.ShowBar(target.usedText, "按空格或点击继续");
            }
            else
            {
                ShowStep();
            }
        }

        void ShowStep()
        {
            if (!active || current == null)
            {
                End();
                return;
            }

            if (stepIndex >= current.steps.Count)
            {
                End();
                return;
            }

            var step = current.steps[stepIndex];
            if (step.style == InteractableStepStyle.Bar)
            {
                Time.timeScale = 1f;
                ui.ShowBar(step.text, "按空格或点击继续");
            }
            else
            {
                Time.timeScale = 0f;
                bool nextIsPage = stepIndex + 1 < current.steps.Count &&
                                  current.steps[stepIndex + 1].style == InteractableStepStyle.Page;
                if (nextIsPage)
                {
                    ui.ShowPage(step.text, "按空格或点击右侧箭头继续", true, step.signature);
                }
                else
                {
                    ui.ShowPage(step.text, "按 E 关闭", false, step.signature);
                }
            }
        }

        // 一次性提示：只暂停角色，按空格或点击继续；关闭后可执行一个回调（例如重新开始本局）。
        public void ShowHint(string text, string hint = "按空格或点击继续", Action onDone = null)
        {
            if (active || game == null || game.player == null)
            {
                return;
            }

            active = true;
            usedNotice = true;
            current = null;
            stepIndex = 0;
            hintDone = onDone;
            ui.HidePrompt();
            game.player.Hold();
            Time.timeScale = 1f;
            ui.ShowBar(text, hint);
        }

        // 由按钮点击或空格键调用：字幕条、信封页的箭头都走这里。
        public void Advance()
        {
            if (!active)
            {
                return;
            }

            if (usedNotice)
            {
                End();
                return;
            }

            if (current == null || stepIndex >= current.steps.Count)
            {
                End();
                return;
            }

            stepIndex++;
            ShowStep();
        }

        void Tick()
        {
            if (usedNotice)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    Advance();
                }

                return;
            }

            if (current == null || stepIndex >= current.steps.Count)
            {
                End();
                return;
            }

            var step = current.steps[stepIndex];
            if (step.style == InteractableStepStyle.Bar)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    Advance();
                }
            }
            else
            {
                bool nextIsPage = stepIndex + 1 < current.steps.Count &&
                                  current.steps[stepIndex + 1].style == InteractableStepStyle.Page;
                if (nextIsPage)
                {
                    if (Input.GetKeyDown(KeyCode.Space))
                    {
                        Advance();
                    }
                }
                else if (Input.GetKeyDown(KeyCode.E))
                {
                    Advance();
                }
            }
        }

        void End()
        {
            var finished = current;
            var done = hintDone;
            hintDone = null;
            active = false;
            usedNotice = false;
            current = null;
            Time.timeScale = 1f;
            ui.HideAll();

            if (game != null && game.State == GameState.Playing && game.player != null)
            {
                game.player.Release();
            }

            if (finished != null)
            {
                if (finished.once)
                {
                    finished.MarkConsumed();
                }

                if (finished.onInteract != null)
                {
                    finished.onInteract.Invoke();
                }
            }

            if (done != null)
            {
                done();
            }
        }

        void Abort()
        {
            active = false;
            usedNotice = false;
            current = null;
            hintDone = null;
            Time.timeScale = 1f;
            if (ui != null)
            {
                ui.HideAll();
            }
        }
    }
}
