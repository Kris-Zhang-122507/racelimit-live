"""Shared by lights.py, fiamap.py and posts.py."""
import json, os
def real(slug, n=0, **put): # what's known of the real places, kept apart from the circuits' files as an export writes those afresh (real.json; n: how many samples the lap has now)
    f = os.path.join(os.path.dirname(os.path.abspath(__file__)), "real.json"); R = json.load(open(f)) if os.path.exists(f) else {}; r = R.setdefault(slug, {"n": n})
    if put: r.update(put, n=n); open(f, "w").write("{\n" + ",\n".join(f'"{s}": ' + json.dumps(v, separators=(",", ":")) for s, v in sorted(R.items())) + "\n}\n")
    return {k: [round(x * n / r["n"]) % n if j % (2 if k == "lights" else 3) == 0 else x for j, x in enumerate(v)] if n and n != r["n"] else v for k, v in r.items() if k != "n"}
