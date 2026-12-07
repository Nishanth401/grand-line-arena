using UnityEngine;

namespace GrandLine {
    public static class CombatRules {
        public const float ArenaRadius = 11.5f;
        public static float Damage(float amount, bool guarded, bool invulnerable) => invulnerable ? 0 : amount * (guarded ? .22f : 1f);
        public static bool InRange(Vector3 a, Vector3 b, float range) { a.y=b.y=0; return (a-b).sqrMagnitude <= range*range; }
        public static Vector3 Clamp(Vector3 position) { var flat=new Vector2(position.x,position.z); flat=Vector2.ClampMagnitude(flat,ArenaRadius);return new Vector3(flat.x,0,flat.y); }
    }
}
