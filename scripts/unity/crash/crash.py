"""Crashes the player's car (the game's own RaceCar.cs, through Bridge.cs) into another car and into walls, with the Bullet
physics engine doing the contacts, and says how high it flew. Needs: pip install pybullet; mono.
  mcs -langversion:7.2 -out:/tmp/crash.exe ../sim/SimUnity.cs ../puffs/More.cs Bridge.cs ../../../unity/com.racelimit.game/Runtime/RaceCar.cs ../../../unity/com.racelimit.game/Runtime/RLSurface.cs
  python3 crash.py /tmp/crash.exe [-v]
The other car can't be moved, as in the game (it's driven by the race, not by physics)."""
import math, subprocess, sys
import pybullet as p
DT = 1 / 200; M = 800.0
b = subprocess.Popen(["mono", sys.argv[1]], stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, bufsize=1)
def ask(s): b.stdin.write(s + "\n"); b.stdin.flush(); return [float(x) for x in b.stdout.readline().split()]
# the 2026 car's solid shapes (CarShape.cs)
def shapes():
    ax, wr, half = 1.70, .352, .95; ck = ax - 1.55; S = []
    def box(h, y0, y1, z0, z1): S.append(("b", (h, (y1 - y0) / 2, (z1 - z0) / 2), (0, (y0 + y1) / 2, (z0 + z1) / 2), None))
    def bar(a, c, r): S.append(("c", (r, math.dist(a, c)), tuple((x + y) / 2 for x, y in zip(a, c)), tuple(y - x for x, y in zip(a, c))))
    box(.31, .30, .66, .80, 2.05); bar((0, .43, 1.9), (0, .39, 2.83), .12); box(.68, .30, .60, -1.01, .95); box(.2, .28, .55, -2.36, -.91)
    box(.15, .55, .88, -1.35, ck - .4); box(.27, .55, .74, ck - .45, ck + .5); box(.1, .8, 1.03, ck - .66, ck - .4)
    bar((-.82, .36, 2.73), (.82, .36, 2.73), .09); box(.57, .42, .96, -2.46, -1.93)
    for s in (-1, 1):
        for z in (ax, -ax): bar((s * .81, .42, z - wr + .14), (s * .81, .42, z + wr - .14), .14)
    return S
def quat_z_to(d):
    n = math.sqrt(sum(x * x for x in d)); d = [x / n for x in d]; ax = (-d[1], d[0], 0); c = d[2]; q = (ax[0], ax[1], 0, 1 + c); m = math.sqrt(sum(x * x for x in q)); return tuple(x / m for x in q)
def make_car(mass, com):
    t, h, r, l, pos, orn = [], [], [], [], [], []
    for k, dim, c, d in shapes():
        t.append(p.GEOM_BOX if k == "b" else p.GEOM_CAPSULE); h.append(dim if k == "b" else (1, 1, 1)); r.append(1 if k == "b" else dim[0]); l.append(1 if k == "b" else dim[1])
        pos.append(tuple(a - b_ for a, b_ in zip(c, com))); orn.append((0, 0, 0, 1) if d is None else quat_z_to(d))
    col = p.createCollisionShapeArray(shapeTypes=t, halfExtents=h, radii=r, lengths=l, collisionFramePositions=pos, collisionFrameOrientations=orn)
    return p.createMultiBody(mass, col)
def yawq(a): return (0, math.sin(a / 2), 0, math.cos(a / 2))
def rot(q, v): return p.rotateVector(q, v) if hasattr(p, "rotateVector") else p.multiplyTransforms((0, 0, 0), q, v, (0, 0, 0, 1))[0]
def run(v0, other=None, wall=None, step=None, drop=None, ctl=(0.3, 0, 0), secs=3.0, trace=False):
    """other: (dx, dz, yaw deg, speed, lift, sideways speed); wall: (angle deg to the car's path, metres ahead)"""
    p.resetSimulation(); p.setTimeStep(DT); p.setGravity(0, 0, 0); r = ask("NEW 6"); com, dep = r[:3], r[3]
    # (Unity's push-out speed: Bullet's is a share of the overlap each step, so the share is set to match a 5 cm overlap)
    erp = min(.2, dep * DT / .05); p.setPhysicsEngineParameter(numSolverIterations=30, contactERP=erp, erp=erp, restitutionVelocityThreshold=.5)
    g = p.createMultiBody(0, p.createCollisionShape(p.GEOM_BOX, halfExtents=(400, .5, 400)), basePosition=(0, -.5, 0))
    me = make_car(M, com); p.resetBasePositionAndOrientation(me, (com[0], com[1] - .02, com[2]), (0, 0, 0, 1)); p.resetBaseVelocity(me, (0, 0, v0), (0, 0, 0))
    p.changeDynamics(me, -1, localInertiaDiagonal=(1100, 1150, 260), lateralFriction=.4, restitution=.33, linearDamping=0, angularDamping=.05, contactProcessingThreshold=0)
    oth = w = st = None
    if step: # the ground steps up by step[1] metres, step[0] ahead
        ask(f"STEP {step[0]} {step[1]}"); st = p.createMultiBody(0, p.createCollisionShape(p.GEOM_BOX, halfExtents=(400, .5, 400)), basePosition=(0, step[1] - .5, step[0] + 400))
    if drop: # dropped from the air: height, pitch and roll (deg)
        p.resetBasePositionAndOrientation(me, (com[0], com[1] + drop[0], com[2]), p.getQuaternionFromEuler((math.radians(drop[1]), 0, math.radians(drop[2])))); p.resetBaseVelocity(me, (0, 0, v0), (0, 0, 0))
    if other:
        dx, dz, yw, sp, lift, sv = other; oth = make_car(1e7, com); oq = yawq(math.radians(yw)); op = [dx + com[0], com[1] + lift, dz + com[2]]
        p.changeDynamics(oth, -1, localInertiaDiagonal=(1e8, 1e8, 1e8), lateralFriction=.4, restitution=.33, linearDamping=0, angularDamping=0)
        f = rot(oq, (0, 0, 1)); ov = (f[0] * sp + sv, 0, f[2] * sp)
    if wall:
        a = math.radians(wall[0]); wq = yawq(-a if wall[0] < 90 else math.pi / 2); nrm = rot(wq, (1, 0, 0)); face = wall[1]
        w = p.createMultiBody(0, p.createCollisionShape(p.GEOM_BOX, halfExtents=(.5, 1.0, 200)), basePosition=(nrm[0] * .5, .8, face + nrm[2] * .5), baseOrientation=wq); p.changeDynamics(w, -1, lateralFriction=.6, restitution=.36)
    base = (step[1] if step else 0); landed = not drop
    top = vup = tilt = 0; touched = set(); cons = []; flew = 0
    for k in range(int(secs / DT)):
        if oth is not None: p.resetBasePositionAndOrientation(oth, op, oq); p.resetBaseVelocity(oth, ov, (0, 0, 0))
        pos, q = p.getBasePositionAndOrientation(me); v, av = p.getBaseVelocity(me); o = [a - c for a, c in zip(pos, rot(q, com))]
        r = ask(" ".join(repr(float(x)) for x in (*o, *q, *v, *av, *ctl, len(cons), *[x for c in cons for x in c])))
        F, T, v, av = r[0:3], r[3:6], r[6:9], r[9:12]
        if any(abs(x) > 1e-6 for x in r[12:15]): pos = [a + b_ for a, b_ in zip(pos, r[12:15])]; p.resetBasePositionAndOrientation(me, pos, q)
        r = r[:12] + r[15:]
        v = [v[i] + (F[i] / M - (9.81 if i == 1 else 0)) * DT for i in range(3)]; loc = rot(p.invertTransform((0, 0, 0), q)[1], T); I = (1100, 1150, 260); dw = rot(q, [loc[i] / I[i] * DT for i in range(3)]); av = [av[i] + dw[i] for i in range(3)]
        m = math.sqrt(sum(x * x for x in av));  av = [x * min(1, 20 / m) if m else 0 for x in av]
        p.resetBaseVelocity(me, v, av); p.stepSimulation()
        if oth is not None: op = [op[i] + ov[i] * DT for i in range(3)]
        now = set(); cons = []
        for what, bd in ((0, g), (0.5, st), (1, w), (2, oth)):
            if bd is None: continue
            cp = [c for c in p.getContactPoints(me, bd) if c[9] > 0]
            if not cp: continue
            now.add(what); tot = sum(c[9] for c in cp); im = [sum(c[7][i] * c[9] * DT for c in cp) for i in range(3)]; pt = [sum(c[5][i] * c[9] for c in cp) / tot for i in range(3)]; nn = [sum(c[7][i] * c[9] for c in cp) / tot for i in range(3)]
            rv = [v[i] - (ov[i] if what == 2 else 0) for i in range(3)]; cons.append((0 if what in touched else 1, int(what), *im, *rv, *pt, *nn))
        touched = now
        pos, q = p.getBasePositionAndOrientation(me); v2, av2 = p.getBaseVelocity(me); u = rot(q, (0, 1, 0))
        if not landed and k > 20 and v2[1] >= -.2: landed = True # (for a drop: how high it goes after landing)
        if not landed: continue
        top = max(top, pos[1] - com[1] - base); vup = max(vup, v2[1]); tilt = max(tilt, math.degrees(math.acos(max(-1, min(1, u[1])))))
        if r[12] == 0: flew += DT
        if trace and (k < 200 and (cons or k % 20 == 0)): print(f"   t{k*DT:5.2f} y {pos[1]-com[1]:5.2f} vy {v2[1]:6.2f} w {av2[0]:5.1f} {av2[2]:5.1f} v {v2[2]:5.1f} F {F[1]/M/9.81:6.1f} g down {int(r[12])}", [(int(c[0]), c[1], round(c[2] / M, 1), round(c[3] / M, 1), round(c[4] / M, 1)) for c in cons])
    return top, vup, tilt, flew, r[13], v2
CASES = []
for dv in (4, 10, 20, 35):
    for dx in (0, .8, 1.6): CASES.append((f"run into the back of a car, {dv*3.6:.0f} km/h faster, {dx} m to one side", dict(v0=60, other=(dx, 6.5, 0, 60 - dv, 0, 0))))
for dv in (4, 10, 20): CASES.append((f"the same while braking, {dv*3.6:.0f} km/h", dict(v0=60, other=(.8, 7, 0, 58 - dv, 0, 0), ctl=(0, 1, 0))))
for lift in (-.05, .05, .1): CASES.append((f"the other car {lift*100:+.0f} cm (a kerb), 54 km/h, wheel to wheel", dict(v0=60, other=(1.6, 6.5, 0, 45, lift, 0))))
for sv in (1.5, 4, 8):
    for dz in (0, 1.2, 2.6): CASES.append((f"side by side, it comes across at {sv*3.6:.0f} km/h, {dz} m ahead", dict(v0=60, other=(2.4, dz, 0, 60, 0, -sv))))
for sp in (15, 30, 50):
    for dx in (0, 1.6): CASES.append((f"into a car stopped sideways at {sp*3.6:.0f} km/h", dict(v0=sp, other=(dx, 8, 90, 0, 0, 0))))
for dv in (5, 15, 30):
    for dx in (0, 1.2): CASES.append((f"hit from behind, {dv*3.6:.0f} km/h faster, {dx} m to one side", dict(v0=40, other=(dx, -6.5, 0, 40 + dv, 0, 0), secs=2)))
for a in (12, 30, 60, 90):
    for sp in (20, 45, 75): CASES.append((f"wall at {a} degrees, {sp*3.6:.0f} km/h", dict(v0=sp, wall=(a, 8))))
for h in (.05, .1, .2, .28, .4):
    for sp in (15, 40, 75): CASES.append((f"the ground steps up {h*100:.0f} cm, {sp*3.6:.0f} km/h", dict(v0=sp, step=(8, h))))
for h, a, b_ in ((.4, 0, 0), (.6, 12, 0), (.6, -12, 0), (.8, 25, 0), (.8, 0, 25), (.8, 15, 30), (1.2, 0, 0)):
    for sp in (20, 60): CASES.append((f"lands from {h} m, nose {a} deg, roll {b_} deg, {sp*3.6:.0f} km/h", dict(v0=sp, drop=(h, a, b_))))
def many(n, seed=1):
    """random crashes: every angle, speed and side, some of them on a kerb"""
    import random; R = random.Random(seed); out = []
    for _ in range(n):
        v = R.uniform(8, 85); ctl = R.choice([(0.5, 0, 0), (0, 1, 0), (1, 0, 0), (0.3, 0, R.uniform(-1, 1))]); t = R.random()
        if t < .25: k = dict(v0=v, wall=(R.uniform(8, 90), 6), ctl=ctl); n_ = f"wall {k['wall'][0]:.0f} deg {v*3.6:.0f} km/h"
        else:
            if t < .5: o = (R.uniform(-1.9, 1.9), 6.5, R.gauss(0, 12), v - R.uniform(2, min(v, 40)), R.uniform(-.08, .12), 0); w = "into the back"
            elif t < .7: o = (R.uniform(-1.9, 1.9), -6.5, R.gauss(0, 12), v + R.uniform(2, 35), R.uniform(-.08, .12), 0); w = "hit from behind"
            elif t < .85: s = R.choice((-1, 1)); o = (2.5 * s, R.uniform(-4, 4), R.gauss(0, 8), v, R.uniform(-.08, .12), -s * R.uniform(1, 9)); w = "from the side"
            else: o = (R.uniform(-2, 2), 9, R.uniform(0, 360), 0, R.uniform(-.08, .12), 0); w = "into a stopped car"
            k = dict(v0=v, other=o, ctl=ctl); n_ = w + " " + " ".join(f"{x:.2f}" for x in o) + f" at {v:.0f}"
        out.append((n_, k))
    return out
if __name__ == "__main__":
    p.connect(p.DIRECT); bad = 0; worst = 0; v = "-v" in sys.argv
    if "-many" in sys.argv: CASES = many(int(sys.argv[sys.argv.index("-many") + 1]))
    for n, k in CASES:
        r = run(**k); high = r[0]; worst = max(worst, high); f = high > .5 or r[2] > 45; bad += f
        if v or f or "-many" not in sys.argv: print(f"{'FLEW ' if f else 'ok   '} up {high:5.2f} m  {r[1]:5.1f} m/s  tilt {r[2]:4.0f} deg  off the ground {r[3]:4.2f} s  hit {r[4]:4.1f}  {n}")
    print(f"{bad} of {len(CASES)} hits threw the car (more than half a metre up, or over 45 degrees); highest {worst:.2f} m")
