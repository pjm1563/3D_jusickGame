using System;
using System.IO;
using UnityEngine;

namespace StockHouse
{
    /// <summary>
    /// 암호화+무결성 서명 파일 저장. (변조/치트 세이브 감지)
    /// PlayerPrefs보다 용량/구조에 유리하며, 실패 시 안전하게 기본값 반환.
    /// </summary>
    public static class SecureSaveSystem
    {
        static string Dir => Path.Combine(Application.persistentDataPath, "SaveData");

        public static void Save(string slot, string json)
        {
            try
            {
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
                string blob = SaveCrypto.Protect(json ?? "{}");
                if (blob == null) { Debug.LogWarning("[SecureSave] protect failed"); return; }
                string path = PathFor(slot);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, blob);
                if (File.Exists(path))
                {
                    // 백업(손상 대비)
                    try { File.Copy(path, path + ".bak", true); } catch { }
                    File.Delete(path);
                }
                File.Move(tmp, path);
            }
            catch (Exception e) { Debug.LogWarning("[SecureSave] save failed: " + e.Message); }
        }

        public static bool TryLoad(string slot, out string json)
        {
            json = null;
            try
            {
                string path = PathFor(slot);
                if (!File.Exists(path)) return false;
                string blob = File.ReadAllText(path);
                if (!SaveCrypto.TryUnprotect(blob, out json))
                {
                    Debug.LogWarning("[SecureSave] tamper/corrupt detected: " + slot);
                    // 백업 복구 시도
                    string bak = path + ".bak";
                    if (File.Exists(bak))
                    {
                        string b2 = File.ReadAllText(bak);
                        if (SaveCrypto.TryUnprotect(b2, out json)) return true;
                    }
                    json = null;
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SecureSave] load failed: " + e.Message);
                json = null;
                return false;
            }
        }

        public static void Delete(string slot)
        {
            try { string p = PathFor(slot); if (File.Exists(p)) File.Delete(p); } catch { }
        }

        static string PathFor(string slot)
        {
            string safe = string.IsNullOrEmpty(slot) ? "default" : slot;
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
            // 파일명도 해시로(슬롯명 노출 완화)
            return Path.Combine(Dir, SaveCrypto.Hash("slot:" + safe).Substring(0, 24) + ".dat");
        }
    }
}
