using UnityEngine;

namespace StockHouse
{
    [DefaultExecutionOrder(-1000)]
    public class AntiCheatGuard : MonoBehaviour
    {
        public static AntiCheatGuard I { get; private set; }

        public bool blockDebugInRelease = true;
        public bool detectTimeScaleCheat = true;
        public float maxAllowedTimeScale = 2.0f;

        float _lastRealTime;
        int _strike;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);

            if (blockDebugInRelease && !Debug.isDebugBuild)
            {
                Debug.unityLogger.logEnabled = false;
                Application.logMessageReceived += OnLog;
            }

            _lastRealTime = Time.realtimeSinceStartup;
        }

        void Update()
        {
            if (!detectTimeScaleCheat) return;

            float now = Time.realtimeSinceStartup;
            float dt = now - _lastRealTime;
            _lastRealTime = now;
            if (dt <= 0.0001f) return;

            float ratio = Time.deltaTime / dt;
            if (Time.timeScale > maxAllowedTimeScale || ratio > maxAllowedTimeScale * 1.25f)
            {
                _strike++;
                if (_strike >= 3)
                {
                    Debug.LogWarning("[AntiCheat] abnormal timescale detected");
                    Time.timeScale = 1f;
                    _strike = 0;
                }
            }
            else if (_strike > 0)
            {
                _strike--;
            }
        }

        void OnLog(string condition, string stackTrace, LogType type)
        {
            // 릴리스 빌드에서 상세 스택 노출을 줄이는 용도(필요 시 서버 리포트로 확장).
        }

        public static int SealInt(int value, int salt)
        {
            unchecked { return value ^ (salt * 397) ^ 0x5A17C3; }
        }

        public static bool CheckInt(int value, int sealedValue, int salt)
        {
            return SealInt(value, salt) == sealedValue;
        }

        public static long SealLong(long value, int salt)
        {
            unchecked { return value ^ ((long)salt * 397 ^ 0x5A17C3L); }
        }

        public static bool CheckLong(long value, long sealedValue, int salt)
        {
            return SealLong(value, salt) == sealedValue;
        }
    }
}
