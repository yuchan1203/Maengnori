using System;
using System.Globalization;

namespace Maengnori.Core
{
    /// <summary>만, 억, 조 … 무량대수까지 한국의 큰 수 단위로 적는다.</summary>
    public static class Num
    {
        public static readonly string[] Units =
        {
            "", "만", "억", "조", "경", "해", "자", "양", "구", "간", "정", "재", "극",
            "항하사", "아승기", "나유타", "불가사의", "무량대수"
        };

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static bool Scientific;

        public static string Format(double v)
        {
            if (double.IsNaN(v)) return "0";
            if (v < 0) return "-" + Format(-v);
            if (double.IsInfinity(v)) return "∞";
            if (v < 10000)
            {
                if (v >= 100 || v == Math.Floor(v)) return Math.Floor(v + 1e-9).ToString("#,##0", Inv);
                return (Math.Floor(v * 10 + 1e-9) / 10).ToString("0.#", Inv);
            }

            int e = (int)Math.Floor(Math.Log10(v) + 1e-12);
            if (Scientific) return (v / Math.Pow(10, e)).ToString("0.00", Inv) + "e" + e;

            int u = Math.Min(e / 4, Units.Length - 1);
            double m = v / Math.Pow(10, 4.0 * u);
            if (m >= 9999.5 && u < Units.Length - 1)
            {
                u++;
                m /= 10000;
            }
            if (m >= 1e6) return (m / Math.Pow(10, Math.Floor(Math.Log10(m)))).ToString("0.00", Inv)
                                 + "×10^" + (int)Math.Floor(Math.Log10(m)) + " " + Units[u];
            string digits = m >= 1000 ? m.ToString("#,##0", Inv)
                : m >= 100 ? m.ToString("0.0", Inv)
                : m >= 10 ? m.ToString("0.00", Inv)
                : m.ToString("0.000", Inv);
            return digits + Units[u];
        }

        public static string Mult(double v)
        {
            if (v < 10) return "×" + v.ToString("0.00", Inv);
            if (v < 100) return "×" + v.ToString("0.0", Inv);
            return "×" + Format(v);
        }

        public static string Percent(double v, int digits = 0) => (v * 100).ToString(digits == 0 ? "0" : "0.0", Inv) + "%";

        public static string Time(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds)) seconds = 0;
            if (double.IsInfinity(seconds) || seconds > 360000) return "아주 오래";
            long s = (long)seconds;
            if (s >= 3600) return $"{s / 3600}시간 {s % 3600 / 60}분";
            if (s >= 60) return $"{s / 60}분 {s % 60}초";
            return $"{s}초";
        }
    }
}
