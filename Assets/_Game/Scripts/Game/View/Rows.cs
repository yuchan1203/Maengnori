using Unity.Collections;
using UnityEngine;

namespace Maengnori
{
    /// <summary>
    /// 한꺼번에 그리는 것들의 자료를 셰이더에 넘기는 표. 웹에서는 정점 셰이더가 버퍼를 읽지 못해 어디서나 텍스처에 담는다.
    /// 하나가 화소 셋(float 열둘)이고 한 줄에 예순넷씩 놓인다. 읽는 쪽은 Maengnori.hlsl의 ROW다.
    /// </summary>
    public sealed class Rows<T> where T : struct
    {
        const int Wide = 64, Texels = 3;

        readonly Texture2D _tex;

        public Rows(string label, int max)
        {
            _tex = new Texture2D(Wide * Texels, (max + Wide - 1) / Wide, TextureFormat.RGBAFloat, false, true)
                { name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        }

        public Texture Texture => _tex;

        public void Set(T[] from, int count)
        {
            NativeArray<T>.Copy(from, _tex.GetPixelData<T>(0), count);
            _tex.Apply(false, false);
        }

        public void Dispose() => Object.Destroy(_tex);
    }
}
