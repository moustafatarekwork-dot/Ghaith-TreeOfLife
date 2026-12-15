"""Procedural music + SFX for Ghaith. Writes WAV, then ffmpeg -> OGG."""
import numpy as np, subprocess, os, sys
from scipy.signal import fftconvolve, butter, sosfilt

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
os.makedirs(OUT + "/Music", exist_ok=True)
os.makedirs(OUT + "/Sfx", exist_ok=True)
rng = np.random.default_rng(7)

NOTE = {'C': 0, 'C#': 1, 'Db': 1, 'D': 2, 'D#': 3, 'Eb': 3, 'E': 4, 'F': 5, 'F#': 6, 'Gb': 6, 'G': 7, 'G#': 8, 'Ab': 8, 'A': 9, 'A#': 10, 'Bb': 10, 'B': 11}
def hz(midi): return 440.0 * 2 ** ((midi - 69) / 12)
def t_(n): return np.arange(n) / SR

def lp(x, cut, order=2):
    return sosfilt(butter(order, min(cut, SR / 2 - 100), 'low', fs=SR, output='sos'), x)
def hp(x, cut, order=2):
    return sosfilt(butter(order, cut, 'high', fs=SR, output='sos'), x)
def bp(x, lo, hi):
    return sosfilt(butter(2, [lo, hi], 'band', fs=SR, output='sos'), x)

def env(n, a=0.01, d=0.1, s=0.7, r=0.2):
    a_, d_, r_ = int(a * SR), int(d * SR), int(r * SR)
    e = np.ones(n) * s
    a_ = min(a_, n); e[:a_] = np.linspace(0, 1, a_)
    d_ = min(d_, n - a_); e[a_:a_ + d_] = np.linspace(1, s, d_)
    r_ = min(r_, n); e[n - r_:] *= np.linspace(1, 0, r_)
    return e

def osc(f, n, kind='sine', vib=0.0, vibf=5.0, ph=0.0):
    t = t_(n)
    fm = f * (1 + vib * np.sin(2 * np.pi * vibf * t))
    p = 2 * np.pi * np.cumsum(fm) / SR + ph
    if kind == 'sine': return np.sin(p)
    if kind == 'tri': return 2 / np.pi * np.arcsin(np.sin(p))
    if kind == 'saw':  # band-limited-ish additive saw
        y = np.zeros(n)
        for k in range(1, int(min(16, 9000 / max(f, 1))) + 1): y += np.sin(k * p) / k
        return y * 0.6
    if kind == 'square':
        y = np.zeros(n)
        for k in range(1, int(min(15, 9000 / max(f, 1))) + 1, 2): y += np.sin(k * p) / k
        return y * 0.8

def pluck(f, dur, bright=0.5, decay=0.996):
    n = int(dur * SR); N = max(2, int(SR / f))
    buf = rng.uniform(-1, 1, N); buf = lp(buf, 1500 + 6000 * bright)
    y = np.zeros(n); i = 0
    for k in range(n):
        y[k] = buf[i]; nxt = (i + 1) % N
        buf[i] = decay * 0.5 * (buf[i] + buf[nxt]); i = nxt
    return y

def pluck_fast(f, dur, bright=0.5, tone=0.0):
    # cheaper pluck: decaying harmonics
    n = int(dur * SR); t = t_(n); y = np.zeros(n)
    for k in range(1, 9):
        y += (bright ** (k - 1)) * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (2.5 + k * (1.6 - tone)))
    return y * env(n, 0.003, 0.05, 1, 0.03)

def bell(f, dur):
    n = int(dur * SR); t = t_(n)
    y = np.sin(2 * np.pi * f * t + 1.8 * np.sin(2 * np.pi * f * 3.5 * t) * np.exp(-t * 3)) * np.exp(-t * 2.2)
    return y * env(n, 0.002, 0.01, 1, 0.05)

def pad(freqs, dur, kind='saw', cut=1800, a=0.6, r=0.8, det=0.006):
    n = int(dur * SR); y = np.zeros(n)
    for f in freqs:
        for d in (-det, 0, det):
            y += osc(f * (1 + d), n, kind, ph=rng.uniform(0, 6.28))
    y = lp(y, cut) / (len(freqs) * 3)
    return y * env(n, a, 0.2, 0.9, r)

def reverb(x, secs=2.2, wet=0.3, damp=4000):
    n = int(secs * SR)
    ir = rng.standard_normal(n) * np.exp(-np.linspace(0, 7, n))
    ir = lp(ir, damp); ir /= np.sqrt(np.sum(ir ** 2))
    w = fftconvolve(x, ir)[:len(x) + n]
    out = np.zeros(len(x) + n); out[:len(x)] += x * (1 - wet); out[:len(w)] += w * wet * 0.5
    return out

def kick(dur=0.35, f0=120, f1=45):
    n = int(dur * SR); t = t_(n)
    f = f1 + (f0 - f1) * np.exp(-t * 30)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 9)
def hat(dur=0.06, open_=False):
    n = int((0.25 if open_ else dur) * SR); t = t_(n)
    return hp(rng.standard_normal(n), 7000) * np.exp(-t * (14 if open_ else 60)) * 0.5
def snare(dur=0.25):
    n = int(dur * SR); t = t_(n)
    return (bp(rng.standard_normal(n), 1200, 6000) * np.exp(-t * 18) * 0.7 + np.sin(2 * np.pi * 190 * t) * np.exp(-t * 25) * 0.5)
def shaker(dur=0.08):
    n = int(dur * SR); t = t_(n)
    return bp(rng.standard_normal(n), 4000, 10000) * np.sin(np.pi * t / dur) * 0.35
def clap():
    n = int(0.2 * SR); t = t_(n); y = np.zeros(n)
    for o in (0, 0.01, 0.022):
        s = int(o * SR); m = n - s
        y[s:] += bp(rng.standard_normal(m), 900, 3500) * np.exp(-t[:m] * 30)
    return y * 0.5
def tom(f=110):
    n = int(0.4 * SR); t = t_(n)
    ff = f * (1 + 0.6 * np.exp(-t * 20))
    return np.sin(2 * np.pi * np.cumsum(ff) / SR) * np.exp(-t * 7)

def chord(root, quality):
    iv = {'M': [0, 4, 7], 'm': [0, 3, 7], '7': [0, 4, 7, 10], 'm7': [0, 3, 7, 10], 'M7': [0, 4, 7, 11], 'sus': [0, 5, 7], 'dim': [0, 3, 6]}[quality]
    return [root + i for i in iv]

def parse(sym, octave=4):
    q = 'M'
    for suf in ('m7', 'M7', 'sus', 'dim', '7', 'm'):
        if sym.endswith(suf) and sym[:-len(suf)] in NOTE: q = suf; sym = sym[:-len(suf)]; break
    return chord(12 * (octave + 1) + NOTE[sym], q)

class Track:
    def __init__(self, bpm, bars, beats=4):
        self.bpm = bpm; self.beat = 60 / bpm; self.bars = bars; self.beats = beats
        self.len = bars * beats * self.beat
        self.n = int(self.len * SR)
        self.bus = {}
    def add(self, bus, sig, at, gain=1.0, pan=0.0):
        L = self.bus.setdefault(bus, np.zeros((2, self.n + SR * 4)))
        s = int(at * SR); e = min(s + len(sig), L.shape[1])
        if s >= L.shape[1]: return
        sig = sig[:e - s] * gain
        L[0, s:e] += sig * np.sqrt(0.5 * (1 - pan)); L[1, s:e] += sig * np.sqrt(0.5 * (1 + pan))
    def mix(self, fx, master=0.9):
        out = np.zeros((2, self.n + SR * 4))
        for name, sig in self.bus.items():
            rv = fx.get(name, 0.0)
            if rv > 0:
                for c in range(2):
                    w = reverb(sig[c], 2.4, rv)
                    out[c] += w[:out.shape[1]]
            else: out += sig
        # wrap tail so the loop is seamless
        loop = out[:, :self.n].copy(); tail = out[:, self.n:]
        k = min(tail.shape[1], self.n); loop[:, :k] += tail[:, :k]
        loop -= loop.mean(axis=1, keepdims=True)
        peak = np.max(np.abs(loop)) + 1e-9
        return loop / peak * master

def melody_line(tr, prog, scale, octave, rhythm, seed, inst, bus='lead', gain=0.5, rest=0.2, pan=0.15):
    r = np.random.default_rng(seed)
    pos = 0.0; idx = len(scale) // 2
    phrase = []
    # write a 4-bar phrase then repeat with variation, so it sounds composed
    bars_per_phrase = 4; motif = []
    t = 0.0
    while t < bars_per_phrase * tr.beats - 1e-6:
        d = r.choice(rhythm)
        if t + d > bars_per_phrase * tr.beats: d = bars_per_phrase * tr.beats - t
        idx = int(np.clip(idx + r.choice([-2, -1, -1, 0, 1, 1, 2]), 0, len(scale) - 1))
        motif.append((t, d, idx, r.random() < rest)); t += d
    for p in range(tr.bars // bars_per_phrase):
        var = p % 2 == 1
        for (t0, d, i, silent) in motif:
            if silent: continue
            bar = int((t0) // tr.beats) + p * bars_per_phrase
            ch = parse(prog[bar % len(prog)], octave)
            ii = i
            if var and t0 >= 2 * tr.beats: ii = int(np.clip(i + r.choice([-1, 1, 2]), 0, len(scale) - 1))
            note = 12 * (octave + 1) + scale[ii]
            # snap downbeats to chord tones
            if abs(t0 % tr.beats) < 1e-6:
                note = min(ch + [c + 12 for c in ch], key=lambda c: abs(c - note))
            tr.add(bus, inst(hz(note), d * tr.beat), (p * bars_per_phrase * tr.beats + t0) * tr.beat, gain, pan)

def scale_of(root, minor=False, penta=False):
    base = NOTE[root]
    steps = ([0, 3, 5, 7, 10] if minor else [0, 2, 4, 7, 9]) if penta else ([0, 2, 3, 5, 7, 8, 10] if minor else [0, 2, 4, 5, 7, 9, 11])
    return [base + s + 12 * o for o in range(2) for s in steps] + [base + 24]

def save(path, stereo):
    wav = path + ".wav"
    data = (np.clip(stereo.T, -1, 1) * 32767).astype(np.int16)
    import wave
    with wave.open(wav, 'wb') as w:
        w.setnchannels(2 if data.ndim == 2 else 1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", path + ".ogg"], check=True)
    os.remove(wav)

# ------------------------------------------------------------------ instruments
flute = lambda f, d: osc(f, int(d * SR), 'sine', 0.006, 5) * 0.8 + osc(2 * f, int(d * SR), 'sine') * 0.12 \
    if d > 0 else np.zeros(1)
def flute_i(f, d):
    n = int(max(d, 0.1) * SR)
    y = osc(f, n, 'sine', 0.005, 5.2) + 0.15 * osc(2 * f, n, 'sine') + 0.05 * osc(3 * f, n, 'sine')
    y += lp(rng.standard_normal(n), 3000) * 0.03
    return y * env(n, 0.06, 0.1, 0.8, min(0.15, d * 0.4))
def marimba(f, d): return pluck_fast(f, max(d, 0.4) + 0.3, 0.25, -1.5) * 0.9
def uke(f, d): return pluck_fast(f, max(d, 0.3) + 0.4, 0.55, 0.4)
def piano(f, d):
    n = int((max(d, 0.5) + 1.2) * SR); t = t_(n); y = np.zeros(n)
    for k, a in enumerate([1, 0.5, 0.28, 0.14, 0.08, 0.04], 1):
        y += a * np.sin(2 * np.pi * f * k * 1.0005 ** k * t) * np.exp(-t * (1.1 + 0.5 * k))
    return y * env(n, 0.004, 0.05, 1, 0.3) * 0.7
def lead_sq(f, d):
    n = int(max(d, 0.08) * SR)
    return lp(osc(f, n, 'square'), 3200) * env(n, 0.005, 0.06, 0.6, 0.04) * 0.5
def bellm(f, d): return bell(f, max(d, 0.6) + 1.0) * 0.6

# ------------------------------------------------------------------ music
def song(name, key, minor, bpm, prog, lead, drums, bars=16, pad_kind='saw', pad_cut=1600, bass=True, arp=None,
         lead_oct=5, rhythm=(1, 1, 0.5, 0.5, 2), extra=None, rv=None, master=0.85, lead_gain=0.45, seed=1, pad_gain=0.5):
    tr = Track(bpm, bars)
    b = tr.beat
    for bar in range(bars):
        ch = parse(prog[bar % len(prog)], 3)
        t0 = bar * tr.beats * b
        tr.add('pad', pad([hz(m) for m in ch], tr.beats * b + 0.4, pad_kind, pad_cut), t0, pad_gain)
        if bass:
            root = hz(ch[0] - 12)
            pat = bass if isinstance(bass, list) else [0, 2]
            for beat in pat:
                n = int(b * 1.6 * SR)
                y = (osc(root, n, 'tri') + 0.3 * osc(root * 2, n, 'sine')) * env(n, 0.01, 0.1, 0.7, 0.15)
                tr.add('bass', lp(y, 900), t0 + beat * b, 0.55)
        if arp:
            notes = ch + [ch[0] + 12]
            steps = int(tr.beats / arp['div'])
            for s in range(steps):
                m = notes[arp['order'][s % len(arp['order'])] % len(notes)] + 12 * arp.get('oct', 1)
                tr.add('arp', arp['inst'](hz(m), arp['div'] * b), t0 + s * arp['div'] * b, arp.get('gain', 0.25), 0.3 if s % 2 else -0.3)
        if drums: drums(tr, t0, bar)
    if lead: melody_line(tr, prog, scale_of(key, minor, penta=True), lead_oct, rhythm, seed, lead, gain=lead_gain)
    if extra: extra(tr)
    fx = {'pad': 0.45, 'lead': 0.35, 'arp': 0.4, 'bass': 0.0, 'drums': 0.12, 'amb': 0.6}
    if rv: fx.update(rv)
    save(f"{OUT}/Music/{name}", tr.mix(fx, master))
    print("music", name, round(tr.len, 1), "s")

def d_light(tr, t0, bar):
    b = tr.beat
    for i in range(8): tr.add('drums', shaker(), t0 + i * b / 2, 0.35 if i % 2 else 0.2, 0.4)
    if bar % 2 == 1: tr.add('drums', tom(140), t0 + 3.5 * b, 0.2)
def d_pop(tr, t0, bar):
    b = tr.beat
    for i in range(4): tr.add('drums', kick(), t0 + i * b, 0.55 if i % 2 == 0 else 0.3)
    for i in range(8): tr.add('drums', hat(), t0 + i * b / 2, 0.25 if i % 2 else 0.12, 0.3)
    tr.add('drums', clap(), t0 + 1 * b, 0.35); tr.add('drums', clap(), t0 + 3 * b, 0.35)
def d_farm(tr, t0, bar):
    b = tr.beat
    tr.add('drums', kick(), t0, 0.5); tr.add('drums', kick(), t0 + 2.5 * b, 0.35)
    for i in range(8): tr.add('drums', shaker(), t0 + i * b / 2, 0.3 if i % 2 else 0.18, -0.3)
    tr.add('drums', clap(), t0 + b, 0.3); tr.add('drums', clap(), t0 + 3 * b, 0.3)
def d_boss(tr, t0, bar):
    b = tr.beat
    for i in range(4): tr.add('drums', kick(0.3, 140, 40), t0 + i * b, 0.7)
    tr.add('drums', kick(0.3, 140, 40), t0 + 2.5 * b, 0.5)
    tr.add('drums', snare(), t0 + b, 0.55); tr.add('drums', snare(), t0 + 3 * b, 0.55)
    for i in range(8): tr.add('drums', hat(), t0 + i * b / 2, 0.22, 0.25)
    if bar % 4 == 3:
        for i, f in enumerate([180, 150, 120, 95]): tr.add('drums', tom(f), t0 + (3 + i * 0.25) * b, 0.45)
def d_cave(tr, t0, bar):
    b = tr.beat
    if bar % 2 == 0: tr.add('drums', tom(70), t0, 0.35)
    # water drips
    r = np.random.default_rng(bar)
    for _ in range(2):
        f = r.uniform(1400, 2600); n = int(0.15 * SR); t = t_(n)
        drip = np.sin(2 * np.pi * np.cumsum(f * (1 + 1.5 * np.exp(-t * 40))) / SR) * np.exp(-t * 30)
        tr.add('amb', drip, t0 + r.uniform(0, tr.beats) * b, 0.18, r.uniform(-0.8, 0.8))
def d_ending(tr, t0, bar):
    b = tr.beat
    if bar >= 8:
        tr.add('drums', kick(0.5, 90, 40), t0, 0.35)
        tr.add('drums', tom(100), t0 + 2 * b, 0.18)

def cave_extra(tr):
    n = tr.n
    drone = (osc(hz(33), n, 'saw') * 0.5 + osc(hz(40), n, 'sine') * 0.4)
    drone = lp(drone, 400) * (0.7 + 0.3 * np.sin(2 * np.pi * t_(n) / tr.len * 2))
    tr.add('amb', drone, 0, 0.35)
    wind = bp(rng.standard_normal(n), 300, 900) * (0.5 + 0.5 * np.sin(2 * np.pi * t_(n) / tr.len * 3))
    tr.add('amb', wind, 0, 0.08)

def ending_extra(tr):
    # string swell under the second half
    b = tr.beat
    for bar in range(8, tr.bars):
        pass

def birds(tr):
    r = np.random.default_rng(3)
    for _ in range(int(tr.len / 3)):
        at = r.uniform(0, tr.len); f = r.uniform(2500, 4200)
        n = int(0.09 * SR); t = t_(n)
        for k in range(r.integers(2, 4)):
            ch = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.25 * np.sin(2 * np.pi * 30 * t))) / SR) * np.sin(np.pi * t / t[-1])
            tr.add('amb', ch, at + k * 0.12, 0.06, r.uniform(-0.9, 0.9))

def bells_sparkle(tr):
    r = np.random.default_rng(5)
    for _ in range(int(tr.len / 2.5)):
        tr.add('amb', bell(hz(r.choice([84, 86, 88, 91, 93, 96])), 1.5), r.uniform(0, tr.len), 0.08, r.uniform(-0.8, 0.8))

def build_music():
    song("menu", 'C', False, 80, ['C', 'Am', 'F', 'G'], piano, None, 16, 'tri', 2000, bass=[0],
         arp=dict(div=0.5, order=[0, 1, 2, 3, 2, 1, 0, 2], inst=lambda f, d: pluck_fast(f, 0.9, 0.3), gain=0.18, oct=1),
         rhythm=(1, 1, 2, 0.5, 0.5), seed=11, lead_gain=0.4, extra=birds)
    song("forest", 'D', False, 92, ['D', 'Bm', 'G', 'A'], flute_i, d_light, 16, 'saw', 1400, bass=[0, 2],
         arp=dict(div=0.5, order=[0, 2, 1, 2, 3, 2, 1, 2], inst=lambda f, d: pluck_fast(f, 0.7, 0.4), gain=0.16, oct=0),
         rhythm=(1, 1, 0.5, 0.5, 1.5, 2), seed=21, extra=birds)
    song("valley", 'F', False, 108, ['F', 'C', 'Dm', 'Bb'], marimba, d_pop, 16, 'tri', 1800, bass=[0, 1.5, 2, 3.5],
         rhythm=(0.5, 0.5, 1, 0.5, 1), seed=31, lead_gain=0.55, extra=bells_sparkle)
    song("cave", 'A', True, 66, ['Am', 'F', 'Am', 'E'], bellm, d_cave, 16, 'saw', 700, bass=[0],
         rhythm=(2, 2, 1, 3), seed=41, lead_oct=5, lead_gain=0.28, extra=cave_extra,
         rv={'lead': 0.6, 'pad': 0.6}, pad_gain=0.6)
    song("farm", 'G', False, 118, ['G', 'C', 'D', 'G', 'Em', 'C', 'D', 'G'], uke, d_farm, 16, 'tri', 1800, bass=[0, 2, 2.5],
         arp=dict(div=0.5, order=[0, 1, 2, 1, 0, 1, 2, 3], inst=lambda f, d: pluck_fast(f, 0.5, 0.5), gain=0.14, oct=0),
         rhythm=(0.5, 0.5, 1, 1, 0.5), seed=51, extra=birds)
    song("life", 'D', True, 84, ['Dm', 'Bb', 'C', 'Am'], bellm, d_light, 16, 'saw', 1100, bass=[0, 2],
         arp=dict(div=0.25, order=[0, 1, 2, 3, 2, 1], inst=lambda f, d: pluck_fast(f, 0.4, 0.35), gain=0.12, oct=1),
         rhythm=(1, 2, 1, 0.5, 0.5), seed=61, lead_gain=0.32, rv={'lead': 0.55})
    song("boss", 'E', True, 140, ['Em', 'C', 'D', 'B'], lead_sq, d_boss, 16, 'saw', 2200,
         bass=[0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5],
         arp=dict(div=0.25, order=[0, 2, 1, 3], inst=lambda f, d: lp(osc(f, int(0.12 * SR), 'saw'), 2500) * env(int(0.12 * SR), 0.003, 0.05, 0.5, 0.03), gain=0.13, oct=1),
         rhythm=(0.5, 0.5, 0.25, 0.25, 1), seed=71, lead_gain=0.4, master=0.9)
    song("ending", 'C', False, 72, ['C', 'G', 'Am', 'F', 'C', 'G', 'F', 'C'], piano, d_ending, 16, 'saw', 1500, bass=[0],
         arp=dict(div=0.5, order=[0, 1, 2, 3, 2, 1, 2, 1], inst=lambda f, d: pluck_fast(f, 1.2, 0.25), gain=0.14, oct=1),
         rhythm=(1, 1, 2, 1.5, 0.5), seed=81, lead_gain=0.5, extra=bells_sparkle, rv={'lead': 0.4})

# ------------------------------------------------------------------ sfx
def mono_save(name, y, rv=0.0, gain=0.85):
    if rv: y = reverb(y, 1.2, rv)
    y = y - y.mean(); y = y / (np.max(np.abs(y)) + 1e-9) * gain
    fade = int(0.01 * SR); y[-fade:] *= np.linspace(1, 0, fade)
    save(f"{OUT}/Sfx/{name}", np.vstack([y, y]))

def sweep(f0, f1, dur, kind='sine', curve=2.0):
    n = int(dur * SR); t = np.linspace(0, 1, n)
    f = f0 + (f1 - f0) * t ** curve
    p = 2 * np.pi * np.cumsum(f) / SR
    return {'sine': np.sin(p), 'square': np.sign(np.sin(p)) * 0.5, 'tri': 2 / np.pi * np.arcsin(np.sin(p))}[kind]

def seq(notes, step, inst):
    total = int((len(notes) * step + 1.2) * SR); y = np.zeros(total)
    for i, f in enumerate(notes):
        s = inst(f); a = int(i * step * SR); y[a:a + len(s)] += s[:total - a]
    return y

def build_sfx():
    n = lambda d: int(d * SR)
    # movement
    y = sweep(280, 720, 0.16, 'tri', 1.0) * env(n(0.16), 0.005, 0.05, 0.6, 0.06); mono_save("jump", y)
    m = n(0.12); t = t_(m)
    y = lp(rng.standard_normal(m), 600) * np.exp(-t * 35) + np.sin(2 * np.pi * 90 * t) * np.exp(-t * 30) * 0.6; mono_save("land", y, gain=0.6)
    y = sweep(500, 140, 0.28, 'square', 0.6) * env(n(0.28), 0.003, 0.05, 0.7, 0.1)
    y = lp(y, 2500) + lp(rng.standard_normal(n(0.28)), 1500) * np.exp(-t_(n(0.28)) * 18) * 0.4; mono_save("hurt", y)
    # pickups
    mono_save("pickup_seed", seq([hz(m) for m in (84, 88, 91, 96)], 0.055, lambda f: bell(f, 0.5) * 0.7), rv=0.25)
    bub = np.zeros(n(0.4))
    for i, f in enumerate([500, 700, 950]):
        k = sweep(f, f * 1.8, 0.08) * np.sin(np.pi * np.linspace(0, 1, n(0.08))); a = n(i * 0.07); bub[a:a + len(k)] += k
    mono_save("pickup_water", bub, rv=0.15)
    chirp = np.zeros(n(0.35))
    for i in range(2):
        k = sweep(2200, 3400, 0.09) * np.sin(np.pi * np.linspace(0, 1, n(0.09))); a = n(i * 0.13); chirp[a:a + len(k)] += k
    mono_save("pickup_helper", chirp + seq([hz(91)], 0.1, lambda f: bell(f, 0.3) * 0.4)[:len(chirp)], rv=0.2)
    # tools
    m = n(1.1); t = t_(m)
    pour = bp(rng.standard_normal(m), 900, 4000) * (0.6 + 0.4 * np.sin(2 * np.pi * 9 * t)) * env(m, 0.08, 0.1, 0.8, 0.3)
    for i in range(10):
        a = rng.integers(0, m - n(0.06)); k = sweep(rng.uniform(600, 1300), 1800, 0.05) * np.sin(np.pi * np.linspace(0, 1, n(0.05))) * 0.4
        pour[a:a + len(k)] += k
    mono_save("water_pour", pour, gain=0.6)
    dig = np.zeros(n(0.9))
    for i in range(3):
        k = n(0.18); tt = t_(k)
        s = lp(rng.standard_normal(k), 1200) * np.exp(-tt * 14) + np.sin(2 * np.pi * 70 * tt) * np.exp(-tt * 25) * 0.6
        a = n(i * 0.28); dig[a:a + k] += s
    mono_save("dig", dig, gain=0.7)
    y = seq([hz(m) for m in (79, 83, 86, 91, 95)], 0.04, lambda f: bell(f, 0.35) * 0.5); mono_save("scan", y, rv=0.35, gain=0.6)
    mono_save("correct", seq([hz(76), hz(83), hz(88)], 0.09, lambda f: pluck_fast(f, 0.5, 0.35)), rv=0.2)
    mono_save("wrong", seq([hz(58), hz(55)], 0.16, lambda f: lp(osc(f, n(0.3), 'square'), 1400) * env(n(0.3), 0.005, 0.1, 0.5, 0.1)), gain=0.6)
    mono_save("reward", seq([hz(m) for m in (72, 76, 79, 84, 88)], 0.08, lambda f: piano(f, 0.4)), rv=0.3)
    mono_save("ui_click", sweep(1400, 900, 0.05, 'tri') * env(n(0.05), 0.002, 0.02, 0.5, 0.02), gain=0.45)
    mono_save("dialogue", sweep(700, 760, 0.045, 'tri') * env(n(0.045), 0.003, 0.02, 0.6, 0.02), gain=0.3)
    # enemies
    m = n(0.2); t = t_(m)
    y = sweep(400, 120, 0.2) * np.exp(-t * 10) + lp(rng.standard_normal(m), 900) * np.exp(-t * 25) * 0.5; mono_save("stomp", y)
    m = n(0.5); t = t_(m)
    y = bp(rng.standard_normal(m), 400, 3000) * np.exp(-t * 9) * 0.7 + sweep(300, 900, 0.5) * np.exp(-t * 8) * 0.4; mono_save("poof", y, rv=0.25)
    m = n(1.4); t = t_(m)
    f = 70 + 40 * np.sin(2 * np.pi * 6 * t) * np.exp(-t * 1.5)
    roar = (np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.6 * np.sin(2 * np.pi * np.cumsum(f * 2.02) / SR))
    roar += lp(rng.standard_normal(m), 700) * 1.2
    roar = lp(roar * (1 + 0.5 * np.sin(2 * np.pi * 23 * t)), 1300) * env(m, 0.12, 0.3, 0.8, 0.5); mono_save("boss_roar", roar, rv=0.3)
    m = n(0.7); t = t_(m)
    wh = bp(rng.standard_normal(m), 300, 2500) * np.sin(np.pi * t / t[-1]) ** 2; mono_save("whoosh", wh, gain=0.6)
    m = n(0.45); t = t_(m)
    y = kick(0.45, 160, 50) + lp(rng.standard_normal(m), 2500) * np.exp(-t * 20) * 0.7 + sweep(900, 200, 0.45) * np.exp(-t * 12) * 0.3
    mono_save("boss_hit", y, rv=0.2)
    m = n(1.2); t = t_(m)
    rock = lp(rng.standard_normal(m), 400) * np.exp(-t * 4) + kick(1.2, 80, 35) * 0.8; mono_save("rock", rock, gain=0.7)
    m = n(0.5); crum = np.zeros(m)
    for i in range(14):
        a = rng.integers(0, m - n(0.05)); k = n(0.04); crum[a:a + k] += hp(rng.standard_normal(k), 800) * np.exp(-t_(k) * 80)
    mono_save("crumble", crum, gain=0.6)
    # magic
    y = sweep(300, 1200, 1.0, 'tri', 1.5) * env(n(1.0), 0.2, 0.2, 0.7, 0.4) * 0.5
    y += seq([hz(m) for m in (72, 76, 79, 83, 86, 88, 91)], 0.1, lambda f: bell(f, 0.6) * 0.5)[:len(y)]
    mono_save("heal", y, rv=0.4)
    y = pad([hz(m) for m in (60, 64, 67, 72)], 1.2, 'tri', 2500, 0.3, 0.6) + \
        seq([hz(m) for m in (84, 88, 91, 96)], 0.12, lambda f: bell(f, 0.8) * 0.4)[:n(1.2)]
    mono_save("portal", y, rv=0.5)
    mono_save("checkpoint", seq([hz(79), hz(84), hz(91)], 0.07, lambda f: bell(f, 0.6) * 0.6), rv=0.3)
    # big moments
    fan = seq([hz(m) for m in (67, 72, 76, 79)], 0.13, lambda f: piano(f, 0.5))
    k = pad([hz(m) for m in (60, 64, 67, 72, 76)], 1.8, 'saw', 2400, 0.05, 0.9)
    fan[n(0.52):n(0.52) + len(k)] += k[:len(fan) - n(0.52)] * 0.8
    mono_save("level_complete", fan, rv=0.4)
    m = n(4.0)
    big = pad([hz(m_) for m_ in (48, 55, 60, 64, 67, 72, 76)], 4.0, 'saw', 2600, 1.2, 1.6)
    big += sweep(200, 1600, 4.0, 'tri', 2) * env(m, 1.5, 0.5, 0.6, 1.5) * 0.15
    sp = seq([hz(m_) for m_ in (84, 88, 91, 93, 96, 100, 103)], 0.35, lambda f: bell(f, 1.2) * 0.4)[:m]
    big[:len(sp)] += sp
    mono_save("tree_awake", big, rv=0.5)

if __name__ == "__main__":
    which = sys.argv[2] if len(sys.argv) > 2 else "all"
    if which in ("all", "sfx"): build_sfx()
    if which in ("all", "music"): build_music()
