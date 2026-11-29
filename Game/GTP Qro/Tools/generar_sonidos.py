"""
Genera los efectos de sonido PROVISIONALES de GTP QroCITY stories (sin música), sintetizados con Python puro.

Uso (desde "Game/GTP Qro"):
    python Tools/generar_sonidos.py

Escribe WAV (22 050 Hz, mono, 16 bits) en Assets/Resources/SFX_Provisionales/. El juego (GameAudio) usa estos
solo mientras no haya un archivo del equipo con la misma clave en Assets/Resources/Sonidos/: para reemplazar un
sonido basta con poner ahí, por ejemplo, "paso_concreto_1.wav" (o .ogg/.mp3). Las variantes se numeran _1, _2...
Todo es determinista (semillas fijas).
"""
import math
import os
import random
import struct
import wave

SR = 22050
AQUI = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(AQUI, "..", "Assets", "Resources", "SFX_Provisionales"))


# ---------------------------------------------------------------------------------------------
# Utilidades de síntesis
# ---------------------------------------------------------------------------------------------
def n_samples(seconds):
    return max(1, int(seconds * SR))


def silence(seconds):
    return [0.0] * n_samples(seconds)


def noise(seconds, rnd):
    return [rnd.uniform(-1.0, 1.0) for _ in range(n_samples(seconds))]


def lowpass(x, cutoff):
    a = 1.0 - math.exp(-2.0 * math.pi * cutoff / SR)
    y, s = [], 0.0
    for v in x:
        s += a * (v - s)
        y.append(s)
    return y


def highpass(x, cutoff):
    low = lowpass(x, cutoff)
    return [v - l for v, l in zip(x, low)]


def bandpass(x, lo, hi):
    return lowpass(highpass(x, lo), hi)


def env_exp(x, attack, decay):
    """Ataque lineal y caída exponencial (decay = constante de tiempo en s)."""
    na = n_samples(attack)
    return [v * (min(1.0, i / na) if na > 0 else 1.0) * math.exp(-max(0, i - na) / (decay * SR)) for i, v in enumerate(x)]


def env_ad(x, attack, release):
    n = len(x)
    na, nr = n_samples(attack), n_samples(release)
    out = []
    for i, v in enumerate(x):
        g = 1.0
        if i < na:
            g = i / na
        if i > n - nr:
            g *= max(0.0, (n - i) / nr)
        out.append(v * g)
    return out


def tone(seconds, freq, kind="sine", freq_end=None, phase=0.0):
    n = n_samples(seconds)
    out, ph = [], phase
    for i in range(n):
        f = freq if freq_end is None else freq + (freq_end - freq) * i / n
        ph += 2.0 * math.pi * f / SR
        if kind == "sine":
            v = math.sin(ph)
        elif kind == "square":
            v = 1.0 if math.sin(ph) >= 0 else -1.0
        elif kind == "saw":
            v = ((ph / (2 * math.pi)) % 1.0) * 2.0 - 1.0
        else:  # triangle
            t = (ph / (2 * math.pi)) % 1.0
            v = 4.0 * abs(t - 0.5) - 1.0
        out.append(v)
    return out


def damped(seconds, freqs, decay, rnd=None):
    """Suma de senos amortiguados (metal, madera)."""
    n = n_samples(seconds)
    out = [0.0] * n
    for k, f in enumerate(freqs):
        ph = rnd.uniform(0, math.tau) if rnd else 0.0
        d = decay * (1.0 - 0.12 * k)
        amp = 1.0 / (1 + k * 0.5)
        for i in range(n):
            out[i] += amp * math.sin(ph + 2 * math.pi * f * i / SR) * math.exp(-i / (max(0.01, d) * SR))
    return out


def mix(*tracks, offsets=None):
    offsets = offsets or [0.0] * len(tracks)
    length = max(n_samples(o) + len(t) for t, o in zip(tracks, offsets))
    out = [0.0] * length
    for t, o in zip(tracks, offsets):
        s = n_samples(o) if o > 0 else 0
        for i, v in enumerate(t):
            out[s + i] += v
    return out


def gain(x, g):
    return [v * g for v in x]


def concat(*parts):
    out = []
    for p in parts:
        out.extend(p)
    return out


def fade(x, fin=0.005, fout=0.02):
    return env_ad(x, fin, fout)


def save(name, x, peak=0.8):
    os.makedirs(OUT, exist_ok=True)
    m = max(1e-9, max(abs(v) for v in x))
    x = [v / m * peak for v in x]
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, v)) * 32767)) for v in x))
    print("  %s.wav  %.2f s" % (name, len(x) / SR))


# ---------------------------------------------------------------------------------------------
# Sonidos
# ---------------------------------------------------------------------------------------------
def pasos():
    for k in range(4):
        r = random.Random(100 + k)
        # Concreto: golpe seco de suela + "cuerpo" grave
        golpe = env_exp(lowpass(noise(0.12, r), r.uniform(900, 1500)), 0.002, r.uniform(0.018, 0.03))
        cuerpo = env_exp(tone(0.12, r.uniform(85, 120)), 0.002, 0.03)
        roce = env_exp(highpass(noise(0.12, r), 2500), 0.004, 0.012)
        save("paso_concreto_%d" % (k + 1), fade(mix(golpe, gain(cuerpo, 0.5), gain(roce, 0.25), offsets=[0, 0, 0.012])), 0.7)

        # Pasto: crujido de hierba (ráfagas cortas de ruido agudo)
        partes = []
        for j in range(3):
            partes.append(env_exp(bandpass(noise(0.08, r), 1500, 6500), 0.004, r.uniform(0.015, 0.03)))
        save("paso_pasto_%d" % (k + 1), fade(mix(*partes, offsets=[0, r.uniform(0.02, 0.04), r.uniform(0.05, 0.08)])), 0.55)

        # Madera: golpe con resonancia hueca
        madera = damped(0.16, [r.uniform(170, 230), r.uniform(380, 460), r.uniform(800, 950)], 0.035, r)
        tac = env_exp(lowpass(noise(0.16, r), 2500), 0.001, 0.012)
        save("paso_madera_%d" % (k + 1), fade(mix(gain(madera, 0.7), tac)), 0.7)


def acciones():
    r = random.Random(7)
    save("brinco", fade(env_ad(lowpass(noise(0.2, r), 900), 0.06, 0.12)), 0.45)
    save("aterrizaje", fade(mix(env_exp(lowpass(noise(0.2, r), 700), 0.002, 0.04), gain(env_exp(tone(0.2, 70), 0.002, 0.06), 0.8))), 0.75)
    save("interactuar", fade(concat(env_ad(tone(0.05, 880), 0.004, 0.02), env_ad(tone(0.07, 1320), 0.004, 0.05))), 0.45)
    save("dialogo", fade(mix(env_exp(tone(0.04, 1800), 0.001, 0.01), gain(env_exp(highpass(noise(0.04, r), 3000), 0.0005, 0.003), 0.4))), 0.35)
    save("ui_click", fade(mix(env_exp(tone(0.05, 1200, "triangle"), 0.001, 0.012), gain(env_exp(highpass(noise(0.05, r), 2000), 0.0005, 0.004), 0.5))), 0.5)

    # Contenedor: tapa metálica que golpea
    def metal(seed, freqs, dur):
        rr = random.Random(seed)
        hit = env_exp(lowpass(noise(dur, rr), 3000), 0.001, 0.02)
        ring = damped(dur, freqs, 0.18, rr)
        thud = env_exp(tone(dur, 75), 0.002, 0.06)
        return fade(mix(hit, gain(ring, 0.55), gain(thud, 0.6)), 0.002, 0.08)
    save("contenedor_entrar", metal(11, [312, 527, 811, 1187, 1630], 0.6), 0.75)
    salir = mix(metal(12, [295, 498, 760, 1140], 0.5), gain(env_ad(lowpass(tone(0.25, 160, "saw", 120), 900), 0.03, 0.08), 0.35), offsets=[0.12, 0])
    save("contenedor_salir", salir, 0.7)

    # Batería: campanita ascendente
    notas = [660, 880, 1320]
    partes = [env_exp(mix(tone(0.3, f), gain(tone(0.3, f * 2), 0.25)), 0.003, 0.09) for f in notas]
    save("bateria", fade(mix(*partes, offsets=[0, 0.06, 0.12])), 0.6)

    # Grafiti: agitar la lata (clac clac) y rocío
    clacs = [mix(env_exp(highpass(noise(0.05, r), 2000), 0.0005, 0.006), gain(damped(0.05, [3100, 4700], 0.01, r), 0.6)) for _ in range(3)]
    sh = env_ad(bandpass(noise(0.45, r), 2500, 9000), 0.03, 0.15)
    save("grafiti", fade(mix(*clacs, sh, offsets=[0, 0.09, 0.18, 0.3])), 0.6)

    # Punto de control y sigilo perfecto
    save("checkpoint", fade(mix(env_exp(tone(0.5, 1046), 0.003, 0.15), env_exp(tone(0.5, 1568), 0.003, 0.18), offsets=[0, 0.1])), 0.5)
    arp = [env_exp(mix(tone(0.35, f, "triangle"), gain(tone(0.35, f * 2), 0.2)), 0.003, 0.1) for f in (523, 659, 784, 1046)]
    save("sigilo_perfecto", fade(mix(*arp, offsets=[0, 0.08, 0.16, 0.24])), 0.55)
    fan = [env_exp(mix(tone(0.4, f, "square"), tone(0.4, f, "triangle")), 0.004, 0.12) for f in (392, 523, 784)]
    save("nivel_completado", fade(lowpass(mix(*fan, offsets=[0, 0.12, 0.24]), 3500)), 0.45)
    over = [env_exp(lowpass(tone(0.45, f, "square"), 2000), 0.004, 0.2) for f in (392, 311, 233)]
    save("game_over", fade(mix(*over, offsets=[0, 0.25, 0.5])), 0.5)

    # Atrapado: golpe + zumbido que cae
    golpe = env_exp(lowpass(noise(0.5, r), 1800), 0.001, 0.05)
    buzz = env_ad(lowpass(tone(0.5, 220, "saw", 95), 1600), 0.01, 0.2)
    save("atrapado", fade(mix(golpe, gain(buzz, 0.6))), 0.8)


def policia():
    r = random.Random(21)
    # Silbato (¡eh!): tono agudo con vibrato rápido, dos toques
    def silbato(dur):
        n = n_samples(dur)
        out, ph = [], 0.0
        for i in range(n):
            f = 2650 + 120 * math.sin(2 * math.pi * 32 * i / SR)
            ph += 2 * math.pi * f / SR
            out.append(math.sin(ph))
        return env_ad(mix(out, gain(bandpass(noise(dur, r), 2000, 4000), 0.3)), 0.01, 0.04)
    save("policia_alerta", fade(concat(silbato(0.12), silence(0.05), silbato(0.3))), 0.55)

    # Radio: chasquido de squelch, pitido y estática
    sq = env_exp(bandpass(noise(0.12, r), 800, 3500), 0.001, 0.05)
    beep = env_ad(tone(0.08, 1000), 0.003, 0.01)
    estatica = env_ad(bandpass(noise(0.35, r), 600, 3000), 0.02, 0.1)
    save("policia_radio", fade(mix(sq, gain(beep, 0.6), gain(estatica, 0.45), offsets=[0, 0.12, 0.22])), 0.5)

    # Persecución: golpe tenso
    stab = env_exp(lowpass(mix(tone(0.6, 110, "saw"), tone(0.6, 116, "saw")), 1200), 0.005, 0.25)
    sube = env_ad(highpass(noise(0.4, r), 1500), 0.3, 0.05)
    save("persecucion", fade(mix(gain(sube, 0.35), stab, offsets=[0, 0.35])), 0.7)

    # Sirena (ululante) para la redada
    dur = 3.6
    n = n_samples(dur)
    out, ph = [], 0.0
    for i in range(n):
        t = i / SR
        f = 1000 + 380 * math.sin(2 * math.pi * t / 1.2 - math.pi / 2)
        ph += 2 * math.pi * f / SR
        out.append(math.sin(ph) + 0.35 * math.sin(2 * ph) + 0.15 * math.sin(3 * ph))
    save("sirena", fade(lowpass(out, 4000), 0.3, 0.6), 0.6)

    # Helicóptero (bucle de 2 s, 26 aspazos)
    dur = 2.0
    base = lowpass(noise(dur, r), 500)
    n = len(base)
    out = []
    for i in range(n):
        ph = (i / SR) * 13.0
        am = 0.25 + 0.75 * (0.5 + 0.5 * math.cos(2 * math.pi * ph)) ** 4
        out.append(base[i] * am + 0.25 * math.sin(2 * math.pi * 52 * i / SR) * am)
    cross = n_samples(0.08)
    for i in range(cross):  # empalme suave del final con el inicio
        k = i / cross
        out[i] = out[i] * k + out[n - cross + i] * (1 - k)
    save("helicoptero", out[: n - cross], 0.6)


def objetos():
    r = random.Random(31)
    # Ganzúa
    clic = mix(env_exp(highpass(noise(0.06, r), 3000), 0.0005, 0.004), gain(damped(0.06, [4200, 6100], 0.012, r), 0.7))
    save("ganzua_clic", fade(clic), 0.6)
    save("ganzua_fallo", fade(mix(env_exp(lowpass(noise(0.25, r), 900), 0.002, 0.04), gain(env_ad(tone(0.22, 140, "square", 110), 0.005, 0.08), 0.35))), 0.6)
    save("ganzua_exito", fade(mix(clic, gain(damped(0.5, [880, 1320, 1760], 0.15, r), 0.6), offsets=[0, 0.05])), 0.6)

    # Portón metálico que se recorre
    n = n_samples(1.0)
    rech = []
    for i in range(n):
        t = i / SR
        f = 140 - 40 * t + 18 * math.sin(2 * math.pi * 7 * t)
        rech.append(math.sin(2 * math.pi * f * t) * (0.6 + 0.4 * math.sin(2 * math.pi * 23 * t)))
    rech = env_ad(lowpass([v + 0.4 * w for v, w in zip(rech, noise(1.0, r))], 1800), 0.05, 0.2)
    golpe = damped(0.6, [240, 410, 690, 1010], 0.15, r)
    save("porton", fade(mix(rech, gain(golpe, 0.7), offsets=[0, 0.85])), 0.7)

    # Encendedor: raspón de piedra
    save("encendedor", fade(mix(env_exp(highpass(noise(0.12, r), 2500), 0.001, 0.02), gain(env_ad(lowpass(noise(0.12, r), 1200), 0.03, 0.06), 0.3))), 0.5)

    # Celular: vibración y desbloqueo
    def vib(dur):
        return env_ad(lowpass(tone(dur, 165, "square"), 600), 0.01, 0.02)
    save("celular_vibra", fade(concat(vib(0.28), silence(0.12), vib(0.28))), 0.55)
    save("celular_desbloquear", fade(mix(env_exp(highpass(noise(0.05, r), 2500), 0.0005, 0.004),
                                          env_exp(tone(0.25, 1568), 0.003, 0.06), env_exp(tone(0.25, 2093), 0.003, 0.07), offsets=[0, 0.03, 0.09])), 0.45)

    # Tocar la cortina metálica (tres toquidos)
    def toc(seed):
        rr = random.Random(seed)
        return mix(env_exp(lowpass(noise(0.35, rr), 2500), 0.001, 0.015), gain(damped(0.35, [190, 330, 520, 870], 0.09, rr), 0.6))
    save("tocar_puerta", fade(mix(toc(41), toc(42), toc(43), offsets=[0, 0.22, 0.42])), 0.75)
    save("salida_bloqueada", fade(mix(toc(44), gain(toc(45), 0.7), offsets=[0, 0.12])), 0.6)

    # Audífonos: clic de plástico y un destello suave
    destello = [env_exp(tone(0.4, f), 0.01, 0.12) for f in (784, 988, 1175)]
    save("audifonos", fade(mix(env_exp(highpass(noise(0.05, r), 2500), 0.0005, 0.006), gain(mix(*destello, offsets=[0, 0.07, 0.14]), 0.5), offsets=[0, 0.05])), 0.45)


def main():
    print("Generando sonidos provisionales en " + OUT)
    pasos(); acciones(); policia(); objetos()
    print("Listo.")


if __name__ == "__main__":
    main()
