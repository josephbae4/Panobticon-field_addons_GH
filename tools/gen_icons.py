#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Panobticon Field – unified component icon generator (monochrome edition).

Design language:
  * Pure black-and-white line drawing on a transparent background.
    No fills of colour; only black strokes (+ small black nodes/pupils).
  * Detailed, geometric linework: two/three stroke weights build a light
    hierarchy (structure / detail / hairline) so each icon reads its function.
  * Rendered at 16x supersampling then Lanczos-downsampled to 24x24 for
    crisp antialiased edges (standard Grasshopper icon size).

Output overwrites the existing PNGs in ../src/Panobticon.Components/Resources
so no .csproj / IconLoader wiring changes are required.
"""

import math
import os
from PIL import Image, ImageDraw

N = 24            # logical design grid (coordinates authored in 24-space)
OUT = 96          # exported icon size (4x — crisp on high-DPI; GH scales to fit)
SUP = 8           # supersampling factor for antialiasing
HS = OUT * SUP    # hi-res render canvas (768)
SS = HS / N       # design-space -> hi-res scale (32.0)

BLACK = (24, 24, 24, 255)
CLEAR = (0, 0, 0, 0)

MW = 1.55   # structural strokes
TW = 1.10   # detail strokes
HW = 0.85   # hairline strokes

HERE = os.path.dirname(os.path.abspath(__file__))
DST = os.path.normpath(os.path.join(
    HERE, "..", "src", "Panobticon.Components", "Resources"))

# ---------------------------------------------------------------- primitives
def new():
    img = Image.new("RGBA", (HS, HS), CLEAR)
    return img, ImageDraw.Draw(img)

def P(p):
    return (p[0] * SS, p[1] * SS)

def _w(w):
    return max(1, int(round(w * SS)))

def cap(d, p, w, color):
    r = w * SS / 2.0
    x, y = P(p)
    d.ellipse([x - r, y - r, x + r, y + r], fill=color)

def line(d, a, b, w, color=BLACK, caps=True):
    d.line([P(a), P(b)], fill=color, width=_w(w), joint="curve")
    if caps:
        cap(d, a, w, color)
        cap(d, b, w, color)

def poly(d, pts, w, color=BLACK, closed=False, caps=True):
    seq = [P(p) for p in pts]
    if closed:
        seq = seq + [seq[0]]
    d.line(seq, fill=color, width=_w(w), joint="curve")
    if caps:
        for p in pts:
            cap(d, p, w, color)

def circle(d, c, r, w, color=BLACK):
    x, y = P(c); rr = r * SS
    d.ellipse([x - rr, y - rr, x + rr, y + rr], outline=color, width=_w(w))

def dot(d, c, r, color=BLACK):
    x, y = P(c); rr = r * SS
    d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=color)

def arc(d, c, r, a0, a1, w, color=BLACK):
    x, y = P(c); rr = r * SS
    d.arc([x - rr, y - rr, x + rr, y + rr], a0, a1, fill=color, width=_w(w))

def dline(d, a, b, w, color=BLACK, dash=1.3, gap=1.0):
    dx, dy = b[0] - a[0], b[1] - a[1]
    L = math.hypot(dx, dy)
    if L < 1e-6:
        return
    ux, uy = dx / L, dy / L
    t = 0.0
    while t < L:
        s = min(t + dash, L)
        line(d, (a[0] + ux * t, a[1] + uy * t),
                (a[0] + ux * s, a[1] + uy * s), w, color, caps=False)
        t += dash + gap

def darc(d, c, r, a0, a1, w, color=BLACK, seg=20):
    step = (a1 - a0) / seg
    for k in range(seg):
        if k % 2 == 0:
            arc(d, c, r, a0 + k * step, a0 + (k + 1) * step, w, color)

def dcircle(d, c, r, w, color=BLACK, seg=24):
    darc(d, c, r, 0, 360, w, color, seg)

def ticks(d, c, r0, r1, count, w, color=BLACK, off=0.0):
    for k in range(count):
        a = math.radians(off + k * 360.0 / count)
        line(d, (c[0] + r0 * math.cos(a), c[1] + r0 * math.sin(a)),
                (c[0] + r1 * math.cos(a), c[1] + r1 * math.sin(a)),
             w, color, caps=False)

def arrow(d, a, b, w, color=BLACK, head=2.1, ang=30):
    line(d, a, b, w, color)
    an = math.atan2(b[1] - a[1], b[0] - a[0])
    for s in (1, -1):
        a2 = an + math.pi - s * math.radians(ang)
        line(d, b, (b[0] + head * math.cos(a2), b[1] + head * math.sin(a2)),
             w, color)

def eye(d, c, wid, hei, w, color=BLACK, pupil=1.2, iris=None):
    x, y = c
    poly(d, [(x - wid, y), (x - wid * 0.45, y - hei), (x + wid * 0.45, y - hei),
             (x + wid, y)], w, color)
    poly(d, [(x - wid, y), (x - wid * 0.45, y + hei), (x + wid * 0.45, y + hei),
             (x + wid, y)], w, color)
    if iris:
        circle(d, c, iris, HW, color)
    dot(d, c, pupil, color)

def orbit(d, c, r, w=TW, color=BLACK, a0=-38, a1=214, tk=0):
    arc(d, c, r, a0, a1, w, color)
    if tk:
        ticks(d, c, r - 0.9, r + 0.9, tk, HW, color)
    A = math.radians(a1)
    E = (c[0] + r * math.cos(A), c[1] + r * math.sin(A))
    t = A + math.pi / 2.0
    for s in (150, -150):
        aa = t + math.radians(s)
        line(d, E, (E[0] + 1.8 * math.cos(aa), E[1] + 1.8 * math.sin(aa)),
             w, color)

C = (12, 12)

# ------------------------------------------------------------------- icons
def i_panobticon(d):
    circle(d, C, 9.2, MW)
    circle(d, C, 5.4, TW)
    ticks(d, C, 5.4, 9.2, 12, HW)
    eye(d, C, 3.2, 1.9, TW, pupil=1.2, iris=2.0)

def i_observeragent(d):
    A = (6, 12)
    poly(d, [(19.2, 6), A, (19.2, 18)], MW)
    arc(d, A, 13.4, -25, 25, TW)
    darc(d, A, 9.4, -25, 25, HW, seg=10)
    circle(d, A, 1.7, TW)
    dot(d, A, 0.9)

def i_subjectagent(d):
    dcircle(d, C, 8.4, HW)
    dcircle(d, C, 5.6, HW, seg=18)
    circle(d, (12, 10), 1.7, TW)          # head
    poly(d, [(9.4, 16.2), (10.4, 13), (13.6, 13), (14.6, 16.2)], TW)  # bust

def i_buildingloader(d):
    poly(d, [(7, 10), (15, 10), (15, 20), (7, 20)], MW, closed=True)
    line(d, (7, 10), (10, 7.5), MW)
    line(d, (15, 10), (18, 7.5), MW)
    line(d, (10, 7.5), (18, 7.5), MW)
    line(d, (18, 7.5), (18, 17.5), MW)
    line(d, (15, 20), (18, 17.5), MW)
    line(d, (15, 13.3), (18, 10.8), HW)   # side floor line
    line(d, (15, 16.6), (18, 14.1), HW)
    for yy in (11.4, 14.4, 17.4):         # front windows (2 cols x 3 rows)
        line(d, (7, yy), (15, yy), HW, caps=False)
    line(d, (11, 10), (11, 20), HW, caps=False)
    dline(d, (7, 20), (15, 20), HW)       # footprint
    dline(d, (15, 20), (18, 17.5), HW)

def i_cctvloader(d):
    poly(d, [(8, 9), (18, 6.5), (18.8, 10.2), (8.8, 12.7)], MW, closed=True)
    line(d, (16.4, 7.1), (16.4, 4.4), MW)
    line(d, (16.4, 4.4), (20, 4.4), MW)   # ceiling mount
    circle(d, (9.6, 11.0), 1.7, TW)       # lens
    dot(d, (9.6, 11.0), 0.7)
    dline(d, (8.6, 12.4), (6, 18), HW)    # FOV
    dline(d, (10.6, 12.9), (13, 19), HW)

def i_settings(d):
    for k in range(10):
        a = math.radians(k * 36)
        line(d, (12 + 5.6 * math.cos(a), 12 + 5.6 * math.sin(a)),
                (12 + 8.1 * math.cos(a), 12 + 8.1 * math.sin(a)), TW)
    circle(d, C, 5.6, MW)
    circle(d, C, 2.3, TW)                 # hub hole
    for k in range(8):                    # small satellite gear
        a = math.radians(k * 45)
        line(d, (18 + 1.9 * math.cos(a), 6.4 + 1.9 * math.sin(a)),
                (18 + 3.0 * math.cos(a), 6.4 + 3.0 * math.sin(a)), HW)
    circle(d, (18, 6.4), 1.9, TW)

def i_exposure(d):
    circle(d, C, 1.9, TW)                 # observed point
    for k in range(6):
        a = math.radians(k * 60 + 15)
        obs = (12 + 8.8 * math.cos(a), 12 + 8.8 * math.sin(a))
        inr = (12 + 3.0 * math.cos(a), 12 + 3.0 * math.sin(a))
        if k == 3:                        # occluded ray
            mid = (12 + 6.0 * math.cos(a), 12 + 6.0 * math.sin(a))
            line(d, obs, mid, HW)
            line(d, (mid[0] - 1.3, mid[1] - 1.0),
                    (mid[0] + 1.3, mid[1] + 1.0), TW)  # occluder bar
        else:
            line(d, obs, inr, HW)
        arc(d, obs, 1.4, math.degrees(a) + 110, math.degrees(a) + 250, HW)

def i_gaze(d):
    poly(d, [(4.5, 12), (9, 7.6), (15, 7.6), (19.5, 12)], MW)
    poly(d, [(4.5, 12), (9, 16.4), (15, 16.4), (19.5, 12)], MW)
    circle(d, C, 3.2, TW)
    dot(d, C, 1.5)
    dot(d, (10.9, 10.9), 0.55, CLEAR)     # (highlight left blank)
    for x in (8, 10.5, 13, 15.5):         # upper lashes
        line(d, (x, 7.6), (x - 0.4, 6.3), HW)

def i_dynexp(d):
    circle(d, C, 1.6, TW)
    ticks(d, C, 3.0, 5.4, 8, HW)
    orbit(d, C, 8.6, TW, tk=12)

def i_dyngaze(d):
    eye(d, C, 4.0, 2.3, TW, pupil=1.3, iris=2.0)
    orbit(d, C, 8.9, TW, tk=12)

def i_poweranalyst(d):
    circle(d, C, 1.8, TW)
    for k in range(6):
        a = math.radians(k * 60 + 20)
        b = (12 + 8.7 * math.cos(a), 12 + 8.7 * math.sin(a))
        e = (12 + 3.6 * math.cos(a), 12 + 3.6 * math.sin(a))
        arrow(d, b, e, HW, head=1.5)
    ar = (19.5, 5.5)                       # resultant vector
    arrow(d, C, ar, TW, head=2.4)

def i_spatialprobe(d):
    patch = [(5, 8), (18, 6), (19, 16), (6, 18)]
    poly(d, patch, MW, closed=True)
    for t in (0.33, 0.66):                 # UV grid
        top = (patch[0][0] + (patch[1][0] - patch[0][0]) * t,
               patch[0][1] + (patch[1][1] - patch[0][1]) * t)
        bot = (patch[3][0] + (patch[2][0] - patch[3][0]) * t,
               patch[3][1] + (patch[2][1] - patch[3][1]) * t)
        line(d, top, bot, HW, caps=False)
        lft = (patch[0][0] + (patch[3][0] - patch[0][0]) * t,
               patch[0][1] + (patch[3][1] - patch[0][1]) * t)
        rgt = (patch[1][0] + (patch[2][0] - patch[1][0]) * t,
               patch[1][1] + (patch[2][1] - patch[1][1]) * t)
        line(d, lft, rgt, HW, caps=False)
    for gx, gy in [(9.3, 9.9), (13.0, 9.4), (9.6, 13.6), (13.3, 13.1)]:
        dot(d, (gx, gy), 0.85)
    circle(d, (12.9, 12.9), 1.7, TW)       # probe crosshair
    line(d, (12.9, 10.8), (12.9, 15.0), HW, caps=False)
    line(d, (10.8, 12.9), (15.0, 12.9), HW, caps=False)

def i_temporalsim(d):
    circle(d, C, 7.0, MW)
    ticks(d, C, 6.1, 7.0, 12, HW)
    dot(d, (12, 5), 1.8)                    # observer on path
    poly(d, [(10.6, 4.2), (12, 5), (12.9, 3.6)], HW)  # small fov
    arrow(d, (18.4, 9.0), (18.9, 11.6), TW, head=1.6)
    dot(d, (5.4, 13.5), 1.0)               # waypoints
    dot(d, (16, 17), 1.0)

def _scale(d, temporal=False):
    top = 6.5 if temporal else 5.5
    line(d, (12, top), (12, 18.2), MW)     # post
    poly(d, [(9.3, 18.2), (14.7, 18.2), (12, 20.2)], TW)   # foot
    ba, bb = (5.5, top + 2.0), (18.5, top + 6.0)           # tilted beam
    line(d, ba, bb, MW)
    line(d, (5.5, top), (5.5, top + 2.0), HW)              # hanger
    line(d, ba, (4.2, ba[1] + 2.0), HW)
    line(d, ba, (6.8, ba[1] + 2.0), HW)
    arc(d, (5.5, ba[1] + 0.4), 1.5, 20, 160, TW)           # left pan
    line(d, bb, bb, HW)
    line(d, bb, (17.2, bb[1] + 2.0), HW)
    line(d, bb, (19.8, bb[1] + 2.0), HW)
    arc(d, (18.5, bb[1] + 0.4), 1.7, 20, 160, TW)          # right pan (low)
    dot(d, (18.0, bb[1] + 1.2), 0.8)
    dot(d, (19.0, bb[1] + 1.2), 0.8)

def i_asymmetry(d):
    _scale(d)

def i_dynamicasymmetry(d):
    line(d, (12, 7.5), (12, 16.5), TW)
    poly(d, [(10.2, 16.5), (13.8, 16.5), (12, 18.2)], HW)
    ba, bb = (7, 9.3), (17, 12.3)
    line(d, ba, bb, TW)
    arc(d, (7, 10.6), 1.3, 20, 160, HW)
    arc(d, (17, 13.6), 1.5, 20, 160, HW)
    dot(d, (17, 13.0), 0.7)
    orbit(d, C, 9.4, HW, a0=-25, a1=150)

def i_flowtectonics(d):
    circle(d, (4.6, 12), 1.5, TW)          # source
    dot(d, (4.6, 12), 0.6)
    circle(d, (13.5, 12), 1.8, HW)         # obstacle
    for oy in (-4.6, -1.6, 1.6, 4.6):
        pts = [(6, 12 + oy), (10, 12 + oy - 1.4),
               (13.5, 12 + oy * 1.55), (17, 12 + oy - 0.6), (19.3, 12 + oy)]
        poly(d, pts, HW)
        arrow(d, pts[-2], pts[-1], HW, head=1.3)

def i_surfacemorph(d):
    base = [(4, 15.5), (8, 15.5), (12, 15.5), (16, 15.5), (20, 15.5)]
    top = [(4, 13), (8, 10.5), (12, 13), (16, 10.5), (20, 13)]
    poly(d, top, MW)
    poly(d, base, HW)
    for i in range(5):                     # quad verticals
        line(d, base[i], top[i], HW, caps=False)
    for i in (1, 3):                       # normal push arrows
        arrow(d, top[i], (top[i][0], top[i][1] - 4.2), TW, head=1.5)

def i_volumemodulator(d):
    poly(d, [(7, 10), (15, 10), (15, 20), (7, 20)], MW, closed=True)
    line(d, (7, 10), (10, 7.5), MW)
    line(d, (15, 10), (18, 7.5), MW)
    line(d, (10, 7.5), (18, 7.5), MW)
    line(d, (18, 7.5), (18, 17.5), MW)
    line(d, (15, 20), (18, 17.5), MW)
    for x in (9.67, 12.33):                # front 3x3 grid
        line(d, (x, 10), (x, 20), HW, caps=False)
    for y in (13.33, 16.66):
        line(d, (7, y), (15, y), HW, caps=False)
    line(d, (13.33, 10), (16.33, 7.5), HW)  # top grid
    line(d, (12.33, 13.33), (15.33, 10.83), HW)
    for cell in [((12.33, 10), (15, 13.33)), ((7, 16.66), (9.67, 20))]:
        (x0, y0), (x1, y1) = cell          # eroded voxels marked with X
        line(d, (x0, y0), (x1, y1), HW)
        line(d, (x0, y1), (x1, y0), HW)

def i_fitnessbridge(d):
    circle(d, C, 7.2, MW)
    circle(d, C, 4.6, TW)
    circle(d, C, 2.0, HW)
    dot(d, C, 0.9)
    ticks(d, C, 7.2, 8.6, 4, HW)           # crosshair reticle
    arrow(d, (5.5, 5.5), (10.4, 10.4), TW, head=2.0)   # convergence hit

def i_displayconductor(d):
    for tx in (5.5, 9.0, 12.5):            # tabs
        poly(d, [(tx, 6.4), (tx, 8), (tx + 2.6, 8), (tx + 2.6, 6.4)], HW)
    poly(d, [(4.5, 8), (19.5, 8), (19.5, 17), (4.5, 17)], MW, closed=True)
    for i, x in enumerate((7.5, 10.5, 13.5, 16.5)):   # gradient cells
        line(d, (x, 8), (x, 17), HW, caps=False)
    for j in range(1, 5):                  # hatch density ramp
        for k in range(j):
            xx = 4.9 + (j - 1) * 3.0 + k * (2.6 / max(1, j))
            line(d, (xx, 16.6), (xx, 8.4), HW, caps=False)
    eye(d, (12, 4.2), 2.2, 1.2, HW, pupil=0.7)

def i_reportexporter(d):
    poly(d, [(5.5, 3.5), (14.5, 3.5), (17.5, 6.5), (17.5, 20.5), (5.5, 20.5)],
         MW, closed=True)
    poly(d, [(14.5, 3.5), (14.5, 6.5), (17.5, 6.5)], HW)
    line(d, (8, 8.4), (15, 8.4), TW)       # title
    line(d, (8, 10.6), (13, 10.6), HW)
    line(d, (8, 12.4), (14, 12.4), HW)
    for i, (x, h) in enumerate([(8, 3.0), (10.4, 4.6), (12.8, 2.2),
                                (15.2, 3.8)]):   # histogram
        line(d, (x, 18.5), (x, 18.5 - h), TW)
    line(d, (7.5, 18.5), (16, 18.5), HW)

def i_graphreporter(d):
    line(d, (6, 5.5), (6, 18), MW)
    line(d, (6, 18), (19.5, 18), MW)
    for y in (8, 11, 14):                  # y ticks
        line(d, (5.2, y), (6, y), HW)
    bars = [(8.5, 5), (11.3, 8.5), (14.1, 3.5), (16.9, 6.5)]
    for x, top in bars:
        poly(d, [(x - 1.0, 18), (x - 1.0, top), (x + 1.0, top),
                 (x + 1.0, 18)], TW)
    poly(d, [(8.5, 10), (11.3, 7.5), (14.1, 11.5), (16.9, 9)], HW)  # trend
    for x, _ in bars:
        pass

def i_visualflow(d):
    for row, oy in enumerate((-5, -1.7, 1.7, 5)):
        pts = [(4.5, 12 + oy), (9, 12 + oy - 1.6), (14, 12 + oy + 1.6),
               (18, 12 + oy * 0.6)]
        poly(d, pts, HW)
        arrow(d, pts[-2], pts[-1], HW, head=1.6)
    dot(d, (4.5, 12 - 1.7), 0.8)
    dot(d, (4.5, 12 + 1.7), 0.8)

def i_baselineisovist(d):
    radii = [8.6, 4.2, 8.2, 6.0, 9.0, 3.8, 7.6, 6.6]
    verts = []
    for k in range(8):
        a = math.radians(k * 45 + 12)
        verts.append((12 + radii[k] * math.cos(a), 12 + radii[k] * math.sin(a)))
    for v in verts:                        # sight rays
        line(d, C, v, HW, caps=False)
    poly(d, verts, TW, closed=True)
    line(d, (14.5, 5.2), (16.6, 7.0), MW)  # occluders creating notches
    line(d, (6.0, 14.6), (7.8, 16.4), MW)
    circle(d, C, 1.6, TW)
    dot(d, C, 0.8)

def i_baselinevga(d):
    nodes = [(x, y) for y in (7, 12, 17) for x in (7, 12, 17)]
    for a in range(3):
        for b in range(3):
            i = a * 3 + b
            if b < 2:
                line(d, nodes[i], nodes[i + 1], HW, caps=False)
            if a < 2:
                line(d, nodes[i], nodes[i + 3], HW, caps=False)
            if a < 2 and b < 2:            # diagonals (connectivity)
                line(d, nodes[i], nodes[i + 4], HW, caps=False)
    for i, nd in enumerate(nodes):
        dot(d, nd, 1.0)
    circle(d, nodes[4], 2.1, TW)           # integration core

def i_correlationreport(d):
    line(d, (6, 5.5), (6, 18), MW)
    line(d, (6, 18), (19.5, 18), MW)
    for y in (8, 11, 14):
        line(d, (5.2, y), (6, y), HW)
    for x in (9.5, 13, 16.5):
        line(d, (x, 18), (x, 18.8), HW)
    line(d, (7.5, 16.5), (18.5, 7.5), TW)  # regression
    pts = [(8.5, 15.2), (10.5, 14.2), (12, 12.4), (13.8, 11.6),
           (15.6, 9.4), (10.8, 10.6), (16.8, 8.4)]
    for p in pts:
        dot(d, p, 1.0)
    dline(d, (12, 12.4), (12, 11.0), HW)   # a residual

def i_metricsexport(d):
    poly(d, [(4.5, 6), (13.5, 6), (13.5, 18), (4.5, 18)], MW, closed=True)
    line(d, (4.5, 9), (13.5, 9), TW)       # header row
    line(d, (4.5, 12), (13.5, 12), HW)
    line(d, (4.5, 15), (13.5, 15), HW)
    line(d, (9, 6), (9, 18), HW)
    for cy in (10.5, 13.5, 16.5):          # cell values
        for cx in (6.7, 11.2):
            line(d, (cx - 0.9, cy), (cx + 0.9, cy), HW, caps=False)
    arrow(d, (14.5, 12), (20.5, 12), TW, head=2.1)   # export

def i_vulnerabilitygrade(d):
    poly(d, [(5.5, 6.5), (12, 3.8), (18.5, 6.5), (18.5, 12.5), (12, 20.2),
             (5.5, 12.5)], MW, closed=True)
    poly(d, [(7.2, 7.7), (12, 5.7), (16.8, 7.7), (16.8, 12), (12, 18),
             (7.2, 12)], HW, closed=True)
    for i, h in enumerate((2.2, 3.6, 5.0)):   # grade bars
        x = 9.4 + i * 1.7
        line(d, (x, 14.2), (x, 14.2 - h), TW)

def i_deadzonefinder(d):
    pts = [(9.5, 9.5), (12.2, 8.8), (11.2, 11.4), (13.4, 11.0), (12.6, 12.9)]
    for p in pts:
        dot(d, p, 1.05)
    hull = [(8.3, 8.4), (12.8, 7.3), (14.7, 10.4), (13.4, 13.6), (9.4, 13.4)]
    poly(d, hull, HW, closed=True)         # bounding polygon
    circle(d, (11.3, 10.6), 6.2, MW)       # magnifier lens
    line(d, (15.7, 15.0), (19.5, 18.8), MW)   # handle

def i_placementoptimizer(d):
    dcircle(d, (11.5, 10), 7.2, HW)        # coverage radius
    circle(d, (11.5, 9.5), 4.0, MW)        # pin head
    poly(d, [(8.1, 11.6), (11.5, 20.2), (14.9, 11.6)], MW)
    line(d, (11.5, 7.2), (11.5, 11.8), TW)   # plus (new)
    line(d, (9.2, 9.5), (13.8, 9.5), TW)
    for cx, cy in [(4.5, 17), (19, 6)]:    # rejected candidates
        line(d, (cx - 1, cy - 1), (cx + 1, cy + 1), HW)
        line(d, (cx - 1, cy + 1), (cx + 1, cy - 1), HW)

def i_visibilityfield(d):
    f = [(6.5, 10.5), (13.5, 10.5), (13.5, 17.5), (6.5, 17.5)]
    b = [(10.5, 6.5), (17.5, 6.5), (17.5, 13.5), (10.5, 13.5)]
    poly(d, f, MW, closed=True)
    poly(d, b, TW, closed=True)
    for i in range(4):
        line(d, f[i], b[i], TW)
    mid = [((f[i][0] + b[i][0]) / 2, (f[i][1] + b[i][1]) / 2) for i in range(4)]
    poly(d, mid, HW, closed=True)          # mid lattice slice
    for v in b + f:
        dot(d, v, 0.8)
    circle(d, b[1], 1.8, TW)

def i_disparityfield(d):
    tri = [(12, 4.5), (19.5, 19.5), (4.5, 19.5)]
    poly(d, tri, MW, closed=True)
    line(d, (7.2, 14.3), (16.8, 14.3), TW)    # E | P divider
    for k in range(4):                        # upper-region hatch (E)
        x = 9.0 + k * 1.5
        line(d, (x, 14.3), (x + 2.0, 10.3), HW, caps=False)
    line(d, (10.6, 17), (13.4, 17), TW)       # minus (P)
    line(d, (11.2, 8.4), (12.8, 8.4), TW)     # plus (E)
    line(d, (12, 7.6), (12, 9.2), TW)

def i_subjectpressure(d):
    circle(d, (12, 10.2), 1.6, TW)            # head
    poly(d, [(9.4, 16), (10.4, 12.9), (13.6, 12.9), (14.6, 16)], TW)  # bust
    circle(d, C, 5.0, HW)                     # awareness ring
    dot(d, (12, 7.0), 0.7)                     # eye on ring (awareness)
    for k in range(4):                        # inward pressure chevrons
        a = math.radians(k * 90 + 45)
        tip = (12 + 6.0 * math.cos(a), 12 + 6.0 * math.sin(a))
        for s in (1, -1):
            a2 = a + s * math.radians(30)
            line(d, (12 + 8.9 * math.cos(a2), 12 + 8.9 * math.sin(a2)),
                 tip, HW)

def i_temporaloverlay(d):
    for i in range(4):                        # stacked layers
        o = i * 1.9
        w = HW if i < 3 else TW
        poly(d, [(5 + o, 13.5 - o), (11.5 + o, 13.5 - o),
                 (11.5 + o, 20 - o), (5 + o, 20 - o)], w, closed=True)
    line(d, (8.7, 6.6), (11.5, 6.6), HW)      # grid on top layer
    line(d, (8.7, 9.8), (11.5, 9.8), HW)
    line(d, (10.1, 6.6), (10.1, 13.1), HW)
    arrow(d, (4, 8.2), (7.2, 5.0), TW, head=1.6)   # time axis

def i_fieldvalidation(d):
    x0, y0, x1, y1 = 4.5, 5.0, 13.0, 13.5
    poly(d, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], TW, closed=True)
    for t in (1 / 3.0, 2 / 3.0):              # clean 3x3 field grid
        vx = x0 + (x1 - x0) * t
        hy = y0 + (y1 - y0) * t
        line(d, (vx, y0), (vx, y1), HW, caps=False)
        line(d, (x0, hy), (x1, hy), HW, caps=False)
    for cx in (5.92, 8.75, 11.58):            # voxel samples
        for cy in (6.42, 9.25, 12.08):
            dot(d, (cx, cy), 0.6)
    poly(d, [(10.5, 15.5), (13.5, 20), (21, 8.6)], MW)   # validation check

ICONS = {
    "panobticon_icon": i_panobticon,
    "observeragent_icon": i_observeragent,
    "subjectagent_icon": i_subjectagent,
    "buildingloader_icon": i_buildingloader,
    "cctvloader_icon": i_cctvloader,
    "settings_icon": i_settings,
    "exposure_icon": i_exposure,
    "gaze_icon": i_gaze,
    "dynexp_icon": i_dynexp,
    "dyngaze_icon": i_dyngaze,
    "poweranalyst_icon": i_poweranalyst,
    "spatialprobe_icon": i_spatialprobe,
    "temporalsim_icon": i_temporalsim,
    "asymmetry_icon": i_asymmetry,
    "dynamicasymmetry_icon": i_dynamicasymmetry,
    "flowtectonics_icon": i_flowtectonics,
    "surfacemorph_icon": i_surfacemorph,
    "volumemodulator_icon": i_volumemodulator,
    "fitnessbridge_icon": i_fitnessbridge,
    "displayconductor_icon": i_displayconductor,
    "reportexporter_icon": i_reportexporter,
    "graphreporter_icon": i_graphreporter,
    "visualflow_icon": i_visualflow,
    "baselineisovist_icon": i_baselineisovist,
    "baselinevga_icon": i_baselinevga,
    "correlationreport_icon": i_correlationreport,
    "metricsexport_icon": i_metricsexport,
    "vulnerabilitygrade_icon": i_vulnerabilitygrade,
    "deadzonefinder_icon": i_deadzonefinder,
    "placementoptimizer_icon": i_placementoptimizer,
    "visibilityfield_icon": i_visibilityfield,
    "disparityfield_icon": i_disparityfield,
    "subjectpressure_icon": i_subjectpressure,
    "temporaloverlay_icon": i_temporaloverlay,
    "fieldvalidation_icon": i_fieldvalidation,
}

def main():
    os.makedirs(DST, exist_ok=True)
    for name, fn in ICONS.items():
        img, d = new()
        fn(d)
        img = img.resize((OUT, OUT), Image.LANCZOS)
        img.save(os.path.join(DST, name + ".png"))
    print("generated %d icons -> %s" % (len(ICONS), DST))

if __name__ == "__main__":
    main()
