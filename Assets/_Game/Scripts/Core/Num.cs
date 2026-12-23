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
            if (Scientific) return Power(v / Math.Pow(10, e), e, "e");

            int u = Math.Min(e / 4, Units.Length - 1);
            double m = v / Math.Pow(10, 4.0 * u);
            if (m >= 9999.5 && u < Units.Length - 1)
            {
                u++;
                m /= 10000;
            }
            // 단위를 다 쓴 뒤로는 거듭제곱만 적는다. 단위까지 붙이면 상점 칸을 넘친다
            if (m >= 1e6) return Power(v / Math.Pow(10, e), e, "×10^");
            // 반올림해서 자릿수가 하나 늘 값은 미리 다음 칸으로 넘긴다
            string digits = m >= 999.95 ? m.ToString("#,##0", Inv)
                : m >= 99.995 ? m.ToString("0.0", Inv)
                : m >= 9.9995 ? m.ToString("0.00", Inv)
                : m.ToString("0.000", Inv);
            return digits + Units[u];
        }

        static string Power(double head, int e, string mark)
        {
            if (head >= 9.995) { head /= 10; e++; }
            return head.ToString("0.00", Inv) + mark + e;
        }

        public static string Mult(double v)
        {
            if (v < 9.995) return "×" + v.ToString("0.00", Inv);
            if (v < 99.95) return "×" + v.ToString("0.0", Inv);
            return "×" + Format(v);
        }

        public static string Percent(double v, int digits = 0) => (v * 100).ToString(digits == 0 ? "0" : "0.0", Inv) + "%";

        /// <summary>줄어드는 몫. 0.8이면 -20%다.</summary>
        public static string Less(double v) => v >= 0.9995 ? "0%" : "-" + ((1 - v) * 100).ToString("0", Inv) + "%";

        /// <summary>짧은 동안.</summary>
        public static string Seconds(double v) => v.ToString("0.#", Inv) + "초";

        /// <summary>시계처럼 적는다. 한 시간이 넘으면 1:23:45, 아니면 3:20.</summary>
        public static string Time(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds)) seconds = 0;
            if (double.IsInfinity(seconds)) return "…";
            long s = (long)seconds;
            return s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }

        /// <summary>기다릴 시간. 하룻밤을 넘기는 기다림은 재어 봐야 뜻이 없으므로 세지 않는다.</summary>
        public static string Wait(double seconds) => seconds > 36000 ? "" : Time(seconds);
    }
}
