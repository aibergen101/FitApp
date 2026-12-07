"""
Generates the app's looping videos (no internet, no licensing issues):
  - intro.mp4: animated background for the welcome screen (8 s)
  - <exercise_key>.mp4: technique animation for each built-in exercise (6 s, 2 reps)
All clips share the same format: 1280x720, 30 fps, H.264 (yuv420p), MP4, silent, seamless loop.

Usage: python tools/make_videos.py [key ...]      (needs Pillow, NumPy and ffmpeg on PATH)
"""
import math, os, subprocess, sys
from PIL import Image, ImageDraw, ImageFilter

W, H, FPS = 1280, 720, 30
SS = 2  # supersampling for smooth (anti-aliased) lines
OUT = os.path.join(os.path.dirname(__file__), "..", "src", "FitApp", "Assets", "Videos")

# Body segment lengths (world units)
TORSO, NECK, HEAD_R = 150, 12, 25
UPPER_ARM, FOREARM = 78, 74
THIGH, SHIN, FOOT = 106, 102, 32

NEAR = (245, 247, 250)
FAR = (138, 146, 160)
ACCENT = (79, 139, 255)
EQUIP = (255, 176, 32)
EQUIP_DARK = (150, 110, 40)
BENCH = (70, 78, 94)

# ---------------------------------------------------------------- math helpers
def P(x, y): return (float(x), float(y))
def add(a, b): return (a[0] + b[0], a[1] + b[1])
def lerp(a, b, t): return a + (b - a) * t
def lerpP(a, b, t): return (lerp(a[0], b[0], t), lerp(a[1], b[1], t))
def polar(origin, ang_deg, length):
    r = math.radians(ang_deg)
    return (origin[0] + math.cos(r) * length, origin[1] + math.sin(r) * length)
def dist(a, b): return math.hypot(a[0] - b[0], a[1] - b[1])

def ik(a, b, l1, l2, bend=1):
    """Two-bone inverse kinematics: joint between a and b. bend=+1/-1 picks the side."""
    d = min(dist(a, b), l1 + l2 - 0.01)
    d = max(d, abs(l1 - l2) + 0.01)
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    cos_a = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)
    off = math.acos(max(-1, min(1, cos_a)))
    t = ang + bend * off
    return (a[0] + math.cos(t) * l1, a[1] + math.sin(t) * l1)

def phase(t, period, shift=0.0):
    """0 -> 1 -> 0 smoothly over one period (cosine), so every clip loops seamlessly."""
    return (1 - math.cos(2 * math.pi * (t / period + shift))) / 2

# ---------------------------------------------------------------- scene model
class Scene:
    """Collects drawing commands in world coordinates (y up, floor at y=0)."""
    def __init__(self):
        self.cmds = []
    def limb(self, a, b, color, w):          self.cmds.append(("limb", a, b, color, w))
    def circle(self, c, r, color, fill=True): self.cmds.append(("circle", c, r, color, fill))
    def rect(self, x0, y0, x1, y1, color):    self.cmds.append(("rect", x0, y0, x1, y1, color))
    def poly(self, pts, color):               self.cmds.append(("poly", pts, color))
    def points(self):
        for c in self.cmds:
            if c[0] == "limb": yield c[1]; yield c[2]
            elif c[0] == "circle": yield (c[1][0] - c[2], c[1][1] - c[2]); yield (c[1][0] + c[2], c[1][1] + c[2])
            elif c[0] == "rect": yield (c[1], c[2]); yield (c[3], c[4])
            elif c[0] == "poly": yield from c[1]

def barbell(s, c, far=False):
    s.circle(c, 30, EQUIP_DARK if far else EQUIP)
    s.circle(c, 9, (40, 40, 40))

def dumbbell(s, c, color=EQUIP):
    s.limb((c[0] - 16, c[1]), (c[0] + 16, c[1]), color, 8)
    s.circle((c[0] - 16, c[1]), 12, color)
    s.circle((c[0] + 16, c[1]), 12, color)

def side_figure(s, hip, torso_ang, near_hand=None, far_hand=None, near_ankle=None, far_ankle=None,
                near_arm=None, far_arm=None, near_leg=None, far_leg=None,
                arm_bend=1, leg_bend=-1, near_toe_ang=0, far_toe_ang=0, head_tilt=0):
    """Side-view figure facing +x. Hands/ankles can be fixed (IK) or given as angles (FK).
    *_arm = (shoulder_angle, elbow_relative_angle); *_leg = (hip_angle, knee_relative_angle)."""
    shoulder = polar(hip, torso_ang, TORSO)
    neck = polar(shoulder, torso_ang + head_tilt, NECK)
    head = polar(neck, torso_ang + head_tilt, HEAD_R)

    def arm(hand, angles):
        if hand is not None:
            return ik(shoulder, hand, UPPER_ARM, FOREARM, arm_bend), hand
        a, e = angles
        elbow = polar(shoulder, a, UPPER_ARM)
        return elbow, polar(elbow, a + e, FOREARM)

    def leg(ankle, angles, toe_ang):
        if ankle is not None:
            knee = ik(hip, ankle, THIGH, SHIN, leg_bend)
        else:
            a, k = angles
            knee = polar(hip, a, THIGH)
            ankle = polar(knee, a + k, SHIN)
        return knee, ankle, polar(ankle, toe_ang, FOOT)

    fe, fh = arm(far_hand, far_arm or (-90, 0))
    fk, fa, ft = leg(far_ankle, far_leg or (-90, 0), far_toe_ang)
    ne, nh = arm(near_hand, near_arm or (-90, 0))
    nk, na, nt = leg(near_ankle, near_leg or (-90, 0), near_toe_ang)

    # far side first
    s.limb(shoulder, fe, FAR, 16); s.limb(fe, fh, FAR, 14)
    s.limb(hip, fk, FAR, 20); s.limb(fk, fa, FAR, 17); s.limb(fa, ft, FAR, 12)
    # body
    s.limb(hip, shoulder, NEAR, 30)
    s.limb(shoulder, neck, NEAR, 14)
    s.circle(head, HEAD_R, NEAR)
    # near side
    s.limb(hip, nk, NEAR, 20); s.limb(nk, na, NEAR, 17); s.limb(na, nt, NEAR, 12)
    s.limb(shoulder, ne, ACCENT, 17); s.limb(ne, nh, ACCENT, 15)
    s.circle(ne, 5, NEAR); s.circle(nk, 5, (200, 205, 215))
    return dict(shoulder=shoulder, head=head, near_hand=nh, far_hand=fh, near_elbow=ne)

def front_figure(s, base_y, arm_ang, elbow_bend=10, bent_over=False, lying=False):
    """Front view, arms symmetric. arm_ang: 0 = arms straight down, 90 = arms out to the sides."""
    if lying:
        # seen from the feet: torso is a short horizontal block on a bench, arms move up/out
        sy = base_y
        ls, rs = (-48, sy), (48, sy)
        s.rect(-70, sy - 40, 70, sy - 12, BENCH)
        s.limb(ls, rs, NEAR, 30)
        s.circle((0, sy + 8), HEAD_R * 0.9, NEAR)
        for side, sh in ((-1, ls), (1, rs)):
            a = 90 + side * (90 - arm_ang)  # 90 = up
            e = polar(sh, a, UPPER_ARM)
            h = polar(e, a + side * -elbow_bend, FOREARM)
            col = ACCENT if side > 0 else ACCENT
            s.limb(sh, e, col, 17); s.limb(e, h, col, 15)
            dumbbell(s, h)
        return
    if bent_over:
        hip_y, sh_y = base_y + THIGH + SHIN, base_y + THIGH + SHIN + 40
        head = (0, sh_y - 30)
    else:
        hip_y, sh_y = base_y + THIGH + SHIN, base_y + THIGH + SHIN + TORSO
        head = (0, sh_y + NECK + HEAD_R)
    lh, rh = (-26, hip_y), (26, hip_y)
    ls, rs = (-50, sh_y), (50, sh_y)
    for hp, foot_x in ((lh, -40), (rh, 40)):
        knee = (hp[0] * 1.2, base_y + SHIN)
        s.limb(hp, knee, NEAR, 20); s.limb(knee, (foot_x, base_y + 6), NEAR, 17)
        s.limb((foot_x, base_y + 6), (foot_x + (14 if foot_x > 0 else -14), base_y + 2), NEAR, 12)
    if bent_over:
        s.poly([ls, rs, rh, lh], (225, 228, 235))
    else:
        s.poly([ls, rs, rh, lh], NEAR)
    s.limb((0, sh_y), (0, head[1] - (HEAD_R if not bent_over else -HEAD_R)), NEAR, 14)
    s.circle(head, HEAD_R, NEAR)
    for side, sh in ((-1, ls), (1, rs)):
        a = -90 + side * arm_ang
        e = polar(sh, a, UPPER_ARM)
        h = polar(e, a + side * elbow_bend, FOREARM)
        s.limb(sh, e, ACCENT, 17); s.limb(e, h, ACCENT, 15)
        dumbbell(s, h)

def floor_props(s, extra=None):
    pass

# ---------------------------------------------------------------- exercises
def ex_squat(s, t):
    p = phase(t, 3)
    hip = lerpP(P(-8, THIGH + SHIN - 4), P(-78, 110), p)
    torso = lerp(86, 52, p)
    sh = polar(hip, torso, TORSO)
    bar = polar(sh, torso + 180 - 20, -4)
    bar = add(sh, (-10, 8))
    barbell(s, bar, far=True)
    side_figure(s, hip, torso, near_hand=add(bar, (4, 0)), far_hand=add(bar, (0, 0)),
                near_ankle=P(0, 0), far_ankle=P(6, 0), arm_bend=1, leg_bend=1)
    barbell(s, bar)

def ex_deadlift(s, t):
    p = phase(t, 3)
    hip = lerpP(P(-62, 118), P(-6, THIGH + SHIN - 3), p)
    torso = lerp(28, 88, p)
    sh = polar(hip, torso, TORSO)
    hand = (sh[0], max(sh[1] - UPPER_ARM - FOREARM + 2, 30))
    barbell(s, (hand[0], hand[1]), far=True)
    side_figure(s, hip, torso, near_hand=hand, far_hand=add(hand, (-3, 0)), near_ankle=P(0, 0), far_ankle=P(6, 0), leg_bend=1)
    barbell(s, hand)

def ex_romanian_deadlift(s, t):
    p = phase(t, 3)
    hip = lerpP(P(-6, THIGH + SHIN - 6), P(-52, THIGH + SHIN - 20), p)
    torso = lerp(87, 18, p)
    sh = polar(hip, torso, TORSO)
    hand = (sh[0] + 4, sh[1] - UPPER_ARM - FOREARM + 3)
    barbell(s, hand, far=True)
    side_figure(s, hip, torso, near_hand=hand, far_hand=add(hand, (-3, 0)), near_ankle=P(0, 0), far_ankle=P(6, 0), leg_bend=1)
    barbell(s, hand)

def ex_lunge(s, t):
    p = phase(t, 3)
    hip = lerpP(P(-14, THIGH + SHIN - 8), P(-20, 112), p)
    sh = polar(hip, 88, TORSO)
    hand_n = (sh[0] + 4, sh[1] - UPPER_ARM - FOREARM + 2)
    side_figure(s, hip, 88, near_hand=hand_n, far_hand=add(hand_n, (-4, 0)),
                near_ankle=P(72, 0), far_ankle=lerpP(P(-110, 18), P(-150, 22), p), far_toe_ang=-20 - 10 * p, leg_bend=1)
    dumbbell(s, (hand_n[0], hand_n[1] - 4))

def ex_calf_raise(s, t):
    p = phase(t, 3)
    s.rect(-60, 0, 80, 40, BENCH)
    toe = P(38, 40)
    ang = lerp(-12, 32, p)  # foot angle around the toe
    ankle = polar(toe, 180 + ang, FOOT)
    hip = (ankle[0] - 4, ankle[1] + SHIN + THIGH - 2)
    side_figure(s, hip, 90, near_arm=(-92, 4), far_arm=(-88, 4), near_ankle=ankle, far_ankle=add(ankle, (-5, 0)),
                near_toe_ang=ang, far_toe_ang=ang, leg_bend=1)

def ex_bench_press(s, t):
    p = phase(t, 3)
    s.rect(-250, 50, 20, 70, BENCH); s.rect(-200, 0, -186, 50, BENCH); s.rect(-20, 0, -6, 50, BENCH)
    hip = P(-10, 84)
    sh = polar(hip, 180, TORSO)
    hand = (sh[0] + 14, lerp(84 + UPPER_ARM + FOREARM - 4, 84 + 34, p))
    barbell(s, hand, far=True)
    side_figure(s, hip, 180, near_hand=hand, far_hand=add(hand, (-4, 0)), near_ankle=P(72, 0), far_ankle=P(80, 0),
                arm_bend=-1, leg_bend=1, head_tilt=0)
    barbell(s, hand)

def ex_incline_dumbbell_press(s, t):
    p = phase(t, 3)
    s.poly([(-20, 55), (10, 55), (-110, 205), (-140, 190)], BENCH); s.rect(-40, 0, -26, 55, BENCH)
    hip = P(-6, 76)
    torso = 128
    sh = polar(hip, torso, TORSO)
    hand = (sh[0] + lerp(8, 34, p), lerp(sh[1] + UPPER_ARM + FOREARM - 6, sh[1] + 28, p))
    side_figure(s, hip, torso, near_hand=hand, far_hand=add(hand, (-4, 0)), near_ankle=P(86, 0), far_ankle=P(94, 0),
                arm_bend=-1, leg_bend=1)
    dumbbell(s, hand)

def ex_dumbbell_fly(s, t):
    p = phase(t, 3)
    front_figure(s, 140, lerp(0, 72, p) and lerp(4, 74, p), elbow_bend=14, lying=True)
    s.rect(-20, 0, 20, 100, BENCH)

def ex_push_up(s, t):
    p = phase(t, 3)
    toe = P(-180, 0)
    ang = lerp(24, 9, p)
    ankle = polar(toe, 160, -FOOT)
    ankle = (toe[0] + FOOT * 0.3, 18)
    body_len = SHIN + THIGH
    hip = polar(ankle, ang, body_len)
    hand = P(polar(hip, ang, TORSO)[0] + 6, 0)
    side_figure(s, hip, ang, near_hand=hand, far_hand=add(hand, (-6, 0)), near_ankle=ankle, far_ankle=add(ankle, (-6, 0)),
                near_toe_ang=-150, far_toe_ang=-150, arm_bend=-1, leg_bend=-1, head_tilt=0)

def ex_pull_up(s, t):
    p = phase(t, 3)
    bar_y = 470
    s.rect(-160, bar_y - 6, 160, bar_y + 6, (180, 185, 195))
    s.rect(-160, 0, -148, bar_y, BENCH); s.rect(148, 0, 160, bar_y, BENCH)
    hand = P(14, bar_y)
    sh = (0, lerp(bar_y - UPPER_ARM - FOREARM + 4, bar_y - 46, p))
    hip = (sh[0] - 4, sh[1] - TORSO)
    side_figure(s, hip, 92, near_hand=hand, far_hand=add(hand, (-6, 0)), near_leg=(-100, -40), far_leg=(-95, -50),
                near_toe_ang=-110, far_toe_ang=-120, arm_bend=-1)

def ex_barbell_row(s, t):
    p = phase(t, 2.6)
    hip = P(-46, 172)
    torso = 32
    sh = polar(hip, torso, TORSO)
    low = (sh[0] + 6, sh[1] - UPPER_ARM - FOREARM + 4)
    high = polar(hip, torso, TORSO * 0.42)
    high = (high[0] + 6, high[1] - 32)
    hand = lerpP(low, high, p)
    barbell(s, hand, far=True)
    side_figure(s, hip, torso, near_hand=hand, far_hand=add(hand, (-4, 0)), near_ankle=P(0, 0), far_ankle=P(6, 0),
                arm_bend=1, leg_bend=1)
    barbell(s, hand)

def ex_lat_pulldown(s, t):
    p = phase(t, 3)
    s.rect(-50, 0, 40, 80, BENCH)
    s.rect(-60, 0, -46, 560, BENCH)
    s.rect(-60, 548, 80, 560, BENCH)
    s.rect(70, 70, 130, 100, BENCH)  # thigh pad
    hip = P(0, 92)
    torso = 98
    sh = polar(hip, torso, TORSO)
    top = (sh[0] + 22, sh[1] + UPPER_ARM + FOREARM - 8)
    low = (sh[0] + 30, sh[1] + 8)
    hand = lerpP(top, low, p)
    s.limb((hand[0], 548), hand, (200, 200, 210), 3)
    s.limb((hand[0] - 70, hand[1]), (hand[0] + 70, hand[1]), (180, 185, 195), 8)
    side_figure(s, hip, torso, near_hand=hand, far_hand=add(hand, (-6, 0)), near_leg=(2, -92), far_leg=(4, -94),
                arm_bend=-1)

def ex_overhead_press(s, t):
    p = phase(t, 3)
    hip = P(-4, THIGH + SHIN - 3)
    sh = polar(hip, 90, TORSO)
    hand = lerpP((sh[0] + 26, sh[1] + 6), (sh[0] + 6, sh[1] + UPPER_ARM + FOREARM - 6), p)
    barbell(s, hand, far=True)
    side_figure(s, hip, 90, near_hand=hand, far_hand=add(hand, (-5, 0)), near_ankle=P(0, 0), far_ankle=P(6, 0),
                arm_bend=-1, leg_bend=1, head_tilt=lerp(-8, 0, p))
    barbell(s, hand)

def ex_lateral_raise(s, t):
    p = phase(t, 3)
    front_figure(s, 0, lerp(10, 86, p), elbow_bend=8)

def ex_front_raise(s, t):
    p = phase(t, 3)
    hip = P(-4, THIGH + SHIN - 3)
    a = lerp(-82, 2, p)
    f = side_figure(s, hip, 90, near_arm=(a, 6), far_arm=(-86, 4), near_ankle=P(0, 0), far_ankle=P(6, 0), leg_bend=1)
    dumbbell(s, f["near_hand"])
    dumbbell(s, f["far_hand"], EQUIP_DARK)

def ex_rear_delt_fly(s, t):
    p = phase(t, 3)
    front_figure(s, 0, lerp(8, 80, p), elbow_bend=12, bent_over=True)

def ex_biceps_curl(s, t):
    p = phase(t, 3)
    hip = P(-4, THIGH + SHIN - 3)
    e = lerp(4, 140, p)
    f = side_figure(s, hip, 90, near_arm=(-88, e), far_arm=(-90, e), near_ankle=P(0, 0), far_ankle=P(6, 0), leg_bend=1)
    dumbbell(s, f["far_hand"], EQUIP_DARK)
    dumbbell(s, f["near_hand"])

def ex_hammer_curl(s, t):
    pn, pf = phase(t, 3), phase(t, 3, 0.5)
    hip = P(-4, THIGH + SHIN - 3)
    f = side_figure(s, hip, 90, near_arm=(-88, lerp(4, 135, pn)), far_arm=(-90, lerp(4, 135, pf)),
                    near_ankle=P(0, 0), far_ankle=P(6, 0), leg_bend=1)
    for h, c in ((f["far_hand"], EQUIP_DARK), (f["near_hand"], EQUIP)):
        s.limb((h[0], h[1] - 16), (h[0], h[1] + 16), c, 8)
        s.circle((h[0], h[1] - 16), 11, c); s.circle((h[0], h[1] + 16), 11, c)

def ex_bench_dip(s, t):
    p = phase(t, 3)
    s.rect(-140, 82, -20, 100, BENCH); s.rect(-130, 0, -116, 82, BENCH); s.rect(-44, 0, -30, 82, BENCH)
    hand = P(-30, 100)
    sh = (-22, lerp(100 + UPPER_ARM + FOREARM - 6, 100 + 70, p))
    hip = (sh[0] + 6, sh[1] - TORSO + 6)
    side_figure(s, hip, 92, near_hand=hand, far_hand=add(hand, (-6, 0)), near_ankle=P(190, 0), far_ankle=P(196, 0),
                near_toe_ang=70, far_toe_ang=70, arm_bend=-1, leg_bend=1)

def ex_overhead_triceps_extension(s, t):
    p = phase(t, 3)
    hip = P(-4, THIGH + SHIN - 3)
    e = lerp(0, 150, p)
    f = side_figure(s, hip, 90, near_arm=(98, e), far_arm=(96, e), near_ankle=P(0, 0), far_ankle=P(6, 0), leg_bend=1)
    h = lerpP(f["near_hand"], f["far_hand"], 0.5)
    s.limb((h[0], h[1] - 18), (h[0], h[1] + 18), EQUIP, 9)
    s.circle((h[0], h[1] + 18), 14, EQUIP); s.circle((h[0], h[1] - 18), 14, EQUIP)

def ex_plank(s, t):
    p = phase(t, 3)
    elbow = P(40, 6)
    sh = (34, 6 + UPPER_ARM)
    body = TORSO + THIGH + SHIN
    ankle = (sh[0] - math.sqrt(body ** 2 - (sh[1] - 18) ** 2), 18)
    ang = math.degrees(math.atan2(sh[1] - ankle[1], sh[0] - ankle[0]))
    hip = polar(sh, ang + 180, TORSO)
    hip = (hip[0], hip[1] + lerp(-3, 3, p))
    ang = math.degrees(math.atan2(sh[1] - hip[1], sh[0] - hip[0]))
    side_figure(s, hip, ang, near_hand=(elbow[0] + FOREARM, 8), far_hand=(elbow[0] + FOREARM - 6, 8),
                near_ankle=ankle, far_ankle=add(ankle, (-6, 0)), near_toe_ang=-150, far_toe_ang=-150, arm_bend=-1, leg_bend=-1)

def ex_crunch(s, t):
    p = phase(t, 3)
    hip = P(0, 16)
    torso = lerp(176, 140, p)
    f = side_figure(s, hip, torso, near_arm=(torso - 30, -150), far_arm=(torso - 34, -150), near_ankle=P(118, 0), far_ankle=P(124, 0),
                    leg_bend=1, near_toe_ang=10, far_toe_ang=10)

def ex_lying_leg_raise(s, t):
    p = phase(t, 3)
    hip = P(0, 16)
    a = lerp(6, 88, p)
    side_figure(s, hip, 180, near_arm=(-10, 0), far_arm=(-6, 0), near_leg=(a, -4), far_leg=(a + 2, -4),
                near_toe_ang=a + 85, far_toe_ang=a + 85)

def ex_mountain_climber(s, t):
    pn, pf = phase(t, 1.5), phase(t, 1.5, 0.5)
    hand = P(130, 0)
    sh = (124, UPPER_ARM + FOREARM - 6)
    hip = (-20, 112)
    ang = math.degrees(math.atan2(sh[1] - hip[1], sh[0] - hip[0]))
    back = (-195, 14)
    front = (40, 30)
    side_figure(s, hip, ang, near_hand=hand, far_hand=add(hand, (-6, 0)),
                near_ankle=lerpP(back, front, pn), far_ankle=lerpP(back, front, pf),
                near_toe_ang=lerp(-150, -60, pn), far_toe_ang=lerp(-150, -60, pf), leg_bend=-1)

EXERCISES = {k[3:]: v for k, v in globals().items() if k.startswith("ex_")}

# ---------------------------------------------------------------- rendering
def background():
    img = Image.new("RGB", (W * SS, H * SS))
    d = ImageDraw.Draw(img)
    for y in range(H * SS):
        k = y / (H * SS)
        d.line([(0, y), (W * SS, y)], fill=(int(lerp(26, 14, k)), int(lerp(31, 16, k)), int(lerp(42, 22, k))))
    return img

def fit(fn, duration):
    """Finds a scale/offset so that the whole movement fits nicely in the frame."""
    xs, ys = [], []
    for i in range(0, int(duration * FPS), 5):
        s = Scene(); fn(s, i / FPS)
        for x, y in s.points(): xs.append(x); ys.append(y)
    x0, x1, y0, y1 = min(xs), max(xs), min(min(ys), 0), max(ys)
    scale = min(1.35, (H * 0.78) / (y1 - y0), (W * 0.8) / (x1 - x0))
    cx = (x0 + x1) / 2
    floor_y = H * 0.89 if y0 >= 0 else H * 0.89 + y0 * scale
    return scale, cx, floor_y

def render(fn, t, bg, scale, cx, floor_y):
    img = bg.copy()
    d = ImageDraw.Draw(img)
    def S(p): return ((W / 2 + (p[0] - cx) * scale) * SS, (floor_y - p[1] * scale) * SS)
    fy = floor_y * SS
    d.rectangle([0, fy, W * SS, H * SS], fill=(18, 20, 27))
    d.line([(0, fy), (W * SS, fy)], fill=(60, 66, 80), width=3 * SS)
    s = Scene(); fn(s, t)
    for c in s.cmds:
        kind = c[0]
        if kind == "limb":
            _, a, b, color, w = c
            ww = max(2, int(w * scale * SS))
            A, B = S(a), S(b)
            d.line([A, B], fill=color, width=ww)
            r = ww / 2
            for q in (A, B): d.ellipse([q[0] - r, q[1] - r, q[0] + r, q[1] + r], fill=color)
        elif kind == "circle":
            _, cc, r, color, fill = c
            C = S(cc); R = r * scale * SS
            d.ellipse([C[0] - R, C[1] - R, C[0] + R, C[1] + R], fill=color if fill else None, outline=color)
        elif kind == "rect":
            _, x0, y0, x1, y1, color = c
            A, B = S((x0, y1)), S((x1, y0))
            d.rounded_rectangle([A, B], radius=4 * SS, fill=color)
        elif kind == "poly":
            _, pts, color = c
            d.polygon([S(q) for q in pts], fill=color)
    return img.resize((W, H), Image.LANCZOS)

def encode(name, frames_iter, n):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".mp4")
    cmd = ["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS),
           "-i", "-", "-c:v", "libx264", "-profile:v", "main", "-pix_fmt", "yuv420p", "-crf", "26", "-preset", "slow",
           "-movflags", "+faststart", "-an", path]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for frame in frames_iter:
        proc.stdin.write(frame.tobytes())
    proc.stdin.close()
    proc.wait()
    print(f"{name}.mp4  {os.path.getsize(path) // 1024} KB")

def make_exercise(key, duration=6.0):
    fn = EXERCISES[key]
    bg = background()
    scale, cx, floor_y = fit(fn, duration)
    n = int(duration * FPS)
    encode(key, (render(fn, i / FPS, bg, scale, cx, floor_y) for i in range(n)), n)

# ---------------------------------------------------------------- intro
def make_intro(duration=8.0):
    import random
    random.seed(7)
    n = int(duration * FPS)
    w, h = W // 2, H // 2  # draw small, blur, upscale: soft background
    dots = [(random.uniform(0, w), random.uniform(0, h), random.uniform(6, 40), random.uniform(20, 90),
             random.randint(1, 2), random.uniform(0, 1), random.choice([ACCENT, (34, 197, 160), (255, 176, 32), (167, 139, 250)]))
            for _ in range(34)]
    runner_bg = Image.new("RGB", (W * SS, H * SS), (0, 0, 0))
    def frames():
        for i in range(n):
            t = i / n
            img = Image.new("RGB", (w, h))
            d = ImageDraw.Draw(img)
            for y in range(h):
                k = y / h
                wave = 0.5 + 0.5 * math.sin(2 * math.pi * (t + k * 0.5))
                d.line([(0, y), (w, y)], fill=(int(10 + 14 * wave * (1 - k)), int(14 + 10 * k), int(30 + 30 * wave * (1 - k))))
            # diagonal light bands that sweep across once per loop
            for j in range(3):
                x = (t + j / 3) % 1 * (w + 400) - 200
                d.polygon([(x, 0), (x + 60, 0), (x - 140, h), (x - 200, h)], fill=(30 + 10 * j, 44 + 8 * j, 80))
            # floating bokeh dots on circular paths (seamless loop)
            for (x, y, r, rad, speed, ph, col) in dots:
                a = 2 * math.pi * (speed * t + ph)
                cx_, cy_ = x + math.cos(a) * rad, y + math.sin(a) * rad * 0.6
                glow = 0.35 + 0.25 * math.sin(a * 2)
                c = tuple(int(v * glow) for v in col)
                d.ellipse([cx_ - r, cy_ - r, cx_ + r, cy_ + r], fill=c)
            img = img.filter(ImageFilter.GaussianBlur(6)).resize((W, H), Image.BICUBIC)
            # an athlete silhouette doing squats on the right, faint
            s = Scene()
            ex_squat(s, t * 6)  # two reps per loop (3 s period * 2 = 6 s mapped onto 8 s loop -> use t*6)
            fig = Image.new("L", (W, H), 0)
            fd = ImageDraw.Draw(fig)
            scale, ox, fy = 0.95, W * 0.78, H * 0.93
            for c in s.cmds:
                if c[0] == "limb":
                    _, a, b, _, wdt = c
                    A = (ox + a[0] * scale, fy - a[1] * scale); B = (ox + b[0] * scale, fy - b[1] * scale)
                    ww = max(2, int(wdt * scale)); fd.line([A, B], fill=255, width=ww)
                    for q in (A, B): fd.ellipse([q[0] - ww / 2, q[1] - ww / 2, q[0] + ww / 2, q[1] + ww / 2], fill=255)
                elif c[0] == "circle":
                    _, cc, r, _, _ = c
                    C = (ox + cc[0] * scale, fy - cc[1] * scale); R = r * scale
                    fd.ellipse([C[0] - R, C[1] - R, C[0] + R, C[1] + R], fill=255)
            fig = fig.filter(ImageFilter.GaussianBlur(1.2))
            tint = Image.new("RGB", (W, H), (120, 160, 255))
            img = Image.composite(Image.blend(img, tint, 0.35), img, fig)
            yield img
    encode("intro", frames(), n)

if __name__ == "__main__":
    keys = sys.argv[1:] or (["intro"] + list(EXERCISES))
    for k in keys:
        if k == "intro": make_intro()
        else: make_exercise(k)
