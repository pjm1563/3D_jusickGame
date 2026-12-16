using System;
using System.Security.Cryptography;
using System.Text;

namespace StockHouse
{
    /// <summary>
    /// 저장/네트워크 페이로드용 경량 암호화 + 무결성(HMAC) 유틸.
    /// (실제 릴리스에서는 키를 서버/플랫폼 키체인과 결합해 교체하는 것을 권장)
    /// </summary>
    public static class SaveCrypto
    {
        // 빌드별로 교체할 수 있는 앱 시크릿(난독화/분리 보관 권장).
        static readonly byte[] AppSecret = Encoding.UTF8.GetBytes("SH_v1_!8fK2p#Qm9zR7sT4wX6yB0nC3dE5gH");
        static readonly byte[] Salt = Encoding.UTF8.GetBytes("StockHouse.Save.v1");

        public static string Protect(string plain)
        {
            if (plain == null) return null;
            try
            {
                byte[] key = Derive("enc");
                byte[] macKey = Derive("mac");
                byte[] iv = new byte[16];
                using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(iv);

                byte[] cipher;
                using (var aes = Aes.Create())
                {
                    aes.Key = key; aes.IV = iv; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    using (var enc = aes.CreateEncryptor())
                        cipher = enc.TransformFinalBlock(Encoding.UTF8.GetBytes(plain), 0, Encoding.UTF8.GetByteCount(plain));
                }

                // payload = iv || cipher, sig = HMAC(payload)
                byte[] payload = new byte[iv.Length + cipher.Length];
                Buffer.BlockCopy(iv, 0, payload, 0, iv.Length);
                Buffer.BlockCopy(cipher, 0, payload, iv.Length, cipher.Length);
                byte[] sig;
                using (var h = new HMACSHA256(macKey)) sig = h.ComputeHash(payload);

                return "v1:" + B64(payload) + "." + B64(sig);
            }
            catch { return null; }
        }

        public static bool TryUnprotect(string blob, out string plain)
        {
            plain = null;
            if (string.IsNullOrEmpty(blob) || !blob.StartsWith("v1:")) return false;
            try
            {
                string body = blob.Substring(3);
                int dot = body.LastIndexOf('.');
                if (dot <= 0) return false;
                byte[] payload = UB64(body.Substring(0, dot));
                byte[] sig = UB64(body.Substring(dot + 1));
                byte[] macKey = Derive("mac");
                byte[] expect;
                using (var h = new HMACSHA256(macKey)) expect = h.ComputeHash(payload);
                if (!FixedTimeEquals(sig, expect)) return false; // 변조 탐지

                byte[] iv = new byte[16];
                byte[] cipher = new byte[payload.Length - 16];
                Buffer.BlockCopy(payload, 0, iv, 0, 16);
                Buffer.BlockCopy(payload, 16, cipher, 0, cipher.Length);

                using (var aes = Aes.Create())
                {
                    aes.Key = Derive("enc"); aes.IV = iv; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    using (var dec = aes.CreateDecryptor())
                        plain = Encoding.UTF8.GetString(dec.TransformFinalBlock(cipher, 0, cipher.Length));
                }
                return true;
            }
            catch { plain = null; return false; }
        }

        public static string Hash(string input)
        {
            if (input == null) return null;
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(input))).Replace("-", "").ToLowerInvariant();
        }

        static byte[] Derive(string purpose)
        {
            // PBKDF2로 용도별 키 분리
            byte[] material = Encoding.UTF8.GetBytes(purpose + ":" + Convert.ToBase64String(AppSecret));
            using (var kdf = new Rfc2898DeriveBytes(material, Salt, 4096, HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }

        static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        static byte[] UB64(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; }
            return Convert.FromBase64String(s);
        }
    }
}
