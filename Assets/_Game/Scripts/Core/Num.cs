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

        /// <summary>값과 목표를 적는다. 십만까지는 다 적고, 그 위로는 소수 둘째 자리까지만 적는다. 뒤에 붙는 0은 뺀다.</summary>
        public static string Format(double v) => Write(v, false);

        /// <summary>줄곧 오르내리는 수를 적는다. 폭이 출렁이지 않게 늘 네 자리로 맞춘다.</summary>
        public static string Live(double v) => Write(v, true);

        static string Write(double v, bool live)
        {
            if (double.IsNaN(v)) return "0";
            if (v < 0) return "-" + Write(-v, live);
            if (double.IsInfinity(v)) return "∞";
            if (v < 100000)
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
                : m >= 99.995 ? m.ToString(live ? "0.0" : "0.#", Inv)
                : m >= 9.9995 || !live ? m.ToString(live ? "0.00" : "0.##", Inv)
                : m.ToString("0.000", Inv);
            return digits + Units[u];
        }

        static string Power(double head, int e, string mark)
        {
            if (head >= 9.995) { head /= 10; e++; }
            return head.ToString("0.00", Inv) + mark + e;
        }

        public static string Mult(double v) => "×" + (v < 99.95 ? v.ToString(v < 9.995 ? "0.##" : "0.#", Inv) : Format(v));

        /// <summary>줄곧 오르내리는 곱.</summary>
        public static string LiveMult(double v) => "×" + (v < 99.95 ? v.ToString(v < 9.995 ? "0.00" : "0.0", Inv) : Live(v));

        public static string Percent(double v, int digits = 0) => (v * 100).ToString(digits == 0 ? "0" : "0.0", Inv) + "%";

        /// <summary>걸리는 시간이 줄어 빨라진 몫. 0.8배면 +25%다.</summary>
        public static string Faster(double time) => "+" + ((1 / time - 1) * 100).ToString("0", Inv) + "%";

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

        /// <summary>지나온 시간을 말로 적는다. 분보다 잘게 세지 않는다.</summary>
        public static string Span(double seconds)
        {
            long m = double.IsNaN(seconds) || seconds < 60 ? 0 : (long)(Math.Min(seconds, 3.6e9) / 60);
            return m < 60 ? Math.Max(1, m) + "분" : m % 60 == 0 ? m / 60 + "시간" : m / 60 + "시간 " + m % 60 + "분";
        }

        /// <summary>기다릴 시간. 한 시간을 넘기는 기다림은 재어 봐야 뜻이 없으므로 세지 않는다. 다 되기 전에 0이 뜨지 않게 올려 적는다.</summary>
        public static string Wait(double seconds) => seconds > 3600 ? "" : Time(Math.Ceiling(seconds));
    }
}
