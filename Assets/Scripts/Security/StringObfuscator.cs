using System;
using System.Text;

namespace StockHouse
{
    /// <summary>
    /// 간단한 문자열 난독화(XOR+Base64). 소스/메모리에 평문이 그대로 남는 것을 줄인다.
    /// 주의: 결정적 공격자를 막는 완전한 비밀 보관은 아니며(클라이언트 한계),
    /// 정적 분석/문자열 덤프 난이도를 올리는 용도다. 핵심 비밀은 서버/플랫폼에 둔다.
    /// </summary>
    public static class StringObfuscator
    {
        // 빌드 시 교체 가능한 키(다층 키 분산 권장)
        static readonly byte[] K = Encoding.UTF8.GetBytes("SH$7kP!2mQ9xZ#4vL8nR@1cD6wF0tY5hJ");

        public static string Enc(string plain)
        {
            if (plain == null) return null;
            byte[] b = Encoding.UTF8.GetBytes(plain);
            for (int i = 0; i < b.Length; i++) b[i] = (byte)(b[i] ^ K[i % K.Length] ^ (byte)(i * 31));
            return Convert.ToBase64String(b);
        }

        public static string Dec(string enc)
        {
            if (string.IsNullOrEmpty(enc)) return enc;
            try
            {
                byte[] b = Convert.FromBase64String(enc);
                for (int i = 0; i < b.Length; i++) b[i] = (byte)(b[i] ^ K[i % K.Length] ^ (byte)(i * 31));
                return Encoding.UTF8.GetString(b);
            }
            catch { return string.Empty; }
        }
    }
}
