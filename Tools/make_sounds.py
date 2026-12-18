"""Synthesizes the farm's original UI and gameplay sounds (stdlib only).

Run:  python Tools/make_sounds.py
Writes 44.1 kHz mono WAVs plus matching .sound events to Assets/farm/sounds.
"""
import json, math, os, random, struct, wave

RATE = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "farm", "sounds")
random.seed(7)


def env(t, a, d, total):
    """Attack/decay envelope with exponential tail."""
    if t < a:
        return t / a
    return math.exp(-(t - a) / max(d, 1e-4)) * (1 if t < total else 0)


def tone(freq, t, kind="sine"):
    p = 2 * math.pi * freq * t
    if kind == "sine":
        return math.sin(p)
    if kind == "tri":
        return 2 / math.pi * math.asin(math.sin(p))
    if kind == "square":
        return 1 if math.sin(p) >= 0 else -1
    if kind == "saw":
        return 2 * ((freq * t) % 1) - 1
    return 0


def render(length, fn):
    n = int(RATE * length)
    return [fn(i / RATE) for i in range(n)]


def mix(*tracks):
    n = max(len(t) for t in tracks)
    return [sum(t[i] for t in tracks if i < len(t)) for i in range(n)]


def delay(track, seconds):
    return [0.0] * int(RATE * seconds) + track


def lowpass(track, cutoff):
    rc = 1 / (2 * math.pi * cutoff)
    a = (1 / RATE) / (rc + 1 / RATE)
    out, y = [], 0.0
    for x in track:
        y += a * (x - y)
        out.append(y)
    return out


def noise(length, a, d):
    return render(length, lambda t: (random.random() * 2 - 1) * env(t, a, d, length))


def normalize(track, peak=0.9):
    m = max(1e-6, max(abs(x) for x in track))
    fade = int(RATE * 0.004)
    out = [x / m * peak for x in track]
    for i in range(min(fade, len(out))):
        out[-1 - i] *= i / fade
    return out


def save(name, track, volume, ui=True):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, x)) * 32767)) for x in normalize(track)))
    event = {
        "UI": ui,
        "Volume": str(volume),
        "Pitch": "1",
        "Decibels": 70,
        "SelectionMode": "Random",
        "Sounds": [f"farm/sounds/{name}.vsnd"],
        "Occlusion": not ui,
        "AirAbsorption": not ui,
        "Transmission": False,
        "OcclusionRadius": 64,
        "DistanceAttenuation": not ui,
        "Distance": 4000,
        "__references": [],
        "__version": 1,
    }
    with open(os.path.join(OUT, name + ".sound"), "w") as f:
        json.dump(event, f, indent=2)


def blip(freq, length, kind="sine", a=0.002, d=0.04, glide=0.0):
    return render(length, lambda t: tone(freq * (1 + glide * t / length), t, kind) * env(t, a, d, length))


# --- UI -------------------------------------------------------------------
save("ui_hover", mix(blip(2600, 0.05, "sine", d=0.012), [x * 0.15 for x in lowpass(noise(0.03, 0.001, 0.006), 6000)]), 0.18)
save("ui_click", mix(blip(1250, 0.09, "tri", d=0.025), delay(blip(1880, 0.08, "sine", d=0.03), 0.028),
                     [x * 0.35 for x in lowpass(noise(0.02, 0.0005, 0.004), 4000)]), 0.32)
save("ui_back", mix(blip(1400, 0.09, "tri", d=0.03), delay(blip(940, 0.11, "tri", d=0.04), 0.045)), 0.3)
save("ui_confirm", mix(blip(110, 0.4, "sine", d=0.12), lowpass(noise(0.12, 0.001, 0.025), 1800),
                       delay([x * 0.5 for x in blip(660, 0.08, "square", d=0.015)], 0.05)), 0.45)
save("ui_error", mix(blip(180, 0.22, "square", d=0.08), delay(blip(150, 0.22, "square", d=0.08), 0.09)), 0.22)
save("ui_open", mix(blip(70, 0.6, "saw", a=0.05, d=0.25), [x * 0.3 for x in lowpass(noise(0.5, 0.15, 0.15), 900)]), 0.3)

# --- Gameplay ---------------------------------------------------------------
save("hit_tick", mix(blip(3200, 0.05, "sine", d=0.01), blip(1600, 0.05, "tri", d=0.012)), 0.35)
save("kill_confirm", mix(blip(900, 0.08, "tri", d=0.02), blip(180, 0.12, "sine", d=0.04)), 0.4)
save("pickup", mix(lowpass(noise(0.1, 0.001, 0.02), 2500), blip(240, 0.14, "tri", d=0.05),
                   delay(blip(360, 0.1, "tri", d=0.03), 0.04)), 0.4)
knock = lambda f: mix(lowpass(noise(0.18, 0.001, 0.03), 900), [x * 0.8 for x in blip(f, 0.18, "sine", d=0.05)])
save("build_knock", mix(knock(140), delay(knock(165), 0.11)), 0.6, ui=False)
save("hurt", mix(lowpass(noise(0.25, 0.002, 0.07), 700), blip(90, 0.25, "sine", d=0.09)), 0.5)
save("low_health", mix(blip(62, 0.35, "sine", d=0.08), delay(blip(58, 0.35, "sine", d=0.1), 0.18)), 0.5)

# Night falls: low drone + dissonant horn swell.
night = render(2.6, lambda t: (0.6 * tone(55, t, "saw") + 0.4 * tone(82.4, t, "saw") + 0.35 * tone(87.3, t, "saw"))
               * min(1, t / 0.9) * math.exp(-max(0, t - 1.4) * 2.2))
save("night_falls", mix(lowpass(night, 600), [x * 0.3 for x in lowpass(noise(2.6, 0.8, 0.8), 300)]), 0.55)

# Dawn: distant low horn, minor and tired.
dawn = lowpass(mix(blip(98, 2.2, "saw", a=0.4, d=0.9), blip(116.5, 2.2, "saw", a=0.5, d=0.9)), 700)
save("dawn", mix(dawn, [x * 0.2 for x in lowpass(noise(2.2, 0.6, 0.7), 400)]), 0.4)

# Siren for warnings / events.
save("warning", render(1.4, lambda t: tone(620 + 260 * math.sin(2 * math.pi * 2.2 * t), t, "tri")
                       * min(1, t / 0.05) * math.exp(-max(0, t - 1.0) * 8)), 0.3)

# Victory / defeat stings: sombre, not triumphant.
win = lowpass(mix(*[delay(blip(f, 2.4, "saw", a=0.15, d=0.9), i * 0.35) for i, f in enumerate([147, 175, 220])]), 900)
save("victory", win, 0.45)
lose = mix(*[delay(blip(f, 1.3, "saw", a=0.02, d=0.5), i * 0.22) for i, f in enumerate([392, 349, 311, 233])])
save("defeat", lowpass(lose, 1400), 0.45)

print("wrote sounds to", os.path.abspath(OUT))
