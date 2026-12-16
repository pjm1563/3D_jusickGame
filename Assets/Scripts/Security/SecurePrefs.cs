using UnityEngine;

namespace StockHouse
{
    /// <summary>PlayerPrefs 래퍼: 값 암호화 + HMAC 서명으로 변조를 막는다.</summary>
    public static class SecurePrefs
    {
        const string Prefix = "shp_v1_";
        const string SigSuffix = "__sig";

        public static void SetString(string key, string value)
        {
            string k = Prefix + SaveCrypto.Hash(key ?? "");
            string blob = SaveCrypto.Protect(value ?? "");
            if (blob == null) { Debug.LogWarning("[SecurePrefs] encrypt failed"); return; }
            PlayerPrefs.SetString(k, blob);
            // 키 자체도 서명해 교체 공격을 어렵게 함
            PlayerPrefs.SetString(k + SigSuffix, SaveCrypto.Hash(k + "|" + blob));
        }

        public static string GetString(string key, string fallback = "")
        {
            string k = Prefix + SaveCrypto.Hash(key ?? "");
            if (!PlayerPrefs.HasKey(k)) return fallback;
            string blob = PlayerPrefs.GetString(k, "");
            string sig = PlayerPrefs.GetString(k + SigSuffix, "");
            if (string.IsNullOrEmpty(sig) || sig != SaveCrypto.Hash(k + "|" + blob))
            {
                Debug.LogWarning("[SecurePrefs] tamper detected: " + key);
                return fallback;
            }
            string plain;
            if (!SaveCrypto.TryUnprotect(blob, out plain))
            {
                Debug.LogWarning("[SecurePrefs] decrypt failed: " + key);
                return fallback;
            }
            return plain;
        }

        public static void SetInt(string key, int value) => SetString(key, value.ToString());
        public static int GetInt(string key, int fallback = 0)
        {
            int v; return int.TryParse(GetString(key, fallback.ToString()), out v) ? v : fallback;
        }

        public static void SetFloat(string key, float value) => SetString(key, value.ToString("R"));
        public static float GetFloat(string key, float fallback = 0f)
        {
            float v; return float.TryParse(GetString(key, fallback.ToString("R")), out v) ? v : fallback;
        }

        public static void DeleteKey(string key)
        {
            string k = Prefix + SaveCrypto.Hash(key ?? "");
            PlayerPrefs.DeleteKey(k);
            PlayerPrefs.DeleteKey(k + SigSuffix);
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
