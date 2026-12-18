using System;
using System.Reflection;
using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>읽기 전용 리플렉션 헬퍼. 기존 스크립트의 필드/프로퍼티/무인자 메서드 값을 float/bool로만 읽는다(쓰기 없음).</summary>
    public sealed class MemberReader
    {
        readonly Component target; readonly string name;
        FieldInfo f; PropertyInfo p; MethodInfo m; bool resolved, warned;

        public MemberReader(Component target, string name) { this.target = target; this.name = name; }
        public bool IsValid => target != null && !string.IsNullOrEmpty(name);

        public bool TryGetFloat(out float v)
        {
            v = 0f; object o;
            if (!TryGet(out o) || o == null) return false;
            try { if (o is bool b) { v = b ? 1f : 0f; return true; } v = Convert.ToSingle(o); return true; }
            catch { return false; }
        }
        public bool TryGetBool(out bool v)
        {
            v = false; float x; if (!TryGetFloat(out x)) return false; v = x > 0.5f; return true;
        }

        bool TryGet(out object o)
        {
            o = null;
            if (!IsValid) return false;
            if (!resolved)
            {
                resolved = true;
                const BindingFlags fl = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var t = target.GetType();
                f = t.GetField(name, fl); p = f == null ? t.GetProperty(name, fl) : null;
                if (f == null && (p == null || !p.CanRead)) { p = null; m = t.GetMethod(name, fl, null, Type.EmptyTypes, null); }
                if (f == null && p == null && m == null && !warned)
                { warned = true; Debug.LogWarning($"[Presentation] '{name}' 멤버를 {t.Name}에서 찾지 못했습니다(해당 연출만 스킵).", target); }
            }
            try
            {
                if (f != null) o = f.GetValue(target);
                else if (p != null) o = p.GetValue(target, null);
                else if (m != null) o = m.Invoke(target, null);
                else return false;
                return true;
            }
            catch { return false; }
        }
    }
}
