using System;
using System.Runtime.InteropServices;

namespace Maengnori
{
    /// <summary>
    /// 브라우저에서 돌 때만 다른 것. 닫을 창이 없고, 탭이 가려지면 프레임이 멎고, 기록은 브라우저가 맡는다.
    /// 브라우저에 시키는 일은 Web.jslib에 있다.
    /// </summary>
    public static class Web
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool On => true;

        static Action _left;

        /// <summary>탭이 가려지거나 닫히기 직전에 부를 일. 가려진 동안에는 소리도 함께 멎는다.</summary>
        public static void Watch(Action left)
        {
            _left = left;
            PageWatch(Left);
        }

        [AOT.MonoPInvokeCallback(typeof(Action))]
        static void Left() => _left?.Invoke();

        /// <summary>지금 소리가 나는가. 브라우저는 처음 누를 때까지 소리를 막는다.</summary>
        public static bool Hears => PageHears() != 0;

        /// <summary>전체 화면을 켜고 끈다. 브라우저는 방금 누른 것이 있을 때에만 켜 준다.</summary>
        public static void Full(bool on) => PageFull(on ? 1 : 0);

        /// <summary>캔버스가 쥘 칸 수의 한도. 0이면 화면이 가진 만큼 다 쓴다.</summary>
        public static void Cells(float most) => PageCells(most);

        /// <summary>되풀이하는 소리의 이음매를 잇는다. 소리를 틀기 전에 한 번 부른다.</summary>
        public static void Mend() => PageMend();

        /// <summary>모든 소리에서 이 높이(Hz) 위를 걷어 낸다. 유니티의 저역 통과 필터는 웹에서 돌지 않는다.</summary>
        public static void Muffle(float hz) => PageMuffle(hz);

        /// <summary>그림 한 장을 파일로 내려받게 한다. 아래 줄부터 담긴 RGBA를 넘긴다. 압축하고 건네는 일은 브라우저가 뒤에서 한다.</summary>
        public static bool Give(string name, byte[] pixels, int wide, int high) => PageGive(name, pixels, wide, high) != 0;

        public static bool Has(string key) => PageRead(key) != null;
        public static string Read(string key) => PageRead(key);
        public static bool Write(string key, string text) => PageWrite(key, text) != 0;
        public static void Erase(string key) => PageErase(key);

        [DllImport("__Internal")] static extern void PageWatch(Action left);
        [DllImport("__Internal")] static extern int PageHears();
        [DllImport("__Internal")] static extern void PageFull(int on);
        [DllImport("__Internal")] static extern void PageCells(float most);
        [DllImport("__Internal")] static extern void PageMend();
        [DllImport("__Internal")] static extern void PageMuffle(float hz);
        [DllImport("__Internal")] static extern int PageGive(string name, byte[] pixels, int wide, int high);
        [DllImport("__Internal")] static extern string PageRead(string key);
        [DllImport("__Internal")] static extern int PageWrite(string key, string text);
        [DllImport("__Internal")] static extern void PageErase(string key);
#else
        /// <summary>에디터에서는 SessionState의 maengnori.web을 켜면 웹의 배치와 셈을 볼 수 있다.</summary>
        public static bool On =>
#if UNITY_EDITOR
            UnityEditor.SessionState.GetBool("maengnori.web", false);
#else
            false;
#endif

        public static bool Hears => true;
        public static void Watch(Action left) { }
        public static void Full(bool on) { }
        public static void Cells(float most) { }
        public static void Mend() { }
        public static void Muffle(float hz) { }
        public static bool Give(string name, byte[] pixels, int wide, int high) => false;
        public static bool Has(string key) => false;
        public static string Read(string key) => null;
        public static bool Write(string key, string text) => false;
        public static void Erase(string key) { }
#endif
    }
}
