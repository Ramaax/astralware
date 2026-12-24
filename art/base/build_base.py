"""Genera la base de nivel 1 (exterior, hangar, sala y torreta) y la exporta a FBX para Unity.

Uso (Blender 5.x o el módulo `bpy` de PyPI):
    python build_base.py --out ../../unity/Assets/Astralware/Art/Base [--glb vista.glb]

El exterior sigue la referencia de rama (referencia-bases-t1-t3.png, "Tier 1, base inicial"): un disco con una cúpula blanca,
arco naranja, antena, plato y anillos de luz celeste. El arco es la entrada del hangar, y de ahí sale la escala: la nave básica
(13,6 x 11,8 x 4,2 m) entra volando y puede girar adentro.

La entrada mira hacia -Y en Blender (+Z en Unity) y el piso está en z = 0. Usa las herramientas de modelado de la nave
(../nave/build_ship.py).

Contenido del nivel 1 según el GDD §9: 1 puerta, 4 cajas, 1 estacionamiento, 1 torreta, 4 tanques, sección de traje, mesa de
investigación y 1 lugar para un procesador T1, que empieza vacío. Lo que Unity mueve o reemplaza sale como pieza aparte; los
puntos con nombre salen como objetos vacíos.
"""
import argparse
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "nave"))
import build_ship  # noqa: E402
from build_ship import V, X, Y, Z, lerp, make_object, make_point, rot, write_palettes  # noqa: E402

# Colores propios de la base, detrás de los de la nave.
for entry in (("cyan", (96, 214, 255), 0.0, 0.50, 1.0), ("cyan2", (38, 112, 190), 0.0, 0.50, 0.6),
              ("warm", (255, 190, 104), 0.0, 0.50, 0.9), ("deck", (58, 57, 74), 0.1, 0.30, 0.0)):
    build_ship.COLOR[entry[0]] = len(build_ship.PALETTE)
    build_ship.PALETTE.append(entry)

# --- Medidas (m) ---
DRUM_R, RIM_IN, RIM_OUT = 22.3, 31.0, 35.2   # cúpula y borde del disco
GATE_W, GATE_H, GATE_Y = 7.5, 8.2, -24.2     # entrada: medio ancho, alto y frente del arco
MOUTH, BACK = -18.0, 3.4                     # hangar: pared de la entrada y pared del fondo
ROOM_FRONT, ROOM_BACK = 5.0, 18.6            # sala
DOOR_W, DOOR_H, DOOR_Y = 1.4, 3.0, 3.98      # medio ancho y alto de la puerta
WINDOW = (2.3, 1.4, 3.9)                     # ventana del fondo: medio ancho, z inferior y superior
PARK_Y = -7.3
TURRET = V(-22.5, -16.5, 0)

# Medios contornos interiores (x, z): borde del techo, hombro, piso.
HANGAR_IN = [(7.2, 9.4), (9.8, 6.8), (9.8, 0.0), (6.0, 0.0), (3.0, 0.0)]
ROOM_IN = [(6.0, 4.7), (7.4, 3.5), (7.4, 0.0), (4.0, 0.0), (2.0, 0.0)]


def Part(name, pivot=(0, 0, 0), material="BaseT1"):
    return build_ship.Part(name, pivot, material)


def ring(half, y):
    pts = [V(x, y, z) for x, z in half]
    return pts + [V(-p.x, p.y, p.z) for p in reversed(pts)]


def polar(r, degrees, z=0.0):
    """0 grados es el frente (-Y); los positivos van hacia +X."""
    a = math.radians(degrees)
    return V(r * math.sin(a), -r * math.cos(a), z)


def round_ring(r, z, n=24):
    """Contorno redondo con una cara plana al frente."""
    return [polar(r / math.cos(math.pi / n), 360 * (i - 0.5) / n, z) for i in range(n)]


def clip(pts, axis, value, sign):
    """Recorta un polígono convexo: queda el lado donde sign * (coordenada - value) >= 0."""
    out = []
    for a, b in zip(pts, pts[1:] + pts[:1]):
        da, db = sign * (a[axis] - value), sign * (b[axis] - value)
        if da >= 0:
            out.append(a)
        if da * db < 0:
            out.append(lerp(a, b, da / (da - db)))
    return out


def clip_line(pts, origin, direction):
    """Recorta un polígono convexo: queda lo que está del lado de direction."""
    out = []
    for a, b in zip(pts, pts[1:] + pts[:1]):
        da, db = (a - origin).dot(direction), (b - origin).dot(direction)
        if da >= 0:
            out.append(a)
        if da * db < 0:
            out.append(lerp(a, b, da / (da - db)))
    return out


def wall_with_hole(part, contour, color, toward, half, z0, z1):
    """Pared plana con un hueco rectangular centrado en x."""
    middle = clip(clip(contour, 0, -half, 1), 0, half, -1)
    for pts in (clip(contour, 0, half, 1), clip(contour, 0, -half, -1), clip(middle, 2, z1, 1), clip(middle, 2, z0, -1)):
        if len(pts) > 2 and poly_area(pts) > 1e-4:
            part.face(pts, color, toward)


def poly_area(pts):
    n = V(0, 0, 0)
    for a, b in zip(pts, pts[1:] + pts[:1]):
        n += a.cross(b)
    return n.length / 2


def tunnel(part, half, z0, z1, y0, y1, color, floor=None):
    """Caras interiores de un hueco que atraviesa una pared."""
    for s in (1, -1):
        part.face([V(s * half, y0, z0), V(s * half, y1, z0), V(s * half, y1, z1), V(s * half, y0, z1)], color, V(-s, 0, 0))
    part.face([V(-half, y0, z1), V(half, y0, z1), V(half, y1, z1), V(-half, y1, z1)], color, -Z)
    part.face([V(-half, y0, z0), V(half, y0, z0), V(half, y1, z0), V(-half, y1, z0)], floor or color, Z)


def octagon(center, r, z, cut=0.414):
    k = r * cut
    return [center + V(x, y, z) for x, y in ((r, -k), (r, k), (k, r), (-k, r), (-r, k), (-r, -k), (-k, -r), (k, -r))]


SEGMENTS = {1: "bc", 2: "abged", 3: "abgcd", 4: "fgbc"}


def digit(part, n, center, right, up, size, color):
    """Número de siete segmentos en relieve."""
    normal = right.cross(up)
    w, h, t = size * 0.5, size, size * 0.13
    bars = {"a": (0, h / 2, 0), "g": (0, 0, 0), "d": (0, -h / 2, 0), "b": (w / 2, h / 4, 1), "c": (w / 2, -h / 4, 1),
            "f": (-w / 2, h / 4, 1), "e": (-w / 2, -h / 4, 1)}
    for s in SEGMENTS[n]:
        x, y, vertical = bars[s]
        a, b = (t / 2, h / 4 + t / 2) if vertical else (w / 2 + t / 2, t / 2)
        c = center + right * x + up * y + normal * 0.01
        part.face([c - right * a - up * b, c + right * a - up * b, c + right * a + up * b, c - right * a + up * b], color, normal)


# ---------------------------------------------------------------------------------------------- exterior

# Perfil de la cúpula (radio, z) y del borde del disco.
DRUM = [(22.0, 0.0), (22.3, 1.2), (22.3, 10.2), (21.8, 13.4), (20.0, 15.7), (16.6, 16.8)]
RIM = [(RIM_IN, 0.05), (31.5, 0.65), (34.0, 0.65), (RIM_OUT, -0.35), (RIM_OUT, -1.9), (34.0, -2.9), (RIM_IN, -2.9)]


def drum_panel(part, facet, strip, u0, u1, v0, v1, color, height=0.12, gap=0.07, bevel=0.08):
    """Panel en relieve sobre una cara de la cúpula: u de izquierda a derecha, v de abajo hacia arriba."""
    (r0, z0), (r1, z1) = DRUM[strip], DRUM[strip + 1]
    a, b = round_ring(r0, z0), round_ring(r1, z1)
    i, j = facet % 24, (facet + 1) % 24
    at = lambda u, v: lerp(lerp(a[i], a[j], u), lerp(b[i], b[j], u), v)
    center = at(0.5, 0.5)
    part.plate([at(u0, v0), at(u1, v0), at(u1, v1), at(u0, v1)], V(center.x, center.y, 4), color, height, gap, bevel)


def cube_emblem(part, center, right, up, size, color):
    """El cubo de la referencia: hexágono con tres aristas al centro."""
    normal = right.cross(up)
    corner = [center + (right * math.sin(math.radians(60 * i)) + up * math.cos(math.radians(60 * i))) * size for i in range(6)]
    lines = [(corner[i], corner[(i + 1) % 6]) for i in range(6)] + [(center, corner[i]) for i in (1, 3, 5)]
    for a, b in lines:
        part.beam(a, b, normal, size * 0.13, 0.08, color, 0.0)


def build_dome(hull, glass):
    n, gate = 24, (23, 0, 1)
    rings = [round_ring(r, z) for r, z in DRUM]
    for k in range(len(rings) - 1):
        for i in range(n):
            if (k < 2 and i in gate) or (k == 1 and i == 12):
                continue        # hueco de la entrada y de la ventana del fondo
            j = (i + 1) % n
            quad = [rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]]
            c = sum(quad, V(0, 0, 0)) / 4
            hull.face(quad, "grey2" if k == 0 else "white2", V(c.x, c.y, 3))
    hull.face(rings[-1], "grey", Z)
    # Las dos esquinas que quedan entre el arco y la cúpula.
    for i, s in ((1, 1), (23, -1)):
        facet = [rings[1][i], rings[1][(i + 1) % n], rings[2][(i + 1) % n], rings[2][i]]
        hull.face(clip_line(facet, V(s * 9.0, 0, 7.2), V(s, 0, 1)), "white2", -Y)

    # Revestimiento blanco, con juntas entre paneles y algunas piezas de otro color.
    for i in range(n):
        if i not in gate and i != 12:
            drum_panel(hull, i, 0, 0, 1, 0.1, 0.95, "orange" if i % 6 == 3 else "grey", 0.25, 0.0)
            if i in (3, 21):
                pass        # llevan el emblema y la placa de servicio, más abajo
            elif i % 5 == 2:
                drum_panel(hull, i, 1, 0.02, 0.98, 0.02, 0.36, "white")
                drum_panel(hull, i, 1, 0.02, 0.98, 0.36, 0.98, "white")
            else:
                drum_panel(hull, i, 1, 0.02, 0.98, 0.02, 0.98, "white")
        drum_panel(hull, i, 2, 0.02, 0.98, 0.04, 0.96, "white")
        drum_panel(hull, i, 3, 0.02, 0.98, 0.04, 0.96, "white2" if i % 4 == 1 else "white")
        if i % 3 == 0:
            drum_panel(hull, i, 4, 0.06, 0.94, 0.1, 0.9, "grey2", 0.08)
        else:
            drum_panel(hull, i, 4, 0.02, 0.98, 0.04, 0.96, "white")
    # Ventanas con marco naranja, rejillas y luces.
    for i in (4, 20, 8, 16):
        drum_panel(hull, i, 1, 0.16, 0.84, 0.44, 0.76, "orange", 0.42, 0.0, 0.14)
        drum_panel(hull, i, 1, 0.24, 0.76, 0.49, 0.71, "dark", 0.46, 0.0, 0.02)
        drum_panel(hull, i, 1, 0.26, 0.76, 0.50, 0.70, "cyan2" if i in (8, 16) else "warm", 0.50, 0.0, 0.02)
        drum_panel(hull, i, 1, 0.485, 0.515, 0.49, 0.71, "grey2", 0.56, 0.0, 0.0)
    for i in (6, 10, 14, 18):
        for v in (0.18, 0.24, 0.30):
            drum_panel(hull, i, 1, 0.25, 0.75, v, v + 0.035, "dark", 0.18, 0.0, 0.0)
        drum_panel(hull, i, 1, 0.3, 0.7, 0.86, 0.90, "cyan", 0.22, 0.0, 0.0)
    # Emblema a la derecha de la entrada y placa de servicio a la izquierda.
    for i in (3, 21):
        drum_panel(hull, i, 1, 0.02, 0.98, 0.02, 0.98, "white")
    a, b = round_ring(22.3, 0)[3], round_ring(22.3, 0)[4]
    right = (b - a).normalized()
    cube_emblem(hull, (a + b) / 2 + V(0, 0, 6.2) + right.cross(Z) * 0.16, right, Z, 1.75, "cyan")
    drum_panel(hull, 21, 1, 0.18, 0.82, 0.52, 0.80, "grey", 0.30, 0.0)
    for v in (0.57, 0.64, 0.71):
        drum_panel(hull, 21, 1, 0.26, 0.74, v, v + 0.04, "dark", 0.38, 0.0, 0.0)
    drum_panel(hull, 21, 1, 0.18, 0.82, 0.36, 0.42, "orange", 0.24, 0.0)

    # Ventana del fondo.
    half, z0, z1 = WINDOW
    y = 22.3
    wall_with_hole(hull, [rings[1][12], rings[1][13], rings[2][13], rings[2][12]], "white2", Y, half, z0, z1)
    tunnel(hull, half, z0, z1, ROOM_BACK, y, "grey2")
    glass.face([V(-half, y - 0.4, z0), V(half, y - 0.4, z0), V(half, y - 0.4, z1), V(-half, y - 0.4, z1)], "dark", Y)
    for s in (1, -1):
        hull.beam(V(s * (half + 0.18), y + 0.1, z0 - 0.4), V(s * (half + 0.18), y + 0.1, z1 + 0.4), Y, 0.40, 0.36, "orange")
        hull.block((s * half / 3, y - 0.3, (z0 + z1) / 2), (0.10, 0.12, z1 - z0), "grey2")
    for z in (z0 - 0.2, z1 + 0.2):
        hull.beam(V(-half, y + 0.1, z), V(half, y + 0.1, z), Y, 0.40, 0.36, "orange")
    drum_panel(hull, 12, 1, 0.02, 0.98, 0.42, 0.98, "white")
    build_roof(hull)


def build_roof(hull):
    top = DRUM[-1][1]
    # Módulo del techo.
    hull.box((2.0, 0.5, top + 1.5), (14.0, 12.0, 3.0), "white", bevel=0.24)
    hull.box((2.0, 0.5, top + 3.2), (10.4, 8.6, 0.6), "white2", bevel=0.25)
    hull.box((0.0, 0.5, top + 3.6), (3.0, 4.0, 0.5), "grey", bevel=0.25)
    for x in (-1.4, 2.0, 5.4):
        hull.box((x, -5.52, top + 1.6), (2.4, 0.12, 0.90), "grey2")
        hull.box((x, -5.60, top + 1.6), (1.8, 0.10, 0.42), "cyan2" if x > 5 else "warm")
    for y in (-2.0, 0.5, 3.0):
        hull.box((9.03, y, top + 1.6), (0.12, 1.4, 0.7), "grey2")
    # Antena con cuerpo naranja, a la derecha.
    m = V(13.2, -4.6, 16.0)
    hull.box(m + V(0, 0, 1.0), (2.6, 2.6, 2.4), "grey", bevel=0.25)
    hull.loops([octagon(m, 0.85, 2.0), octagon(m, 0.75, 5.0)], "white", (None, "grey"))
    hull.loops([octagon(m, 0.90, 3.2), octagon(m, 0.88, 4.2)], "orange", ("orange", "orange"))
    hull.loops([octagon(m, 0.55, 5.0), octagon(m, 0.50, 8.0)], "orange", (None, "orange"))
    for z in (5.8, 6.8):
        hull.loops([octagon(m, 0.60, z), octagon(m, 0.60, z + 0.35)], "grey2", ("grey2", "grey2"))
    hull.loops([octagon(m, 0.28, 8.0), octagon(m, 0.20, 12.0)], "white2", (None, "grey"))
    hull.loops([octagon(m, 0.26, 12.0), octagon(m, 0.20, 12.9)], "cyan", ("cyan", "cyan"))
    hull.box(m + V(-1.6, 0.6, 2.6), (0.3, 0.3, 4.4), "grey")
    hull.box(m + V(-1.6, 0.6, 5.0), (0.24, 0.24, 0.5), "cyan")
    # Pie del plato, a la izquierda. El plato es otra pieza, para poder girarlo.
    c = DISH
    hull.box(V(c.x, c.y, 16.6), (4.2, 4.2, 2.2), "grey", bevel=0.25)
    hull.box(V(c.x, c.y, 17.8), (2.8, 2.8, 0.4), "orange", bevel=0.2)
    hull.loops([octagon(V(c.x, c.y, 0), 0.8, 18.0), octagon(V(c.x, c.y, 0), 0.55, c.z)], "grey2", (None, "grey2"))


DISH = V(-9.6, -2.6, 20.6)


def build_dish():
    dish = Part("Dish", DISH)
    r = rot("Z", -28) @ rot("X", 48)
    at = lambda radius, h, n=16: [DISH + r @ V(radius * math.cos(2 * math.pi * i / n), radius * math.sin(2 * math.pi * i / n), h) for i in range(n)]
    dish.box(DISH + r @ V(0, 0, 0.2), (1.3, 1.3, 1.2), "grey2", r, 0.25)
    profile = [(0.5, 0.75), (2.6, 1.15), (4.3, 2.2), (5.0, 3.0)]
    for (r0, h0), (r1, h1) in zip(profile[:-1], profile[1:]):
        for lift, color, sign in ((0.0, "white2", -1), (0.16, "white", 1)):
            a, b = at(r0, h0 + lift), at(r1, h1 + lift)
            for i in range(16):
                j = (i + 1) % 16
                quad = [a[i], a[j], b[j], b[i]]
                mid = sum(quad, V(0, 0, 0)) / 4
                dish.face(quad, color, (DISH + r @ V(0, 0, 9) - mid) * sign)
    a, b = at(5.0, 3.0), at(5.0, 3.16)
    for i in range(16):
        dish.face([a[i], a[(i + 1) % 16], b[(i + 1) % 16], b[i]], "orange", (a[i] - (DISH + r @ V(0, 0, 3))))
    dish.face(at(0.5, 0.91), "grey", r @ Z)
    dish.beam(DISH + r @ V(0, 0, 0.8), DISH + r @ V(0, 0, 4.6), r @ X, 0.26, 0.26, "grey2")
    dish.box(DISH + r @ V(0, 0, 4.7), (0.6, 0.6, 0.6), "orange", r, 0.25)
    dish.box(DISH + r @ V(0, 0, 5.15), (0.26, 0.26, 0.4), "cyan", r)
    return dish


def arch(half, height, y, corner=2.4):
    """Recorrido de la entrada, de un piso al otro."""
    pts = [(half, 0.0), (half, height - corner), (half - corner, height)]
    return [V(x, y, z) for x, z in pts] + [V(-x, y, z) for x, z in reversed(pts)]


def build_gate(hull):
    """Arco naranja: la entrada del hangar."""
    rings = [arch(GATE_W, GATE_H, GATE_Y + 0.5), arch(GATE_W + 0.45, GATE_H + 0.45, GATE_Y), arch(GATE_W + 1.9, GATE_H + 1.9, GATE_Y, 3.0),
             arch(GATE_W + 2.4, GATE_H + 2.4, GATE_Y + 0.6, 3.2), arch(GATE_W + 2.4, GATE_H + 2.4, -17.4, 3.2)]
    for k in range(4):
        for i in range(5):
            quad = [rings[k][i], rings[k][i + 1], rings[k + 1][i + 1], rings[k + 1][i]]
            mid = sum(quad, V(0, 0, 0)) / 4
            hull.face(quad, "orange", mid - V(0, -19.5, 3) if k else V(0, -30, 3) - mid)
    # Paso interior, gris, con luz cálida.
    a, b = arch(GATE_W, GATE_H, GATE_Y + 0.5), arch(GATE_W, GATE_H, MOUTH)
    for i in range(5):
        quad = [a[i], a[i + 1], b[i + 1], b[i]]
        hull.face(quad, "wall", V(0, -21, 3) - sum(quad, V(0, 0, 0)) / 4)
    for y in (-22.9, -20.6):
        path = arch(GATE_W, GATE_H, y)
        for p, q in zip(path[:-1], path[1:]):
            inward = V(0, y, 3.5) - (p + q) / 2
            hull.beam(p, q, inward, 0.9, 0.30, "grey2")
            hull.beam(lerp(p, q, 0.06) + inward.normalized() * 0.16, lerp(p, q, 0.94) + inward.normalized() * 0.16, inward, 0.30, 0.10, "warm")
    hull.face([V(GATE_W, GATE_Y + 0.5, 0.01), V(GATE_W, MOUTH, 0.01), V(-GATE_W, MOUTH, 0.01), V(-GATE_W, GATE_Y + 0.5, 0.01)], "floor", Z)
    # Detalles del marco: placas blancas y luces.
    for s in (1, -1):
        hull.box((s * (GATE_W + 1.18), GATE_Y - 0.04, 2.4), (0.8, 0.22, 3.2), "white", bevel=0.2)
        hull.box((s * (GATE_W + 1.18), GATE_Y - 0.17, 2.4), (0.26, 0.10, 2.6), "cyan")
        hull.box((s * (GATE_W + 1.18), GATE_Y - 0.04, 5.2), (0.8, 0.18, 0.7), "grey2", bevel=0.2)
    hull.box((0, GATE_Y - 0.04, GATE_H + 1.18), (5.4, 0.24, 0.9), "white", bevel=0.2)
    hull.box((0, GATE_Y - 0.17, GATE_H + 1.18), (4.4, 0.10, 0.28), "cyan")
    for s in (1, -1):
        hull.box((s * 3.9, GATE_Y - 0.04, GATE_H + 1.18), (1.0, 0.18, 0.7), "grey2", bevel=0.2)


def build_disc(hull):
    n = 32
    angle = lambda i: 360 * (i - 0.5) / n
    at = lambda r, i, z: polar(r, angle(i), z)
    core = V(0, 0, -1.2)
    closed = RIM + RIM[:1]
    for i in range(n):
        # Cubierta: anillo caminable entre la cúpula y el borde.
        hull.face([at(21.0, i, 0), at(21.0, i + 1, 0), at(RIM_IN, i + 1, 0), at(RIM_IN, i, 0)], "deck", Z)
        if i % 32 not in (0, 1, 31, 30, 2):
            hull.plate([at(23.6, i, 0), at(23.6, i + 1, 0), at(30.4, i + 1, 0), at(30.4, i, 0)], Z, "grey2", 0.03, 0.12, 0.03)
        hull.plate([at(30.35, i, 0), at(30.35, i + 1, 0), at(30.7, i + 1, 0), at(30.7, i, 0)], Z, "orange", 0.03, 0.0, 0.0)
        # Borde.
        stripe = i % 8 in (2, 3)
        for k, ((r0, z0), (r1, z1)) in enumerate(zip(closed[:-1], closed[1:])):
            quad = [at(r0, i, z0), at(r0, i + 1, z0), at(r1, i + 1, z1), at(r1, i, z1)]
            mid = sum(quad, V(0, 0, 0)) / 4
            tube = polar(33.1, angle(i + 0.5), -1.1)
            hull.face(quad, "grey2" if k >= 4 else "white2", mid - tube)
        side = lambda u0, u1, z0, z1, color, h: hull.plate(
            [lerp(at(RIM_OUT, i, z), at(RIM_OUT, i + 1, z), u) for u, z in ((u0, z0), (u1, z0), (u1, z1), (u0, z1))],
            polar(1, angle(i + 0.5)), color, h, 0.05, 0.05)
        side(0, 1, -1.85, -0.40, "orange" if stripe else "white", 0.14)
        if i % 4 == 0:
            side(0.25, 0.75, -1.30, -0.95, "cyan", 0.24)
        elif i % 4 == 2:
            side(0.2, 0.8, -1.40, -0.85, "grey", 0.20)
        hull.plate([at(31.6, i, 0.65), at(31.6, i + 1, 0.65), at(33.9, i + 1, 0.65), at(33.9, i, 0.65)], Z, "orange" if stripe else "white", 0.10, 0.06)
        # Panza: chapas oscuras, aro de luz y escalones hacia el centro.
        under = [(31.0, -2.9), (29.0, -2.5), (20.5, -3.3), (19.5, -4.3), (16.0, -4.6)]
        for k, ((r0, z0), (r1, z1)) in enumerate(zip(under[:-1], under[1:])):
            quad = [at(r0, i, z0), at(r0, i + 1, z0), at(r1, i + 1, z1), at(r1, i, z1)]
            hull.face(quad, ("grey2", "dark", "grey", "grey2")[k], V(0, 0, -20) if k != 2 else polar(1, angle(i + .5), -0.5))
        if i % 4 == 1:
            a, b = polar(20.0, angle(i + 0.5), -3.5), polar(30.8, angle(i + 0.5), -2.75)
            hull.beam(a, b, Z, 1.5, 0.9, "grey", 0.25)
        glow = [(27.4, -2.85), (27.0, -3.35), (25.6, -3.45), (25.2, -3.0)]
        for (r0, z0), (r1, z1) in zip(glow[:-1], glow[1:]):
            hull.face([at(r0, i, z0), at(r0, i + 1, z0), at(r1, i + 1, z1), at(r1, i, z1)], "cyan", polar(r0 + r1 - 52.6, angle(i + .5), -1.5))
    # Abrazaderas grises que toman el borde.
    for deg in (-31, 31, 76, 122, 180, -122, -76):
        c, r = polar(33.1, deg, -1.1), rot("Z", deg)
        hull.box(c, (3.0, 5.2, 4.4), "grey", r, 0.22)
        hull.box(c + polar(2.62, deg), (1.7, 0.2, 2.2), "white", r, 0.2)
        hull.box(c + polar(2.76, deg), (0.9, 0.12, 0.4), "cyan" if deg % 2 else "glow", r)
        hull.box(c + V(0, 0, 2.24), (1.6, 2.8, 0.2), "white2", r, 0.2)
    # Torre inferior: escalones con aros de luz.
    steps = [(16.0, -4.6), (15.2, -6.4), (13.2, -6.6), (12.6, -8.6), (10.4, -8.8), (9.6, -10.6), (6.5, -11.2)]
    hull.loops([round_ring(r, z) for r, z in steps], lambda k, i: ("grey", "dark", "grey2", "dark", "grey", "dark")[k], (None, "grey2"))
    for r, z in ((15.4, -5.9), (12.95, -8.1)):
        hull.loops([round_ring(r + 0.35, z + 0.25), round_ring(r + 0.35, z - 0.25)], "cyan", ("cyan", "cyan"))
    hull.loops([round_ring(6.0, -11.25), round_ring(5.0, -11.7)], "cyan", (None, "cyan"))
    build_runway(hull)
    build_deck_gear(hull)


def build_runway(hull):
    """Marcas de la cubierta, del borde a la entrada."""
    for s in (1, -1):
        hull.block((s * 7.0, -27.3, 0.02), (0.35, 5.6, 0.04), "orange")
        for y in (-29.3, -27.3, -25.3):
            hull.box((s * 7.7, y, 0.08), (0.30, 0.9, 0.16), "cyan")
            hull.beam(V(s * 0.08, y - 0.9, 0.02), V(s * 2.4, y + 0.5, 0.02), Z, 0.45, 0.04, "orange", 0.0)


def build_deck_gear(hull):
    # Tanque blanco del costado derecho, como en la referencia.
    c = polar(26.6, 62)
    hull.loops([octagon(c, 2.3, 0.0), octagon(c, 2.3, 0.6)], "grey2", (None, "grey"))
    hull.loops([octagon(c, 1.5, 0.6), octagon(c, 2.0, 1.4), octagon(c, 2.0, 7.4), octagon(c, 1.5, 8.6), octagon(c, 0.8, 8.9)], "white", (None, "grey"))
    for z in (2.0, 6.6):
        hull.loops([octagon(c, 2.12, z), octagon(c, 2.12, z + 0.5)], "orange", ("orange", "orange"))
    hull.box(c + V(0, 0, 9.1), (0.9, 0.9, 0.7), "grey2", bevel=0.25)
    toward = -c.normalized()
    for z in (2.6, 5.6):
        hull.beam(c + V(0, 0, z), c + toward * 4.2 + V(0, 0, z), Z, 0.7, 0.6, "grey")
    face = rot("Z", 62)
    hull.box(c + polar(2.02, 62, 4.4), (0.9, 0.14, 1.8), "grey2", face, 0.2)
    hull.box(c + polar(2.12, 62, 4.4), (0.4, 0.10, 1.3), "cyan", face)
    # Equipos bajos pegados a la cúpula.
    for deg in (100, 140, -100, -146):
        c, r = polar(23.4, deg), rot("Z", deg)
        hull.box(c + V(0, 0, 1.1), (4.6, 2.6, 2.2), "grey", r, 0.22)
        hull.box(c + V(0, 0, 2.25), (3.4, 1.7, 0.3), "orange", r, 0.25)
        hull.box(c + polar(1.33, deg, 1.1), (2.6, 0.12, 0.5), "dark", r)


def build_float_rings():
    """Aros de luz sueltos bajo la base; son piezas aparte para animarlos."""
    parts = []
    for i, (r, z) in enumerate(((7.2, -13.2), (4.9, -15.4), (2.9, -17.4))):
        part = Part(f"FloatRing_{i + 1}", (0, 0, z))
        w, h = 0.55, 0.28
        rings = [round_ring(r, z + h), round_ring(r + w, z), round_ring(r, z - h), round_ring(r - w, z), round_ring(r, z + h)]
        for a, b in zip(rings[:-1], rings[1:]):
            for j in range(24):
                quad = [a[j], a[(j + 1) % 24], b[(j + 1) % 24], b[j]]
                mid = sum(quad, V(0, 0, 0)) / 4
                part.face(quad, "cyan", mid - V(mid.x, mid.y, 0).normalized() * r - V(0, 0, z))
        parts.append(part)
    return parts


# ---------------------------------------------------------------------------------------------- torreta


def build_turret():
    c = TURRET
    base, head, guns = Part("Turret_Base"), Part("Turret_Head", c + V(0, 0, 1.75)), Part("Turret_Guns", c + V(0, -0.2, 2.35))
    base.loops([octagon(c, 1.15, 0.0), octagon(c, 1.15, 0.25), octagon(c, 0.78, 0.55), octagon(c, 0.62, 1.45), octagon(c, 0.85, 1.55),
                octagon(c, 0.85, 1.75)], lambda k, i: ("orange", "grey", "grey2", "grey", "orange")[k], (None, "grey2"))
    for s in (1, -1):
        base.box(c + V(s * 0.70, 0, 0.95), (0.08, 0.22, 0.5), "glow")
    head.loops([octagon(c, 0.74, 1.77), octagon(c, 0.80, 1.95)], "dark", ("dark", "dark"))
    head.box(c + V(0, 0.25, 2.35), (0.80, 1.50, 0.80), "white", bevel=0.25)
    head.box(c + V(0, 0.35, 2.80), (0.50, 0.90, 0.14), "orange", bevel=0.25)
    head.box(c + V(0, 1.02, 2.35), (0.50, 0.16, 0.40), "grey2")
    head.box(c + V(0, -0.52, 2.55), (0.34, 0.10, 0.16), "glow")
    for s in (1, -1):
        head.box(c + V(s * 0.50, 0.15, 2.35), (0.24, 0.70, 0.50), "grey", bevel=0.2)
        guns.box(c + V(s * 0.74, -0.10, 2.35), (0.30, 1.10, 0.36), "white", bevel=0.2)
        guns.box(c + V(s * 0.74, -0.40, 2.35), (0.33, 0.20, 0.39), "orange", bevel=0.2)
        guns.box(c + V(s * 0.74, -1.25, 2.35), (0.14, 1.40, 0.14), "grey2", bevel=0.2)
        guns.box(c + V(s * 0.74, -1.95, 2.35), (0.20, 0.30, 0.20), "dark", bevel=0.2)
    return [base, head, guns]


# ---------------------------------------------------------------------------------------------- hangar


def build_hangar_inside(hangar, room):
    colors = lambda k, i: ("wall2", "wall", "floor", "floor", "floor", "floor", "floor", "wall", "wall2", "wall2")[i]
    hangar.loops([ring(HANGAR_IN, MOUTH), ring(HANGAR_IN, BACK)], colors, inward=True)
    wall_with_hole(hangar, ring(HANGAR_IN, BACK), "wall2", -Y, DOOR_W, 0.0, DOOR_H)
    wall_with_hole(hangar, ring(HANGAR_IN, MOUTH), "wall2", Y, GATE_W, 0.0, GATE_H)
    for s in (1, -1):   # esquinas del arco
        hangar.face([V(s * GATE_W, MOUTH, GATE_H - 2.4), V(s * GATE_W, MOUTH, GATE_H), V(s * (GATE_W - 2.4), MOUTH, GATE_H)], "wall2", Y)
        hangar.plate([V(s * 7.9, MOUTH, 0.2), V(s * 9.6, MOUTH, 0.2), V(s * 9.6, MOUTH, 6.4), V(s * 7.9, MOUTH, 6.4)], Y, "white2", 0.08)
    tunnel(room, DOOR_W, 0.0, DOOR_H, BACK, ROOM_FRONT, "grey2", "floor")

    ribs = (-17.7, -13.5, -9.4, -5.2, -1.0, 3.1)
    contour = lambda y: [V(x, y, z) for x, z in reversed(HANGAR_IN[:3])] + [V(-x, y, z) for x, z in HANGAR_IN[:3]]
    for y in ribs:
        pts = contour(y)
        for a, b in zip(pts[:-1], pts[1:]):
            hangar.beam(a, b, V(0, y, 4) - (a + b) / 2, 0.55, 0.50, "grey2")
    for y0, y1 in zip(ribs[:-1], ribs[1:]):
        a, b = y0 + 0.30, y1 - 0.30
        mid = (a + b) / 2
        for s in (1, -1):
            band = lambda z0, z1, color, h, g=0.06: hangar.plate(
                [V(s * 9.8, a, z0), V(s * 9.8, b, z0), V(s * 9.8, b, z1), V(s * 9.8, a, z1)], V(-s, 0, 0), color, h, g, 0.06)
            band(0.05, 1.5, "grey", 0.14, 0.03)
            band(1.5, 4.6, "white2", 0.10)
            band(4.6, 6.7, "wall", 0.08)
            hangar.box((s * 9.66, mid, 1.52), (0.16, b - a, 0.18), "orange", bevel=0.1)
            hangar.box((s * 9.68, mid, 5.6), (0.20, 2.4, 0.30), "warm")
            hi, lo = V(s * 7.2, 0, 9.4), V(s * 9.8, 0, 6.8)
            slope = lambda y, t: lerp(hi, lo, t) + V(0, y, 0)
            hangar.plate([slope(a, 0.08), slope(b, 0.08), slope(b, 0.92), slope(a, 0.92)], V(-s, 0, -1), "wall", 0.08, 0.05, 0.05)
            hangar.box((s * 4.0, mid, 9.30), (0.9, 2.9, 0.16), "grey2")
            hangar.box((s * 4.0, mid, 9.21), (0.55, 2.5, 0.08), "lamp")
        hangar.plate([V(-2.8, a, 9.4), V(2.8, a, 9.4), V(2.8, b, 9.4), V(-2.8, b, 9.4)], -Z, "wall2", 0.08, 0.05, 0.05)

    # Piso: lugar de estacionamiento y guías.
    c = V(0, PARK_Y, 0)
    pad = lambda r, z: octagon(c, r, z)
    hangar.face(pad(8.6, 0.012), "grey2", Z)
    for r0, r1, color in ((8.25, 7.85, "orange"), (3.3, 3.12, "orange")):
        a, b = pad(r0, 0.024), pad(r1, 0.024)
        for i in range(8):
            hangar.face([a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i]], color, Z)
    hangar.letter((0, PARK_Y, 0.012), X, Y, 2.9, "wall", 0.012)
    for p in pad(8.6, 0.05):
        hangar.box(lerp(c + V(0, 0, 0.05), p, 0.985), (0.40, 0.40, 0.10), "cyan")
    for s in (1, -1):
        hangar.block((s * 1.2, 2.2, 0.014), (0.16, 1.9, 0.03), "orange")

    # Pared del fondo: la única puerta, paneles, luces y tuberías.
    y = BACK
    for s in (1, -1):
        for x0, x1 in ((2.4, 5.8), (5.8, 9.4)):
            hangar.plate([V(s * x0, y, 0.2), V(s * x1, y, 0.2), V(s * x1, y, 3.6), V(s * x0, y, 3.6)], -Y, "white2", 0.12, 0.07)
        hangar.box((s * 5.8, y - 0.16, 4.1), (5.4, 0.14, 0.24), "warm")
        for i, z in enumerate((4.9, 5.4, 5.9)):
            hangar.box((s * 6.0, y - 0.28, z), (7.0 - i * 0.7, 0.28, 0.28), ("grey", "orange", "grey")[i], bevel=0.25)
        hangar.beam(V(s * (DOOR_W + 0.28), y - 0.14, 0.0), V(s * (DOOR_W + 0.28), y - 0.14, DOOR_H + 0.1), -Y, 0.56, 0.50, "orange")
        hangar.box((s * (DOOR_W + 0.26), y - 0.42, 1.55), (0.16, 0.06, 2.5), "warm")
    hangar.beam(V(-DOOR_W - 0.56, y - 0.14, DOOR_H + 0.28), V(DOOR_W + 0.56, y - 0.14, DOOR_H + 0.28), -Y, 0.56, 0.50, "orange")
    hangar.box((0, y - 0.42, DOOR_H + 0.28), (2.4, 0.06, 0.16), "warm")
    hangar.box((0, y - 0.16, 5.6), (3.4, 0.34, 2.6), "white", bevel=0.15)
    cube_emblem(hangar, V(0, y - 0.34, 5.6), X, Z, 0.90, "cyan")


def build_door():
    leaves = []
    for s, name in ((1, "Door_L"), (-1, "Door_R")):
        leaf = Part(name, (s * DOOR_W / 2, DOOR_Y, 0))
        leaf.box((s * DOOR_W / 2, DOOR_Y, DOOR_H / 2), (DOOR_W - 0.008, 0.22, DOOR_H - 0.02), "wall", bevel=0.04)
        for f in (1, -1):
            y = DOOR_Y + f * 0.11
            quad = lambda x0, x1, z0, z1: [V(s * x0, y, z0), V(s * x1, y, z0), V(s * x1, y, z1), V(s * x0, y, z1)]
            leaf.plate(quad(0.08, 1.30, 0.12, 1.02), Y * f, "wall2", 0.03)
            leaf.plate(quad(0.08, 1.30, 1.06, 2.84), Y * f, "white2", 0.03)
            leaf.plate(quad(1.08, 1.27, 1.20, 2.70), Y * f, "orange", 0.05, 0.0)
            at = lambda px, pz: V(s * px * 0.95, y + f * 0.045, 1.95 + pz * 0.95)
            leaf.face([at(0.40, -0.5), at(0.23, -0.5), at(0.01, 0.18), at(0.01, 0.5), at(0.12, 0.5)], "letter", Y * f)
            leaf.face([at(0.01, -0.26), at(0.22, -0.26), at(0.18, -0.12), at(0.01, -0.12)], "letter", Y * f)
        leaves.append(leaf)
    return leaves


# ---------------------------------------------------------------------------------------------- sala

STORAGE_Y = (7.0, 9.5, 12.0, 14.5)
TANK_Y = (7.0, 9.4, 11.8, 14.2)
BOX_X, TANK_X = -6.35, 6.35
TANKS = ("Petroleo", "CombustibleT2", "CombustibleT3", "Carbono")
SUIT_AT, TABLE_AT, PROCESSOR_AT = V(-5.2, 17.6, 0), V(0, 16.4, 0), V(5.2, 17.3, 0)


def build_room_inside(room):
    colors = lambda k, i: ("wall2", "wall", "floor", "floor", "floor", "floor", "floor", "wall", "wall2", "wall2")[i]
    room.loops([ring(ROOM_IN, ROOM_FRONT), ring(ROOM_IN, ROOM_BACK)], colors, inward=True)
    wall_with_hole(room, ring(ROOM_IN, ROOM_FRONT), "wall2", Y, DOOR_W, 0.0, DOOR_H)
    half, z0, z1 = WINDOW
    wall_with_hole(room, ring(ROOM_IN, ROOM_BACK), "wall2", -Y, half, z0, z1)

    contour = lambda y: [V(x, y, z) for x, z in reversed(ROOM_IN[:3])] + [V(-x, y, z) for x, z in ROOM_IN[:3]]
    ribs = (5.2, 8.25, 10.75, 13.25, 15.75, 18.4)
    for y in ribs:
        pts = contour(y)
        for a, b in zip(pts[:-1], pts[1:]):
            room.beam(a, b, V(0, y, 2.2) - (a + b) / 2, 0.28, 0.26, "grey2")
    for y0, y1 in zip(ribs[:-1], ribs[1:]):
        a, b, mid = y0 + 0.16, y1 - 0.16, (y0 + y1) / 2
        for s in (1, -1):
            for z0_, z1_, color in ((0.05, 1.0, "wall2"), (1.0, 3.4, "white2")):
                room.plate([V(s * 7.4, a, z0_), V(s * 7.4, b, z0_), V(s * 7.4, b, z1_), V(s * 7.4, a, z1_)], V(-s, 0, 0), color, 0.06, 0.04, 0.03)
            room.box((s * 6.62, mid, 4.02), (0.18, (b - a) * 0.8, 0.12), "warm", rot("Y", s * 41))
            room.box((s * 2.6, mid, 4.65), (0.60, (b - a) * 0.9, 0.10), "grey2")
            room.box((s * 2.6, mid, 4.59), (0.36, (b - a) * 0.8, 0.06), "lamp")
            for x0, x1 in ((0.95, 3.1), (3.1, 5.3)):
                room.plate([V(s * x0, a - 0.1, 0), V(s * x1, a - 0.1, 0), V(s * x1, b + 0.1, 0), V(s * x0, b + 0.1, 0)], Z, "wall2", 0.012, 0.02, 0.01)
        room.plate([V(-0.9, a - 0.1, 0), V(0.9, a - 0.1, 0), V(0.9, b + 0.1, 0), V(-0.9, b + 0.1, 0)], Z, "grey2", 0.012, 0.02, 0.01)
    for s in (1, -1):
        room.block((s * 1.05, 10.0, 0.012), (0.12, 9.4, 0.028), "orange")
        # Marco de la puerta y de la ventana.
        room.beam(V(s * (DOOR_W + 0.2), ROOM_FRONT + 0.06, 0), V(s * (DOOR_W + 0.2), ROOM_FRONT + 0.06, DOOR_H), Y, 0.40, 0.28, "orange")
        room.box((s * (DOOR_W + 0.19), ROOM_FRONT + 0.22, 1.55), (0.12, 0.05, 2.4), "warm")
        room.beam(V(s * (half + 0.12), ROOM_BACK - 0.04, z0 - 0.2), V(s * (half + 0.12), ROOM_BACK - 0.04, z1 + 0.2), -Y, 0.24, 0.16, "grey2")
        for x0, x1 in ((2.1, 4.6), (4.6, 7.2)):
            room.plate([V(s * x0, ROOM_FRONT, 0.9), V(s * x1, ROOM_FRONT, 0.9), V(s * x1, ROOM_FRONT, 3.3), V(s * x0, ROOM_FRONT, 3.3)], Y, "white2", 0.05)
    room.beam(V(-DOOR_W - 0.4, ROOM_FRONT + 0.06, DOOR_H + 0.18), V(DOOR_W + 0.4, ROOM_FRONT + 0.06, DOOR_H + 0.18), Y, 0.36, 0.28, "orange")
    for z in (z0 - 0.1, z1 + 0.1):
        room.beam(V(-half, ROOM_BACK - 0.04, z), V(half, ROOM_BACK - 0.04, z), -Y, 0.22, 0.16, "grey2")
    room.box((0, ROOM_BACK - 0.14, z1 + 0.1), (4.4, 0.05, 0.08), "glow")

    build_tanks(room)
    build_table(room)
    build_suit_bay(room)
    build_processor_slot(room)


def build_storage():
    """Las cuatro cajas de la base, numeradas. No hay cajas de adorno: todo lo que parece caja, guarda cosas."""
    parts = []
    for i, y in enumerate(STORAGE_Y):
        x = BOX_X
        box = Part(f"Storage_{i + 1}", (x, y, 0))
        box.box((x, y, 0.10), (1.50, 2.00, 0.20), "grey2")
        box.box((x, y, 0.98), (1.44, 1.94, 1.60), "white", bevel=0.10)
        box.box((x, y, 1.20), (1.50, 2.00, 0.06), "grey2", bevel=0.1)
        for dy in (-0.68, 0.68):
            box.box((x, y + dy, 0.98), (1.52, 0.24, 1.67), "orange", bevel=0.05)
        box.box((x + 0.74, y, 1.34), (0.10, 0.72, 0.56), "grey2")
        front = x + 0.795
        box.face([V(front, y - 0.30, 1.12), V(front, y + 0.30, 1.12), V(front, y + 0.30, 1.56), V(front, y - 0.30, 1.56)], "screen2", X)
        digit(box, i + 1, V(front + 0.002, y, 1.34), Y, Z, 0.30, "letter_light")
        box.box((x + 0.74, y, 0.70), (0.10, 0.60, 0.13), "dark")
        parts.append(box)
    return parts


def build_tanks(room):
    """Petróleo, combustible T2, combustible T3 y carbono refinado. Marcas: una, dos o tres barras, y un hexágono para el carbono."""
    mid = (TANK_Y[0] + TANK_Y[-1]) / 2
    room.box((TANK_X, mid, 0.15), (2.0, 9.4, 0.30), "grey2", bevel=0.15)
    room.box((7.15, mid, 3.35), (0.26, 9.2, 0.26), "orange", bevel=0.2)
    for i, y in enumerate(TANK_Y):
        c = V(TANK_X, y, 0)
        room.loops([octagon(c, 0.68, 0.30), octagon(c, 0.82, 0.48), octagon(c, 0.82, 2.75), octagon(c, 0.58, 3.08), octagon(c, 0.30, 3.14)],
                   lambda k, j: "white" if k == 1 else "grey", (None, "grey"))
        for z in (0.72, 2.55):
            room.loops([octagon(c, 0.88, z - 0.10), octagon(c, 0.88, z + 0.10)], "orange", ("orange", "orange"))
        room.box(c + V(0, 0, 3.24), (0.26, 0.26, 0.34), "grey2", bevel=0.2)
        room.box(c + V(0.40, 0, 3.35), (0.95, 0.22, 0.22), "grey2", bevel=0.2)
        # Visor de nivel: vacío, porque se empieza sin recursos.
        room.box(c + V(-0.82, 0, 1.30), (0.09, 0.34, 0.86), "grey2")
        room.box(c + V(-0.86, 0, 1.30), (0.06, 0.20, 0.72), "dark")
        room.box(c + V(-0.87, 0, 0.98), (0.06, 0.20, 0.07), "warm")
        mark = c + V(-0.825, 0, 2.10)
        if i < 3:
            for j in range(i + 1):
                room.block(mark + V(0, (j - i / 2) * 0.16, 0), (0.03, 0.09, 0.36), "letter")
        else:
            hexagon = [mark + V(-0.015, 0.17 * a, 0.20 * b) for a, b in ((0, 1), (1, .5), (1, -.5), (0, -1), (-1, -.5), (-1, .5))]
            room.face(hexagon, "letter", -X)


def build_table(room):
    """Mesa de investigación: ocupa 3x3 celdas como objeto, así que se ve grande."""
    c = TABLE_AT
    room.box(c + V(0, 0, 0.06), (2.5, 1.5, 0.12), "grey2")
    room.box(c + V(0, 0.1, 0.45), (1.5, 0.8, 0.70), "grey", bevel=0.2)
    r = rot("X", 14)
    room.box(c + V(0, 0, 0.92), (2.4, 1.25, 0.18), "white", r, 0.25)
    room.box(c + V(0, 0, 0.95), (2.1, 1.0, 0.17), "grey2", r)
    top = lambda x, y, h=0.0: c + V(0, 0, 0.92) + r @ V(x, y, 0.118 + h)
    room.face([top(-1.0, -0.45), top(1.0, -0.45), top(1.0, 0.45), top(-1.0, 0.45)], "screen2", Z)
    nodes = [(0, -0.32), (-0.45, -0.08), (0, -0.08), (0.45, -0.08), (-0.7, 0.18), (-0.3, 0.18), (0.15, 0.18), (0.6, 0.18), (-0.7, 0.36), (0.15, 0.36), (0.6, 0.36)]
    for a, b in ((0, 1), (0, 2), (0, 3), (1, 4), (1, 5), (2, 6), (3, 7), (4, 8), (6, 9), (7, 10)):
        room.beam(top(*nodes[a], 0.004), top(*nodes[b], 0.004), r @ Z, 0.018, 0.004, "screen", 0.0)
    for i, (x, y) in enumerate(nodes):
        room.box(top(x, y, 0.008), (0.13, 0.10, 0.016), "letter_light" if i == 0 else "screen", r)
    for s in (1, -1):
        room.box(c + V(s * 1.22, 0, 0.92), (0.10, 1.10, 0.22), "orange", r, 0.25)
        room.box(c + V(s * 0.78, 0.0, 0.45), (0.06, 0.40, 0.40), "glow")


def build_suit_bay(room):
    """Sección de traje: nicho abierto. El traje instalado es otra pieza (Suit_Stand)."""
    c = SUIT_AT
    room.loops([octagon(c, 0.82, 0.0), octagon(c, 0.82, 0.14), octagon(c, 0.70, 0.18)], lambda k, i: "orange" if k == 0 else "grey", (None, "grey2"))
    room.box(c + V(0, 0.66, 1.35), (1.50, 0.16, 2.50), "grey2", bevel=0.2)
    room.box(c + V(0, 0.56, 1.35), (1.06, 0.06, 2.10), "wall", bevel=0.2)
    for s in (1, -1):
        room.box(c + V(s * 0.86, 0.36, 1.35), (0.24, 0.66, 2.50), "white", bevel=0.2)
        room.box(c + V(s * 0.86, 0.02, 1.35), (0.12, 0.05, 1.90), "glow")
        room.box(c + V(s * 0.24, 0.50, 1.45), (0.10, 0.18, 0.12), "orange")
    room.box(c + V(0, 0.30, 2.66), (1.96, 0.80, 0.26), "orange", bevel=0.2)
    room.box(c + V(0, 0.20, 2.51), (0.80, 0.40, 0.05), "lamp")


def build_processor_slot(room):
    """Lugar para el procesador de materiales T1. Se empieza sin máquina: hay que investigarla, fabricarla e instalarla."""
    c = PROCESSOR_AT
    room.box(c + V(0, 0, 0.09), (2.5, 1.9, 0.18), "grey2", bevel=0.2)
    room.box(c + V(0, 0, 0.185), (2.1, 1.5, 0.03), "dark")
    for sx in (1, -1):
        for sy in (1, -1):
            room.box(c + V(sx * 0.90, sy * 0.72, 0.21), (0.46, 0.12, 0.06), "orange")
            room.box(c + V(sx * 1.07, sy * 0.55, 0.21), (0.12, 0.46, 0.06), "orange")
    room.box(c + V(0, 1.12, 1.15), (1.7, 0.18, 1.5), "grey", bevel=0.2)
    room.box(c + V(0, 1.02, 1.45), (0.90, 0.06, 0.44), "screen2")
    for s in (1, -1):
        room.box(c + V(s * 0.45, 1.00, 0.80), (0.34, 0.12, 0.34), "dark", bevel=0.3)
        room.box(c + V(s * 0.45, 0.95, 0.80), (0.20, 0.08, 0.20), "grey2", bevel=0.3)
    room.box(c + V(0, 0.98, 1.45), (0.30, 0.02, 0.05), "screen")
    room.box(c + V(0, 0.98, 1.45), (0.05, 0.02, 0.30), "screen")


# ---------------------------------------------------------------------------------------------- exportación

POINTS = [
    ("Ship_Park", V(0, PARK_Y, 0), 0), ("Ship_Approach", V(0, -90, 2.0), 0), ("Room_Door", V(0, DOOR_Y, 0), 0), ("Respawn", V(-3.2, 15.4, 0), 0),
    ("Suit_Stand", SUIT_AT + V(0, 0.08, 0.18), 0), ("Research_Table", TABLE_AT, 0), ("Processor_1", PROCESSOR_AT + V(0, 0, 0.20), 0),
    ("Turret_Muzzle", TURRET + V(0, -2.1, 2.35), 0), ("Turret_1", TURRET, 0),
] + [("Tank_" + name, V(TANK_X, y, 0.30), 0) for name, y in zip(TANKS, TANK_Y)]


def build_parts():
    hull, hangar, room, glass = Part("Hull"), Part("Hangar"), Part("Room"), Part("Glass", material="BaseT1_Glass")
    build_dome(hull, glass)
    build_gate(hull)
    build_disc(hull)
    build_hangar_inside(hangar, room)
    build_room_inside(room)
    return [hull, hangar, room, glass] + build_door() + build_storage() + build_turret() + [build_dish()] + build_float_rings()


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--glb")
    args = parser.parse_args(argv)
    os.makedirs(args.out, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    write_palettes(args.out)
    for name in ("Color", "Metallic", "Emission"):
        os.replace(os.path.join(args.out, f"ShipT1_{name}.png"), os.path.join(args.out, f"BaseT1_{name}.png"))
    image = bpy.data.images.load(os.path.abspath(os.path.join(args.out, "BaseT1_Color.png")))
    materials = {}
    for name in ("BaseT1", "BaseT1_Glass"):
        material = materials[name] = bpy.data.materials.new(name)
        material.use_nodes = True
        material.use_backface_culling = True
        tree = material.node_tree
        shader = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
        texture = tree.nodes.new("ShaderNodeTexImage")
        texture.image, texture.interpolation = image, "Closest"
        tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])

    root = bpy.data.objects.new("BaseT1", None)
    bpy.context.collection.objects.link(root)
    parts = build_parts()
    for p in parts:
        make_object(p, materials, root)
    for name, at, yaw in POINTS:
        make_point(name, at, root, yaw)

    points = [v for p in parts for v in p.verts]
    low, high = ([f(v[i] for v in points) for i in range(3)] for f in (min, max))
    triangles = sum(len(f) - 2 for p in parts for f in p.faces)
    print(f"Triángulos: {triangles}. Largo {high[1] - low[1]:.1f}, ancho {high[0] - low[0]:.1f}, alto {high[2] - low[2]:.1f} m")
    for p in parts:
        print(f"  {p.name}: {sum(len(f) - 2 for f in p.faces)}")

    if args.glb:
        bpy.ops.export_scene.gltf(filepath=os.path.abspath(args.glb), export_format="GLB", export_yup=True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.abspath(os.path.join(args.out, "BaseT1.fbx")), object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=False,
        mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", embed_textures=False)


if __name__ == "__main__":
    main()
