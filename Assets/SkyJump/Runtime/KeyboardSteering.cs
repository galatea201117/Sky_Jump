using UnityEngine;

namespace SkyJump
{
    [RequireComponent(typeof(PlayerJumper))]
    public sealed class KeyboardSteering : MonoBehaviour
    {
        PlayerJumper player;

        void Awake()
        {
            player = GetComponent<PlayerJumper>();
        }

        void Update()
        {
            if (GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            player.Steer(Input.GetAxisRaw("Horizontal"));

            // 只记录 ↑ 按下的瞬间，长按不会在落地时自动再跳。
            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                player.RequestJump();
            }
        }
    }
}
