using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TopDownShooter
{
    /// <summary>撤离任务的三种状态。</summary>
    public enum ExtractionState { Playing, Success, Failed }

    /// <summary>
    /// 撤离玩法管理器：
    /// - 限时倒计时（timeLimit 秒）。
    /// - 玩家在时限内抵达撤离点（ExtractionZone 调用 <see cref="ReportExtraction"/>）→ 撤离成功。
    /// - 时间耗尽仍未抵达 → 撤离失败。
    /// 结束后暂停游戏（Time.timeScale = 0），按 R 重开本场景。
    /// 顶部 HUD 与结算文字用 OnGUI 直接绘制，无需额外搭建 Canvas。
    /// </summary>
    public class ExtractionGameManager : MonoBehaviour
    {
        [Header("撤离目标")]
        [Tooltip("撤离的限制时间（秒）。")]
        [SerializeField] private float timeLimit = 30f;

        [Header("结束后")]
        [Tooltip("结束后是否允许按 R 重开当前场景。")]
        [SerializeField] private bool allowRestart = true;

        /// <summary>当前状态。</summary>
        public ExtractionState State { get; private set; } = ExtractionState.Playing;
        /// <summary>剩余时间（秒）。</summary>
        public float TimeRemaining { get; private set; }

        /// <summary>游戏结束事件（参数为结算状态）。</summary>
        public event System.Action<ExtractionState> OnGameEnded;

        private GUIStyle timerStyle;
        private GUIStyle resultStyle;
        private GUIStyle hintStyle;

        private void Awake()
        {
            TimeRemaining = Mathf.Max(0f, timeLimit);
            Time.timeScale = 1f; // 重新加载场景后恢复正常时间流速
        }

        private void Update()
        {
            if (State == ExtractionState.Playing)
            {
                TimeRemaining -= Time.deltaTime;
                if (TimeRemaining <= 0f)
                {
                    TimeRemaining = 0f;
                    EndGame(ExtractionState.Failed);
                }
                return;
            }

            // 已结束：按 R 重开（timeScale 为 0 时 Update 仍会执行，输入照常读取）
            if (allowRestart && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                Restart();
        }

        /// <summary>玩家抵达撤离点时由 <see cref="ExtractionZone"/> 调用。</summary>
        public void ReportExtraction()
        {
            if (State != ExtractionState.Playing) return;
            EndGame(ExtractionState.Success);
        }

        private void EndGame(ExtractionState result)
        {
            if (State != ExtractionState.Playing) return;
            State = result;
            Time.timeScale = 0f;
            OnGameEnded?.Invoke(result);
            Debug.Log($"[Extraction] 游戏结束：{(result == ExtractionState.Success ? "撤离成功" : "撤离失败")}");
        }

        private void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnGUI()
        {
            EnsureStyles();

            // 顶部倒计时（剩余 10 秒内变红警示）
            timerStyle.normal.textColor = (State == ExtractionState.Playing && TimeRemaining <= 10f)
                ? new Color(1f, 0.35f, 0.3f) : Color.white;
            int seconds = Mathf.CeilToInt(TimeRemaining);
            GUI.Label(new Rect(0f, 18f, Screen.width, 50f),
                $"撤离倒计时  {seconds / 60:00}:{seconds % 60:00}", timerStyle);

            if (State == ExtractionState.Playing)
            {
                GUI.Label(new Rect(0f, 70f, Screen.width, 30f), "抵达绿色撤离点完成撤离", hintStyle);
                return;
            }

            // 结算
            bool win = State == ExtractionState.Success;
            resultStyle.normal.textColor = win ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.4f, 0.35f);
            GUI.Label(new Rect(0f, Screen.height * 0.5f - 60f, Screen.width, 80f),
                win ? "撤离成功" : "撤离失败", resultStyle);

            if (allowRestart)
                GUI.Label(new Rect(0f, Screen.height * 0.5f + 30f, Screen.width, 30f),
                    "按 R 重新开始", hintStyle);
        }

        private void EnsureStyles()
        {
            if (timerStyle != null) return;

            timerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            resultStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 56,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter
            };
            hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
        }
    }
}
