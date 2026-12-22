"""Genera el traje T1 (malla low-poly, esqueleto y animaciones) y lo exporta a FBX para Unity.

Uso (Blender 5.x o el módulo `bpy` de PyPI):
    python build_suit.py --out ../../unity/Assets/Astralware/Art/Suit [--glb vista.glb] [--blend traje.blend]

El personaje mira hacia -Y en Blender (+Z en Unity) y tiene los pies en el origen. Las medidas y velocidades
siguen a MotorSettings: 1,8 m de pie, 1,1 m agachado; 4,5 / 7,5 / 2 m/s. Las animaciones son en el sitio:
quien mueve al personaje es siempre PlanetaryMotor.
El aspecto sigue la referencia de rama (referencia-t1.png): low-poly facetado, blanco, gris violáceo, naranja y negro.
"""
import argparse
import math
import os
import struct
import sys
import zlib

import bpy  # antes que bmesh: fuera de Blender es quien lo registra
import bmesh
from mathutils import Matrix, Quaternion, Vector

FPS = 60
WALK_SPEED, RUN_SPEED, CROUCH_SPEED = 4.5, 7.5, 2.0

# --- Paleta: un solo material para todo el traje; cada color es una celda de una textura de 8x1. ---
# nombre: (color sRGB, metálico, suavidad, emisión)
PALETTE = [
    ("white", (222, 218, 228), 0.0, 0.30, 0.0),
    ("grey", (84, 81, 104), 0.0, 0.25, 0.0),
    ("orange", (242, 120, 30), 0.0, 0.35, 0.0),
    ("dark", (38, 38, 48), 0.0, 0.20, 0.0),
    ("glow", (255, 164, 40), 0.0, 0.50, 1.0),
    ("visor", (14, 14, 22), 0.2, 0.92, 0.0),
    ("visor_light", (40, 42, 70), 0.2, 0.92, 0.0),
    ("spare", (128, 128, 128), 0.0, 0.30, 0.0),
]
COLOR = {entry[0]: i for i, entry in enumerate(PALETTE)}
CELL = 8

# --- Esqueleto: nombre -> (inicio, fin, padre). Los nombres sirven para pasar a Humanoid más adelante. ---
ARM = Vector((math.cos(math.radians(45)), 0, -math.sin(math.radians(45))))
SHOULDER = Vector((0.178, 0.005, 1.392))
UPPER_ARM, LOWER_ARM, HAND = 0.215, 0.205, 0.19
HIP = Vector((0.088, 0.0, 0.900))
KNEE = Vector((0.118, -0.012, 0.555))
ANKLE = Vector((0.148, 0.010, 0.140))
TOE_JOINT = Vector((0.148, -0.105, 0.020))


def mirror(v):
    return Vector((-v.x, v.y, v.z))


def rx(d):
    return Matrix.Rotation(math.radians(d), 3, "X")


def ry(d):
    return Matrix.Rotation(math.radians(d), 3, "Y")


def rz(d):
    return Matrix.Rotation(math.radians(d), 3, "Z")


def bone_table():
    table = {
        "Root": (Vector((0, 0, 0)), Vector((0, 0, 0.15)), None),
        "Hips": (Vector((0, 0, 0.93)), Vector((0, 0, 1.05)), "Root"),
        "Spine": (Vector((0, 0, 1.05)), Vector((0, 0, 1.20)), "Hips"),
        "Chest": (Vector((0, 0, 1.20)), Vector((0, 0, 1.43)), "Spine"),
        "Neck": (Vector((0, 0, 1.43)), Vector((0, 0, 1.53)), "Chest"),
        "Head": (Vector((0, 0, 1.53)), Vector((0, 0, 1.80)), "Neck"),
    }
    elbow = SHOULDER + ARM * UPPER_ARM
    wrist = elbow + ARM * LOWER_ARM
    side = {
        "Shoulder": (Vector((0.06, 0.005, 1.40)), SHOULDER, "Chest"),
        "UpperArm": (SHOULDER, elbow, "Shoulder"),
        "LowerArm": (elbow, wrist, "UpperArm"),
        "Hand": (wrist, wrist + ARM * HAND, "LowerArm"),
        "UpperLeg": (HIP, KNEE, "Hips"),
        "LowerLeg": (KNEE, ANKLE, "UpperLeg"),
        "Foot": (ANKLE, TOE_JOINT, "LowerLeg"),
        "Toes": (TOE_JOINT, TOE_JOINT + Vector((0, -0.09, 0)), "Foot"),
    }
    for suffix, f in (("_L", lambda v: v.copy()), ("_R", mirror)):
        for name, (head, tail, parent) in side.items():
            p = parent if parent in table else parent + suffix
            table[name + suffix] = (f(head), f(tail), p)
    return table


BONES = bone_table()

# ---------------------------------------------------------------------------------------------- malla


class MeshBuilder:
    """Acumula piezas con color por cara y pesos por vértice."""

    def __init__(self):
        self.verts, self.weights, self.faces, self.colors = [], [], [], []

    def vert(self, co, weights):
        co = Vector(co)
        if callable(weights):
            weights = weights(co)
        self.verts.append(co)
        self.weights.append(weights if isinstance(weights, dict) else {weights: 1.0})
        return len(self.verts) - 1

    def face(self, ids, color):
        self.faces.append(tuple(ids))
        self.colors.append(COLOR[color])

    def skin(self, loops, color, cap_start=None, cap_end=None):
        """Une anillos de puntos [(puntos, pesos)]. color: nombre, o función (tramo, segmento) -> nombre."""
        pick = color if callable(color) else (lambda k, i: color)
        ids = [[self.vert(p, w) for p in points] for points, w in loops]
        n = len(ids[0])
        for k in range(len(ids) - 1):
            for i in range(n):
                j = (i + 1) % n
                self.face((ids[k][i], ids[k][j], ids[k + 1][j], ids[k + 1][i]), pick(k, i))
        self.face(reversed(ids[0]), cap_start or pick(0, FRONT))
        self.face(ids[-1], cap_end or pick(len(ids) - 2, FRONT))

    def box(self, center, size, color, weights, rot=None, bevel=0.2, top=1.0):
        """Caja con aristas achaflanadas. top < 1 estrecha la cara +Z."""
        sx, sy, sz = (s / 2 for s in size)
        b = min(sx, sy, sz) * bevel * 2
        rot = rot or Matrix.Identity(3)
        loops = []
        for z, inset, k in ((-sz, b, 1), (-sz + b, 0, 1), (sz - b, 0, top), (sz, b, top)):
            hx, hy = (sx - inset) * k, (sy - inset) * k
            pts = octagon(hx, hy, hy, 1 - b / sx, 1 - b / sy)
            loops.append(([center + rot @ Vector((x, y, z)) for x, y in pts], weights))
        self.skin(loops, color)

    def beam(self, a, b, normal, width, thickness, color, weights):
        """Correa recta de a hacia b, con la cara ancha mirando a normal."""
        axis = (b - a).normalized()
        n = (normal - axis * normal.dot(axis)).normalized()
        rot = Matrix((axis.cross(n), n, axis)).transposed()
        self.box((a + b) / 2, (width, thickness, (b - a).length), color, weights, rot, 0.22)


# Segmentos de un octágono, en orden: el personaje mira hacia -Y y su izquierda es +X.
FRONT_L, SIDE_L, BACK_L, BACK, BACK_R, SIDE_R, FRONT_R, FRONT = range(8)


def octagon(hw, front, back, cw=0.55, cd=0.5):
    """Octágono de medio ancho hw. cw y cd: parte plana de las caras de frente/espalda y de los lados."""
    a = hw * cw
    return [(a, -front), (hw, -front * cd), (hw, back * cd), (a, back),
            (-a, back), (-hw, back * cd), (-hw, -front * cd), (-a, -front)]


X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def ring(z, hw, front, back, weights, cx=0.0, cy=0.0, cw=0.55, cd=0.5):
    """Anillo horizontal."""
    return [Vector((cx + x, cy + y, z)) for x, y in octagon(hw, front, back, cw, cd)], weights


def blend(a, b, t):
    if t <= 0:
        return {a: 1.0}
    if t >= 1:
        return {b: 1.0}
    return {a: 1.0 - t, b: t}


def plate(mb, base, face, color, weights, frame_of, cap=None):
    """Placa facetada entre dos contornos [(a, b, altura)]; frame_of pasa (a, b, altura) a coordenadas."""
    mb.skin([([frame_of(*p) for p in base], weights), ([frame_of(*p) for p in face], weights)], color, cap_end=cap)


def build_torso(mb):
    hs = lambda t: blend("Hips", "Spine", t)
    sc = lambda t: blend("Spine", "Chest", t)
    pelvis = [ring(0.868, 0.045, 0.045, 0.055, "Hips"), ring(0.900, 0.112, 0.082, 0.095, "Hips"),
              ring(0.957, 0.160, 0.108, 0.118, "Hips"), ring(1.055, 0.140, 0.098, 0.102, hs(0.35))]
    mb.skin(pelvis, lambda k, i: "white" if k < 2 or i in (FRONT, BACK) else "grey", cap_start="white")
    trunk = [ring(1.050, 0.128, 0.092, 0.095, hs(0.35)), ring(1.140, 0.122, 0.090, 0.092, hs(0.8)),
             ring(1.215, 0.120, 0.092, 0.094, sc(0.3)), ring(1.300, 0.148, 0.102, 0.105, sc(0.85)),
             ring(1.395, 0.155, 0.100, 0.105, "Chest"), ring(1.450, 0.105, 0.078, 0.085, "Chest"),
             ring(1.470, 0.072, 0.065, 0.070, "Chest")]
    mb.skin(trunk, lambda k, i: "white" if k < 3 and i == FRONT else ("dark" if k >= 4 else "grey"))
    mb.skin([ring(1.430, 0.064, 0.060, 0.062, blend("Chest", "Neck", 0.2)), ring(1.480, 0.060, 0.058, 0.060, "Neck"),
             ring(1.560, 0.060, 0.058, 0.060, "Head")], "dark")

    # Cinturón.
    belt = hs(0.45)
    mb.skin([ring(1.058, 0.150, 0.112, 0.116, belt, cw=0.6), ring(1.066, 0.158, 0.120, 0.124, belt, cw=0.6),
             ring(1.122, 0.158, 0.120, 0.124, belt, cw=0.6), ring(1.130, 0.150, 0.112, 0.116, belt, cw=0.6)], "dark")
    mb.box(Vector((0, -0.124, 1.094)), (0.108, 0.034, 0.088), "grey", belt)
    mb.box(Vector((0, 0.128, 1.094)), (0.130, 0.034, 0.088), "grey", belt)
    for s in (-1, 1):
        mb.box(Vector((s * 0.122, -0.098, 1.094)), (0.060, 0.036, 0.086), "orange", belt, rz(s * 40))
        mb.box(Vector((s * 0.130, 0.098, 1.094)), (0.054, 0.036, 0.086), "orange", belt, rz(-s * 40))

    # Peto con el emblema.
    front = lambda x, z, y: Vector((x, y, 1.362 + z))
    base = [(0.082, 0.088, -0.080), (0.114, 0.050, -0.070), (0.114, -0.046, -0.070), (0.080, -0.088, -0.080)]
    face = [(0.070, 0.068, -0.140), (0.090, 0.042, -0.140), (0.090, -0.022, -0.152), (0.066, -0.046, -0.156)]
    both = lambda pts: pts + [(-x, z, y) for x, z, y in reversed(pts)]
    plate(mb, both(base), both(face), "white", "Chest", front)
    top, bottom = Vector((0, -0.1455, 1.402)), Vector((0, -0.1525, 1.345))
    for s in (-1, 1):
        mb.beam(top + X * s * 0.004, bottom + X * s * 0.029, -Y, 0.014, 0.006, "dark", "Chest")
        # Arnés: de los hombros al peto y del peto a los costados.
        a, b = Vector((s * 0.074, -0.098, 1.438)), Vector((s * 0.112, -0.040, 1.492))
        c, d = Vector((s * 0.118, 0.040, 1.500)), Vector((s * 0.105, 0.115, 1.470))
        out = Vector((s * 0.5, -0.5, 1))
        mb.beam(a, b, out, 0.062, 0.030, "white", "Chest")
        mb.beam(a.lerp(b, 0.12), a.lerp(b, 0.66), out, 0.050, 0.042, "orange", "Chest")
        mb.beam(b.lerp(a, 0.08), c, Vector((s * 0.5, 0, 1)), 0.066, 0.030, "white", "Chest")
        mb.beam(c.lerp(b, 0.08), d, Vector((s * 0.4, 0.4, 1)), 0.066, 0.030, "white", "Chest")
        e, f = Vector((s * 0.086, -0.108, 1.302)), Vector((s * 0.150, -0.066, 1.226))
        out = Vector((s * 0.5, -1, 0))
        mb.beam(e, f, out, 0.050, 0.030, "white", "Chest")
        mb.beam(e.lerp(f, 0.22), e.lerp(f, 0.55), out, 0.053, 0.036, "orange", "Chest")
        mb.beam(f, Vector((s * 0.150, 0.080, 1.215)), X * s, 0.044, 0.024, "grey", "Chest")
        mb.box(Vector((s * 0.093, -0.128, 1.312)), (0.016, 0.014, 0.016), "dark", "Chest", ry(45))
    build_backpack(mb)


def build_backpack(mb):
    w = "Chest"
    mb.skin([ring(1.170, 0.100, 0.0, 0.070, w, cy=0.095, cw=0.8), ring(1.215, 0.152, 0.0, 0.112, w, cy=0.095, cw=0.8),
             ring(1.440, 0.152, 0.0, 0.112, w, cy=0.095, cw=0.8), ring(1.492, 0.110, 0.0, 0.080, w, cy=0.095, cw=0.8)], "grey")
    back = lambda x, z, y: Vector((x, y, z))
    contour = lambda hw, cut, lo, hi, y: [(hw - cut, hi, y), (hw, hi - cut, y), (hw, lo + cut, y), (hw - cut, lo, y),
                                          (cut - hw, lo, y), (-hw, lo + cut, y), (-hw, hi - cut, y), (cut - hw, hi, y)]
    mb.skin([([back(*p) for p in contour(*c)], w) for c in ((0.112, 0.045, 1.150, 1.518, 0.110), (0.112, 0.045, 1.150, 1.518, 0.165),
                                                          (0.080, 0.022, 1.196, 1.462, 0.240))], "white")
    slope = rx(-math.degrees(math.atan2(0.056, 0.075)))
    mb.box(Vector((0, 0.206, 1.489)), (0.105, 0.030, 0.012), "dark", w, slope)
    mb.box(Vector((0, 0.240, 1.424)), (0.078, 0.008, 0.026), "dark", w)
    mb.box(Vector((0, 0.240, 1.254)), (0.108, 0.010, 0.092), "dark", w)
    for z in (1.274, 1.236):
        mb.box(Vector((0, 0.246, z)), (0.080, 0.010, 0.017), "glow", w)
    for s in (-1, 1):
        mb.box(Vector((s * 0.128, 0.204, 1.345)), (0.030, 0.016, 0.150), "orange", w, rz(-s * 12))
        for i in range(4):
            mb.box(Vector((s * 0.129, 0.212, 1.396 - 0.034 * i)), (0.020, 0.008, 0.020), "glow", w, rz(-s * 12))


def build_head(mb):
    """Casco lofteado de atrás hacia delante: cáscara, marco y visera facetada."""
    cz = 1.660
    # Contorno de medio casco visto de frente: arriba, lado alto, lado bajo, mentón.
    half = [(0.062, 0.140), (0.128, 0.066), (0.134, -0.066), (0.064, -0.140)]

    def contour(scale, ys, dz=0.0, flat=1.0):
        pts = [(x * scale, y, cz + dz + z * scale * flat) for (x, z), y in zip(half, ys)]
        return [Vector(p) for p in pts + [(-x, y, z) for x, y, z in reversed(pts)]]

    # Segmentos: 0 chaflán alto izq., 1 lado izq., 2 chaflán bajo izq., 3 mentón, 4-6 derecha, 7 techo.
    rim = (-0.118, -0.070, -0.066, -0.132)
    inner = tuple(y + 0.004 for y in rim)
    deep = tuple(y + 0.022 for y in rim)
    shell = [(contour(0.56, (0.158,) * 4, 0.012), "Head"), (contour(0.84, (0.128,) * 4, 0.006), "Head"),
             (contour(1.0, (0.050, 0.050, 0.050, 0.050)), "Head"), (contour(1.0, (-0.040, -0.030, -0.026, -0.030)), "Head"),
             (contour(0.965, rim), "Head"), (contour(0.83, inner), "Head"), (contour(0.81, deep), "Head")]
    mb.skin(shell, lambda k, i: "dark" if k == 5 else ("grey" if k in (0, 1) and i in (2, 3, 4) else "white"), cap_start="white")

    # Visera: pliegue horizontal a media altura, como en la referencia.
    out = contour(0.82, deep)
    ids = [mb.vert(p, "Head") for p in out]
    fold = [mb.vert((s * 0.066, -0.150, cz + 0.020), "Head") for s in (1, -1)]
    tl, ul, ll, bl, br, lr, ur, tr = ids
    for face, color in (((tl, tr, fold[1], fold[0]), "visor_light"), ((bl, br, fold[1], fold[0]), "visor"),
                        ((tl, ul, fold[0]), "visor_light"), ((ul, ll, fold[0]), "visor"), ((ll, bl, fold[0]), "visor"),
                        ((tr, ur, fold[1]), "visor_light"), ((ur, lr, fold[1]), "visor"), ((lr, br, fold[1]), "visor")):
        mb.face(face, color)
    mb.face(reversed(ids), "visor")
    # Reflejo cálido en la faceta superior izquierda.
    a, b, c = out[0], out[1], Vector((0.066, -0.150, cz + 0.020))
    normal = (b - a).cross(c - a).normalized()
    normal = normal if normal.y < 0 else -normal
    tri = [c.lerp(a, 0.04).lerp(b, 0.04), c.lerp(a, 0.60), c.lerp(b, 0.72)]
    mb.skin([([p - normal * 0.002 for p in tri], "Head"), ([p + normal * 0.0015 for p in tri], "Head")],
            lambda k, i: "glow", "glow", "glow")

    for s in (-1, 1):
        rot = ry(s * 90) @ rz(0)
        mb.box(Vector((s * 0.140, 0.000, cz + 0.018)), (0.118, 0.086, 0.040), "orange", "Head", rot, 0.28, 0.86)


def build_arm(mb, s):
    sfx = "_L" if s > 0 else "_R"
    f = (lambda v: v) if s > 0 else mirror
    axis = f(ARM)
    out = f(Vector((-ARM.z, 0, ARM.x)))                  # hacia fuera con el brazo colgando
    shoulder = f(SHOULDER)
    ua, la, hand = "UpperArm" + sfx, "LowerArm" + sfx, "Hand" + sfx
    e, wr = UPPER_ARM, UPPER_ARM + LOWER_ARM

    def r(d, hw, front, weights):
        return [shoulder + axis * d + out * x + Y * y for x, y in octagon(hw, front, front)], weights

    arm = [r(-0.050, 0.044, 0.050, blend("Chest", ua, 0.2)), r(0.005, 0.060, 0.068, blend("Chest", ua, 0.7)),
           r(0.070, 0.062, 0.070, ua), r(0.130, 0.060, 0.066, ua), r(e - 0.036, 0.052, 0.058, ua),
           r(e - 0.030, 0.045, 0.050, blend(ua, la, 0.2)), r(e, 0.046, 0.051, blend(ua, la, 0.5)),
           r(e + 0.030, 0.045, 0.050, blend(ua, la, 0.8)), r(e + 0.036, 0.054, 0.060, la), r(e + 0.095, 0.066, 0.070, la),
           r(wr - 0.034, 0.056, 0.060, la), r(wr - 0.010, 0.053, 0.056, la), r(wr - 0.006, 0.036, 0.040, la),
           r(wr + 0.020, 0.034, 0.040, hand)]
    names = ["grey", "white", "white", "white", "dark", "dark", "dark", "dark", "white", "white", "orange", "dark", "dark"]
    mb.skin(arm, lambda k, i: names[k])

    # Hombrera: casquete facetado sobre la cara exterior.
    c = shoulder + axis * 0.030
    cap = []
    for h, half_len, half_width in ((0.020, 0.062, 0.074), (0.052, 0.070, 0.076), (0.084, 0.036, 0.042)):
        cap.append(([c + out * h + axis * x + Y * y for x, y in octagon(half_len, half_width, half_width)], ua))
    mb.skin(cap, "orange")

    # Guante: palma, placa naranja en el dorso, cuatro dedos de dos falanges y pulgar.
    wrist = shoulder + axis * wr
    basis = Matrix((axis, Y, axis.cross(Y))).transposed()

    def curl(deg):
        """Base girada hacia la palma."""
        d = (axis * math.cos(math.radians(deg)) - out * math.sin(math.radians(deg))).normalized()
        return d, Matrix((d, Y, d.cross(Y))).transposed()

    mb.box(wrist + axis * 0.058, (0.092, 0.084, 0.042), "grey", hand, basis, 0.3)
    mb.box(wrist + axis * 0.052 + out * 0.023, (0.066, 0.062, 0.016), "orange", hand, basis, 0.3)
    d1, r1 = curl(24)
    d2, r2 = curl(66)
    for i, length in enumerate((0.043, 0.048, 0.045, 0.036)):
        root = wrist + axis * 0.100 + Y * (-0.0315 + 0.021 * i)
        mid = root + d1 * length
        mb.box(root + d1 * length / 2, (length + 0.006, 0.0185, 0.024), "grey", hand, r1, 0.25)
        mb.box(mid + d2 * length * 0.42, (length * 0.9, 0.0175, 0.022), "dark", hand, r2, 0.25)
    root = wrist + axis * 0.030 - Y * 0.040 - out * 0.008
    tip = root + axis * 0.046 - Y * 0.022 - out * 0.012
    mb.beam(root, tip, -Y, 0.026, 0.026, "grey", hand)
    mb.beam(tip - axis * 0.004, tip + axis * 0.036 - out * 0.012, -Y, 0.022, 0.022, "dark", hand)


def build_leg(mb, s):
    sfx = "_L" if s > 0 else "_R"
    f = (lambda v: v) if s > 0 else mirror
    ul, ll, foot, toes = "UpperLeg" + sfx, "LowerLeg" + sfx, "Foot" + sfx, "Toes" + sfx
    hip, knee, ankle = f(HIP), f(KNEE), f(ANKLE)

    def r(z, hw, front, back, weights):
        a, b = (hip, knee) if z > knee.z else (knee, ankle)
        c = a.lerp(b, (a.z - z) / (a.z - b.z))
        return ring(z, hw, front, back, weights, c.x, c.y)

    k = knee.z
    leg = [r(0.945, 0.050, 0.060, 0.070, blend("Hips", ul, 0.45)), r(0.875, 0.076, 0.084, 0.092, blend("Hips", ul, 0.8)),
           r(0.803, 0.080, 0.086, 0.092, ul), r(0.800, 0.077, 0.083, 0.089, ul), r(0.728, 0.075, 0.081, 0.086, ul),
           r(0.725, 0.079, 0.085, 0.090, ul), r(0.680, 0.083, 0.088, 0.092, ul), r(0.612, 0.070, 0.074, 0.078, blend(ul, ll, 0.05)),
           r(k + 0.040, 0.058, 0.062, 0.062, blend(ul, ll, 0.25)), r(k, 0.057, 0.062, 0.058, blend(ul, ll, 0.5)),
           r(k - 0.034, 0.058, 0.060, 0.062, blend(ul, ll, 0.8)), r(0.516, 0.068, 0.066, 0.076, ll),
           r(0.452, 0.088, 0.078, 0.098, ll), r(0.372, 0.066, 0.066, 0.074, ll), r(0.272, 0.061, 0.062, 0.066, ll),
           r(0.268, 0.050, 0.052, 0.055, ll), r(0.150, 0.050, 0.052, 0.055, blend(ll, foot, 0.6))]
    names = ["white", "white", "white", "dark", "dark", "white", "white", "dark", "dark", "dark", "dark", "white", "white", "white",
             "dark", "dark"]
    mb.skin(leg, lambda j, i: names[j])

    # Rodillera facetada.
    both = lambda pts: pts + [(-x, z, y) for x, z, y in reversed(pts)]
    pad = lambda x, z, y: Vector((knee.x + x, knee.y + y, k + z))
    plate(mb, both([(0.034, 0.074, -0.052), (0.062, 0.030, -0.020), (0.062, -0.020, -0.020), (0.030, -0.076, -0.050)]),
          both([(0.030, 0.052, -0.088), (0.040, 0.020, -0.096), (0.040, -0.008, -0.096), (0.024, -0.050, -0.076)]),
          "grey", blend(ul, ll, 0.5), pad)

    # Cartuchera del muslo.
    tilt = Matrix.Rotation(-math.atan2(knee.x - hip.x, hip.z - knee.z), 3, "Y")
    pod = Vector((s * 0.166, 0.005, 0.880))
    mb.box(pod, (0.046, 0.120, 0.172), "grey", ul, tilt)
    mb.box(pod + tilt @ Vector((s * 0.028, -0.006, 0)), (0.024, 0.086, 0.176), "orange", ul, tilt, 0.28)

    # Bota. El peso pasa del pie a los dedos según la distancia a la articulación de la puntera.
    x = ankle.x

    def shoe(co):
        return blend(foot, toes, (-(co.y) + TOE_JOINT.y + 0.02) / 0.04)

    def b(z, hw, front, back, weights=shoe, cw=0.68, cd=0.62):
        return ring(z, hw, front, back, weights, x, 0.0, cw, cd)

    boot = [b(0.000, 0.070, 0.205, 0.100), b(0.030, 0.076, 0.214, 0.108), b(0.032, 0.079, 0.218, 0.112), b(0.066, 0.079, 0.216, 0.112),
            b(0.108, 0.072, 0.180, 0.104, cw=0.60), b(0.146, 0.060, 0.112, 0.092, foot), b(0.200, 0.058, 0.056, 0.080, foot),
            b(0.212, 0.052, 0.046, 0.074, foot)]

    def boot_color(j, i):
        if j == 0:
            return "dark"
        if j <= 2:
            return "orange" if i in (FRONT, FRONT_L, FRONT_R, BACK) else "white"
        if j == 3:
            return "orange" if i == BACK else "white"
        if j == 4:
            return "white" if i in (FRONT, FRONT_L, FRONT_R) else "grey"
        return "grey"

    mb.skin(boot, boot_color)
    # Tobillera con hebillas.
    cy = 0.012
    cuff = ll
    mb.skin([ring(0.206, 0.058, 0.064, 0.066, cuff, x, cy), ring(0.214, 0.066, 0.072, 0.074, cuff, x, cy),
             ring(0.266, 0.066, 0.072, 0.074, cuff, x, cy), ring(0.274, 0.058, 0.064, 0.066, cuff, x, cy)], "dark")
    mb.box(Vector((x, cy - 0.074, 0.240)), (0.062, 0.030, 0.072), "orange", cuff)
    for q in (-1, 1):
        mb.box(Vector((x + q * 0.056, cy + 0.056, 0.240)), (0.050, 0.030, 0.070), "orange", cuff, rz(-q * 48))


def build_mesh(armature):
    mb = MeshBuilder()
    build_torso(mb)
    build_head(mb)
    for s in (1, -1):
        build_arm(mb, s)
        build_leg(mb, s)

    mesh = bpy.data.meshes.new("SuitT1")
    mesh.from_pydata(mb.verts, [], mb.faces)
    uv = mesh.uv_layers.new(name="UVMap")
    for poly, color in zip(mesh.polygons, mb.colors):
        for li in poly.loop_indices:
            uv.data[li].uv = ((color + 0.5) / len(PALETTE), 0.5)
    obj = bpy.data.objects.new("SuitT1", mesh)
    bpy.context.scene.collection.objects.link(obj)
    for name in BONES:
        obj.vertex_groups.new(name=name)
    for i, weights in enumerate(mb.weights):
        for name, w in weights.items():
            obj.vertex_groups[name].add([i], w, "REPLACE")

    # Cada pieza es un volumen cerrado: se orientan las normales hacia fuera y se triangula.
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    for poly in mesh.polygons:
        poly.use_smooth = False

    obj.parent = armature
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = armature
    return obj


def build_armature():
    data = bpy.data.armatures.new("SuitRig")
    obj = bpy.data.objects.new("SuitRig", data)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (head, tail, parent) in BONES.items():
        b = data.edit_bones.new(name)
        b.head, b.tail = head, tail
        if parent:
            b.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in obj.pose.bones:
        pb.rotation_mode = "QUATERNION"
    return obj


# ----------------------------------------------------------------------------------------- animación


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def curve(t, keys):
    """Interpolación suave entre claves (t, valor)."""
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            return v0 + (v1 - v0) * smooth((t - t0) / (t1 - t0))
    return keys[-1][1]


def spline(u, keys, column, start=None):
    """Curva cúbica que pasa por las claves (u, a, b, c...). start: pendiente inicial opcional."""
    pts = [(k[0], k[column]) for k in keys]

    def slope(i):
        if i == 0:
            return start if start is not None else (pts[1][1] - pts[0][1]) / (pts[1][0] - pts[0][0])
        if i == len(pts) - 1:
            return (pts[i][1] - pts[i - 1][1]) / (pts[i][0] - pts[i - 1][0])
        return (pts[i + 1][1] - pts[i - 1][1]) / (pts[i + 1][0] - pts[i - 1][0])

    i = next(k for k in range(len(pts) - 1) if u <= pts[k + 1][0] or k == len(pts) - 2)
    (u0, v0), (u1, v1) = pts[i], pts[i + 1]
    w, x = u1 - u0, (u - u0) / (u1 - u0)
    return ((2 * x**3 - 3 * x**2 + 1) * v0 + (x**3 - 2 * x**2 + x) * w * slope(i)
            + (3 * x**2 - 2 * x**3) * v1 + (x**3 - x**2) * w * slope(i + 1))


class Pose:
    """Pose en ejes del personaje. Rotación +X: inclinarse adelante, pierna o brazo hacia atrás."""

    def __init__(self):
        self.hips = Vector((0, 0, 0))
        self.hips_rot = Matrix.Identity(3)
        self.spine = self.chest = self.neck = self.head = Matrix.Identity(3)
        # Por lado (+1 izquierda, -1 derecha).
        self.arm = {s: dict(swing=4, out=14, elbow=-22, inward=12, wrist=0) for s in (1, -1)}
        self.foot = {s: dict(pos=Vector((s * ANKLE.x, ANKLE.y, ANKLE.z)), pitch=0, yaw=s * 6, toes=0) for s in (1, -1)}

    def solve(self):
        """Rotación global (respecto del reposo) de cada hueso y desplazamiento de la cadera."""
        g = {"Root": Matrix.Identity(3), "Hips": self.hips_rot}
        g["Spine"] = g["Hips"] @ self.spine
        g["Chest"] = g["Spine"] @ self.chest
        g["Neck"] = g["Chest"] @ self.neck
        g["Head"] = g["Neck"] @ self.head
        hips_head = BONES["Hips"][0]
        for s, sfx in ((1, "_L"), (-1, "_R")):
            a = self.arm[s]
            g["Shoulder" + sfx] = g["Chest"]
            hang = ry(s * (45 - a["out"]))
            g["UpperArm" + sfx] = g["Chest"] @ rx(a["swing"]) @ hang
            g["LowerArm" + sfx] = g["Chest"] @ rx(a["swing"]) @ rz(-s * a["inward"]) @ rx(a["elbow"]) @ hang
            g["Hand" + sfx] = g["Chest"] @ rx(a["swing"]) @ rz(-s * a["inward"]) @ rx(a["elbow"] + a["wrist"]) @ hang

            # Pierna: cinemática inversa de dos huesos hacia el tobillo.
            f = self.foot[s]
            rest = [BONES[n + sfx][0] for n in ("UpperLeg", "LowerLeg", "Foot")]
            hip = hips_head + self.hips + g["Hips"] @ (rest[0] - hips_head)
            l1, l2 = (rest[1] - rest[0]).length, (rest[2] - rest[1]).length
            to = f["pos"] - hip
            d = min(to.length, (l1 + l2) * 0.995)
            n = to.normalized()
            pole = rz(f["yaw"]) @ Vector((0, -1, 0))
            pole = (pole - n * pole.dot(n)).normalized()
            along = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
            knee = hip + n * along + pole * math.sqrt(max(l1 * l1 - along * along, 0))
            ankle = hip + n * d
            for bone, r0, r1, p0, p1 in (("UpperLeg", rest[0], rest[1], hip, knee), ("LowerLeg", rest[1], rest[2], knee, ankle)):
                g[bone + sfx] = frame(p1 - p0, pole) @ frame(r1 - r0, Vector((0, -1, 0))).transposed()
            g["Foot" + sfx] = rz(f["yaw"]) @ rx(f["pitch"])
            g["Toes" + sfx] = g["Foot" + sfx] @ rx(f["toes"])
        return g


def frame(direction, forward):
    z = direction.normalized()
    y = (forward - z * forward.dot(z)).normalized()
    return Matrix((y.cross(z), y, z)).transposed()


def foot_on(ground_xy, pitch, lift=0.0):
    """Posición del tobillo para una huella en el suelo; con el talón levantado gira sobre la puntera."""
    pos = Vector((ground_xy[0], ground_xy[1] + ANKLE.y, ANKLE.z + lift))
    if pitch > 0:
        arm = ANKLE - TOE_JOINT
        turned = rx(pitch) @ Vector((0, arm.y, arm.z))
        pos += Vector((0, turned.y - arm.y, turned.z - arm.z))
    return pos


def gait(t, direction, speed, period, duty, style):
    """Un instante t (0..1) del ciclo. direction: ángulo del avance en grados (0 adelante, 90 izquierda, 180 atrás)."""
    p = Pose()
    stride = speed * period * duty                       # lo que recorre el pie apoyado: así no patina
    travel = rz(direction) @ Vector((0, -1, 0))
    back = abs(direction) > 90
    turn = 0 if back or direction == 0 else math.copysign(style["turn"], direction)
    leg = rz(turn)
    crouch = style["hips"]

    for s, offset in ((1, 0.0), (-1, 0.5)):
        ph = (t + offset) % 1.0
        if ph < duty:
            u = ph / duty
            along = style.get("reach", stride / 2) - stride * u
            heel = curve(u, [(0, -style["heel"]), (0.25, 0), (style.get("flat", 0.55), 0), (1, style["toe_off"])])
            lift = 0.0
            toes = -max(heel, 0)
        elif "swing" in style:
            # Zancada de carrera: el pie sale atrás, sube hacia el glúteo, pasa bajo la cadera y vuelve hacia el suelo.
            u = (ph - duty) / (1 - duty)
            keys = [(0.0, style["reach"] - stride, 0.0, style["toe_off"])] + style["swing"] + [(1.0, style["reach"], 0.0, -style["heel"])]
            along = spline(u, keys, 1, start=-0.8)
            lift = max(spline(u, keys, 2), 0.0)
            heel = spline(u, keys, 3)
            toes = -style["toe_off"] * (1 - smooth(u * 3))
        else:
            u = (ph - duty) / (1 - duty)
            m = -stride / duty * (1 - duty) * style["follow"]
            h00, h10 = 2 * u**3 - 3 * u**2 + 1, u**3 - 2 * u**2 + u
            h01, h11 = -2 * u**3 + 3 * u**2, u**3 - u**2
            along = h00 * (-stride / 2) + h10 * m + h01 * (stride / 2) + h11 * m
            heel = curve(u, [(0, style["toe_off"]), (0.3, style["kick"]), (0.75, 0), (1, -style["heel"])])
            lift = style["lift"] * math.sin(math.pi * u ** 0.8) ** 1.3
            toes = -style["toe_off"] * (1 - smooth(u * 4))
        if back:
            heel = heel * 0.6 if heel > 0 else heel * 0.3
            toes *= 0.6
        base = leg @ Vector((s * style["width"], 0, 0))
        ground = base + travel * along
        f = p.foot[s]
        f["pos"] = foot_on((ground.x, ground.y), 0, lift)
        if heel > 0:
            f["pos"] += leg @ (foot_on((0, 0), heel) - foot_on((0, 0), 0))
        f["pitch"], f["toes"], f["yaw"] = heel, toes, turn + s * style["splay"]

    w = 2 * math.pi
    bob = -math.cos(2 * w * (t - duty / 2)) * style["bob"]
    side = math.cos(w * (t - duty / 2)) * style["sway"]
    # La cadera va un poco adelantada: el cuerpo se inclina en bloque desde los pies, no se dobla por la cintura.
    p.hips = leg @ Vector((side, 0, crouch + bob)) + travel * style.get("forward", 0)
    twist = -math.cos(w * t) * style["twist"] * (-1 if back else 1)
    lean = style["lean"] * (-0.35 if back else 1)
    tilt = rz(direction) @ Vector((1, 0, 0))
    lean_rot = rx(lean) if back else Matrix.Rotation(math.radians(lean), 3, tilt)
    hips_pitch = style["hips_pitch"]
    p.hips_rot = lean_rot @ rz(turn + twist) @ rx(hips_pitch) @ ry(-math.cos(w * (t - duty / 2)) * style["roll"])
    # De lado, el torso compensa parte de la inclinación para no volcar la cabeza.
    upright = Matrix.Rotation(math.radians(-lean * 0.6), 3, tilt) if turn else Matrix.Identity(3)
    p.spine = upright @ rx(style["spine"]) @ rz(-(turn + twist) * 0.6)
    p.chest = rx(style["spine"]) @ rz(-(turn + twist) * 0.4 - twist * 0.9)
    total = hips_pitch + 2 * style["spine"] + (lean if direction in (0, 180) else 0)
    gaze = style.get("gaze", 0.9)                       # cuánto compensa la cabeza para mirar al frente
    p.neck = rx(-total * gaze * 0.4) @ rz(twist * 0.5)
    p.head = rx(-total * gaze * 0.6 + math.cos(2 * w * (t - duty / 2)) * style["nod"]) @ rz(twist * 0.4)
    for s in (1, -1):
        c = math.cos(w * t) * s * (-0.6 if back else 1)
        a = p.arm[s]
        a["swing"] = style["arm_base"] + c * style["arm"]
        a["elbow"] = style["elbow"] + c * style["elbow_var"]
        a["out"], a["inward"] = style["arm_out"], style["inward"]
    return p


# A 4,5 m/s nadie camina: el paso normal del juego es un trote suave.
WALK = dict(hips=-0.034, bob=0.026, sway=0.010, twist=7, roll=3, lean=8, hips_pitch=0, spine=2, nod=1, gaze=0.7, forward=0.025, turn=50, width=0.085,
            heel=6, toe_off=50, flat=0.45, reach=0.25, splay=3,
            swing=[(0.22, -0.46, 0.13, 72), (0.48, -0.10, 0.19, 40), (0.74, 0.25, 0.12, 4), (0.90, 0.31, 0.04, -8)],
            arm=25, arm_base=20, elbow=-52, elbow_var=10, arm_out=13, inward=16)
RUN = dict(hips=-0.046, bob=0.034, sway=0.006, twist=11, roll=3, lean=15, hips_pitch=0, spine=3, nod=1.5, gaze=0.7, forward=0.045, turn=50, width=0.070,
           heel=2, toe_off=58, flat=0.40, reach=0.25, splay=1,
           swing=[(0.22, -0.52, 0.28, 95), (0.46, -0.08, 0.36, 62), (0.72, 0.34, 0.25, 12), (0.90, 0.36, 0.08, -4)],
           arm=38, arm_base=26, elbow=-82, elbow_var=8, arm_out=14, inward=18)
WALK_BACK = dict(hips=-0.040, bob=0.022, sway=0.012, twist=6, roll=3, lean=5, hips_pitch=0, spine=1.5, nod=1, turn=0, width=0.100,
                 heel=14, toe_off=32, kick=48, follow=0.22, lift=0.105, splay=4, arm=20, arm_base=2, elbow=-50, elbow_var=6,
                 arm_out=17, inward=18)
RUN_BACK = dict(hips=-0.050, bob=0.030, sway=0.010, twist=8, roll=3, lean=8, hips_pitch=0, spine=2, nod=1.5, turn=0, width=0.095,
                heel=8, toe_off=36, kick=60, follow=0.22, lift=0.170, splay=3, arm=28, arm_base=2, elbow=-70, elbow_var=6,
                arm_out=18, inward=20)
CROUCH = dict(hips=-0.480, bob=0.010, sway=0.018, twist=6, roll=2, lean=2, hips_pitch=22, spine=17, nod=0.5, turn=40, width=0.130,
              heel=4, toe_off=24, kick=28, follow=0.35, lift=0.070, splay=12, arm=12, arm_base=-28, elbow=-62, elbow_var=6,
              arm_out=20, inward=24)


def idle(t):
    p = Pose()
    w = 2 * math.pi
    breath = math.sin(w * t)
    p.hips = Vector((math.sin(w * t) * 0.006, 0, -0.022 + breath * 0.004))
    p.chest = rx(-1.2 * breath)
    p.head = rx(1.0 * breath) @ rz(3 * math.sin(w * t + 0.8))
    for s in (1, -1):
        p.foot[s]["pos"] = foot_on((s * 0.145, 0.012 * s), 0)
        p.foot[s]["yaw"] = s * 10
        p.arm[s].update(swing=3 + breath, out=17 + 1.2 * breath, elbow=-24 - 2 * breath, inward=14)
    return p


def crouch_idle(t):
    p = Pose()
    breath = math.sin(2 * math.pi * t)
    c = CROUCH
    p.hips = Vector((0, 0.03, c["hips"] + breath * 0.005))
    p.hips_rot = rx(c["hips_pitch"])
    p.spine, p.chest = rx(c["spine"]), rx(c["spine"] - breath)
    total = c["hips_pitch"] + 2 * c["spine"]
    p.neck, p.head = rx(-total * 0.4), rx(-total * 0.5 + breath)
    for s in (1, -1):
        pitch = 0 if s > 0 else 24
        p.foot[s].update(pos=foot_on((s * 0.135, -0.09 if s > 0 else 0.10), pitch), yaw=s * 14, pitch=pitch, toes=-pitch)
        p.arm[s].update(swing=c["arm_base"] - 2 * breath, out=c["arm_out"], elbow=c["elbow"], inward=c["inward"])
    return p


def air(t, k):
    """En el aire. k = 1 subiendo, 0 en lo más alto, -1 cayendo."""
    p = Pose()
    w = 2 * math.pi
    wave = math.sin(w * t)
    up, down = max(k, 0), max(-k, 0)
    mid = 1 - up - down
    p.hips_rot = rx(8 * up + 4 * mid - 4 * down)
    p.spine = p.chest = rx(3 * up + 4 * mid + 3 * down)
    p.head = rx(-10 * up - 2 * mid + 12 * down)
    for s in (1, -1):
        front = s < 0                                    # la pierna derecha sube primero
        y = {True: -0.16 * up - 0.13 * mid - 0.07 * down, False: 0.16 * up + 0.13 * mid + 0.06 * down}[front]
        z = {True: 0.26 * up + 0.24 * mid + 0.10 * down, False: 0.13 * up + 0.16 * mid + 0.05 * down}[front]
        pitch = {True: 18 * up + 14 * mid + 6 * down, False: 52 * up + 40 * mid + 16 * down}[front]
        p.foot[s].update(pos=Vector((s * (0.10 + 0.03 * down), ANKLE.y + y + 0.015 * wave * s, ANKLE.z + z + 0.01 * wave * s)),
                         pitch=pitch + 3 * wave * s, yaw=s * 6)
        p.arm[s].update(swing=(-30 if front else 25) * up + 4 * mid - 12 * down + 4 * wave * s,
                        out=26 * up + 42 * mid + 66 * down + 4 * wave, elbow=-55 * up - 42 * mid - 34 * down, inward=6)
    return p


def land(t):
    """Aterrizaje en el sitio: amortigua y vuelve a la pose quieta (que es idle en t = 0)."""
    p = idle(0.0)
    k = curve(t, [(0, 0.35), (0.28, 1), (1, 0)])
    p.hips = p.hips + Vector((0, 0.05 * k, -0.20 * k))
    p.hips_rot = rx(16 * k)
    p.spine = p.chest = rx(8 * k)
    p.head = p.head @ rx(-18 * k)
    for s in (1, -1):
        p.foot[s]["pos"] = foot_on((s * 0.145, 0.012 * s), 0)
        a = p.arm[s]
        a["out"] += 26 * k
        a["elbow"] -= 26 * k
        a["swing"] += 10 * k
    return p


def clips():
    """(nombre, duración en s, en bucle, función de t en 0..1)"""
    out = [("Idle", 3.0, True, idle), ("CrouchIdle", 3.0, True, crouch_idle)]
    for name, speed, normal, backwards in (("Walk", WALK_SPEED, (0.62, 0.27, WALK), (0.50, 0.27, WALK_BACK)),
                                           ("Run", RUN_SPEED, (0.54, 0.21, RUN), (0.45, 0.20, RUN_BACK)),
                                           ("CrouchWalk", CROUCH_SPEED, (0.60, 0.42, CROUCH), (0.60, 0.42, CROUCH))):
        for suffix, angle in (("Forward", 0), ("Back", 180), ("Left", 90), ("Right", -90)):
            period, duty, style = backwards if angle == 180 else normal
            out.append((name + suffix, period, True,
                        lambda t, a=angle, v=speed, T=period, d=duty, st=style: gait(t % 1.0, a, v, T, d, st)))
    out += [("AirUp", 1.0, True, lambda t: air(t, 1)), ("AirMid", 1.0, True, lambda t: air(t, 0)),
            ("AirDown", 1.0, True, lambda t: air(t, -1)), ("Land", 0.40, False, land)]
    return out


def bake(armature, clip_list):
    armature.animation_data_create()
    rest = {b.name: b.matrix_local.to_3x3() for b in armature.data.bones}
    actions = []
    for name, seconds, loop, fn in clip_list:
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        armature.animation_data.action = action
        frames = round(seconds * FPS)
        previous = {}
        for f in range(frames + 1):
            pose = fn(0.0 if loop and f == frames else f / frames)
            g = pose.solve()
            for bone, (_, _, parent) in BONES.items():
                local = (g[parent].transposed() @ g[bone]) if parent else g[bone]
                q = (rest[bone].transposed() @ local @ rest[bone]).to_quaternion()
                if bone in previous and previous[bone].dot(q) < 0:
                    q.negate()
                previous[bone] = q.copy()
                pb = armature.pose.bones[bone]
                pb.rotation_quaternion = q
                pb.keyframe_insert("rotation_quaternion", frame=f)
            hips = armature.pose.bones["Hips"]
            hips.location = rest["Hips"].transposed() @ pose.hips
            hips.keyframe_insert("location", frame=f)
        actions.append((action, armature.animation_data.action_slot, frames))
    armature.animation_data.action = None
    for action, slot, frames in actions:
        track = armature.animation_data.nla_tracks.new()
        track.name = action.name
        strip = track.strips.new(action.name, 0, action)
        strip.action_slot = slot
        track.mute = True
    for pb in armature.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    return actions


# ---------------------------------------------------------------------------------------- texturas


def write_png(path, pixels, width, height):
    raw = b"".join(b"\0" + bytes(c for px in pixels[y * width:(y + 1) * width] for c in px) for y in range(height))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

    with open(path, "wb") as fh:
        fh.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
                 + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def write_palettes(folder):
    def image(fn):
        row = [fn(entry) for entry in PALETTE for _ in range(CELL)]
        return row * CELL

    w, h = CELL * len(PALETTE), CELL
    write_png(os.path.join(folder, "SuitT1_Color.png"), image(lambda e: (*e[1], 255)), w, h)
    # Formato de URP Lit: metálico en rojo, suavidad en alfa.
    write_png(os.path.join(folder, "SuitT1_Metallic.png"),
              image(lambda e: (round(e[2] * 255),) * 3 + (round(e[3] * 255),)), w, h)
    write_png(os.path.join(folder, "SuitT1_Emission.png"),
              image(lambda e: tuple(round(c * e[4]) for c in e[1]) + (255,)), w, h)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--glb")
    parser.add_argument("--blend")
    args = parser.parse_args(argv)
    os.makedirs(args.out, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    armature = build_armature()
    body = build_mesh(armature)
    write_palettes(args.out)

    material = bpy.data.materials.new("SuitT1")
    material.use_nodes = True
    body.data.materials.append(material)
    tree = material.node_tree
    shader = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
    texture = tree.nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(os.path.abspath(os.path.join(args.out, "SuitT1_Color.png")))
    texture.interpolation = "Closest"
    tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])

    bake(armature, clips())
    print(f"Triángulos: {len(body.data.polygons)}, vértices: {len(body.data.vertices)}, huesos: {len(BONES)}")

    for track in armature.animation_data.nla_tracks:
        track.mute = False
    if args.glb:
        bpy.ops.export_scene.gltf(filepath=os.path.abspath(args.glb), export_format="GLB", export_animation_mode="NLA_TRACKS",
                                  export_force_sampling=True, export_yup=True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.abspath(os.path.join(args.out, "SuitT1.fbx")), object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", use_armature_deform_only=False,
        add_leaf_bones=False, mesh_smooth_type="FACE", bake_anim=True, bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        path_mode="STRIP", embed_textures=False)
    if args.blend:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.blend))


if __name__ == "__main__":
    main()
