using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>침묵석, 깨진 조각, 얼음꽃과 새싹.</summary>
    public sealed class StoneView : MonoBehaviour
    {
        static readonly int IdCrack = Shader.PropertyToID("_Crack"), IdHit = Shader.PropertyToID("_Hit"), IdColor = Shader.PropertyToID("_CrackColor"), IdQuiet = Shader.PropertyToID("_Quiet"), IdHitColor = Shader.PropertyToID("_HitColor");
        static readonly int IdEmit = Shader.PropertyToID("_EmitGain"), IdEmitColor = Shader.PropertyToID("_Emit"), IdFade = Shader.PropertyToID("_Fade");

        GameHost _host;
        readonly Mesh[] _rocks = new Mesh[4];
        Mesh _shard, _ice, _bud;
        Transform _stone;
        MeshRenderer _renderer;
        MeshFilter _filter;
        MaterialPropertyBlock _props;
        int _shownAct = -1, _shownStone = -1;
        float _rise, _hit, _shake, _crack, _quiet, _spark, _hpShown = 1;

        sealed class Shard
        {
            public Transform T;
            public Vector3 V, Spin;
            public float Life;
        }
        readonly List<Shard> _shards = new List<Shard>();
        readonly Stack<Transform> _pool = new Stack<Transform>();

        sealed class Seasonal
        {
            public GameObject Go;
            public MeshRenderer R;
            public float Grow;
            public int Kind;
            public float Hit;
        }
        readonly List<Seasonal> _targets = new List<Seasonal>();

        public Vector3 Position => _stone != null ? _stone.position : Vector3.zero;

        public void Init(GameHost host)
        {
            _host = host;
            _props = new MaterialPropertyBlock();
            _rocks[0] = MeshKit.Rock(11, new Vector3(1.05f, 1.55f, 1.0f), 9, 0.30f, true, 3, 0.75f);
            _rocks[1] = MeshKit.Rock(23, new Vector3(0.95f, 1.95f, 0.92f), 10, 0.32f, true, 3, 0.8f);
            _rocks[2] = MeshKit.Rock(37, new Vector3(1.10f, 2.05f, 1.02f), 11, 0.32f, true, 3, 0.85f);
            _rocks[3] = MeshKit.Rock(53, new Vector3(1.02f, 2.5f, 0.98f), 12, 0.33f, true, 3, 0.9f);
            _shard = MeshKit.Rock(71, new Vector3(1, 0.8f, 0.9f), 9, 0.45f);
            _ice = Ice();
            _bud = Bud();
            var go = new GameObject("Silence Stone");
            go.transform.SetParent(transform, false);
            _stone = go.transform;
            _filter = go.AddComponent<MeshFilter>();
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = host.Art.stone;
            Plain(_renderer);
        }

        static void Plain(MeshRenderer r)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static Mesh Ice()
        {
            var b = new MeshBuilder();
            var rng = new Rng(5);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2 + rng.Range(-0.2f, 0.2f), tilt = i == 0 ? 0 : rng.Range(0.25f, 0.75f), h = i == 0 ? 1.05f : rng.Range(0.45f, 0.85f);
                var dir = new Vector3(Mathf.Cos(a) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(a) * Mathf.Sin(tilt));
                b.Paint(Palette.Hex(0x9CC4E8), 0.35f);
                Vector3 mid = dir * h * 0.72f;
                b.Cylinder(Vector3.down * 0.08f, mid, 0.10f, 0.085f, 6, false);
                b.Paint(Palette.Hex(0xDCEEFF), 0.9f);
                b.Cylinder(mid, dir * h, 0.085f, 0.0f, 6, false);
            }
            return b.Build("IceFlower");
        }

        static Mesh Bud()
        {
            var b = new MeshBuilder();
            var path = new List<Vector3>();
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                path.Add(new Vector3(Mathf.Sin(t * 2.4f) * 0.10f, t * 0.72f - 0.05f, Mathf.Cos(t * 1.7f) * 0.06f));
            }
            b.Paint(Palette.Hex(0x4F8F5F), 0.12f);
            b.Tube(path, t => Mathf.Lerp(0.045f, 0.025f, t), 6);
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                b.Paint(Palette.Hex(0x7CCB86), 0.3f);
                b.Surface(4, 8, (u, v) =>
                {
                    float w = Mathf.Sin(v * Mathf.PI) * 0.13f;
                    float x = (u * 2 - 1) * w;
                    return path[10] + new Vector3(side * v * 0.36f, Mathf.Sin(v * 1.9f) * 0.26f - Mathf.Abs(x) * 0.5f, x);
                });
            }
            b.Paint(Palette.Hex(0xBFF0B8), 1f);
            b.Ball(path[10] + Vector3.up * 0.06f, Vector3.one * 0.06f, 6);
            return b.Build("Sprout");
        }

        public void OnEvent(in GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.StoneHit:
                    // 조건에 맞는 타격은 금빛으로 달아오르며 불티가 튀고, 빗맞은 타격은 흐린 고리만 번진다
                    bool good = e.Index > 0;
                    float power = Mathf.Clamp01((float)(e.Value * 60));
                    _hit = Mathf.Max(_hit, good ? 0.5f + power * 0.5f : 0.15f);
                    _shake = Mathf.Max(_shake, good ? 0.3f + power : 0.2f);
                    if (_spark > 0) break;
                    float r = _host.Game.StoneRadius;
                    _spark = good ? 0.16f : 0.45f;
                    if (good)
                    {
                        // 보는 쪽 물가에서 튀어야 돌에 가리지 않는다
                        float a = Random.Range(-2.7f, -0.4f);
                        var from = new Vector3(e.X + Mathf.Cos(a) * r, r * 0.45f, e.Y + Mathf.Sin(a) * r);
                        _host.Lake.Burst(from, 7 + (int)(power * 9), 2.6f, HitColor * 2.2f, 0.12f, 0.6f);
                    }
                    else _host.Lake.AddRing(new Vector2(e.X, e.Y), r * 0.9f, r * 1.8f, 0.45f, 0.05f, 0.2f, Palette.Lin(Palette.Wash) * 0.8f);
                    break;
                case GameEventKind.StoneBroken: Break(new Vector3(e.X, 0, e.Y), e.Index); break;
                case GameEventKind.SilenceWave: _quiet = 1; break;
                case GameEventKind.StoneRises:
                    _rise = 0;
                    break;
            }
        }

        void Break(Vector3 at, int index)
        {
            float size = _host.Game.StoneRadius;
            for (int i = 0; i < 22; i++)
            {
                Transform t;
                if (_pool.Count > 0) { t = _pool.Pop(); t.gameObject.SetActive(true); }
                else
                {
                    var go = new GameObject("Shard");
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = _shard;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = _host.Art.stone;
                    Plain(r);
                    t = go.transform;
                }
                var dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y);
                t.position = at + Vector3.Scale(dir, new Vector3(size * 0.7f, size * 1.5f, size * 0.7f));
                t.rotation = Random.rotation;
                t.localScale = Vector3.one * size * Random.Range(0.16f, 0.46f);
                _props.Clear();
                _props.SetFloat(IdCrack, 0.9f);
                _props.SetFloat(IdHit, 1);
                _props.SetColor(IdColor, CrackColor());
                _props.SetColor(IdHitColor, HitColor);
                t.GetComponent<MeshRenderer>().SetPropertyBlock(_props);
                _shards.Add(new Shard { T = t, V = dir * Random.Range(1.6f, 4.6f) + Vector3.up * Random.Range(1.5f, 3.8f), Spin = Random.onUnitSphere * Random.Range(120, 420), Life = 0 });
            }
        }

        // 맞은 빛은 계절이 바뀌어도 금빛이다. 금의 색을 따라가면 여름에는 붉게 번쩍여 잘못된 것처럼 보인다
        static Color HitColor => Palette.Lin(Palette.Gold) * 1.3f;

        Color CrackColor()
        {
            int act = Mathf.Min(_host.Game.Perm.act, 4);
            return Color.Lerp(Palette.Lin(Palette.Gold), Palette.Lin(Palette.Tones[act]), 0.45f) * 1.25f;
        }

        public void Tick(float dt)
        {
            var g = _host.Game;
            _hit = Mathf.Max(0, _hit - dt * 3.2f);
            _shake = Mathf.Max(0, _shake - dt * 4f);
            _quiet = Mathf.Max(0, _quiet - dt * 0.7f);
            _spark -= dt;

            bool on = g.StoneActive;
            if (on && (_shownAct != g.Perm.act || _shownStone != g.Perm.stones))
            {
                _shownAct = g.Perm.act;
                _shownStone = g.Perm.stones;
                _filter.sharedMesh = _rocks[_shownStone];
                _rise = 0;
                _crack = 0;
                _hpShown = 0;
                _stone.rotation = Quaternion.Euler(0, _shownAct * 71 + _shownStone * 133, 0);
            }
            _stone.gameObject.SetActive(on);
            if (on)
            {
                // 누각을 보는 동안에는 기다렸다가, 호수로 돌아왔을 때 솟아오른다
                if (!_host.Story.Due) _rise = Mathf.MoveTowards(_rise, 1, dt / 2.6f);
                var s = g.StonePosition(g.Perm.stones);
                float r = g.StoneRadius;
                float e = 1 - Mathf.Pow(1 - _rise, 3);
                float depth = Mathf.Lerp(-3.4f * r, 0.18f * r, e);
                var jitter = _shake > 0.01f && !g.Data.settings.reduceMotion ? Random.insideUnitSphere * _shake * 0.022f : Vector3.zero;
                _stone.position = new Vector3(s.x, depth, s.y) + jitter;
                _stone.localScale = Vector3.one * r;
                _crack = Mathf.Lerp(_crack, (float)g.StoneProgress, 1 - Mathf.Exp(-dt * 4));
                _hpShown = Mathf.Lerp(_hpShown, 1 - (float)g.StoneProgress, 1 - Mathf.Exp(-dt * 6));
                _props.Clear();
                _props.SetFloat(IdCrack, Mathf.Clamp01(_crack));
                _props.SetFloat(IdHit, _hit);
                _props.SetFloat(IdQuiet, _quiet);
                _props.SetColor(IdColor, CrackColor());
                _props.SetColor(IdHitColor, HitColor);
                _renderer.SetPropertyBlock(_props);
                var at = new Vector2(s.x, s.y);
                _host.Lake.Extra.Add(new LakeView.Decal { At = at, Size = r * 2.6f, Kind = 1, Value = 0, Color = Palette.StoneShade, Power = 0.9f * e });
                _host.Lake.Extra.Add(new LakeView.Decal { At = at, Size = r * 1.72f, Kind = 2, Value = _hpShown, Color = CrackColor(), Power = (0.8f + _hit) * e });
                if (_crack > 0.02f)
                    _host.Lake.Extra.Add(new LakeView.Decal { At = at, Size = r * (2.2f + _hit), Kind = 3, Value = 0, Color = CrackColor(), Power = (_crack * 0.35f + _hit * 0.5f) * e });
                if (_rise < 1 && Random.value < dt * 14)
                    _host.Lake.AddRing(at, r * 0.6f, r * 3.6f, 1.6f, 0.07f, 0.9f, Palette.Lin(Palette.Wash) * 1.4f);
            }

            for (int i = _shards.Count - 1; i >= 0; i--)
            {
                var s = _shards[i];
                s.Life += dt;
                s.V += Vector3.down * 9.5f * dt;
                var p = s.T.position;
                bool above = p.y > 0;
                p += s.V * dt;
                if (above && p.y <= 0)
                {
                    _host.Lake.AddRing(new Vector2(p.x, p.z), 0.05f, 0.9f, 0.8f, 0.05f, 0.7f, Palette.Lin(0xFFD9A0) * 0.7f);
                    _host.Lake.Burst(new Vector3(p.x, 0.05f, p.z), 4, 1.4f, Palette.Lin(0xFFD9A0) * 1.4f, 0.07f, 0.5f);
                    s.V *= 0.25f;
                }
                if (p.y < 0) s.V = Vector3.Lerp(s.V, Vector3.down * 0.5f, dt * 4);
                s.T.position = p;
                s.T.Rotate(s.Spin * dt, Space.World);
                if (s.Life < 3.5f) continue;
                s.T.gameObject.SetActive(false);
                _pool.Push(s.T);
                _shards.RemoveAt(i);
            }
            UpdateSeasonal(g, dt);
        }

        void UpdateSeasonal(Game g, float dt)
        {
            int n = g.Run.targets.Count;
            while (_targets.Count < n)
            {
                var go = new GameObject("Season Target");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>();
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _host.Art.solid;
                Plain(r);
                _targets.Add(new Seasonal { Go = go, R = r, Kind = -1 });
            }
            for (int i = 0; i < _targets.Count; i++)
            {
                var v = _targets[i];
                bool on = i < n;
                if (v.Go.activeSelf != on) { v.Go.SetActive(on); v.Grow = 0; }
                if (!on) continue;
                var t = g.Run.targets[i];
                if (v.Kind != t.kind)
                {
                    v.Kind = t.kind;
                    v.Go.GetComponent<MeshFilter>().sharedMesh = t.kind == 0 ? _ice : _bud;
                }
                v.Grow = Mathf.MoveTowards(v.Grow, 1, dt / 1.2f);
                float p = Mathf.Clamp01(t.got / Mathf.Max(1, t.need));
                float e = 1 - Mathf.Pow(1 - v.Grow, 3);
                float size = t.kind == 0 ? 1.35f : Mathf.Lerp(1.05f, 1.8f, p);
                var at = new Vector3(t.x * g.LakeRadius, 0.02f, t.y * g.LakeRadius);
                v.Go.transform.position = at + Vector3.up * (Mathf.Sin(_host.ViewTime * 1.3f + i) * 0.02f);
                v.Go.transform.rotation = Quaternion.Euler(0, i * 77 + _host.ViewTime * (t.kind == 0 ? 6 : 0), Mathf.Sin(_host.ViewTime * 0.9f + i) * 3);
                v.Go.transform.localScale = Vector3.one * size * e;
                _props.Clear();
                Color c = Palette.Lin(t.kind == 0 ? Palette.Frost : Palette.Sprout);
                _props.SetColor(IdEmitColor, c);
                _props.SetFloat(IdEmit, 0.6f + p * 1.4f);
                v.R.SetPropertyBlock(_props);
                _host.Lake.Focus(new Vector2(at.x, at.z), 1.9f, 0.8f * e);
                _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(at.x, at.z), Size = 0.95f, Kind = 2, Value = p, Color = c, Power = 0.7f * e });
                _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(at.x, at.z), Size = 1.1f, Kind = 3, Value = 0, Color = c, Power = 0.22f * e });
            }
        }
    }
}
