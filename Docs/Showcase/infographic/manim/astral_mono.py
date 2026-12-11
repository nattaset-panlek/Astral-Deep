"""Astral Deep vision card, 1080x1350 still. Mono theme, game accent #8B6CFF, no pictures except the studio logo.
Render: see README note in this folder (manim -s)."""
import random
from pathlib import Path

from mm import *

setup("mono", "1:1", preview=False, accent="#8B6CFF")
# 4:5 card for social feeds
config.pixel_width, config.pixel_height = 1080, 1350
config.frame_width, config.frame_height = 8, 10

HERE = Path(__file__).resolve().parent


def galaxy(seed=7, n=46):
    """Deterministic star field + nearest-neighbour lanes, like the in-game map."""
    rnd = random.Random(seed)
    pts = [np.array([rnd.uniform(-3.4, 3.4), rnd.uniform(0.0, 3.8), 0]) for _ in range(n)]
    lanes = VGroup()
    for i, p in enumerate(pts):
        near = sorted(range(n), key=lambda j: np.linalg.norm(pts[j] - p))[1:3]
        for j in near:
            if i < j or i not in sorted(range(n), key=lambda k: np.linalg.norm(pts[k] - pts[j]))[1:3]:
                lanes.add(Line(p, pts[j], stroke_width=1, color=C["faint"]))
    stars = VGroup(*[Dot(p, radius=0.03, color=C["mute"]) for p in pts])
    return pts, lanes, stars


def route(pts, start, end):
    """Greedy walk from start to end over the field: the player's own route."""
    path, cur = [start], start
    while cur != end and len(path) < 12:
        d0 = np.linalg.norm(pts[cur] - pts[end])
        cand = [j for j in range(len(pts)) if j not in path and np.linalg.norm(pts[j] - pts[cur]) < 1.4
                and np.linalg.norm(pts[j] - pts[end]) < d0]
        if not cand:
            break
        cur = min(cand, key=lambda j: np.linalg.norm(pts[j] - pts[end]))
        path.append(cur)
    return path


class Card(Scene):
    def construct(self):
        pts, lanes, stars = galaxy()
        start = min(range(len(pts)), key=lambda i: pts[i][0] + pts[i][1] * 0.3)   # lower left
        end = max(range(len(pts)), key=lambda i: pts[i][0] + pts[i][1] * 0.6)     # upper right
        path = route(pts, start, end)
        line = VMobject(stroke_width=3, color=C["accent"]).set_points_as_corners([pts[i] for i in path])
        hops = VGroup(*[Dot(pts[i], radius=0.05, color=C["accent"]) for i in path[1:-1]])
        a = Dot0(0.1).move_to(pts[start])
        b = Circle(radius=0.16, stroke_width=2, color=C["accent"]).move_to(pts[path[-1]])
        b_core = Dot(pts[path[-1]], radius=0.06, color=C["accent"])

        head = Tracked("Astral Deep").to_corner(UL, buff=0.55)
        title = T(f'เส้นทางที่<span foreground="{C["accent"]}">คุณเลือกเอง</span>', "title", "BOLD", markup=True)
        title.scale_to_fit_width(6.2).move_to([0, -1.2, 0]).align_to(head, LEFT)

        # three ideas, one primitive each
        y = -2.75
        xs = [-2.6, 0, 2.6]
        g1 = VMobject(stroke_width=2, color=C["ink"]).set_points_as_corners(
            [[-0.45, -0.2, 0], [-0.15, 0.15, 0], [0.15, -0.05, 0], [0.45, 0.25, 0]])
        g1.add(*[Dot(p, radius=0.04, color=C["ink"]) for p in g1.get_anchors()[::2]])
        g2 = VGroup(*[Line([x, -0.25, 0], [x, -0.25 + h, 0], stroke_width=2,
                           color=C["accent"] if i == 3 else C["ink"]) for i, (x, h) in
                      enumerate(zip([-0.36, -0.12, 0.12, 0.36], [0.1, 0.18, 0.32, 0.55]))])
        g3 = VGroup(*[Line([-0.4, 0, 0], [0.4, dy, 0], stroke_width=2, color=C["ink"]) for dy in (0.3, 0, -0.3)],
                    Dot([-0.4, 0, 0], radius=0.05, color=C["ink"]))
        labels = ["วางเส้นทาง", "กล้าเสี่ยง", "เป็นใครก็ได้"]
        ideas = VGroup()
        for x, g, lab in zip(xs, (g1, g2, g3), labels):
            g.move_to([x, y + 0.35, 0])
            t = T(lab, "body", color=C["ink"]).scale(0.9)
            t.move_to([x, 0, 0]).align_to([0, y - 0.15, 0], UP)
            ideas.add(VGroup(g, t))
        rule = Line([-3.45, -2.0, 0], [3.45, -2.0, 0], stroke_width=1, color=C["faint"])

        logo = ImageMobject(str(HERE / "xear_logo_alpha.png")).set_height(0.75)
        logo.to_corner(DL, buff=0.5)
        dev = Tracked("In development").align_to(logo, DOWN).shift(UP * 0.12)
        dev.set_x(3.35 - dev.width / 2)

        self.add(lanes, stars, line, hops, a, b, b_core, head, title, rule, ideas, logo, dev)
