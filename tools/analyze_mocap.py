"""Inspect supplied preset motion to select contact frames for combat clips."""
import json
from pathlib import Path

data = json.loads((Path(__file__).resolve().parent.parent / 'mocap-library.json').read_text())['clips']
clips = [('Boxing', 58, 73), ('Boxing', 73, 95), ('BigFrontKick', 76, 104),
         ('ShadowBoxing', 138, 202), ('SwordFight', 20, 80),
         ('SwordFight', 86, 112), ('EnergyBlast', 92, 186),
         ('EnergyBlast', 92, 208)]
for name, first, last in clips:
    rows = data[name]['frames']
    # Source actor faces -Y. The fist projection combines upper/forearm vectors;
    # the kick uses the sampled toe, relative to the hips.
    scores = []
    for f in range(first, last + 1):
        r = rows[f - 1]
        fists = [-(r[4][1] * .55 + r[5][1] * .45),
                 -(r[7][1] * .55 + r[8][1] * .45)]
        kick = max(r[1][1] - r[12][1], r[1][1] - r[16][1])
        scores.append((f, round(max(fists), 3), round(kick, 3)))
    peaks = sorted(scores, key=lambda s: s[2 if name == 'BigFrontKick' else 1], reverse=True)[:8]
    print(name, first, last, 'peaks:', sorted(peaks))
