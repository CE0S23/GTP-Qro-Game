"""
Genera las texturas del entorno de GTP QroCITY stories (mejoras de diseño: calles, edificios, objetos y grafitis).

Uso (desde la carpeta del proyecto Unity "Game/GTP Qro"):
    python Tools/generar_texturas.py

Requiere Pillow (pip install pillow). Escribe los PNG en Assets/Textures/Generadas/; el constructor de escenas
(GTP > Construir escenas greybox) los importa y arma los materiales. Todo es determinista (semillas fijas):
volver a ejecutarlo produce las mismas imágenes.

Las texturas de superficie (asfalto, banqueta, estuco, block, ladrillo, lámina, cantera, pasto...) son repetibles
(sin costuras): el ruido se desenfoca sobre un mosaico de 3 x 3 y se recorta el centro.
Los grafitis son piezas de letras "bubble" (relleno degradado, contorno, bloque 3D, nube de fondo, brillos y
escurridos) con fondo transparente para pintarse sobre la pared como calcomanía.
"""
import math
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps

AQUI = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(AQUI, "..", "Assets", "Textures", "Generadas"))
FONTS = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts")


def fuente(nombre, tam):
    return ImageFont.truetype(os.path.join(FONTS, nombre), tam)


def guardar(img, nombre):
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, nombre + ".png"), optimize=True)
    print("  " + nombre + ".png", img.size)


def hexc(h, a=None):
    h = h.lstrip("#")
    c = tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
    return c if a is None else c + (a,)


# ---------------------------------------------------------------------------------------------
# Ruido repetible
# ---------------------------------------------------------------------------------------------
def ruido(size, seed):
    r = random.Random(seed)
    return Image.frombytes("L", size, r.randbytes(size[0] * size[1]))


def desenfoque_mosaico(img, radio):
    """Desenfoque que respeta la repetición: se desenfoca un mosaico 3x3 y se toma el centro."""
    w, h = img.size
    big = Image.new(img.mode, (w * 3, h * 3))
    for i in range(3):
        for j in range(3):
            big.paste(img, (i * w, j * h))
    big = big.filter(ImageFilter.GaussianBlur(radio))
    return big.crop((w, h, 2 * w, 2 * h))


def fbm(size, seed, octavas):
    acc, total = None, 0.0
    for k, (radio, peso) in enumerate(octavas):
        n = ruido(size, seed * 97 + k)
        if radio > 0:
            n = desenfoque_mosaico(n, radio)
        n = ImageOps.autocontrast(n, cutoff=1)
        total += peso
        acc = n if acc is None else Image.blend(acc, n, peso / total)
    return ImageOps.autocontrast(acc, cutoff=0.5)


def colorear(gris, c0, c1):
    return ImageOps.colorize(gris, black=c0, white=c1)


def con_envoltura(w, h, fn):
    """Dibuja una figura y sus copias desplazadas para que lo que sale por un borde entre por el opuesto."""
    for dx in (-w, 0, w):
        for dy in (-h, 0, h):
            fn(dx, dy)


def mezclar(base, capa_rgb, mascara):
    return Image.composite(capa_rgb, base, mascara)


def grietas(img, seed, n, color, ancho=1, pasos=60):
    r = random.Random(seed)
    w, h = img.size
    d = ImageDraw.Draw(img)
    for _ in range(n):
        x, y = r.uniform(0, w), r.uniform(0, h)
        ang = r.uniform(0, math.tau)
        pts = [(x, y)]
        for _ in range(pasos):
            ang += r.uniform(-0.5, 0.5)
            x += math.cos(ang) * r.uniform(2, 6)
            y += math.sin(ang) * r.uniform(2, 6)
            pts.append((x, y))
        con_envoltura(w, h, lambda dx, dy: d.line([(px + dx, py + dy) for px, py in pts], fill=color, width=ancho))


def manchas(img, seed, n, color, rmin, rmax, alfa, blur):
    r = random.Random(seed)
    w, h = img.size
    m = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(m)
    for _ in range(n):
        x, y = r.uniform(0, w), r.uniform(0, h)
        rx, ry = r.uniform(rmin, rmax), r.uniform(rmin, rmax) * r.uniform(0.5, 1.0)
        con_envoltura(w, h, lambda dx, dy: d.ellipse([x - rx + dx, y - ry + dy, x + rx + dx, y + ry + dy], fill=alfa))
    m = desenfoque_mosaico(m, blur)
    return mezclar(img, Image.new("RGB", img.size, color), m)


def puntos(img, seed, n, colores, rmax=1.2):
    r = random.Random(seed)
    w, h = img.size
    d = ImageDraw.Draw(img)
    for _ in range(n):
        x, y = r.uniform(0, w), r.uniform(0, h)
        rr = r.uniform(0.4, rmax)
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=r.choice(colores))


# ---------------------------------------------------------------------------------------------
# Superficies (repetibles)
# ---------------------------------------------------------------------------------------------
def asfalto():
    s = (512, 512)
    g = fbm(s, 11, [(28, 0.35), (7, 0.3), (1.0, 0.35)])
    img = colorear(g, (30, 30, 34), (78, 78, 84))
    img = manchas(img, 12, 7, (22, 22, 25), 25, 70, 120, 18)       # parches de bacheo
    img = manchas(img, 13, 5, (18, 18, 20), 10, 26, 150, 6)        # aceite
    puntos(img, 14, 3500, [(105, 105, 110), (120, 118, 112), (92, 92, 98)], 1.0)
    grietas(img, 15, 7, (16, 16, 18), 1)
    grietas(img, 16, 3, (20, 20, 22), 2, 35)
    guardar(img, "asfalto")


def banqueta():
    s = (512, 512)
    g = fbm(s, 21, [(20, 0.3), (5, 0.3), (0.8, 0.4)])
    img = colorear(g, (120, 118, 112), (172, 170, 162))
    img = manchas(img, 22, 10, (100, 98, 92), 15, 45, 90, 14)
    puntos(img, 23, 120, [(70, 70, 70), (85, 82, 80)], 2.6)       # chicles
    d = ImageDraw.Draw(img)
    for p in (0, 256):                                             # juntas cada metro
        for q in range(-1, 3):
            d.line([(p + q, 0), (p + q, 512)], fill=(96, 94, 88) if q in (0, 1) else (186, 184, 176))
            d.line([(0, p + q), (512, p + q)], fill=(96, 94, 88) if q in (0, 1) else (186, 184, 176))
    grietas(img, 24, 4, (95, 93, 88), 1, 30)
    guardar(img, "banqueta")


def estuco():
    s = (512, 512)
    g = fbm(s, 31, [(40, 0.25), (6, 0.25), (1.2, 0.5)])
    img = colorear(g, (186, 182, 174), (242, 240, 234))
    # escurrimientos de lluvia (verticales)
    r = random.Random(32)
    m = Image.new("L", s, 0)
    d = ImageDraw.Draw(m)
    for _ in range(26):
        x = r.uniform(0, 512)
        y0 = r.uniform(0, 512)
        largo = r.uniform(60, 260)
        a = r.randint(25, 60)
        con_envoltura(512, 512, lambda dx, dy: d.line([(x + dx, y0 + dy), (x + dx + r.uniform(-3, 3), y0 + largo + dy)],
                                                      fill=a, width=r.randint(2, 6)))
    m = desenfoque_mosaico(m, 3)
    img = mezclar(img, Image.new("RGB", s, (150, 145, 136)), m)
    img = manchas(img, 33, 6, (170, 165, 155), 30, 80, 60, 24)
    guardar(img, "estuco")


def block():
    s = (512, 512)
    r = random.Random(41)
    img = Image.new("RGB", s, (92, 92, 90))
    g = fbm(s, 42, [(3, 0.4), (0.8, 0.6)])
    d = ImageDraw.Draw(img)
    cols, filas = 5, 10
    bw, bh = 512 / cols, 512 / filas
    for fy in range(filas):
        off = (bw / 2) if fy % 2 else 0
        for fx in range(-1, cols + 1):
            x0 = fx * bw + off + 3
            y0 = fy * bh + 3
            t = r.randint(118, 146)
            d.rectangle([x0, y0, x0 + bw - 6, y0 + bh - 6], fill=(t, t, t - 3))
    tex = colorear(g, (0, 0, 0), (255, 255, 255))
    img = ImageChops.multiply(img, Image.blend(Image.new("RGB", s, (255, 255, 255)), tex, 0.35))
    img = manchas(img, 43, 6, (80, 80, 78), 30, 90, 70, 26)
    guardar(img, "block")


def ladrillo():
    s = (512, 512)
    r = random.Random(51)
    img = Image.new("RGB", s, (168, 156, 140))
    d = ImageDraw.Draw(img)
    cols, filas = 8, 24
    bw, bh = 512 / cols, 512 / filas
    for fy in range(filas):
        off = (bw / 2) if fy % 2 else 0
        for fx in range(-1, cols + 1):
            x0 = fx * bw + off + 2
            y0 = fy * bh + 2
            base = r.choice([(160, 74, 48), (176, 88, 56), (146, 66, 44), (188, 102, 66), (132, 58, 40)])
            j = r.randint(-12, 12)
            d.rectangle([x0, y0, x0 + bw - 4, y0 + bh - 4], fill=tuple(max(0, min(255, c + j)) for c in base))
    g = fbm(s, 52, [(2, 0.4), (0.7, 0.6)])
    img = ImageChops.multiply(img, Image.blend(Image.new("RGB", s, (255, 255, 255)), colorear(g, (0, 0, 0), (255, 255, 255)), 0.3))
    img = manchas(img, 53, 5, (90, 60, 50), 30, 80, 60, 24)
    guardar(img, "ladrillo")


def lamina():
    s = (512, 512)
    img = Image.new("RGB", s)
    d = ImageDraw.Draw(img)
    costillas = 24
    alto = 512 / costillas
    for i in range(costillas):
        y0 = i * alto
        for k in range(int(math.ceil(alto))):
            t = k / alto
            v = 175 - int(70 * t) if t < 0.8 else 95 + int(60 * (t - 0.8) / 0.2)
            d.line([(0, y0 + k), (512, y0 + k)], fill=(v - 4, v, v + 6))
    g = fbm(s, 61, [(12, 0.4), (1, 0.6)])
    img = ImageChops.multiply(img, Image.blend(Image.new("RGB", s, (255, 255, 255)), colorear(g, (0, 0, 0), (255, 255, 255)), 0.25))
    # óxido y escurrimientos
    r = random.Random(62)
    m = Image.new("L", s, 0)
    dm = ImageDraw.Draw(m)
    for _ in range(18):
        x = r.uniform(0, 512)
        y0 = r.uniform(0, 512)
        largo = r.uniform(40, 200)
        con_envoltura(512, 512, lambda dx, dy: dm.line([(x + dx, y0 + dy), (x + dx, y0 + largo + dy)], fill=r.randint(40, 110), width=r.randint(3, 9)))
    m = desenfoque_mosaico(m, 4)
    img = mezclar(img, Image.new("RGB", s, (122, 74, 44)), m)
    guardar(img, "lamina")


def cantera():
    s = (512, 512)
    r = random.Random(71)
    img = Image.new("RGB", s, (128, 96, 86))
    d = ImageDraw.Draw(img)
    n = 4
    t = 512 / n
    for i in range(n):
        for j in range(n):
            base = r.choice([(204, 148, 126), (196, 140, 120), (212, 160, 136), (188, 132, 114), (206, 156, 140)])
            d.rectangle([i * t + 2, j * t + 2, (i + 1) * t - 3, (j + 1) * t - 3], fill=base)
    g = fbm(s, 72, [(6, 0.3), (0.8, 0.7)])
    img = ImageChops.multiply(img, Image.blend(Image.new("RGB", s, (255, 255, 255)), colorear(g, (0, 0, 0), (255, 255, 255)), 0.28))
    puntos(img, 73, 900, [(150, 100, 90), (230, 190, 170)], 1.1)
    img = manchas(img, 74, 6, (150, 110, 96), 20, 60, 70, 18)
    guardar(img, "cantera")


def pasto():
    s = (512, 512)
    g = fbm(s, 81, [(30, 0.35), (6, 0.35), (1, 0.3)])
    img = colorear(g, (30, 58, 28), (78, 122, 50))
    r = random.Random(82)
    d = ImageDraw.Draw(img)
    for _ in range(9000):
        x, y = r.uniform(0, 512), r.uniform(0, 512)
        largo = r.uniform(3, 8)
        ang = r.uniform(-0.5, 0.5) - math.pi / 2
        c = r.choice([(46, 86, 36), (70, 118, 48), (92, 138, 58), (38, 70, 30), (104, 130, 60)])
        x1, y1 = x + math.cos(ang) * largo, y + math.sin(ang) * largo
        con_envoltura(512, 512, lambda dx, dy: d.line([(x + dx, y + dy), (x1 + dx, y1 + dy)], fill=c, width=1))
    img = manchas(img, 83, 6, (96, 110, 52), 30, 80, 70, 26)
    guardar(img, "pasto")


def tierra():
    s = (512, 512)
    g = fbm(s, 91, [(26, 0.35), (5, 0.3), (1, 0.35)])
    img = colorear(g, (74, 58, 42), (138, 112, 82))
    puntos(img, 92, 1800, [(160, 140, 115), (90, 75, 60), (120, 110, 100)], 2.2)
    guardar(img, "tierra")


def madera_piso():
    s = (512, 512)
    r = random.Random(101)
    img = Image.new("RGB", s)
    d = ImageDraw.Draw(img)
    filas = 12
    alto = 512 / filas
    for f in range(filas):
        x = -r.uniform(0, 200)
        while x < 512:
            largo = r.uniform(140, 300)
            base = r.choice([(150, 100, 62), (138, 90, 54), (160, 110, 70), (128, 84, 52)])
            def tabla(dx, dy, x=x, largo=largo, base=base):
                d.rectangle([x + dx, f * alto + dy, x + largo - 2 + dx, (f + 1) * alto - 2 + dy], fill=base)
            con_envoltura(512, 512, tabla)
            x += largo
    veta = ruido((48, 512), 102).resize((512, 512), Image.BILINEAR)
    veta = desenfoque_mosaico(veta, 1)
    img = ImageChops.multiply(img, Image.blend(Image.new("RGB", s, (255, 255, 255)), colorear(ImageOps.autocontrast(veta), (90, 70, 60), (255, 255, 255)), 0.45))
    d = ImageDraw.Draw(img)
    for f in range(filas + 1):
        d.line([(0, f * alto - 1), (512, f * alto - 1)], fill=(70, 46, 30), width=2)
    guardar(img, "madera_piso")


def triplay():
    s = (512, 512)
    veta = ruido((40, 512), 111).resize((512, 512), Image.BILINEAR)
    veta = desenfoque_mosaico(ImageOps.autocontrast(veta), 1.5)
    img = colorear(veta, (150, 116, 74), (206, 170, 120))
    d = ImageDraw.Draw(img)
    for x in (0, 256):
        d.line([(x, 0), (x, 512)], fill=(96, 74, 50), width=3)
    puntos(img, 112, 40, [(60, 50, 40)], 1.6)
    img = manchas(img, 113, 5, (120, 96, 66), 30, 70, 80, 20)
    guardar(img, "triplay")


def agua():
    s = (512, 512)
    g = fbm(s, 121, [(14, 0.5), (4, 0.5)])
    # cáusticas: bandas finas donde el ruido cruza un valor medio
    lut = [255 if abs(v - 128) < 7 else (150 if abs(v - 128) < 14 else 0) for v in range(256)]
    lineas = desenfoque_mosaico(g.point(lut), 1.2)
    img = colorear(g, (20, 70, 110), (40, 120, 160))
    img = mezclar(img, Image.new("RGB", s, (170, 225, 240)), lineas)
    guardar(img, "agua")


def malla():
    s = (256, 256)
    img = Image.new("RGBA", s, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    paso = 32
    for k in range(-256, 512, paso):
        d.line([(k, 0), (k + 256, 256)], fill=(178, 182, 186, 255), width=3)
        d.line([(k, 256), (k + 256, 0)], fill=(160, 164, 168, 255), width=3)
    guardar(img, "malla")


# ---------------------------------------------------------------------------------------------
# Ventanas y fachadas de fondo
# ---------------------------------------------------------------------------------------------
def ventana(tipo, seed):
    r = random.Random(seed)
    w, h = 128, 160
    img = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(img)
    if tipo == "luz":
        for y in range(h):
            t = y / h
            d.line([(0, y), (w, y)], fill=(int(255 - 30 * t), int(206 - 60 * t), int(120 - 50 * t)))
        # lámpara de techo y silueta de mueble
        d.ellipse([w / 2 - 18, -10, w / 2 + 18, 14], fill=(255, 244, 210))
        d.rectangle([20, h - 40, 70, h], fill=(150, 90, 50))
        # cortinas con pliegues
        for lado in (0, 1):
            x0 = 0 if lado == 0 else w - 34
            for k in range(6):
                c = (190, 70, 60) if k % 2 == 0 else (150, 50, 44)
                d.rectangle([x0 + k * 6, 0, x0 + k * 6 + 5, h], fill=c)
    elif tipo == "tv":
        for y in range(h):
            t = y / h
            d.line([(0, y), (w, y)], fill=(int(60 + 40 * t), int(90 + 50 * t), int(170 + 40 * t)))
        d.rectangle([30, 60, 98, 108], fill=(190, 220, 255))
        d.rectangle([0, 0, w, 10], fill=(30, 40, 70))
    else:  # oscura
        for y in range(h):
            t = y / h
            d.line([(0, y), (w, y)], fill=(int(28 + 10 * t), int(34 + 12 * t), int(48 + 14 * t)))
        d.polygon([(10, h), (40, h), (110, 0), (80, 0)], fill=(52, 62, 80))
        d.polygon([(52, h), (60, h), (128, 20), (128, 0)], fill=(44, 52, 68))
    # marcos interiores (cancel de aluminio)
    d.rectangle([0, 0, w - 1, h - 1], outline=(150, 150, 150), width=4)
    d.line([(w / 2, 0), (w / 2, h)], fill=(150, 150, 150), width=4)
    guardar(img, "ventana_" + tipo)


def fachada_fondo():
    """Edificios lejanos: muro con 8 x 4 ventanas por mosaico (16 m x 12 m). Base + emisión (solo luces)."""
    W, H = 1024, 768
    cols, pisos = 8, 4
    cw, ch = W / cols, H / pisos
    g = fbm((W, H), 131, [(20, 0.4), (2, 0.6)])
    base = colorear(g, (150, 146, 140), (205, 200, 192))
    emis = Image.new("RGB", (W, H), (0, 0, 0))
    d, de = ImageDraw.Draw(base), ImageDraw.Draw(emis)
    r = random.Random(132)
    for p in range(pisos):
        y_piso = H - (p + 1) * ch          # v = 0 abajo (planta baja)
        d.rectangle([0, y_piso + ch - 6, W, y_piso + ch], fill=(120, 116, 110))   # losa
        for c in range(cols):
            x0 = c * cw + cw * 0.22
            x1 = c * cw + cw * 0.78
            y0 = y_piso + ch * 0.25
            y1 = y_piso + ch * 0.72
            estado = r.random()
            if estado < 0.36:
                col = r.choice([(255, 196, 110), (255, 214, 140), (250, 180, 96)])
                de.rectangle([x0, y0, x1, y1], fill=col)
                d.rectangle([x0, y0, x1, y1], fill=col)
                if r.random() < 0.6:  # cortina
                    cc = r.choice([(170, 70, 60), (90, 110, 160), (200, 170, 90)])
                    lado = r.random() < 0.5
                    d.rectangle([x0, y0, x0 + (x1 - x0) * 0.35, y1] if lado else [x1 - (x1 - x0) * 0.35, y0, x1, y1], fill=cc)
                    de.rectangle([x0, y0, x0 + (x1 - x0) * 0.35, y1] if lado else [x1 - (x1 - x0) * 0.35, y0, x1, y1], fill=tuple(v // 3 for v in cc))
            elif estado < 0.44:
                d.rectangle([x0, y0, x1, y1], fill=(120, 160, 230))
                de.rectangle([x0, y0, x1, y1], fill=(90, 130, 220))
            else:
                d.rectangle([x0, y0, x1, y1], fill=(34, 40, 54))
            d.rectangle([x0 - 4, y0 - 4, x1 + 4, y1 + 4], outline=(225, 222, 215), width=4)
            d.rectangle([x0 - 8, y1 + 3, x1 + 8, y1 + 9], fill=(225, 222, 215))
    guardar(base, "fachada_fondo")
    guardar(emis, "fachada_fondo_emision")


def tienda_interior():
    W, H = 512, 256
    img = Image.new("RGB", (W, H), (236, 240, 230))
    d = ImageDraw.Draw(img)
    r = random.Random(141)
    for y in range(H):
        t = y / H
        d.line([(0, y), (W, y)], fill=(int(240 - 40 * t), int(244 - 40 * t), int(232 - 50 * t)))
    for k in range(4):  # repisas con productos de colores
        y = 30 + k * 48
        d.rectangle([20, y + 34, W - 20, y + 40], fill=(120, 110, 100))
        x = 24
        while x < W - 30:
            ancho = r.randint(10, 22)
            alto = r.randint(16, 32)
            c = r.choice([(220, 40, 40), (250, 200, 40), (40, 120, 220), (40, 170, 80), (240, 120, 30), (200, 60, 160), (250, 250, 250)])
            d.rectangle([x, y + 34 - alto, x + ancho, y + 34], fill=c)
            x += ancho + r.randint(1, 4)
    d.rectangle([0, H - 50, W, H], fill=(160, 110, 70))      # mostrador
    d.rectangle([0, H - 50, W, H - 44], fill=(200, 150, 100))
    d.rectangle([60, 0, 200, 8], fill=(255, 255, 255))       # lámparas fluorescentes
    d.rectangle([310, 0, 450, 8], fill=(255, 255, 255))
    guardar(img, "tienda_interior")


# ---------------------------------------------------------------------------------------------
# Grafitis (letras bubble con fondo transparente)
# ---------------------------------------------------------------------------------------------
def umbral(img, t):
    return img.point(lambda v: 255 if v >= t else 0)


def dilatar(mask, radio, t=24):
    return umbral(mask.filter(ImageFilter.GaussianBlur(radio)), t)


def desplazar(mask, dx, dy):
    return ImageChops.offset(mask, dx, dy)


def restar(a, b):
    return ImageChops.subtract(a, b)


def unir(a, b):
    return ImageChops.lighter(a, b)


def degradado(size, colores):
    w, h = size
    img = Image.new("RGB", size)
    d = ImageDraw.Draw(img)
    n = len(colores) - 1
    for y in range(h):
        t = y / max(1, h - 1) * n
        i = min(n - 1, int(t))
        k = t - i
        c0, c1 = colores[i], colores[i + 1]
        d.line([(0, y), (w, y)], fill=tuple(int(c0[j] + (c1[j] - c0[j]) * k) for j in range(3)))
    return img


def mascara_letras(lineas, nombre_fuente, W, H, seed, alto_util=0.62, ancho_util=0.86, solape=0.9, giro=6.0):
    r = random.Random(seed)
    tam = int(H * 0.42)
    while True:
        f = fuente(nombre_fuente, tam)
        junta = tam * (1.0 - solape) * 0.75   # solape fijo entre letras (las angostas, como la I, no dejan hueco)
        anchos = [sum(f.getlength(c) * 0.55 if c == " " else f.getlength(c) - junta for c in ln) for ln in lineas]
        alto_total = tam * len(lineas) * 0.92
        if max(anchos) <= W * ancho_util and alto_total <= H * alto_util:
            break
        tam -= 3
    mask = Image.new("L", (W, H), 0)
    y = (H - alto_total) / 2 - tam * 0.2
    for ln, ancho in zip(lineas, anchos):
        x = (W - ancho) / 2
        for c in ln:
            avance = f.getlength(c)
            if c == " ":
                x += avance * 0.55
                continue
            bb = f.getbbox(c)
            pad = 30
            glifo = Image.new("L", (bb[2] - bb[0] + pad * 2, bb[3] - bb[1] + pad * 2), 0)
            ImageDraw.Draw(glifo).text((pad - bb[0], pad - bb[1]), c, font=f, fill=255)
            rot = glifo.rotate(r.uniform(-giro, giro), resample=Image.BICUBIC, expand=True)
            ox = (rot.width - glifo.width) / 2
            oy = (rot.height - glifo.height) / 2
            dy = r.uniform(-0.05, 0.05) * tam
            capa = Image.new("L", (W, H), 0)
            capa.paste(rot, (int(x + bb[0] - pad - ox), int(y + bb[1] - pad - oy + dy)))
            mask = unir(mask, capa)
            x += avance - junta
        y += tam * 0.92
    return mask, tam


def borde_inferior(mask, columnas):
    px = mask.load()
    w, h = mask.size
    res = []
    for x in columnas:
        for y in range(h - 1, -1, -1):
            if px[x, y] > 0:
                res.append((x, y))
                break
    return res


def estrella(d, cx, cy, r, color):
    pts = []
    for k in range(8):
        ang = k * math.pi / 4 - math.pi / 2
        rr = r if k % 2 == 0 else r * 0.28
        pts.append((cx + math.cos(ang) * rr, cy + math.sin(ang) * rr))
    d.polygon(pts, fill=color)


def grafiti(nombre, lineas, relleno, contorno, bloque, nube, seed):
    W, H = 1024, 512
    r = random.Random(seed)
    letras, tam = mascara_letras(lineas, "ariblk.ttf", W, H, seed)
    grueso = max(4, tam // 26)
    fill = dilatar(letras, grueso * 0.9, 40)                       # letras redondeadas (bubble)
    linea = dilatar(fill, grueso * 1.6, 30)                         # contorno
    ext = Image.new("L", (W, H), 0)
    prof = int(tam * 0.11)
    for i in range(1, prof + 1):                                  # bloque 3D hacia abajo a la derecha
        ext = unir(ext, desplazar(linea, int(i * 0.75), i))
    todo = unir(linea, ext)
    nube_m = dilatar(todo, tam * 0.11, 18)
    dn = ImageDraw.Draw(nube_m)
    bb = todo.getbbox()
    for _ in range(26):                                           # burbujas de la nube de fondo
        x = r.uniform(bb[0], bb[2])
        y = r.choice([bb[1], bb[3]]) + r.uniform(-tam * 0.12, tam * 0.12)
        rr = r.uniform(tam * 0.12, tam * 0.3)
        dn.ellipse([x - rr, y - rr, x + rr, y + rr], fill=255)
    nube_m = dilatar(nube_m, 4, 60)
    nube_borde = restar(dilatar(nube_m, 5, 20), nube_m)

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    def pintar(mask, color, alfa=255):
        capa = Image.new("RGBA", (W, H), color + (alfa,)) if isinstance(color, tuple) else color
        m = mask if alfa == 255 else mask.point(lambda v: v * alfa // 255)
        img.paste(capa, (0, 0), m)

    pintar(nube_borde, contorno)
    pintar(nube_m, nube)
    # salpicado de la nube (spray irregular)
    pin = Image.new("L", (W, H), 0)
    puntos_dib = ImageDraw.Draw(pin)
    for _ in range(1600):
        x, y = r.uniform(bb[0] - 60, bb[2] + 60), r.uniform(bb[1] - 60, bb[3] + 60)
        rr = r.uniform(0.6, 2.4)
        puntos_dib.ellipse([x - rr, y - rr, x + rr, y + rr], fill=r.randint(90, 220))
    pintar(restar(pin, nube_m), nube)
    # bloque 3D con degradado (más oscuro al fondo)
    bloque_img = degradado((W, H), [bloque, tuple(int(c * 0.55) for c in bloque)]).convert("RGBA")
    pintar(ext, bloque_img)
    pintar(linea, contorno)
    relleno_img = degradado((W, H), relleno).convert("RGBA")
    pintar(fill, relleno_img)
    # "fade" de burbujas claras dentro de las letras
    burbujas = Image.new("L", (W, H), 0)
    db = ImageDraw.Draw(burbujas)
    for _ in range(40):
        x, y = r.uniform(bb[0], bb[2]), r.uniform(bb[1], bb[3])
        rr = r.uniform(3, tam * 0.07)
        db.ellipse([x - rr, y - rr, x + rr, y + rr], fill=150)
    pintar(ImageChops.multiply(burbujas, fill), (255, 255, 255), 110)
    # brillo arriba-izquierda y sombra interior abajo-derecha
    brillo = restar(fill, desplazar(fill, grueso, grueso))
    sombra = restar(fill, desplazar(fill, -grueso, -grueso))
    pintar(sombra, tuple(int(c * 0.6) for c in relleno[-1]), 170)
    pintar(brillo.filter(ImageFilter.GaussianBlur(0.8)), (255, 255, 255), 215)
    # escurridos
    d = ImageDraw.Draw(img)
    cols = [int(r.uniform(bb[0] + 20, bb[2] - 20)) for _ in range(14)]
    for x, y in borde_inferior(fill, cols):
        largo = r.uniform(18, 80)
        ancho = r.uniform(5, 9)
        c = relleno[-1]
        d.line([(x, y - 4), (x, y + largo)], fill=contorno + (255,), width=int(ancho + 5))
        d.ellipse([x - ancho / 2 - 2.5, y + largo - ancho / 2 - 2.5, x + ancho / 2 + 2.5, y + largo + ancho / 2 + 2.5], fill=contorno + (255,))
        d.line([(x, y - 6), (x, y + largo)], fill=c + (255,), width=int(ancho))
        d.ellipse([x - ancho / 2, y + largo - ancho / 2, x + ancho / 2, y + largo + ancho / 2], fill=c + (255,))
    # destellos
    for _ in range(4):
        x = r.choice([bb[0] + r.uniform(0, 80), bb[2] - r.uniform(0, 80)])
        y = r.uniform(bb[1], bb[3])
        estrella(d, x, y, r.uniform(14, 26), (255, 255, 255, 235))
    # grano de aerosol y desgaste
    a = img.getchannel("A")
    grano = ruido((W, H), seed + 7).point(lambda v: 205 + v * 50 // 255)
    desgaste = ImageOps.autocontrast(desenfoque_mosaico(ruido((W, H), seed + 9), 30)).point(lambda v: 185 + v * 70 // 255)
    a = ImageChops.multiply(ImageChops.multiply(a, grano), desgaste).filter(ImageFilter.GaussianBlur(0.7))
    img.putalpha(a)
    guardar(img, nombre)


def tag(nombre, texto, color, seed, con_corona=False):
    W, H = 512, 256
    r = random.Random(seed)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    capa = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(capa)
    tam = 120
    f = fuente("Inkfree.ttf", tam)
    while f.getlength(texto) > W * 0.82:
        tam -= 6
        f = fuente("Inkfree.ttf", tam)
    x = (W - f.getlength(texto)) / 2
    y = H * 0.18
    d.text((x, y), texto, font=f, fill=color + (255,), stroke_width=4, stroke_fill=color + (255,))
    bb = capa.getbbox() or (0, 0, W, H)
    # subrayado en curva y escurridos
    pts = [(bb[0] + 10 + k * (bb[2] - bb[0] - 20) / 20, bb[3] + 8 + math.sin(k / 3.0) * 6) for k in range(21)]
    d.line(pts, fill=color + (255,), width=5)
    for _ in range(5):
        xx = r.uniform(bb[0] + 10, bb[2] - 10)
        yy = bb[3] - r.uniform(4, 30)
        largo = r.uniform(10, 45)
        d.line([(xx, yy), (xx, yy + largo)], fill=color + (255,), width=3)
    if con_corona:
        cx, cy = bb[0] + 30, bb[1] - 6
        d.line([(cx - 22, cy), (cx - 26, cy - 26), (cx - 10, cy - 12), (cx, cy - 32), (cx + 10, cy - 12), (cx + 26, cy - 26), (cx + 22, cy), (cx - 22, cy)], fill=color + (255,), width=4)
    capa = capa.transform((W, H), Image.AFFINE, (1, 0.22, -H * 0.11, 0, 1, 0), resample=Image.BICUBIC)
    img.alpha_composite(capa)
    a = img.getchannel("A")
    a = ImageChops.multiply(a, ruido((W, H), seed).point(lambda v: 190 + v * 65 // 255)).filter(ImageFilter.GaussianBlur(0.6))
    img.putalpha(a)
    guardar(img, nombre)


# ---------------------------------------------------------------------------------------------
# Letreros pintados a mano (rótulos de negocio)
# ---------------------------------------------------------------------------------------------
def letrero(nombre, texto, sub, fondo, letra, sombra, borde, tam=(1024, 256), icono=None, fuente_tit="impact.ttf"):
    W, H = tam
    img = degradado((W, H), [fondo, tuple(int(c * 0.86) for c in fondo)])
    d = ImageDraw.Draw(img)
    d.rectangle([6, 6, W - 7, H - 7], outline=borde, width=10)
    izq = 30
    if icono == "cruz":
        cx, cy, s = 120, H / 2, 70
        d.rectangle([cx - s * 0.32, cy - s, cx + s * 0.32, cy + s], fill=letra)
        d.rectangle([cx - s, cy - s * 0.32, cx + s, cy + s * 0.32], fill=letra)
        izq = 220
    area = W - izq - 40
    tam_t = int(H * (0.5 if sub else 0.66))
    f = fuente(fuente_tit, tam_t)
    while f.getlength(texto) > area:
        tam_t -= 4
        f = fuente(fuente_tit, tam_t)
    x = izq + (area - f.getlength(texto)) / 2
    y = H * (0.1 if sub else 0.14)
    d.text((x + 6, y + 6), texto, font=f, fill=sombra)
    d.text((x, y), texto, font=f, fill=letra, stroke_width=3, stroke_fill=sombra)
    if sub:
        fs = fuente("arialbd.ttf", int(H * 0.15))
        while fs.getlength(sub) > area:
            fs = fuente("arialbd.ttf", fs.size - 2)
        xs = izq + (area - fs.getlength(sub)) / 2
        d.text((xs, H * 0.7), sub, font=fs, fill=letra)
    # desgaste: grano y manchas claras
    g = ImageOps.autocontrast(desenfoque_mosaico(ruido((W, H), hash(nombre) & 0xffff), 12))
    img = Image.blend(img, ImageChops.multiply(img, colorear(g, (170, 165, 160), (255, 255, 255))), 0.5)
    guardar(img, "letrero_" + nombre)


def placa_calle(nombre, texto):
    W, H = 512, 128
    img = Image.new("RGB", (W, H), (24, 70, 150))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([4, 4, W - 5, H - 5], radius=14, outline=(240, 240, 240), width=6)
    f = fuente("bahnschrift.ttf", 70)
    while f.getlength(texto) > W - 50:
        f = fuente("bahnschrift.ttf", f.size - 3)
    d.text(((W - f.getlength(texto)) / 2, (H - f.size) / 2 - 6), texto, font=f, fill=(245, 245, 245))
    guardar(img, "placa_" + nombre)


# ---------------------------------------------------------------------------------------------
# Objetos: celular, foto, póster, sarape, cielo
# ---------------------------------------------------------------------------------------------
def celular_pantalla():
    W, H = 512, 1024
    img = degradado((W, H), [(38, 22, 74), (120, 48, 110), (236, 118, 74), (250, 180, 90)])
    d = ImageDraw.Draw(img)
    r = random.Random(151)
    # silueta de ciudad del fondo de pantalla
    x = 0
    while x < W:
        ancho = r.randint(30, 70)
        alto = r.randint(80, 240)
        d.rectangle([x, H - alto, x + ancho, H], fill=(30, 16, 40))
        for wy in range(H - alto + 14, H - 10, 26):
            for wx in range(x + 8, x + ancho - 8, 16):
                if r.random() < 0.35:
                    d.rectangle([wx, wy, wx + 6, wy + 9], fill=(255, 200, 110))
        x += ancho + r.randint(2, 8)
    # barra de estado
    fs = fuente("segoeuib.ttf", 26)
    d.text((28, 18), "19:47", font=fs, fill=(255, 255, 255))
    d.rounded_rectangle([W - 120, 22, W - 64, 46], radius=6, outline=(255, 255, 255), width=3)
    d.rectangle([W - 64, 29, W - 58, 39], fill=(255, 255, 255))
    d.rectangle([W - 116, 26, W - 110, 42], fill=(255, 60, 60))
    d.text((W - 210, 18), "12 %", font=fs, fill=(255, 110, 110))
    # hora grande
    fh = fuente("segoeuisl.ttf", 150)
    hora = "19:47"
    d.text(((W - fh.getlength(hora)) / 2, 110), hora, font=fh, fill=(255, 255, 255))
    ff = fuente("segoeui.ttf", 34)
    fecha = "viernes, atardecer"
    d.text(((W - ff.getlength(fecha)) / 2, 300), fecha, font=ff, fill=(255, 235, 220))
    # notificaciones
    tarjetas = [("Novia", "Mensaje no entregado (3)", (255, 90, 120)),
                ("Batería baja", "Queda 12 % de carga", (255, 70, 70)),
                ("Orlando", "¿Vas a ir al Punto o qué?", (90, 200, 120))]
    y = 400
    ft = fuente("segoeuib.ttf", 30)
    fm = fuente("segoeui.ttf", 26)
    for titulo, msg, c in tarjetas:
        capa = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        dc = ImageDraw.Draw(capa)
        dc.rounded_rectangle([24, y, W - 24, y + 118], radius=26, fill=(255, 255, 255, 200))
        img.paste(capa, (0, 0), capa)
        d.ellipse([46, y + 30, 104, y + 88], fill=c)
        d.text((122, y + 22), titulo, font=ft, fill=(30, 20, 40))
        d.text((122, y + 64), msg, font=fm, fill=(60, 50, 70))
        y += 136
    # globo de "3"
    d.ellipse([86, 400 + 18, 116, 400 + 48], fill=(230, 30, 50))
    d.text((94, 400 + 16), "3", font=fuente("segoeuib.ttf", 24), fill=(255, 255, 255))
    d.rounded_rectangle([W / 2 - 70, H - 34, W / 2 + 70, H - 26], radius=4, fill=(255, 255, 255))
    guardar(img, "celular_pantalla")


def foto_spot():
    W, H = 512, 420
    img = Image.new("RGB", (W, H), (244, 240, 230))     # marco de foto instantánea
    foto = degradado((460, 330), [(70, 40, 110), (210, 90, 110), (250, 160, 80), (255, 210, 120)])
    d = ImageDraw.Draw(foto)
    d.ellipse([180, 170, 280, 270], fill=(255, 236, 170))
    r = random.Random(161)
    x = 0
    while x < 460:  # ciudad
        ancho = r.randint(14, 40)
        alto = r.randint(20, 90)
        d.rectangle([x, 300 - alto, x + ancho, 330], fill=(64, 36, 70))
        x += ancho
    for k in range(6):  # arcos del acueducto
        ax = 20 + k * 70
        d.rectangle([ax, 250, ax + 12, 310], fill=(90, 50, 80))
    d.rectangle([0, 245, 460, 255], fill=(90, 50, 80))
    d.rectangle([0, 300, 460, 306], fill=(40, 24, 40))  # barandal del mirador
    # cuatro amigos de espaldas (siluetas con el color de su ropa)
    for k, c in enumerate([(40, 52, 100), (120, 70, 170), (30, 150, 150), (50, 130, 70)]):
        cx = 110 + k * 82
        d.rounded_rectangle([cx - 30, 240, cx + 30, 330], radius=18, fill=c)
        d.ellipse([cx - 22, 196, cx + 22, 244], fill=(40, 26, 30))
    d.line([(140, 262), (192, 262)], fill=(40, 52, 100), width=14)   # abrazados
    d.line([(222, 262), (274, 262)], fill=(120, 70, 170), width=14)
    img.paste(foto, (26, 22))
    d2 = ImageDraw.Draw(img)
    f = fuente("Inkfree.ttf", 40)
    d2.text((60, 360), "el Spot, con ustedes", font=f, fill=(40, 40, 70))
    hx, hy = 440, 382
    d2.ellipse([hx - 16, hy - 12, hx, hy + 4], fill=(220, 40, 70))
    d2.ellipse([hx - 2, hy - 12, hx + 14, hy + 4], fill=(220, 40, 70))
    d2.polygon([(hx - 16, hy - 2), (hx + 14, hy - 2), (hx - 1, hy + 18)], fill=(220, 40, 70))
    guardar(img, "foto_spot")


def poster():
    W, H = 384, 512
    img = degradado((W, H), [(20, 16, 40), (70, 20, 80)])
    d = ImageDraw.Draw(img)
    for yy in range(0, H, 16):   # semitono
        for xx in range(0, W, 16):
            rr = 1 + 5 * (yy / H)
            d.ellipse([xx - rr, yy - rr, xx + rr, yy + rr], fill=(250, 90, 140))
    d.ellipse([92, 120, 292, 320], fill=(255, 196, 60))
    f = fuente("impact.ttf", 92)
    d.text(((W - f.getlength("BEATS")) / 2, 18), "BEATS", font=f, fill=(255, 255, 255), stroke_width=4, stroke_fill=(20, 16, 40))
    f2 = fuente("impact.ttf", 58)
    d.text(((W - f2.getlength("DE LA NOCHE")) / 2, 340), "DE LA NOCHE", font=f2, fill=(80, 230, 255), stroke_width=3, stroke_fill=(20, 16, 40))
    f3 = fuente("arialbd.ttf", 24)
    d.text(((W - f3.getlength("RAP · QRO · VIERNES")) / 2, 430), "RAP · QRO · VIERNES", font=f3, fill=(255, 255, 255))
    guardar(img, "poster")


def sarape():
    W, H = 512, 256
    img = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(img)
    franjas = [(200, 30, 60), (240, 120, 30), (250, 200, 40), (40, 150, 90), (30, 90, 170), (230, 70, 150),
               (250, 250, 240), (20, 20, 30)]
    r = random.Random(171)
    y = 0
    while y < H:
        alto = r.choice([4, 6, 10, 18, 26])
        d.rectangle([0, y, W, y + alto], fill=r.choice(franjas))
        y += alto
    g = fbm((W, H), 172, [(1, 1.0)])
    img = Image.blend(img, ImageChops.multiply(img, colorear(g, (170, 170, 170), (255, 255, 255))), 0.6)
    guardar(img, "sarape")


def cielo_atardecer():
    W, H = 256, 256
    img = degradado((W, H), [(60, 40, 110), (200, 90, 110), (250, 150, 80)])
    d = ImageDraw.Draw(img)
    r = random.Random(181)
    x = 0
    while x < W:
        ancho = r.randint(10, 30)
        alto = r.randint(20, 80)
        d.rectangle([x, H - alto, x + ancho, H], fill=(50, 30, 60))
        x += ancho
    guardar(img, "cielo_atardecer")


def obra():
    W, H = 512, 256
    img = Image.new("RGB", (W, H), (240, 120, 20))
    d = ImageDraw.Draw(img)
    d.rectangle([10, 10, W - 11, H - 11], outline=(20, 20, 20), width=10)
    f = fuente("impact.ttf", 96)
    d.text(((W - f.getlength("PELIGRO")) / 2, 24), "PELIGRO", font=f, fill=(20, 20, 20))
    f2 = fuente("arialbd.ttf", 40)
    d.text(((W - f2.getlength("CALLE CERRADA POR OBRA")) / 2, 160), "CALLE CERRADA POR OBRA", font=f2, fill=(20, 20, 20))
    guardar(img, "letrero_obra")


def main():
    print("Generando texturas en " + OUT)
    asfalto(); banqueta(); estuco(); block(); ladrillo(); lamina(); cantera(); pasto(); tierra()
    madera_piso(); triplay(); agua(); malla()
    for k, t in enumerate(("luz", "tv", "oscura")):
        ventana(t, 190 + k)
    fachada_fondo(); tienda_interior()

    grafiti("grafiti_no_es_salida", ["NO ES UNA", "SALIDA"],
            [hexc("#ffe14d"), hexc("#ff8a1f"), hexc("#ff4f1f")], hexc("#1a0f2e"), hexc("#7a1f63"), hexc("#3fd0ff"), 201)
    grafiti("grafiti_tu_vida", ["TU VIDA", "VALE MÁS"],
            [hexc("#ff9ad0"), hexc("#ff3d8b"), hexc("#b5106a")], hexc("#120a1e"), hexc("#2a1e5c"), hexc("#ffe14d"), 202)
    grafiti("grafiti_necesitas", ["¿DE VERDAD", "LO NECESITAS?"],
            [hexc("#b8fbff"), hexc("#3fd6ff"), hexc("#2b5cff")], hexc("#0b0b1a"), hexc("#3b145a"), hexc("#ff7ac8"), 203)
    grafiti("grafiti_pide_ayuda", ["PIDE AYUDA", "NO ESTÁS SOLO"],
            [hexc("#e6ff7a"), hexc("#6bef5f"), hexc("#14a67e")], hexc("#0d1b1a"), hexc("#12406b"), hexc("#fff1a6"), 204)
    grafiti("grafiti_los_tuyos", ["LA SALIDA ES", "CON LOS TUYOS"],
            [hexc("#fff27a"), hexc("#ffb02e"), hexc("#ff6a1f")], hexc("#2b0f0f"), hexc("#a3261e"), hexc("#8ae1ff"), 205)
    grafiti("grafiti_dosis", ["CADA DOSIS", "TE ALEJA"],
            [hexc("#ff8a8a"), hexc("#ff2e2e"), hexc("#8c0a22")], hexc("#0a0a0a"), hexc("#3a3a3a"), hexc("#c9c9c9"), 206)
    grafiti("grafiti_el_punto", ["EL PUNTO"],
            [hexc("#ffffff"), hexc("#d0d0d0"), hexc("#9a9a9a")], hexc("#0a0a0a"), hexc("#5a1010"), hexc("#d02a2a"), 207)

    tag("tag_krono", "Krono21", (20, 20, 24), 301, True)
    tag("tag_zeta", "ZETA QRO", (235, 235, 235), 302)
    tag("tag_brk", "BRK crew", (200, 30, 40), 303, True)
    tag("tag_vato", "el Wero", (30, 70, 200), 304)

    letrero("abarrotes", "ABARROTES LUPITA", "Refrescos · Botanas · Recargas", hexc("#f2c230"), hexc("#c0281e"), hexc("#3a1208"), hexc("#c0281e"))
    letrero("tortilleria", "TORTILLERÍA LA GÜERA", "Tortillas de maíz · Masa · Totopos", hexc("#2f80c8"), hexc("#ffffff"), hexc("#0d2a4a"), hexc("#ffd23f"))
    letrero("farmacia", "FARMACIA SAN JUDAS", "Abierto las 24 horas", hexc("#f4f4f0"), hexc("#14964a"), hexc("#0a3a1e"), hexc("#14964a"), icono="cruz")
    letrero("taller", "TALLER MECÁNICO EL CHATO", "Afinación · Frenos · Suspensión", hexc("#1d1d22"), hexc("#ffd21f"), hexc("#000000"), hexc("#ffd21f"))
    letrero("lavanderia", "LAVANDERÍA BURBUJAS", "Lavado por kilo · Planchado", hexc("#7fd3f0"), hexc("#14407a"), hexc("#ffffff"), hexc("#14407a"))
    letrero("papeleria", "PAPELERÍA Y CIBER EL BÚHO", "Copias · Impresiones · Internet", hexc("#ff8a2a"), hexc("#ffffff"), hexc("#5a2000"), hexc("#ffffff"))
    letrero("tacos", "TACOS DON BETO", "Pastor · Suadero · Tripa", hexc("#c8221a"), hexc("#ffe14d"), hexc("#3a0808"), hexc("#ffe14d"))
    letrero("cerrajeria", "CERRAJERÍA 24 HRS", "Llaves · Chapas · Aperturas", hexc("#ffe14d"), hexc("#111111"), hexc("#7a6a10"), hexc("#111111"))
    letrero("serenta", "SE RENTA", "Informes aquí", hexc("#ffffff"), hexc("#d01e1e"), hexc("#ffffff"), hexc("#d01e1e"), tam=(512, 256))
    letrero("parque", "PARQUE DEL SOL", "Cuidemos nuestras áreas verdes", hexc("#2f6b3a"), hexc("#ffffff"), hexc("#0f2a14"), hexc("#d9c27a"))
    letrero("bodega", "BODEGA 7", "Prohibido estacionarse", hexc("#d8d8d0"), hexc("#222222"), hexc("#888880"), hexc("#222222"), tam=(512, 256))
    obra()
    placa_calle("mezquite", "CALLE MEZQUITE")
    placa_calle("acueducto", "AV. DEL ACUEDUCTO")
    placa_calle("luna", "CALLEJÓN DE LA LUNA")

    celular_pantalla(); foto_spot(); poster(); sarape(); cielo_atardecer()
    print("Listo.")


if __name__ == "__main__":
    main()
