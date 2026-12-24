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
        /// <summary>찢은 종이의 가장자리.</summary>
        public static readonly Rub Torn = new Rub(5, 3, 0, -1, 0);
        /// <summary>돌에 붙인 젖은 종이. 옅어지는 자리가 흐려지지 않고 알갱이로 끊긴다.</summary>
        public static readonly Rub Wet = new Rub(4, 3, 0, -1, 0) { _bite = 6 };

        static readonly int Scale = Shader.PropertyToID("_Scale"), Slow = Shader.PropertyToID("_Slow"), Fine = Shader.PropertyToID("_Fine"),
            Gain = Shader.PropertyToID("_Gain"), Cut = Shader.PropertyToID("_Cut"), Patch = Shader.PropertyToID("_Patch"), Keep = Shader.PropertyToID("_Keep"), Bite = Shader.PropertyToID("_Bite"), Seed = Shader.PropertyToID("_Seed");

        readonly float _slow, _fine, _gain, _cut, _patch;
        FilterFunctionDefinition _def;
        float _keep, _bite;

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
            Sheets.Clear();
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
            block.SetFloat(Bite, _bite);
            block.SetFloat(Seed, at.filterFunction.GetParameter(0).floatValue);
        }

        /// <param name="seed">자리마다 다르게 주면 같은 자국이 되풀이되지 않는다.</param>
        public void On(VisualElement e, float seed)
        {
            if (_def == null) return;
            var f = new FilterFunction(_def);
            f.AddParameter(new FilterParameter(seed));
            var sheet = new Sheet(e, f);
            e.RegisterCallback<AttachToPanelEvent>(_ => Sheets.Add(sheet));
            e.RegisterCallback<DetachFromPanelEvent>(_ => Sheets.Remove(sheet));
            if (e.panel != null) Sheets.Add(sheet);
        }

        // ─── 숨은 것은 뜨지 않는다 ────────────────────────────────────

        static readonly List<Sheet> Sheets = new List<Sheet>();

        /// <summary>
        /// 엔진은 숨긴 요소의 필터도 매 프레임 그린다. 닫아 둔 창이 계속 그려지고, 필터 안에 겹친 필터는 이미 지운 그림을 찾다 오류를 낸다.
        /// 그래서 보이지 않게 된 것은 필터를 떼고, 다시 보이면 건다. 화면을 그리기 전에 프레임마다 부른다.
        /// </summary>
        public static void Tick()
        {
            foreach (var s in Sheets) s.Look();
        }

        sealed class Sheet
        {
            readonly VisualElement _e;
            readonly FilterFunction _way;
            bool _on;

            public Sheet(VisualElement e, FilterFunction way)
            {
                _e = e;
                _way = way;
            }

            public void Look()
            {
                bool seen = true;
                for (var e = _e; e != null && seen; e = e.hierarchy.parent) seen = e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.opacity > 0;
                if (seen == _on) return;
                _on = seen;
                // 엔진이 떼면서 건넨 목록을 비우므로 걸 때마다 새로 만든다
                _e.style.filter = seen ? new List<FilterFunction> { _way } : new StyleList<FilterFunction>(StyleKeyword.Null);
            }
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
