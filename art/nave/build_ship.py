"""Genera la nave básica T1 (exterior, cabina y zona de carga) y la exporta a FBX para Unity.

Uso (Blender 5.x o el módulo `bpy` de PyPI):
    python build_ship.py --out ../../unity/Assets/Astralware/Art/Ship [--glb vista.glb] [--blend nave.blend]

La nave mira hacia -Y en Blender (+Z en Unity) y apoya las patas en z = 0. Las medidas son las de la referencia de rama
(referencia-nave-inicial.png): 13,6 m de largo, 11,8 m de ancho y 4,2 m de alto.

Piezas separadas que Unity necesita mover o tratar aparte: patas, vidrio, toberas y las dos hojas de la puerta. Los puntos
con nombre (Seat_*, Eye_Pilot, Nozzle_*, Door_Outside, Nose) salen como objetos vacíos.
"""
import argparse
import math
import os
import struct
import sys
import zlib

import bpy
from mathutils import Matrix, Vector

LENGTH, WIDTH, HEIGHT = 13.6, 11.8, 4.2

# --- Paleta: un solo material opaco; cada color es una celda de una textura de 16x1. ---
# nombre: (color sRGB, metálico, suavidad, emisión)
PALETTE = [
    ("white", (222, 218, 228), 0.0, 0.32, 0.0),
    ("white2", (196, 191, 205), 0.0, 0.30, 0.0),
    ("grey", (92, 89, 110), 0.1, 0.30, 0.0),
    ("grey2", (66, 64, 82), 0.1, 0.28, 0.0),
    ("dark", (36, 36, 46), 0.0, 0.25, 0.0),
    ("orange", (244, 122, 28), 0.0, 0.38, 0.0),
    ("orange2", (206, 92, 20), 0.0, 0.35, 0.0),
    ("glow", (255, 146, 34), 0.0, 0.50, 1.0),
    ("lamp", (232, 238, 255), 0.0, 0.50, 1.0),
    ("screen", (30, 140, 235), 0.0, 0.20, 0.9),
    ("screen2", (12, 44, 92), 0.0, 0.20, 0.5),
    ("wall", (112, 108, 130), 0.0, 0.25, 0.0),
    ("wall2", (88, 85, 106), 0.0, 0.25, 0.0),
    ("floor", (74, 72, 90), 0.1, 0.35, 0.0),
    ("letter", (44, 43, 56), 0.0, 0.25, 0.0),
    ("letter_light", (225, 240, 255), 0.0, 0.50, 1.0),
]
COLOR = {entry[0]: i for i, entry in enumerate(PALETTE)}
CELL = 8
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def V(*c):
    return Vector(c)


def lerp(a, b, t):
    return a + (b - a) * t


def rot(axis, degrees):
    return Matrix.Rotation(math.radians(degrees), 3, axis)


# ---------------------------------------------------------------------------------------------- piezas


def poly_normal(pts):
    n = Vector((0, 0, 0))
    for a, b in zip(pts, pts[1:] + pts[:1]):
        n += a.cross(b)
    return n.normalized()


def inset(pts, distance):
    """Contorno convexo encogido una distancia uniforme."""
    if distance == 0:
        return [p.copy() for p in pts]
    n = poly_normal(pts)
    out = []
    for i, p in enumerate(pts):
        e0 = (p - pts[i - 1]).normalized()
        e1 = (pts[(i + 1) % len(pts)] - p).normalized()
        m0, m1 = n.cross(e0), n.cross(e1)
        out.append(p + (m0 + m1) * (distance / max(1 + m0.dot(m1), 0.25)))
    return out


class Part:
    """Una malla con color por cara. Las piezas sólidas orientan solas sus caras hacia fuera."""

    def __init__(self, name, pivot=(0, 0, 0), material="ShipT1"):
        self.name, self.pivot, self.material = name, Vector(pivot), material
        self.verts, self.faces, self.colors = [], [], []

    def face(self, pts, color, toward=None):
        """Cara suelta; toward: dirección hacia la que tiene que mirar."""
        pts = [Vector(p) for p in pts]
        if toward is not None and poly_normal(pts).dot(toward) < 0:
            pts.reverse()
        start = len(self.verts)
        self.verts += pts
        self.faces.append(tuple(range(start, start + len(pts))))
        self.colors.append(COLOR[color])

    def loops(self, rings, color, caps=(None, None), closed=True, inward=False):
        """Une anillos. color: nombre o función (tramo, lado) -> nombre, o None para dejar un hueco."""
        pick = color if callable(color) else (lambda k, i: color)
        n = len(rings[0])
        whole = sum((sum(ring, Vector()) for ring in rings), Vector()) / (n * len(rings))
        for k in range(len(rings) - 1):
            a, b = rings[k], rings[k + 1]
            center = (sum(a, Vector()) + sum(b, Vector())) / (2 * n)
            if (sum(a, Vector()) - sum(b, Vector())).length < 1e-4 * n:
                center = whole  # anillos en el mismo plano: la cara mira hacia afuera del conjunto
            for i in range(n if closed else n - 1):
                j = (i + 1) % n
                c = pick(k, i)
                if c is None:
                    continue
                quad = [a[i], a[j], b[j], b[i]]
                out = sum(quad, Vector()) / 4 - center
                self.face(quad, c, -out if inward else out)
        for ring, cap, sign in ((rings[0], caps[0], -1), (rings[-1], caps[1], 1)):
            if cap:
                axis = sum(rings[-1], Vector()) / n - sum(rings[0], Vector()) / n
                self.face(ring, cap, axis * sign)

    def solid(self, base, top, color, cap=None, bottom=None):
        self.loops([base, top], color, (bottom or cap or color, cap or color))

    def box(self, center, size, color, r=None, bevel=0.12, cap=None):
        """Caja con las cuatro aristas largas en Z y los bordes achaflanados."""
        center, r = Vector(center), r or Matrix.Identity(3)
        hx, hy, hz = (s / 2 for s in size)
        b = min(hx, hy, hz) * bevel * 2
        rings = []
        for z, i in ((-hz, b), (-hz + b, 0), (hz - b, 0), (hz, b)):
            x, y = hx - i, hy - i
            c = min(b, 0.8 * min(x, y))  # en la tapa queda menos lugar: el corte no puede pasar del centro
            pts = [(x - c, -y), (x, -y + c), (x, y - c), (x - c, y), (c - x, y), (-x, y - c), (-x, c - y), (c - x, -y)]
            rings.append([center + r @ V(px, py, z) for px, py in pts])
        self.loops(rings, color, (color, cap or color))

    def block(self, center, size, color, r=None):
        """Caja simple de 6 caras, para detalles chicos."""
        center, r = Vector(center), r or Matrix.Identity(3)
        hx, hy, hz = (s / 2 for s in size)
        ring = lambda z: [center + r @ V(x, y, z) for x, y in ((hx, -hy), (hx, hy), (-hx, hy), (-hx, -hy))]
        self.solid(ring(-hz), ring(hz), color)

    def beam(self, a, b, normal, width, thickness, color, bevel=0.2):
        a, b, normal = Vector(a), Vector(b), Vector(normal)
        axis = (b - a).normalized()
        n = (normal - axis * normal.dot(axis)).normalized()
        self.box((a + b) / 2, (width, thickness, (b - a).length), color, Matrix((axis.cross(n), n, axis)).transposed(), bevel)

    def plate(self, pts, toward, color, height=0.03, gap=0.02, bevel=0.02, cap=None):
        """Panel en relieve sobre una superficie: deja una junta alrededor, que hace de línea de panel."""
        pts = [Vector(p) for p in pts]
        n = poly_normal(pts)
        if n.dot(Vector(toward)) < 0:
            pts.reverse()
            n = -n
        base = inset(pts, gap)
        top = [p + n * height for p in inset(pts, gap + bevel)]
        base = [p - n * 0.01 for p in base]
        self.loops([base, top], color, (None, cap or color))

    def letter(self, center, right, up, size, color, depth=0.012):
        """La "A" de la referencia, como polígonos en relieve."""
        center, right, up = Vector(center), Vector(right).normalized(), Vector(up)
        up = (up - right * up.dot(right)).normalized()
        n = right.cross(up)
        at = lambda x, y: center + (right * x + up * y) * size + n * depth
        for s in (1, -1):
            self.face([at(s * 0.40, -0.5), at(s * 0.23, -0.5), at(s * 0.0, 0.18), at(0, 0.5), at(s * 0.12, 0.5)], color, n)
        self.face([at(-0.22, -0.26), at(0.22, -0.26), at(0.18, -0.12), at(-0.18, -0.12)], color, n)

    def mirrored(self, fn):
        """Ejecuta fn y copia lo que haya agregado al otro lado (x -> -x)."""
        v0, f0 = len(self.verts), len(self.faces)
        fn()
        offset = len(self.verts) - v0
        self.verts += [V(-v.x, v.y, v.z) for v in self.verts[v0:]]
        for f, c in list(zip(self.faces[f0:], self.colors[f0:])):
            self.faces.append(tuple(i + offset for i in reversed(f)))
            self.colors.append(c)


# ---------------------------------------------------------------------------------------------- fuselaje

# Secciones del casco: y, y medio contorno de arriba abajo (borde del techo, hombro, costado, quilla, panza).
HULL = [
    (-6.69, [(0.64, 1.44), (0.88, 1.36), (0.96, 1.18), (0.86, 0.90), (0.56, 0.72)]),
    (-6.12, [(0.74, 1.64), (1.14, 1.50), (1.28, 1.24), (1.18, 0.84), (0.80, 0.57)]),
    (-4.40, [(0.846, 2.203), (1.38, 1.88), (1.54, 1.40), (1.42, 0.94), (0.97, 0.50)]),
    (-2.70, [(0.95, 2.76), (1.56, 2.24), (1.68, 1.54), (1.55, 1.02), (1.05, 0.48)]),
    (-1.55, [(1.00, 2.82), (1.62, 2.28), (1.74, 1.56), (1.60, 1.04), (1.08, 0.48)]),
    (0.70, [(1.00, 2.82), (1.62, 2.28), (1.74, 1.56), (1.60, 1.04), (1.08, 0.48)]),
    (4.70, [(0.95, 2.66), (1.50, 2.16), (1.60, 1.52), (1.46, 1.02), (1.00, 0.58)]),
    (6.45, [(0.66, 2.36), (1.02, 1.98), (1.08, 1.52), (0.98, 1.16), (0.68, 0.94)]),
]
SHOULDER, BELT, SIDE, KEEL = range(4)     # tramos laterales entre los cinco puntos


def hull_point(k, i, side=1):
    y, pts = HULL[k]
    return V(side * pts[i][0], y, pts[i][1])


def hull_ring(k):
    return [hull_point(k, i) for i in range(5)] + [hull_point(k, i, -1) for i in range(4, -1, -1)]


def patch(k, strip, u, v):
    """Punto del casco: u de proa a popa en el tramo k; v de arriba abajo en la franja."""
    a = lerp(hull_point(k, strip), hull_point(k, strip + 1), v)
    b = lerp(hull_point(k + 1, strip), hull_point(k + 1, strip + 1), v)
    return lerp(a, b, u)


def panel(part, k, strip, corners, color, **kw):
    pts = [patch(k, strip, u, v) for u, v in corners]
    outward = sum(pts, Vector()) / len(pts) - V(0, pts[0].y, 1.55)
    part.plate(pts, outward, color, **kw)


def rect(u0, u1, v0=0.0, v1=1.0):
    return [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]


def build_hull(hull, glass):
    # Hueco del parabrisas (techo) y de las ventanas laterales (hombro) entre las secciones 1 y 3.
    def base(k, i):
        window = k in (1, 2)
        if window and i in (9, 0, 8):
            return None
        return "grey2" if i in (3, 4, 5) else "grey"
    hull.loops([hull_ring(k) for k in range(len(HULL))], base, ("grey2", "grey2"))

    # Vidrio: parabrisas y dos paños por lado.
    glass.face([hull_point(1, 0), hull_point(3, 0), hull_point(3, 0, -1), hull_point(1, 0, -1)], "dark", V(0, -1, 1))

    def windows():
        for k in (1, 2):
            a, b, c, d = hull_point(k, 0), hull_point(k + 1, 0), hull_point(k + 1, 1), hull_point(k, 1)
            glass.face([a, b, d], "dark", V(1, 0, 0.5))
            glass.face([b, c, d], "dark", V(1, 0, 0.5))
    glass.mirrored(windows)

    def sides():
        out = V(1, 0, 0.6)
        # Marco gris de la cabina.
        for a, b, w in (((1, 0), (3, 0), 0.13), ((1, 1), (2, 1), 0.11), ((2, 1), (3, 1), 0.11), ((3, 0), (2, 1), 0.10)):
            hull.beam(hull_point(*a), hull_point(*b), out, w, 0.09, "grey")
        # Franja naranja: nace en la proa y sube por el borde de las ventanas.
        for k, corners in ((0, [(0, 0), (1, 0), (1, 1), (0, 1)]), (1, [(0, 0), (1, 0), (1, .62), (0, 1)]),
                           (2, [(0, 0), (1, 0), (1, .22), (0, .62)])):
            panel(hull, k, BELT, corners, "orange", height=0.05, gap=0.004)
        # Costado blanco bajo la franja.
        panel(hull, 1, BELT, [(0.05, 1), (1, .62), (1, 1)], "white", height=0.03, gap=0.0)
        panel(hull, 2, BELT, [(0, .62), (1, .22), (1, 1), (0, 1)], "white", height=0.03, gap=0.004)
        panel(hull, 0, SIDE, rect(0.06, 1), "white", gap=0.008)
        panel(hull, 1, SIDE, rect(0, 0.62), "white", gap=0.008)
        panel(hull, 1, SIDE, rect(0.62, 1), "white", gap=0.008)
        panel(hull, 2, SIDE, rect(0, 1, 0, 0.55), "white", gap=0.008)
        # Banda naranja detrás de la cabina: techo, hombro y arranque del costado.
        panel(hull, 3, SHOULDER, rect(0.02, 0.86), "orange", height=0.06, gap=0.0)
        panel(hull, 3, BELT, [(0.02, 0), (0.86, 0), (0.62, .30), (0.02, .30)], "orange", height=0.06, gap=0.0)
        # Costado blanco con la A.
        panel(hull, 3, BELT, [(0, .30), (0.62, .30), (0.86, 0), (1, 0), (1, 1), (0, 1)], "white", height=0.035, gap=0.012)
        panel(hull, 3, SIDE, rect(0, 1, 0, 0.55), "white", gap=0.012)
        panel(hull, 4, SHOULDER, rect(-0.04, 0.46), "white", height=0.035, gap=0.014)
        panel(hull, 4, SHOULDER, rect(0.46, 0.78), "white", height=0.035, gap=0.014)
        panel(hull, 4, SHOULDER, [(0.78, 0), (1, 0), (0.92, 1), (0.78, 1)], "white2", height=0.02, gap=0.014)
        panel(hull, 4, BELT, rect(0, 0.40), "white", height=0.035, gap=0.012)
        panel(hull, 4, BELT, [(0.40, 0), (0.80, 0), (0.62, 1), (0.40, 1)], "white", height=0.035, gap=0.012)
        a, b = patch(4, BELT, 0.02, 0.48), patch(4, BELT, 0.40, 0.48)
        n = poly_normal([patch(4, BELT, 0, 0), patch(4, BELT, 0, 1), patch(4, BELT, 1, 1)])
        n = n if n.x > 0 else -n
        up = patch(4, BELT, 0, 0) - patch(4, BELT, 0, 1)
        hull.letter(lerp(a, b, 0.5) + n * 0.036, up.cross(n), up, 0.56, "letter")
        # Popa: hombros grises con tapas claras.
        for u0, u1, c in ((0.05, 0.35, "grey"), (0.38, 0.66, "grey2"), (0.70, 0.96, "grey")):
            panel(hull, 5, SHOULDER, rect(u0, u1, 0.1, 0.9), c, height=0.05)
        panel(hull, 6, SHOULDER, rect(0.05, 0.8, 0.08, 0.92), "white2", height=0.04)
        # Quilla oscura, luces de costado y tapas de panza.
        for k, u0, u1 in ((1, 0.25, 0.95), (2, 0.05, 0.95), (3, 0.0, 1.0), (4, 0.02, 0.48), (4, 0.52, 0.98), (5, 0.03, 0.45), (5, 0.5, 0.97)):
            panel(hull, k, KEEL, rect(u0, u1, 0.10, 0.92), "grey", height=0.03)
        for k, strip, u0, u1, v0, v1 in ((2, SIDE, 0.30, 0.72, 0.64, 0.90), (4, BELT, 0.64, 0.80, 0.10, 0.32),
                                         (4, SIDE, 0.10, 0.34, 0.60, 0.84), (5, SIDE, 0.62, 0.80, 0.4, 0.62)):
            panel(hull, k, strip, [(u0 + 0.03, v0), (u1, v0), (u1 - 0.03, v1), (u0, v1)], "orange", height=0.055, gap=-0.02)
            panel(hull, k, strip, [(u0 + 0.03, v0), (u1, v0), (u1 - 0.03, v1), (u0, v1)], "glow", height=0.075, gap=0.022)
        # Faros de proa.
        hull.box((0.62, -6.67, 1.05), (0.46, 0.16, 0.28), "orange", rot("Z", 12))
        hull.box((0.63, -6.74, 1.05), (0.35, 0.10, 0.18), "glow", rot("Z", 12))
        hull.box((1.00, -6.48, 1.05), (0.10, 0.32, 0.17), "glow", rot("Z", 30))
    hull.mirrored(sides)

    # Marco transversal, proa y banda naranja del techo.
    hull.beam(hull_point(1, 0, -1), hull_point(1, 0), V(0, -1, 1), 0.15, 0.09, "grey")
    hull.beam(hull_point(3, 0, -1), hull_point(3, 0), V(0, -1, 1), 0.15, 0.10, "grey")
    top = lambda k, u, x: lerp(hull_point(k, 0), hull_point(k + 1, 0), u) * 1.0 - X * (1 - x) * lerp(hull_point(k, 0), hull_point(k + 1, 0), u).x
    quad = lambda k, u0, u1, x0=-1, x1=1: [top(k, u0, x0), top(k, u1, x0), top(k, u1, x1), top(k, u0, x1)]
    hull.plate(quad(0, 0.0, 0.92), Z, "orange", 0.05, 0.004)
    hull.box((0, -6.68, 1.30), (1.30, 0.12, 0.14), "orange")
    hull.plate(quad(3, 0.02, 0.86), Z, "orange", 0.06, 0.0)
    hull.plate(quad(4, -0.05, 0.28), Z, "white", 0.035)
    hull.plate(quad(4, 0.28, 1.0), Z, "grey", 0.02)
    hull.box((0, -6.71, 1.04), (0.56, 0.08, 0.15), "dark")
    hull.box((0, -6.62, 0.79), (0.96, 0.22, 0.08), "grey")
    build_spine(hull)


def build_spine(hull):
    def vents():
        # Tomas de aire del lomo con marco naranja.
        c = V(0.70, -0.42, 2.98)
        hull.box(c + V(0, 0.62, 0), (0.72, 1.60, 0.40), "grey", bevel=0.25)
        hull.box(c + V(0, 0.75, 0.21), (0.52, 1.20, 0.06), "white")
        for z in (-0.17, 0.17):
            hull.box(c + V(0, -0.20, z), (0.80, 0.34, 0.09), "orange")
        for x in (-0.36, 0.36):
            hull.box(c + V(x, -0.20, 0), (0.09, 0.34, 0.40), "orange")
        hull.block(c + V(0, -0.16, 0), (0.66, 0.10, 0.30), "dark")
        for z in (-0.08, 0.0, 0.08):
            hull.block(c + V(0, -0.24, z), (0.64, 0.10, 0.022), "grey2", rot("X", 25))
        hull.box((0.62, 2.60, 2.92), (0.34, 2.10, 0.34), "grey2", bevel=0.25)
        hull.box((0.62, 2.20, 3.11), (0.22, 0.80, 0.05), "grey")
        hull.box((0.55, 5.20, 2.66), (0.34, 1.50, 0.26), "grey", bevel=0.25)
    hull.mirrored(vents)
    hull.box((0, 0.10, 2.92), (0.52, 0.70, 0.12), "orange", bevel=0.25)
    hull.box((0, 0.10, 2.99), (0.30, 0.44, 0.06), "dark")
    hull.box((0, 2.35, 3.00), (0.90, 2.50, 0.44), "grey", bevel=0.3)
    hull.box((0, 2.10, 3.24), (0.74, 1.30, 0.12), "orange", bevel=0.3)
    hull.box((0, 2.10, 3.31), (0.46, 0.90, 0.07), "grey2", bevel=0.3)
    hull.box((0, 1.12, 3.02), (0.60, 0.10, 0.20), "dark")
    hull.box((0, 4.75, 2.80), (0.70, 1.90, 0.34), "grey2", bevel=0.3)
    hull.box((0, 4.65, 2.99), (0.46, 1.10, 0.07), "white2", bevel=0.3)
    # Antena.
    hull.box((0, 2.45, 3.42), (0.16, 0.16, 0.18), "grey")
    hull.block((0, 2.45, 3.72), (0.05, 0.05, 0.52), "grey")
    hull.block((0, 2.45, 4.07), (0.035, 0.035, 0.22), "glow")
    # Popa entre los motores: escotilla.
    hull.box((0, 6.46, 1.62), (1.10, 0.12, 1.02), "grey", bevel=0.4)
    hull.box((0, 6.52, 1.62), (0.80, 0.10, 0.76), "grey2", bevel=0.4)
    for z in (1.40, 1.62, 1.84):
        hull.block((0, 6.58, z), (0.60, 0.04, 0.05), "dark")
    hull.box((0, 6.40, 2.22), (0.70, 0.20, 0.10), "glow")


# ---------------------------------------------------------------------------------------------- motores, alas y derivas

ENGINE_X, ENGINE_Z, ENGINE_R = 2.16, 2.08, 0.66


def engine_ring(y, r, cut=0.36):
    c, k = V(ENGINE_X, y, ENGINE_Z), r * cut
    pts = [(r - k, r), (r, r - k), (r, k - r), (r - k, -r), (k - r, -r), (-r, k - r), (-r, r - k), (k - r, r)]
    return [c + V(x, 0, z) for x, z in pts]


def build_engines(hull, nozzle):
    def engine():
        ring = engine_ring
        hull.loops([ring(-0.05, 0.60), ring(0.20, 0.64), ring(1.55, 0.66), ring(1.62, 0.58), ring(1.90, 0.58), ring(1.97, 0.66),
                    ring(5.45, 0.66), ring(5.52, 0.60), ring(5.75, 0.60)], lambda k, i: "dark" if k in (3, 7) else "grey2")
        # Toma: marco naranja, hueco y rejilla.
        hull.loops([ring(0.12, 0.70), ring(-0.30, 0.70), ring(-0.36, 0.64), ring(-0.36, 0.52), ring(-0.10, 0.50)],
                   lambda k, i: "orange" if k < 3 else "dark")
        hull.loops([ring(-0.30, 0.70), ring(0.12, 0.70), ring(0.12, 0.60)], lambda k, i: "orange2" if k else None)
        # El interior de la toma mira hacia el eje.
        hull.loops([ring(-0.36, 0.52), ring(-0.10, 0.50)], "dark", inward=True)
        hull.face(ring(-0.10, 0.50), "dark", -Y)
        for z in (-0.30, -0.10, 0.10, 0.30):
            hull.block(V(ENGINE_X, -0.20, ENGINE_Z + z), (0.98, 0.16, 0.05), "grey", rot("X", 25))
        # Filo de luz exterior de la toma.
        hull.box((ENGINE_X + 0.70, -0.12, ENGINE_Z), (0.05, 0.12, 0.72), "glow")
        # Carenado claro.
        for y0, y1, colors in ((0.24, 1.52, ("white", "white", "grey")), (2.02, 3.62, ("white", "white", "grey")),
                               (3.66, 5.40, ("white2", "grey", "grey"))):
            a, b = ring(y0, 0.655), ring(y1, 0.655)
            for i, color in ((7, colors[0]), (0, colors[1]), (1, colors[2])):
                j = (i + 1) % 8
                mid = (a[i] + a[j]) / 2 - V(ENGINE_X, y0, ENGINE_Z)
                hull.plate([a[i], b[i], b[j], a[j]], mid, color, 0.035, 0.02)
        hull.box((ENGINE_X + 0.70, 2.75, ENGINE_Z + 0.10), (0.05, 0.90, 0.24), "dark")
        hull.box((ENGINE_X + 0.70, 4.55, ENGINE_Z + 0.14), (0.05, 0.70, 0.12), "glow")
        # Aro de popa: naranja con filo de luz.
        hull.loops([ring(5.70, 0.60), ring(5.74, 0.72), ring(6.30, 0.74), ring(6.36, 0.70)], "orange", (None, None))
        hull.loops([ring(6.36, 0.70), ring(6.44, 0.70), ring(6.52, 0.70)], "glow")
        hull.loops([ring(6.52, 0.70), ring(6.56, 0.74), ring(6.74, 0.72), ring(6.80, 0.66)], "grey2")
        hull.loops([ring(6.80, 0.66), ring(6.80, 0.52)], "dark")
        for a, b in ((ring(6.80, 0.66), ring(6.80, 0.52)),):
            for i in range(8):
                hull.face([a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i]], "dark", Y)
        hull.loops([ring(6.80, 0.52), ring(6.40, 0.42)], "dark", inward=True)
        nozzle.face(ring(6.42, 0.43), "glow", Y)
        nozzle.loops([ring(6.60, 0.475), ring(6.42, 0.43)], "glow", inward=True)
    n0 = (len(nozzle.verts), len(nozzle.faces))
    hull.mirrored(engine)
    # hull.mirrored solo copia el casco: la tobera se copia aparte.
    count = len(nozzle.verts) - n0[0]
    nozzle.verts += [V(-v.x, v.y, v.z) for v in nozzle.verts[n0[0]:]]
    for f in list(nozzle.faces[n0[1]:]):
        nozzle.faces.append(tuple(i + count for i in reversed(f)))
        nozzle.colors.append(COLOR["glow"])


# Alas: raíz y punta como (x, y del borde de ataque, y del borde de fuga, z, espesor).
WING_ROOT, WING_TIP = (1.45, -1.30, 4.70, 1.42, 0.44), (5.85, 2.75, 4.55, 0.98, 0.13)
WING_CHORD = (0.0, 0.16, 0.78, 1.0)


def wing_point(t, chord, face):
    """t: raíz a punta; chord: ataque a fuga; face: 1 arriba, -1 abajo."""
    x, y0, y1, z, h = (lerp(a, b, t) for a, b in zip(WING_ROOT, WING_TIP))
    if chord <= WING_CHORD[1]:
        k = lerp(0.24, 1, chord / WING_CHORD[1])
    elif chord >= WING_CHORD[2]:
        k = lerp(1, 0.24, (chord - WING_CHORD[2]) / (1 - WING_CHORD[2]))
    else:
        k = 1
    return V(x, lerp(y0, y1, chord), z + face * k * h / 2)


def build_wings(hull):
    def wing():
        section = lambda t: [wing_point(t, c, 1) for c in WING_CHORD] + [wing_point(t, c, -1) for c in reversed(WING_CHORD)]
        hull.loops([section(0), section(1)], "grey2", ("grey2", "orange"))

        def on(t0, t1, c0, c1, color, face=1, height=0.03, gap=0.018, c0b=None, c1b=None):
            c0b, c1b = c0 if c0b is None else c0b, c1 if c1b is None else c1b
            pts = [wing_point(t0, c0, face), wing_point(t0, c1, face), wing_point(t1, c1b, face), wing_point(t1, c0b, face)]
            hull.plate(pts, V(0, 0, face), color, height, gap)
        a, b = WING_CHORD[1], WING_CHORD[2]
        for t0, t1, color in ((0.02, 0.22, "white"), (0.22, 0.40, "white"), (0.40, 0.53, "orange"), (0.53, 0.82, "white"), (0.82, 1.0, "orange")):
            on(t0, t1, 0.0, a, color, gap=0.008)
            on(t0, t1, a, 0.50, color, gap=0.008 if color == "orange" else 0.018)
        on(0.05, 0.50, 0.50, b, "white2")
        on(0.53, 0.82, 0.50, b, "white")
        on(0.82, 1.0, 0.50, 1.0, "orange", gap=0.008)
        on(0.10, 0.48, b, 1.0, "grey")
        on(0.53, 0.82, b, 1.0, "grey")
        on(0.20, 0.44, 0.56, 0.70, "dark", height=0.045)
        on(0.58, 0.78, 0.58, 0.70, "grey2", height=0.045)
        # Panza del ala.
        for t0, t1, color in ((0.04, 0.40, "grey"), (0.40, 0.53, "orange2"), (0.53, 0.82, "grey"), (0.82, 1.0, "orange")):
            on(t0, t1, a, b, color, -1)
        # Luces del borde de ataque y de la punta.
        for t0, t1 in ((0.41, 0.52), (0.88, 0.99)):
            p, q = wing_point(t0, 0, 1), wing_point(t1, 0, 1)
            p.z, q.z = wing_point(t0, 0, 0).z, wing_point(t1, 0, 0).z
            hull.beam(p, q, V(0, -1, 0), 0.09, 0.09, "glow")
        hull.beam(wing_point(1, 0.12, 0) + X * 0.02, wing_point(1, 0.9, 0) + X * 0.02, X, 0.07, 0.05, "glow")
        # Raíz: carenado que une el ala con el casco y el motor.
        hull.box((1.95, 1.90, 1.46), (0.95, 5.2, 0.30), "grey2", bevel=0.3)
    hull.mirrored(wing)


def build_fins(hull):
    def fin():
        # Contorno (y, z, x): deriva inclinada hacia atrás y hacia fuera.
        lo0, lo1, hi0, hi1 = V(1.62, 2.55, 2.62), V(1.62, 5.35, 2.62), V(2.02, 5.10, HEIGHT - 0.015), V(2.02, 6.35, HEIGHT - 0.015)
        out = (hi0 - lo0).cross(Y).normalized()
        out = out if out.x > 0 else -out
        at = lambda u, v: lerp(lerp(lo0, lo1, u), lerp(hi0, hi1, u), v)
        ring = lambda v, h: [at(0, v), at(0.18, v) + out * h, at(0.85, v) + out * h, at(1, v), at(0.85, v) - out * h, at(0.18, v) - out * h]
        hull.loops([ring(0, 0.13), ring(1, 0.06)], "grey2", ("grey2", "orange"))
        for s in (1, -1):
            def on(u0, u1, v0, v1, color, **kw):
                p = lambda u, v: at(u, v) + out * s * lerp(0.13, 0.06, v)
                hull.plate([p(u0, v0), p(u1, v0), p(u1, v1), p(u0, v1)], out * s, color, **kw)
            on(0.16, 0.86, 0.16, 0.80, "white", height=0.025, gap=0.012)
            on(0.16, 0.86, 0.80, 1.0, "orange", height=0.035, gap=0.004)
            on(0.30, 0.86, 0.04, 0.15, "orange", height=0.035, gap=0.004)
            # Los filos de ataque y de fuga siguen los colores de la cara.
            for v0, v1, color in ((0.0, 0.80, "white"), (0.80, 1.0, "orange")):
                for u0, u1 in ((0.0, 0.17), (1.0, 0.85)):
                    q = lambda u, v, h: at(u, v) + out * s * h * lerp(0.13, 0.06, v)
                    hull.plate([q(u0, v0, 0.05), q(u1, v0, 1), q(u1, v1, 1), q(u0, v1, 0.05)], out * s, color, height=0.02, gap=0.004, bevel=0.004)
        c = at(0.55, 0.50) + out * (0.095 + 0.026)
        hull.letter(c, Y, at(0.55, 1) - at(0.55, 0), 0.58, "letter")
        c = at(0.55, 0.50) - out * (0.095 + 0.026)
        hull.letter(c, -Y, at(0.55, 1) - at(0.55, 0), 0.58, "letter")
        hull.box((1.66, 3.9, 2.70), (0.44, 2.9, 0.16), "grey", bevel=0.3)
    hull.mirrored(fin)


# ---------------------------------------------------------------------------------------------- patas

GEAR = {"FL": (V(0.80, -3.55, 0.56), V(1.18, -3.85, 0.0)), "BL": (V(1.18, 2.70, 0.60), V(1.72, 2.95, 0.0))}


def build_gear():
    parts = []
    for name, (hip, foot) in GEAR.items():
        for side, suffix in ((1, name), (-1, name.replace("L", "R"))):
            flip = lambda v: V(v.x * side, v.y, v.z)
            h, f = flip(hip), flip(foot)
            leg = Part("GearLeg_" + suffix, h)
            knee = lerp(h, f, 0.52) + V(side * 0.10, 0, 0.04)
            ankle = f + V(0, 0, 0.17)
            across = V(0, 1, 0)
            leg.box(h + V(0, 0, 0.02), (0.44, 0.60, 0.20), "grey2")
            leg.beam(h + V(0, 0, 0.05), knee, across, 0.24, 0.32, "grey")
            leg.beam(knee, ankle, across, 0.16, 0.24, "grey2")
            leg.beam(h + V(-side * 0.1, 0.22, 0), lerp(knee, ankle, 0.5) + V(0, 0.10, 0), X, 0.07, 0.07, "dark")
            leg.box(knee, (0.20, 0.42, 0.20), "dark")
            pad = Part("GearFoot_" + suffix, f + V(0, 0, 0.17))
            base = [f + V(x, y, 0.0) for x, y in ((0.34, -0.46), (0.34, 0.46), (-0.34, 0.46), (-0.34, -0.46))]
            mid = [f + V(x, y, 0.09) for x, y in ((0.36, -0.48), (0.36, 0.48), (-0.36, 0.48), (-0.36, -0.48))]
            top = [f + V(x, y, 0.17) for x, y in ((0.24, -0.32), (0.24, 0.32), (-0.24, 0.32), (-0.24, -0.32))]
            pad.loops([base, mid, top], "orange", ("grey2", "orange"))
            pad.box(f + V(0, 0, 0.19), (0.26, 0.40, 0.12), "grey2")
            parts += [leg, pad]
    return parts


# ---------------------------------------------------------------------------------------------- interior

FLOOR = 0.78
DECK_FRONT, BULKHEAD, DECK_BACK = -5.55, -2.62, 4.45
# Medio contorno interior de la zona de carga, del piso al techo.
ROOM = [(1.18, FLOOR), (1.44, 1.45), (1.42, 2.12), (0.82, 2.62)]


def room_ring(y, grow=0.0):
    half = [V(x + grow, y, z + (grow if z > 2 else 0)) for x, z in ROOM]
    return half + [V(-p.x, p.y, p.z) for p in reversed(half)]


def build_interior(room, doors):
    # Cabina: piso, zócalo hasta el borde de las ventanas y tapa delantera.
    front = [V(0.74, DECK_FRONT, FLOOR), V(1.02, DECK_FRONT, 1.10), V(1.10, DECK_FRONT, 1.58)]
    mid = [V(1.02, -4.4, FLOOR), V(1.32, -4.4, 1.25), V(1.33, -4.4, 1.83)]
    back = [V(1.18, BULKHEAD, FLOOR), V(1.46, BULKHEAD, 1.45), V(1.53, BULKHEAD, 2.24)]
    for a, b in ((front, mid), (mid, back)):
        for s in (1, -1):
            f = lambda v: V(v.x * s, v.y, v.z)
            for i, color in ((0, "wall2"), (1, "wall")):
                room.face([f(a[i]), f(b[i]), f(b[i + 1]), f(a[i + 1])], color, V(-s, 0, 0))
        room.face([a[0], b[0], V(-b[0].x, b[0].y, FLOOR), V(-a[0].x, a[0].y, FLOOR)], "floor", Z)
    f = [V(-v.x, v.y, v.z) for v in reversed(front)]
    room.face(front + f, "dark", Y)

    # Zona de carga: piso, paredes y techo hacia dentro.
    def colors(k, i):
        return ("wall2", "wall", "wall", "wall2", "wall", "wall", "wall2", "floor")[i]
    room.loops([room_ring(BULKHEAD), room_ring(DECK_BACK)], colors, inward=True)

    # Mamparo entre cabina y carga, con paso de 1,1 m.
    for y, toward in ((BULKHEAD - 0.08, -Y), (BULKHEAD + 0.08, Y)):
        grow = 0.10
        for s in (1, -1):
            pts = [(0.55, FLOOR), (1.18, FLOOR), (1.46, 1.45), (1.53, 2.24), (0.95, 2.74), (0.55, 2.74)]
            room.face([V(s * x, y, z) for x, z in pts], "wall", toward)
        room.face([V(x, y, z) for x, z in ((0.55, 2.52), (0.55, 2.74), (-0.55, 2.74), (-0.55, 2.52))], "wall", toward)
    for s in (1, -1):
        room.box((s * 0.57, BULKHEAD, 1.65), (0.10, 0.26, 1.78), "grey2")
        room.box((s * 0.57, BULKHEAD - 0.14, 1.65), (0.05, 0.03, 1.30), "glow")
        room.box((s * 0.57, BULKHEAD + 0.14, 1.65), (0.05, 0.03, 1.30), "glow")
    room.box((0, BULKHEAD, 2.55), (1.24, 0.26, 0.08), "grey2")

    build_cockpit(room)
    build_cargo(room, doors)


def build_seat(room, at, yaw, pilot):
    r = rot("Z", yaw)
    p = lambda x, y, z: Vector(at) + r @ V(x, y, z)
    k = 1.0 if pilot else 0.86
    if pilot:
        room.box(p(0, 0.02, 0.10), (0.46, 0.50, 0.08), "grey2", r)
        room.box(p(0, 0.02, 0.24), (0.20, 0.22, 0.26), "dark", r)
    else:
        room.beam(p(0, 0.24, 0.30), p(0, -0.05, 0.36), Z, 0.10, 0.08, "dark")
    room.box(p(0, -0.02, 0.43), (0.56 * k, 0.56 * k, 0.14), "dark", r, 0.3)
    room.box(p(0, 0.27, 0.86), (0.54 * k, 0.14, 0.78), "dark", r @ rot("X", -8), 0.3)
    room.box(p(0, 0.34, 1.32), (0.32, 0.13, 0.22), "dark", r @ rot("X", -8), 0.3)
    for s in (1, -1):
        room.box(p(s * 0.27 * k, 0.26, 0.86), (0.07, 0.19, 0.70), "orange", r @ rot("X", -8), 0.3)
        room.box(p(s * 0.27 * k, -0.02, 0.46), (0.07, 0.54 * k, 0.15), "orange", r, 0.3)
        if pilot:
            room.box(p(s * 0.36, -0.02, 0.70), (0.10, 0.44, 0.07), "orange", r, 0.3)
            room.box(p(s * 0.36, 0.10, 0.56), (0.05, 0.08, 0.24), "grey2", r)
            room.block(p(s * 0.36, -0.20, 0.79), (0.04, 0.05, 0.14), "grey")
    room.box(p(0, 0.255, 1.33), (0.18, 0.05, 0.05), "orange", r @ rot("X", -8))


SEATS = [("Seat_Pilot", V(0, -3.74, FLOOR), 0), ("Seat_1", V(1.02, -1.75, FLOOR), -90),
         ("Seat_2", V(1.02, -0.95, FLOOR), -90), ("Seat_3", V(1.02, -0.15, FLOOR), -90)]


def build_cockpit(room):
    build_seat(room, SEATS[0][1], 0, True)
    # Tablero: mesa y tres pantallas inclinadas hacia el piloto.
    room.box((0, -4.92, 1.06), (1.70, 0.60, 0.60), "wall2", bevel=0.2)
    room.box((0, -4.62, 1.36), (1.50, 0.34, 0.10), "grey", rot("X", -18))
    tilt = rot("Z", 180) @ rot("X", 62)     # de cara al piloto, que mira hacia -Y
    room.box((0, -4.90, 1.52), (0.92, 0.50, 0.10), "grey2", tilt)
    screen = lambda x, w, yaw, h=0.36: (V(x, -4.90 + abs(x) * 0.10, 1.52), (w, h, 0.02), rot("Z", yaw) @ tilt)
    c, size, r = screen(0, 0.56, 0)
    room.box(c + r @ Z * 0.055, size, "screen", r)
    room.letter(c + r @ Z * 0.066, r @ X, r @ Y, 0.24, "letter_light")
    for s in (1, -1):
        c, size, r = screen(s * 0.62, 0.36, s * 14, 0.30)
        room.box(c, (0.46, 0.42, 0.10), "grey2", r)
        room.box(c + r @ Z * 0.055, size, "screen2", r)
        for i, w in enumerate((0.26, 0.16, 0.22)):
            room.block(c + r @ V(-(0.28 - w) / 2, 0.08 - i * 0.08, 0.068), (w, 0.022, 0.006), "screen", r)
        for i in range(5):
            room.block((s * (0.18 + i * 0.11), -4.60, 1.425 - 0.0), (0.05, 0.05, 0.03), ("glow", "wall", "screen", "orange", "wall")[i], rot("X", -18))
        # Consolas laterales.
        room.box((s * 0.98, -4.02, 1.02), (0.40, 1.10, 0.50), "wall2", bevel=0.2)
        room.box((s * 0.94, -4.02, 1.29), (0.36, 1.04, 0.07), "grey", rot("Y", -s * 14))
        room.box((s * 0.94, -4.26, 1.335), (0.24, 0.34, 0.02), "screen", rot("Y", -s * 14))
        for i in range(6):
            room.block((s * (0.88 + 0.11 * (i % 2)), -3.94 + 0.12 * (i // 2), 1.33 + 0.027 * (i % 2)), (0.055, 0.055, 0.03),
                       ("glow", "orange", "wall", "glow", "screen", "wall")[i], rot("Y", -s * 14))
        # Luz de cortesía en el zócalo.
        room.box((s * 1.395, -3.15, 1.62), (0.03, 0.10, 0.44), "glow")
    room.block((0, -4.45, FLOOR + 0.02), (0.60, 0.40, 0.04), "grey2")


def build_cargo(room, doors):
    # Costillas, paneles y luces.
    ribs = (-2.30, -0.95, 0.40, 1.75, 3.10, 4.30)
    for y in ribs:
        ring = room_ring(y)
        for a, b in zip(ring[:-1], ring[1:]):
            room.beam(a, b, (V(0, y, 1.7) - (a + b) / 2), 0.16, 0.10, "grey2")
    for y0, y1 in zip(ribs[:-1], ribs[1:]):
        for s in (1, -1):
            f = lambda i, y: V(s * ROOM[i][0], y, ROOM[i][1])
            for i, color in ((0, "wall2"), (1, "wall"), (2, "wall2")):
                room.plate([f(i, y0 + 0.10), f(i, y1 - 0.10), f(i + 1, y1 - 0.10), f(i + 1, y0 + 0.10)],
                           V(-s, 0, -0.3 if i == 2 else 0), color, 0.025, 0.05)
        mid = (y0 + y1) / 2
        room.box((0, mid, 2.60), (0.34, 0.92, 0.05), "grey2")
        room.box((0, mid, 2.575), (0.22, 0.80, 0.03), "lamp")
        for s in (1, -1):
            room.box((s * 1.14, mid, 2.33), (0.07, 0.60, 0.07), "glow", rot("Y", s * 45))
            room.box((s * 0.62, mid, FLOOR + 0.006), (0.07, y1 - y0 - 0.10, 0.016), "orange")
            room.plate([V(s * 0.70, y0 + .04, FLOOR), V(s * 1.10, y0 + .04, FLOOR), V(s * 1.10, y1 - .04, FLOOR), V(s * 0.70, y1 - .04, FLOOR)], Z, "wall2", 0.012, 0.01, 0.01)
        room.plate([V(-0.54, y0 + .04, FLOOR), V(0.54, y0 + .04, FLOOR), V(0.54, y1 - .04, FLOOR), V(-0.54, y1 - .04, FLOOR)], Z, "grey2", 0.012, 0.01, 0.01)
    for y in ribs[1:-1]:
        for s in (1, -1):
            room.box((s * 1.36, y, 1.72), (0.04, 0.07, 0.66), "glow")
    for _, at, yaw in SEATS[1:]:
        build_seat(room, at, yaw, False)

    # Cajas blancas con correas naranjas y estante.
    def crate(x, y, z, w, d, h, strap="orange", body="white"):
        room.box((x, y, z + h / 2), (w, d, h), body, bevel=0.10)
        room.box((x, y, z + h / 2), (w + 0.03, 0.12, h + 0.03), strap)
        room.box((x, y, z + h * 0.70), (w + 0.015, d + 0.015, 0.035), "grey2")
        room.box((x + w / 2 * (-1 if x > 0 else 1), y, z + h * 0.45), (0.045, 0.16, 0.10), "grey2")
    crate(-0.96, -1.70, FLOOR, 0.56, 0.80, 0.62)
    crate(-0.96, -0.82, FLOOR, 0.56, 0.80, 0.62)
    crate(-1.00, -1.26, FLOOR + 0.63, 0.46, 0.66, 0.42)
    crate(-0.98, 0.98, FLOOR, 0.50, 0.62, 0.48, "orange2", "wall")
    crate(0.98, 1.10, FLOOR, 0.52, 0.80, 0.60)
    crate(0.98, 3.75, FLOOR, 0.46, 0.60, 0.46)
    for y in (1.95, 3.05):
        for x in (-1.24, -0.78):
            room.block((x, y, FLOOR + 0.72), (0.05, 0.05, 1.44), "grey")
    for z in (0.10, 0.58, 1.06):
        room.block((-1.01, 2.50, FLOOR + z), (0.52, 1.16, 0.04), "grey2")
        for i, (w, h, color) in enumerate(((0.30, 0.26, "orange"), (0.26, 0.20, "white2"), (0.28, 0.28, "orange2"))):
            if (i + round(z * 10)) % 4 != 3:
                room.box((-1.0, 2.14 + i * 0.36, FLOOR + z + 0.02 + h / 2), (0.36, w, h), color)

    # Pared del fondo y puerta doble con la A.
    ring = room_ring(DECK_BACK)
    room.face(ring, "wall2", -Y)
    y = DECK_BACK - 0.04
    door = [(0.62, FLOOR), (0.62, 2.22), (0.44, 2.42)]
    for s in (1, -1):
        leaf = doors[0] if s > 0 else doors[1]
        base = [V(s * x, y, z) for x, z in [(0.004, FLOOR)] + door + [(0.004, 2.42)]]
        leaf.loops([base, [p - Y * 0.06 for p in base]], "wall", ("wall", "wall"))
        leaf.plate([V(s * x, y - 0.06, z) for x, z in ((0.05, FLOOR + 0.08), (0.54, FLOOR + 0.08), (0.54, 1.25), (0.05, 1.25))], -Y, "wall2", 0.02)
        leaf.box((s * 0.53, y - 0.08, 1.72), (0.05, 0.04, 0.34), "orange")
        # Media A en cada hoja.
        at = lambda px, pz: V(s * px * 0.56, y - 0.075, 1.78 + pz * 0.56)
        leaf.face([at(0.40, -0.5), at(0.23, -0.5), at(0.01, 0.18), at(0.01, 0.5), at(0.12, 0.5)], "letter", -Y)
        leaf.face([at(0.01, -0.26), at(0.22, -0.26), at(0.18, -0.12), at(0.01, -0.12)], "letter", -Y)
        for a, b in zip(door[:-1], door[1:]):
            pa, pb = V(s * (a[0] + 0.07), y - 0.05, a[1]), V(s * (b[0] + 0.07), y - 0.05, b[1] + 0.03)
            room.beam(pa, pb, -Y, 0.15, 0.14, "orange")
            room.beam(lerp(pa, pb, 0.04) - Y * 0.08, lerp(pa, pb, 0.96) - Y * 0.08, -Y, 0.06, 0.03, "glow")
    room.beam(V(-0.50, y - 0.05, 2.49), V(0.50, y - 0.05, 2.49), -Y, 0.15, 0.14, "orange")
    room.beam(V(-0.46, y - 0.13, 2.49), V(0.46, y - 0.13, 2.49), -Y, 0.06, 0.03, "glow")


# ---------------------------------------------------------------------------------------------- exportación


def write_png(path, pixels, width, height):
    raw = b"".join(b"\0" + bytes(c for px in pixels[y * width:(y + 1) * width] for c in px) for y in range(height))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

    with open(path, "wb") as fh:
        fh.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
                 + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def write_palettes(folder):
    def image(fn):
        return [fn(entry) for entry in PALETTE for _ in range(CELL)] * CELL
    w, h = CELL * len(PALETTE), CELL
    write_png(os.path.join(folder, "ShipT1_Color.png"), image(lambda e: (*e[1], 255)), w, h)
    # Formato de URP Lit: metálico en rojo, suavidad en alfa.
    write_png(os.path.join(folder, "ShipT1_Metallic.png"), image(lambda e: (round(e[2] * 255),) * 3 + (round(e[3] * 255),)), w, h)
    write_png(os.path.join(folder, "ShipT1_Emission.png"), image(lambda e: tuple(round(c * e[4]) for c in e[1]) + (255,)), w, h)


def make_object(part, materials, parent):
    mesh = bpy.data.meshes.new(part.name)
    mesh.from_pydata([v - part.pivot for v in part.verts], [], part.faces)
    uv = mesh.uv_layers.new(name="UVMap")
    for polygon, color in zip(mesh.polygons, part.colors):
        polygon.use_smooth = False
        for loop in polygon.loop_indices:
            uv.data[loop].uv = ((color + 0.5) / len(PALETTE), 0.5)
    mesh.materials.append(materials[part.material])
    mesh.validate()
    obj = bpy.data.objects.new(part.name, mesh)
    obj.location = part.pivot
    obj.parent = parent
    bpy.context.collection.objects.link(obj)
    return obj


def make_point(name, at, parent, yaw=0.0):
    obj = bpy.data.objects.new(name, None)
    obj.location, obj.parent = at, parent
    obj.rotation_euler.z = math.radians(yaw)
    bpy.context.collection.objects.link(obj)


def build_flame(side, suffix):
    """Llama de la tobera: un cono con el pivote en la boca, para estirarlo según la potencia."""
    mouth = V(side * ENGINE_X, 6.45, ENGINE_Z)
    flame = Part("Flame_" + suffix, mouth, "ShipT1_Flame")
    ring = [mouth + V(math.cos(a) * 0.40, 0, math.sin(a) * 0.40) for a in (math.pi * (i + 0.5) / 4 for i in range(8))]
    tip = mouth + V(0, 3.0, 0)
    for a, b in zip(ring, ring[1:] + ring[:1]):
        flame.face([a, b, tip], "glow", (a + b) / 2 - mouth)
    return flame


def build_parts():
    hull, room = Part("Hull"), Part("Interior")
    glass, nozzle = Part("Glass", material="ShipT1_Glass"), Part("Nozzles", material="ShipT1_Engine")
    doors = [Part("Door_L"), Part("Door_R")]
    build_hull(hull, glass)
    build_engines(hull, nozzle)
    build_wings(hull)
    build_fins(hull)
    build_interior(room, doors)
    return [hull, glass, nozzle, room] + doors + build_gear() + [build_flame(1, "L"), build_flame(-1, "R")]


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--glb")
    parser.add_argument("--blend")
    args = parser.parse_args(argv)
    os.makedirs(args.out, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    write_palettes(args.out)
    image = bpy.data.images.load(os.path.abspath(os.path.join(args.out, "ShipT1_Color.png")))
    materials = {}
    for name in ("ShipT1", "ShipT1_Glass", "ShipT1_Engine", "ShipT1_Flame"):
        material = materials[name] = bpy.data.materials.new(name)
        material.use_nodes = True
        material.use_backface_culling = True
        tree = material.node_tree
        shader = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
        texture = tree.nodes.new("ShaderNodeTexImage")
        texture.image, texture.interpolation = image, "Closest"
        tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])

    root = bpy.data.objects.new("ShipT1", None)
    bpy.context.collection.objects.link(root)
    parts = build_parts()
    objects = [make_object(p, materials, root) for p in parts]
    for name, at, yaw in SEATS:
        make_point(name, at, root, yaw)
    make_point("Eye_Pilot", V(0, -3.95, 2.04), root)
    make_point("Nose", V(0, -LENGTH / 2, 1.1), root)
    make_point("Door_Outside", V(3.2, -2.6, 0), root, 90)
    for s, name in ((1, "Nozzle_L"), (-1, "Nozzle_R")):
        make_point(name, V(s * ENGINE_X, 6.8, ENGINE_Z), root)

    points = [v for p in parts if not p.name.startswith("Flame") for v in p.verts]
    size = [max(v[i] for v in points) - min(v[i] for v in points) for i in range(3)]
    triangles = sum(len(f) - 2 for p in parts for f in p.faces)
    print(f"Triángulos: {triangles}. Largo {size[1]:.2f}, ancho {size[0]:.2f}, alto {size[2]:.2f} m; suelo en {min(v.z for v in points):.3f}")
    for p in parts:
        print(f"  {p.name}: {sum(len(f) - 2 for f in p.faces)}")

    if args.glb:
        bpy.ops.export_scene.gltf(filepath=os.path.abspath(args.glb), export_format="GLB", export_yup=True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.abspath(os.path.join(args.out, "ShipT1.fbx")), object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=False,
        mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", embed_textures=False)
    if args.blend:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.blend))


if __name__ == "__main__":
    main()
