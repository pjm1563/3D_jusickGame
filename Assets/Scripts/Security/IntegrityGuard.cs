using System;
using System.IO;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 간단한 무결성/환경 가드.
    /// - 디버거 힌트 감지(완전 차단은 불가, 탐지/억제용)
    /// - 민감 값 이중화(간단 메모리 변조 탐지)
    /// </summary>
    public static class IntegrityGuard
    {
        public static bool IsDebuggerLikelyAttached()
        {
            try { return System.Diagnostics.Debugger.IsAttached; }
            catch { return false; }
        }

        public static void HardenRuntime()
        {
            if (!Debug.isDebugBuild)
            {
                Debug.unityLogger.logEnabled = false;
            }
        }

        // 금액 같은 민감 값을 이중 저장해 단순 메모리 변조를 탐지
        public struct SecureFloat
        {
            float _v;
            int _salt;
            long _seal;

            public SecureFloat(float value)
            {
                _salt = UnityEngine.Random.Range(100000, 999999);
                _v = value;
                _seal = AntiCheatGuard.SealLong(FloatToInt(value), _salt);
            }

            public float Value
            {
                get
                {
                    long now = AntiCheatGuard.SealLong(FloatToInt(_v), _salt);
                    if (now != _seal)
                    {
                        Debug.LogWarning("[Integrity] secure value mismatch");
                        return 0f;
                    }
                    return _v;
                }
                set
                {
                    _salt = UnityEngine.Random.Range(100000, 999999);
                    _v = value;
                    _seal = AntiCheatGuard.SealLong(FloatToInt(value), _salt);
                }
            }

            static int FloatToInt(float v)
            {
                var bytes = BitConverter.GetBytes(v);
                return BitConverter.ToInt32(bytes, 0);
            }
        }

        public static bool BasicFileCheck(string path, long minBytes)
        {
            try
            {
                if (!File.Exists(path)) return false;
                var fi = new FileInfo(path);
                return fi.Length >= minBytes;
            }
            catch { return false; }
        }
    }
}
