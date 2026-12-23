using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Maengnori.UI
{
    /// <summary>요소와 그 안의 것을 통째로 탁본 자국으로 바꾸는 필터. 글과 선이 돌에 새긴 것을 뜬 것처럼 흔들리고 닳는다.</summary>
    public sealed class Rub
    {
        static readonly List<Rub> All = new List<Rub>();

        /// <summary>칸을 긋는 선. 많이 닳아 군데군데 끊긴다.</summary>
        public static readonly Rub Line = new Rub(2.6f, 2.4f, 14, 5.05f, 0.44f);
        /// <summary>큰 글자.</summary>
        public static readonly Rub Big = new Rub(0.8f, 1.9f, 11, 2.75f, 0);
        /// <summary>읽어야 하는 작은 글자. 거의 닳지 않는다.</summary>
        public static readonly Rub Small = new Rub(0.4f, 1.1f, 11, 1.6f, 0) { _keep = 1 };
        /// <summary>색을 거두고 뜬다. 금빛으로 그려 둔 움직이는 그림에 쓴다.</summary>
        public static readonly Rub Gray = new Rub(0.4f, 1.2f, 11, 1.7f, 0) { _gray = true, _keep = 0.8f };
        /// <summary>찢은 종이의 가장자리.</summary>
        public static readonly Rub Torn = new Rub(5, 3, 0, -1, 0);

        static readonly int Scale = Shader.PropertyToID("_Scale"), Slow = Shader.PropertyToID("_Slow"), Fine = Shader.PropertyToID("_Fine"),
            Gain = Shader.PropertyToID("_Gain"), Cut = Shader.PropertyToID("_Cut"), Patch = Shader.PropertyToID("_Patch"), Keep = Shader.PropertyToID("_Keep"), Seed = Shader.PropertyToID("_Seed");

        readonly float _slow, _fine, _gain, _cut, _patch;
        FilterFunctionDefinition _def;
        bool _gray;
        float _keep;

        /// <param name="slow">느린 휘어짐의 크기(점).</param>
        /// <param name="fine">잔 떨림의 크기(점).</param>
        /// <param name="gain">닳는 세기. 0에서 1 사이의 결에 곱하고 cut을 뺀 만큼만 남는다.</param>
        /// <param name="patch">넓게 바랜 자리의 몫.</param>
        Rub(float slow, float fine, float gain, float cut, float patch)
        {
            _slow = slow;
            _fine = fine;
            _gain = gain;
            _cut = cut;
            _patch = patch;
            All.Add(this);
        }

        /// <summary>화면을 짜기 전에 재질을 건넨다.</summary>
        public static void Init(Material material)
        {
            foreach (var r in All) r.Make(material);
        }

        void Make(Material material)
        {
            if (_def != null) Object.Destroy(_def);
            _def = ScriptableObject.CreateInstance<FilterFunctionDefinition>();
            _def.hideFlags = HideFlags.HideAndDontSave;
            _def.filterName = "rub";
            _def.parameters = new[] { new FilterParameterDeclaration { name = "seed", interpolationDefaultValue = new FilterParameter(0f) } };
            _def.passes = new[] { new PostProcessingPass { material = material, passIndex = 0, parameterBindings = new ParameterBinding[0], applySettingsCallback = Fill } };
        }

        void Fill(MaterialPropertyBlock block, FilterPassContext at)
        {
            block.SetFloat(Scale, at.scaledPixelsPerPoint);
            block.SetFloat(Slow, _slow);
            block.SetFloat(Fine, _fine);
            block.SetFloat(Gain, _gain);
            block.SetFloat(Cut, _cut);
            block.SetFloat(Patch, _patch);
            block.SetFloat(Keep, _keep);
            block.SetFloat(Seed, at.filterFunction.GetParameter(0).floatValue);
        }

        /// <param name="seed">자리마다 다르게 주면 같은 자국이 되풀이되지 않는다.</param>
        public void On(VisualElement e, float seed)
        {
            if (_def == null) return;
            var f = new FilterFunction(_def);
            f.AddParameter(new FilterParameter(seed));
            var all = new List<FilterFunction>();
            if (_gray)
            {
                var gray = new FilterFunction(FilterFunctionType.Grayscale);
                gray.AddParameter(new FilterParameter(1f));
                all.Add(gray);
            }
            all.Add(f);
            e.style.filter = all;
        }
    }

    public static class RubExtensions
    {
        /// <summary>요소를 탁본으로 뜬다.</summary>
        public static T Rubbed<T>(this T e, Rub way, float seed = 0) where T : VisualElement
        {
            way.On(e, seed);
            return e;
        }
    }
}
