namespace GrandLine {
 // Normalized contact points measured from the supplied mocap ranges in
 // tools/blender_bridge.py. Unity plays each clip over attackDuration, so these
 // fractions keep damage and VFX aligned when boss tempo changes.
 public static class CombatMotion {
  static readonly float[] Punch={.32f};
  static readonly float[] Combo={.35f};
  static readonly float[] Kick={.73f};
  static readonly float[] Mace={.68f};
  static readonly float[] Gatling={.10f,.34f,.66f,.91f};
  static readonly float[] BossGatling={.33f,.47f,.61f,.87f};
  static readonly float[] Blast={.77f};

  public static float[] Contacts(bool boss,string clip) {
   switch(clip) {
    case "Punch": return Punch;
    case "Combo": return Combo;
    case "Heavy": return boss?Mace:Kick;
    case "Gatling": return boss?BossGatling:Gatling;
    case "Finisher": case "Special": return Blast;
    default: return Punch;
   }
  }
 }
}
