"""Synthesize the slice's sound effects and loops as 16-bit mono WAVs from fixed seeds."""
import argparse
import os
import sys
import wave

import numpy as np
from scipy import signal

sys.stdout.reconfigure(encoding="utf-8")
SR = 44100
PEAK = 0.89


def n_of(seconds):
    return max(1, int(round(seconds * SR)))


def silence(seconds):
    return np.zeros(n_of(seconds))


def noise(seconds, seed):
    return np.random.default_rng(seed).standard_normal(n_of(seconds))


def times(count):
    return np.arange(count) / SR


def _sos(kind, hz, order):
    return signal.butter(order, hz, btype=kind, fs=SR, output="sos")


def lowpass(x, hz, order=2):
    return signal.sosfilt(_sos("lowpass", min(hz, SR * 0.45), order), x)


def highpass(x, hz, order=2):
    return signal.sosfilt(_sos("highpass", hz, order), x)


def bandpass(x, lo, hi, order=2):
    return signal.sosfilt(_sos("bandpass", [lo, min(hi, SR * 0.45)], order), x)


def svf(x, cutoff, q, mode="bp"):
    """Zavalishin state variable filter; cutoff may be a per-sample array."""
    cutoff = np.broadcast_to(np.asarray(cutoff, dtype=float), x.shape)
    g = np.tan(np.pi * np.clip(cutoff, 10.0, SR * 0.45) / SR)
    k = 1.0 / q
    a1 = 1.0 / (1.0 + g * (g + k))
    a2 = g * a1
    a3 = g * a2
    out = np.empty_like(x)
    ic1 = 0.0
    ic2 = 0.0
    want_bp = mode == "bp"
    want_lp = mode == "lp"
    for i in range(len(x)):
        v3 = x[i] - ic2
        v1 = a1[i] * ic1 + a2[i] * v3
        v2 = ic2 + a2[i] * ic1 + a3[i] * v3
        ic1 = 2.0 * v1 - ic1
        ic2 = 2.0 * v2 - ic2
        if want_bp:
            out[i] = v1
        elif want_lp:
            out[i] = v2
        else:
            out[i] = x[i] - k * v1 - v2
    return out


def decay_env(count, attack, tau):
    t = times(count)
    env = np.exp(-np.maximum(t - attack, 0.0) / max(tau, 1e-4))
    if attack > 0:
        env *= np.clip(t / attack, 0.0, 1.0)
    return env


def fade(x, attack, release):
    x = x.copy()
    a = min(len(x), n_of(attack)) if attack > 0 else 0
    r = min(len(x), n_of(release)) if release > 0 else 0
    if a:
        ramp = np.linspace(0.0, 1.0, a)
        x[:a] *= ramp * ramp * (3 - 2 * ramp)
    if r:
        ramp = np.linspace(1.0, 0.0, r)
        x[-r:] *= ramp * ramp * (3 - 2 * ramp)
    return x


def sweep(f0, f1, seconds, tau, curve=3.0):
    count = n_of(seconds)
    t = times(count)
    freq = f1 + (f0 - f1) * np.exp(-curve * t / seconds)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    return np.sin(phase) * decay_env(count, 0.002, tau)


def place(dst, src, at, gain=1.0):
    start = int(round(at * SR))
    if start >= len(dst):
        return dst
    src = tail_fade(src)
    end = min(len(dst), start + len(src))
    dst[start:end] += src[: end - start] * gain
    return dst


def tail_fade(src):
    r = min(n_of(0.006), max(1, len(src) // 4))
    src = src.copy()
    src[-r:] *= np.linspace(1.0, 0.0, r)
    return src


def place_wrap(dst, src, at, gain=1.0):
    start = int(round(at * SR)) % len(dst)
    src = tail_fade(src)
    for i0 in range(0, len(src), len(dst)):
        chunk = src[i0 : i0 + len(dst)]
        idx = (start + i0 + np.arange(len(chunk))) % len(dst)
        np.add.at(dst, idx, chunk * gain)
    return dst


def saturate(x, drive):
    peak = np.max(np.abs(x)) or 1.0
    return np.tanh(x / peak * drive) / np.tanh(drive) * peak


def smooth_random(count, rate_hz, seed, lo=0.0, hi=1.0):
    rng = np.random.default_rng(seed)
    knots = max(2, int(count / SR * rate_hz) + 2)
    points = rng.uniform(lo, hi, knots)
    x = np.linspace(0, knots - 1, count)
    i = np.floor(x).astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    i2 = np.minimum(i + 1, knots - 1)
    return points[i] * (1 - f) + points[i2] * f


def wet_am(count, seed, rate=120.0, depth=0.8):
    """Fast irregular amplitude flutter that reads as wet, bubbling matter."""
    m = lowpass(np.random.default_rng(seed).standard_normal(count), rate)
    m /= np.max(np.abs(m)) or 1.0
    return 1.0 - depth + depth * np.abs(m)


def impulse_response(rt60, seed, damp_hz, seconds=None, predelay=0.012):
    seconds = seconds or min(4.5, rt60 * 1.1)
    count = n_of(seconds)
    t = times(count)
    rng = np.random.default_rng(seed)
    tail = rng.standard_normal(count) * np.exp(-6.91 * t / rt60)
    bright = highpass(tail, 180)
    dark = lowpass(bright, damp_hz)
    mix = np.minimum(1.0, t / (rt60 * 0.35))
    ir = bright * (1 - mix) * 0.35 + dark * (0.65 + 0.35 * mix)
    ir *= np.clip(t / 0.02, 0, 1)
    for delay, gain in [(0.007, 0.5), (0.013, -0.35), (0.021, 0.3), (0.034, -0.2)]:
        idx = int(delay * SR)
        if idx < count:
            ir[idx] += gain * (0.8 + 0.4 * rng.random())
    ir = np.concatenate([np.zeros(n_of(predelay)), ir])
    return ir / np.sqrt(np.sum(ir ** 2))


def reverb(x, wet, rt60=0.8, damp=3500, seed=7, wrap=False):
    if wet <= 0:
        return x
    ir = impulse_response(rt60, seed, damp)
    tail = signal.fftconvolve(x, ir)
    if wrap:
        folded = tail[: len(x)].copy()
        rest = tail[len(x) :]
        for i0 in range(0, len(rest), len(x)):
            chunk = rest[i0 : i0 + len(x)]
            folded[: len(chunk)] += chunk
        tail = folded
        dry = x
    else:
        dry = np.concatenate([x, np.zeros(len(tail) - len(x))])
    scale = (np.sqrt(np.mean(x ** 2)) or 1.0) / (np.sqrt(np.mean(tail[: len(x)] ** 2)) or 1.0)
    return dry + tail * scale * wet


def trim(x, floor_db=-62.0, release=0.03):
    level = np.abs(x)
    threshold = np.max(level) * 10 ** (floor_db / 20.0)
    loud = np.nonzero(level > threshold)[0]
    end = int(loud[-1]) + n_of(release) if len(loud) else len(x)
    return fade(x[: min(len(x), end)], 0.0, release)


def normalize(x, peak=PEAK):
    m = np.max(np.abs(x))
    return x if m <= 0 else x * (peak / m)


def finish(x, wet=0.12, rt60=0.8, damp=3500, seed=7, drive=0.0, hp=35.0, release=0.02):
    if drive > 0:
        x = saturate(x, drive)
    x = fade(highpass(x, hp), 0.0005, release)
    x = reverb(x, wet, rt60, damp, seed)
    return normalize(trim(fade(x, 0.0005, 0.0)))


def burst(seconds, seed, lo, hi):
    x = noise(seconds, seed)
    return fade(bandpass(x, lo, hi) * decay_env(len(x), 0.0005, seconds / 3), 0.0, seconds * 0.4)


def resonant_knock(hz, q, tau, seed, length=0.08):
    exc = noise(0.004, seed) * np.hanning(n_of(0.004))
    x = np.concatenate([exc, np.zeros(n_of(length))])
    return svf(x, hz, q) * decay_env(len(x), 0.0, tau)


def jingle(seconds, grains, seed, lo=3800.0, hi=9000.0):
    rng = np.random.default_rng(seed)
    out = silence(seconds + 0.02)
    for g in range(grains):
        at = rng.uniform(0, seconds) * (rng.random() ** 0.7)
        hz = rng.uniform(lo, hi)
        ping = resonant_knock(hz, 18.0, rng.uniform(0.004, 0.012), seed * 31 + g, 0.02)
        place(out, ping, at, rng.uniform(0.3, 1.0))
    return out


def glottal(f0, seed, jitter=0.02, shimmer=0.1, open_q=0.6):
    """Rosenberg-like glottal flow derivative with per-period jitter and shimmer."""
    rng = np.random.default_rng(seed)
    count = len(f0)
    out = np.zeros(count)
    phase = 0.0
    period_jit = 1.0 + jitter * rng.standard_normal()
    amp = 1.0
    prev = 0.0
    for i in range(count):
        phase += f0[i] * period_jit / SR
        if phase >= 1.0:
            phase -= 1.0
            period_jit = max(0.4, 1.0 + jitter * rng.standard_normal())
            amp = max(0.1, 1.0 + shimmer * rng.standard_normal())
        if phase < open_q:
            flow = 0.5 * (1 - np.cos(np.pi * phase / open_q))
        elif phase < open_q + 0.25:
            flow = np.cos(0.5 * np.pi * (phase - open_q) / 0.25)
        else:
            flow = 0.0
        flow *= amp
        out[i] = flow - prev
        prev = flow
    return out


def formants(x, bands):
    out = np.zeros_like(x)
    for hz, bw, gain in bands:
        center = hz if np.isscalar(hz) else float(np.mean(hz))
        out += svf(x, hz, max(0.7, center / bw)) * gain
    return out


def voice(seconds, f0_curve, vowel, seed, jitter=0.03, shimmer=0.15, breath=0.25):
    count = n_of(seconds)
    f0 = np.interp(np.linspace(0, 1, count), np.linspace(0, 1, len(f0_curve)), f0_curve)
    f0 *= 1.0 + 0.015 * (smooth_random(count, 6.0, seed + 1) - 0.5)
    src = glottal(f0, seed, jitter, shimmer)
    src /= np.max(np.abs(src)) or 1.0
    air = bandpass(noise(seconds, seed + 2), 500, 5000) * breath
    air *= 0.5 + 0.5 * smooth_random(count, 20.0, seed + 3)
    excitation = src + air
    bands = [(np.linspace(f_start, f_end, count), bw, gain) for (f_start, f_end, bw, gain) in vowel]
    return formants(excitation, bands)


def swing(v, heavy):
    seed = 100 + v + (50 if heavy else 0)
    peak = 0.26 if heavy else 0.13
    shape = 4.0 if heavy else 6.0
    dur = peak * (5.0 if heavy else 4.5)
    lo = (210 + 25 * v) if heavy else (330 + 45 * v)
    hi = (1500 + 160 * v) if heavy else (2500 + 260 * v)
    count = n_of(dur)
    t = times(count)
    u = np.maximum(t / peak, 1e-6)
    vel = (u ** shape) * np.exp(shape * (1 - u))
    vel /= vel.max()
    fc = lo + (hi - lo) * vel ** 1.3
    body = svf(noise(dur, seed), fc, 1.3) * vel ** 1.4
    whistle = svf(noise(dur, seed + 1), fc * (1.55 + 0.08 * v), 11.0) * vel ** 3.0
    air = lowpass(noise(dur, seed + 2), 260 if heavy else 340) * vel
    out = body + whistle * (0.22 if heavy else 0.3) + air * (0.9 if heavy else 0.4)
    if heavy:
        cloth = bandpass(noise(0.2, seed + 3), 140, 900) * wet_am(n_of(0.2), seed + 4, 25.0, 0.7)
        cloth *= decay_env(len(cloth), 0.02, 0.06)
        place(out, cloth, 0.03, 0.5)
        place(out, jingle(0.12, 22, seed + 5), 0.01, 0.12)
    else:
        place(out, jingle(0.05, 7, seed + 5), 0.0, 0.05)
    return finish(out, wet=0.1, rt60=0.6, damp=3000, seed=seed)


def swipe(v):
    seed = 200 + v
    dur = 0.24
    peak = 0.045
    count = n_of(dur)
    t = times(count)
    u = np.maximum(t / peak, 1e-6)
    vel = (u ** 2.0) * np.exp(2.0 * (1 - u))
    vel /= vel.max()
    fc = 480 + 2700 * vel ** 1.2
    out = svf(noise(dur, seed), fc, 1.6) * vel ** 1.3
    grit = silence(dur)
    rng = np.random.default_rng(seed)
    for g in range(26):
        at = rng.uniform(0.0, 0.09)
        place(grit, burst(rng.uniform(0.001, 0.004), seed * 7 + g, 1400, 6000), at, rng.uniform(0.2, 1.0))
    out += grit * 0.35
    return finish(out, wet=0.1, rt60=0.6, damp=3000, seed=seed)


def rasp(v):
    seed = 300 + v
    dur = 0.55
    count = n_of(dur)
    f0 = [26 + 3 * v, 34 + 4 * v, 44 + 3 * v, 40]
    vowel = [(650, 760, 140, 1.0), (1150, 1300, 180, 0.6), (2500, 2650, 260, 0.35)]
    throat = voice(dur, f0, vowel, seed, jitter=0.18, shimmer=0.45, breath=0.6)
    hiss = bandpass(noise(dur, seed + 9), 1600, 4200) * 0.35
    env = np.clip(times(count) / 0.38, 0, 1) ** 1.6
    env *= np.clip((dur - times(count)) / 0.05, 0, 1)
    out = (throat / (np.max(np.abs(throat)) or 1) + hiss) * env
    return finish(out, wet=0.12, rt60=0.7, damp=2800, seed=seed, drive=1.6)


def bone_crack(seed, hz):
    click = burst(0.004, seed, 1800, 9000)
    ring = resonant_knock(hz, 9.0, 0.022, seed + 1, 0.05)
    out = silence(0.06)
    place(out, click, 0.0, 1.0)
    place(out, ring, 0.0005, 0.7)
    return out


def flesh(v, heavy):
    seed = 400 + v + (40 if heavy else 0)
    dur = 0.75 if heavy else 0.38
    out = silence(dur)
    rng = np.random.default_rng(seed)
    cracks = 3 if heavy else 1
    for c in range(cracks):
        place(out, bone_crack(seed * 3 + c, rng.uniform(1700, 2900)), c * rng.uniform(0.005, 0.009), 0.55 if c == 0 else 0.4)
    thump = sweep(140 - 8 * v if heavy else 165 - 10 * v, 40 if heavy else 55, 0.35 if heavy else 0.18, 0.14 if heavy else 0.07)
    place(out, thump, 0.0, 1.0)
    sq_len = 0.3 if heavy else 0.16
    squelch = bandpass(noise(sq_len, seed + 5), 250, 1600) * wet_am(n_of(sq_len), seed + 6, 140.0, 0.85)
    squelch *= decay_env(len(squelch), 0.002, 0.12 if heavy else 0.06)
    place(out, squelch, 0.002, 0.75)
    splat = lowpass(noise(0.12, seed + 7), 700) * decay_env(n_of(0.12), 0.001, 0.04)
    place(out, splat, 0.0, 0.7)
    if heavy:
        for d in range(16):
            at = 0.09 + rng.uniform(0, 0.4) ** 1.3
            place(out, burst(rng.uniform(0.001, 0.003), seed * 5 + d, 1200, 5000), at, 0.25 * rng.uniform(0.3, 1.0) * (1 - (at - 0.09) / 0.6))
    return finish(out, wet=0.12, rt60=0.7, damp=3200, seed=seed, drive=1.6 if heavy else 1.3)


def plate(base, seed, seconds=0.6, tau=0.22):
    ratios = [1.0, 2.32, 2.76, 4.1, 5.4, 6.9]
    gains = [1.0, 0.55, 0.7, 0.35, 0.3, 0.18]
    count = n_of(seconds)
    t = times(count)
    rng = np.random.default_rng(seed)
    out = np.zeros(count)
    for r, g in zip(ratios, gains):
        hz = base * r * rng.uniform(0.985, 1.015)
        if hz > 9000:
            continue
        beat = 1.0 + 0.35 * np.cos(2 * np.pi * rng.uniform(2, 7) * t)
        out += g * np.sin(2 * np.pi * hz * t + rng.uniform(0, 6.28)) * np.exp(-t / (tau / r ** 0.6)) * beat
    return lowpass(out, 6500)


def armor(v):
    seed = 500 + v
    dur = 0.7
    out = silence(dur)
    place(out, burst(0.003, seed, 2500, 10000), 0.0, 0.8)
    place(out, plate(520 + 95 * v, seed + 1), 0.0, 0.55)
    place(out, jingle(0.09, 26, seed + 2), 0.002, 0.45)
    place(out, sweep(130, 60, 0.15, 0.06), 0.0, 0.7)
    return finish(out, wet=0.15, rt60=0.9, damp=3800, seed=seed, drive=1.2)


def death_undead(v):
    seed = 600 + v
    dur = 1.5
    out = silence(dur)
    rng = np.random.default_rng(seed)
    place(out, bone_crack(seed, 2200 + 200 * v), 0.0, 0.6)
    at = 0.07
    gap = 0.085
    amp = 0.6
    for k in range(9 + v):
        knock = resonant_knock(rng.uniform(650, 1500), 6.0, rng.uniform(0.02, 0.045), seed * 11 + k)
        place(out, knock, at, amp)
        at += gap * rng.uniform(0.6, 1.3)
        gap *= 0.8
        amp *= 0.86
    fall = 0.17 + 0.05 * v
    place(out, sweep(95, 34, 0.4, 0.17), fall, 1.0)
    dirt = lowpass(noise(0.35, seed + 3), 480) * decay_env(n_of(0.35), 0.004, 0.13)
    place(out, dirt, fall, 0.55)
    sigh = voice(0.75, [48 - 2 * v, 38, 26], [(560, 420, 140, 1.0), (1000, 850, 180, 0.5), (2400, 2300, 260, 0.25)], seed + 4, jitter=0.2, shimmer=0.5, breath=0.9)
    sigh = fade(sigh / (np.max(np.abs(sigh)) or 1), 0.06, 0.45)
    place(out, sigh, 0.12, 0.22)
    return finish(out, wet=0.18, rt60=1.0, damp=3000, seed=seed, drive=1.3)


def death_soldier(v):
    seed = 700 + v
    dur = 1.3
    out = silence(dur)
    place(out, burst(0.003, seed, 2500, 10000), 0.0, 0.7)
    place(out, plate(470 + 80 * v, seed + 1, 0.7, 0.25), 0.0, 0.5)
    place(out, jingle(0.45, 60, seed + 2), 0.01, 0.4)
    place(out, plate(610 + 60 * v, seed + 3, 0.6, 0.2), 0.24, 0.4)
    place(out, sweep(100, 36, 0.45, 0.2), 0.27, 1.0)
    dirt = lowpass(noise(0.35, seed + 4), 500) * decay_env(n_of(0.35), 0.004, 0.14)
    place(out, dirt, 0.27, 0.5)
    return finish(out, wet=0.18, rt60=1.0, damp=3200, seed=seed, drive=1.2)


def death_hero():
    seed = 800
    dur = 5.5
    out = silence(dur)
    place(out, death_soldier(1), 0.0, 0.9)
    place(out, sweep(62, 28, 1.6, 0.7), 0.27, 0.9)
    count = n_of(4.6)
    t = times(count)
    drone = np.sin(2 * np.pi * 55 * t) + 0.8 * np.sin(2 * np.pi * 58.3 * t) + 0.5 * np.sin(2 * np.pi * 82.4 * t) + 0.25 * np.sin(2 * np.pi * 110 * t)
    drone = lowpass(drone, 420)
    swell = np.clip(t / 0.9, 0, 1) ** 2 * np.exp(-np.maximum(t - 1.2, 0) / 1.6)
    place(out, drone * swell, 0.5, 0.45)
    wind = bandpass(noise(4.0, seed + 1), 250, 900) * smooth_random(n_of(4.0), 0.7, seed + 2, 0.2, 1.0)
    place(out, fade(wind, 1.0, 1.8), 0.8, 0.18)
    return finish(out, wet=0.25, rt60=2.0, damp=2400, seed=seed, release=0.6)


def step(v):
    seed = 900 + v
    dur = 0.24
    out = silence(dur)
    heel = lowpass(noise(0.08, seed), 260) * decay_env(n_of(0.08), 0.002, 0.028)
    place(out, heel, 0.0, 0.9)
    place(out, sweep(115 - 4 * v, 70, 0.08, 0.035), 0.0, 0.45)
    sq_len = 0.12
    count = n_of(sq_len)
    fc = np.linspace(1250 + 60 * v, 480, count)
    squelch = svf(noise(sq_len, seed + 1), fc, 2.2) * wet_am(count, seed + 2, 160.0, 0.9)
    squelch *= decay_env(count, 0.006, 0.05)
    place(out, squelch, 0.012, 0.7)
    place(out, jingle(0.05, 5, seed + 3), 0.004, 0.06)
    return finish(out, wet=0.06, rt60=0.5, damp=2600, seed=seed)


def dash(v):
    seed = 1000 + v
    dur = 0.6
    count = n_of(dur)
    t = times(count)
    u = np.maximum(t / 0.1, 1e-6)
    vel = (u ** 2.0) * np.exp(2.0 * (1 - u))
    vel /= vel.max()
    out = svf(noise(dur, seed), 200 + 1200 * vel, 1.1) * vel
    out += lowpass(noise(dur, seed + 1), 220) * vel * 0.8
    slide_len = 0.42
    slide = bandpass(noise(slide_len, seed + 2), 200, 1000) * wet_am(n_of(slide_len), seed + 3, 30.0, 0.8)
    slide *= fade(np.ones(n_of(slide_len)), 0.03, 0.3)
    place(out, slide, 0.05, 0.55)
    place(out, jingle(0.15, 18, seed + 4), 0.0, 0.18)
    return finish(out, wet=0.1, rt60=0.6, damp=2800, seed=seed)


def groan(v):
    seed = 1100 + v
    dur = 1.35 + 0.18 * v
    f0 = [88 + 5 * v, 98 + 4 * v, 84, 70 - 3 * v, 46, 34]
    vowel = [(430 + 20 * v, 610, 110, 1.0), (780, 1020 + 30 * v, 150, 0.55), (2350, 2450, 240, 0.22)]
    g = voice(dur, f0, vowel, seed, jitter=0.035, shimmer=0.22, breath=0.18)
    g = fade(g / (np.max(np.abs(g)) or 1), 0.18, 0.5)
    g = lowpass(g, 2600)
    return finish(g, wet=0.28, rt60=1.3, damp=2400, seed=seed, drive=1.8)


def creak(seconds, seed, f0=22.0):
    count = n_of(seconds)
    f = f0 * (1 + 0.4 * smooth_random(count, 3.0, seed))
    pulses = glottal(f, seed, jitter=0.12, shimmer=0.4, open_q=0.15)
    body = formants(pulses, [(310, 40, 1.0), (720, 60, 0.6), (1550, 120, 0.3)])
    return fade(body / (np.max(np.abs(body)) or 1), 0.05, 0.1)


def rise(v):
    seed = 1200 + v
    dur = 2.0
    out = silence(dur)
    rumble = lowpass(lowpass(noise(1.1, seed), 95), 95)
    rumble /= np.max(np.abs(rumble)) or 1
    rumble *= np.sin(np.pi * np.clip(times(len(rumble)) / 1.1, 0, 1)) ** 1.5
    place(out, rumble, 0.0, 0.9)
    rng = np.random.default_rng(seed)
    crumble = silence(1.1)
    for g in range(70):
        place(crumble, burst(rng.uniform(0.001, 0.008), seed * 13 + g, 300, 3000), rng.uniform(0.05, 0.95), rng.uniform(0.2, 1.0))
    place(out, crumble, 0.0, 0.45)
    for k in range(6):
        place(out, resonant_knock(rng.uniform(900, 2000), 5.0, 0.02, seed * 17 + k), rng.uniform(0.2, 0.9), 0.3)
    place(out, creak(0.45, seed + 3, 20 + 3 * v), 0.3, 0.25)
    g = voice(0.7, [30, 42, 58 + 4 * v, 50], [(480, 600, 120, 1.0), (850, 1000, 160, 0.5), (2400, 2500, 240, 0.2)], seed + 4, jitter=0.12, shimmer=0.35, breath=0.5)
    g = fade(g / (np.max(np.abs(g)) or 1), 0.15, 0.25)
    place(out, g, 0.85, 0.5)
    return finish(out, wet=0.22, rt60=1.1, damp=2600, seed=seed, drive=1.4)


def bubble(hz, tau):
    count = n_of(tau * 5)
    t = times(count)
    f = hz * (1 + 0.9 * (1 - np.exp(-t / (tau * 0.8))))
    phase = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(phase) * decay_env(count, 0.001, tau)


def gurgle(out, seconds, count, seed, at=0.0, lo=180.0, hi=520.0, gain=0.35, wrap=False):
    rng = np.random.default_rng(seed)
    for _ in range(count):
        when = at + rng.uniform(0, seconds)
        bub = bubble(rng.uniform(lo, hi), rng.uniform(0.018, 0.05))
        level = gain * rng.uniform(0.3, 1.0)
        if wrap:
            place_wrap(out, bub, when, level)
        else:
            place(out, bub, when, level)
    return out


def mouth_hit(v):
    seed = 1300 + v
    dur = 1.0
    out = silence(dur)
    place(out, sweep(88 - 5 * v, 34, 0.45, 0.13), 0.0, 1.0)
    slam_len = 0.4
    slam = bandpass(noise(slam_len, seed), 120, 800) * wet_am(n_of(slam_len), seed + 1, 45.0, 0.85)
    slam *= decay_env(n_of(slam_len), 0.003, 0.14)
    place(out, slam, 0.0, 0.9)
    gurgle(out, 0.45, 6 + v, seed + 2, at=0.05)
    out = lowpass(out, 4000)
    return finish(out, wet=0.2, rt60=1.1, damp=2200, seed=seed, drive=2.0)


def mouth_closed():
    seed = 1400
    dur = 6.0
    out = silence(dur)
    place(out, sweep(62, 26, 2.2, 0.65), 0.0, 1.0)
    boom = lowpass(lowpass(noise(2.5, seed), 150), 150)
    boom = boom / (np.max(np.abs(boom)) or 1) * decay_env(n_of(2.5), 0.01, 0.9)
    place(out, boom, 0.0, 0.8)
    tear_len = 1.8
    count = n_of(tear_len)
    fc = 1800 * np.exp(-3.0 * times(count) / tear_len) + 220
    tear = svf(noise(tear_len, seed + 1), fc, 3.0) * wet_am(count, seed + 2, 60.0, 0.9)
    tear *= np.sin(np.pi * np.clip(times(count) / tear_len, 0, 1)) ** 0.8
    place(out, tear, 0.05, 0.6)
    rumble = lowpass(lowpass(noise(3.2, seed + 3), 110), 110)
    rumble = rumble / (np.max(np.abs(rumble)) or 1)
    rumble *= fade(np.ones(n_of(3.2)), 0.4, 2.2)
    place(out, rumble, 0.2, 0.7)
    gurgle(out, 3.0, 40, seed + 4, at=0.3, gain=0.3)
    sigh = voice(1.8, [52, 44, 30, 22], [(520, 380, 130, 1.0), (900, 760, 170, 0.5), (2300, 2200, 260, 0.2)], seed + 5, jitter=0.22, shimmer=0.5, breath=0.9)
    sigh = fade(sigh / (np.max(np.abs(sigh)) or 1), 0.2, 1.1)
    place(out, sigh, 2.3, 0.35)
    return finish(out, wet=0.32, rt60=2.2, damp=2000, seed=seed, drive=1.4)


def bell():
    seed = 1500
    dur = 9.0
    count = n_of(dur)
    t = times(count)
    base = 110.0
    partials = [(0.5, 0.6, 6.0), (1.0, 1.0, 4.0), (1.19, 0.65, 3.0), (1.5, 0.3, 2.2), (2.0, 0.7, 2.0), (2.52, 0.25, 1.4), (3.0, 0.25, 1.1), (4.2, 0.15, 0.7)]
    out = np.zeros(count)
    for ratio, gain, tau in partials:
        hz = base * ratio
        out += gain * 0.55 * np.sin(2 * np.pi * hz * t) * np.exp(-t / tau)
        out += gain * 0.45 * np.sin(2 * np.pi * (hz + 0.35 * ratio) * t) * np.exp(-t / tau)
    out *= np.clip(t / 0.003, 0, 1)
    place(out, burst(0.006, seed, 900, 4000), 0.0, 0.25)
    out = lowpass(out, 2200)
    return finish(out, wet=0.45, rt60=3.2, damp=1800, seed=seed, hp=50, release=3.0)


def chirp_note(f_start, f_end, seconds):
    count = n_of(seconds)
    t = times(count)
    f = np.geomspace(f_start, f_end, count)
    f *= 1.0 + 0.02 * np.sin(2 * np.pi * 34 * t)
    phase = 2 * np.pi * np.cumsum(f) / SR
    env = np.sin(np.pi * np.clip(t / seconds, 0, 1)) ** 1.5
    return np.sin(phase) * env


def birds(v):
    seed = 1600 + v
    rng = np.random.default_rng(seed)
    out = silence(2.2)
    at = 0.05
    base = rng.uniform(2600, 3600)
    for k in range(4 + v):
        length = rng.uniform(0.05, 0.11)
        if k % 2 == 0:
            note = chirp_note(base * 1.45, base * 0.95, length)
        else:
            note = chirp_note(base * 0.9, base * 1.3, length * 0.8)
        place(out, note, at, rng.uniform(0.5, 1.0))
        at += length + rng.uniform(0.04, 0.12)
    for k in range(6):
        place(out, chirp_note(base * 1.2, base * 1.05, 0.025), at + 0.1 + k * 0.035, 0.5)
    out = bandpass(out, 1500, 8000)
    return finish(out, wet=0.35, rt60=1.6, damp=4500, seed=seed, hp=1200)


def circular(fn, x, *args):
    """Filter a loop as if it repeats, so its end meets its start."""
    n = len(x)
    return fn(np.tile(x, 3), *args)[n : 2 * n]


def loop_crossfade(x, seconds):
    f = n_of(seconds)
    body = x[: len(x) - f].copy()
    ramp = np.linspace(0, 1, f)
    body[:f] = x[:f] * np.sin(ramp * np.pi / 2) + x[len(x) - f :] * np.cos(ramp * np.pi / 2)
    return body


def loop_wind():
    seed = 1700
    dur = 26.0
    count = n_of(dur)
    low = lowpass(lowpass(noise(dur, seed), 340), 340)
    low /= np.max(np.abs(low))
    low *= 0.35 + 0.65 * smooth_random(count, 0.18, seed + 1)
    fc = 520 + 380 * smooth_random(count, 0.12, seed + 2)
    whistle = svf(noise(dur, seed + 3), fc, 4.0)
    whistle /= np.max(np.abs(whistle))
    whistle *= smooth_random(count, 0.25, seed + 4) ** 2
    hiss = bandpass(noise(dur, seed + 5), 2000, 5000)
    hiss /= np.max(np.abs(hiss))
    hiss *= smooth_random(count, 0.3, seed + 6) ** 3
    out = low + whistle * 0.35 + hiss * 0.06
    return normalize(loop_crossfade(highpass(out, 30), 2.5), 0.8)


def heartbeat(seed):
    out = silence(0.6)
    lub = sweep(58, 40, 0.3, 0.085)
    lub += lowpass(noise(0.3, seed), 120) * decay_env(n_of(0.3), 0.005, 0.06) * 2.0
    dub = sweep(70, 48, 0.25, 0.065)
    place(out, lub, 0.0, 1.0)
    place(out, dub, 0.27, 0.7)
    wet_len = 0.3
    wet = bandpass(noise(wet_len, seed + 1), 150, 600) * wet_am(n_of(wet_len), seed + 2, 50.0, 0.9)
    wet *= decay_env(n_of(wet_len), 0.004, 0.1)
    place(out, wet, 0.0, 0.5)
    place(out, wet * 0.7, 0.27, 0.35)
    return out


def loop_pulse():
    seed = 1800
    beat = 60.0 / 46.0
    beats = 8
    dur = beat * beats
    count = n_of(dur)
    out = np.zeros(count)
    for b in range(beats):
        place_wrap(out, heartbeat(seed + b), b * beat, 1.0 if b % 4 != 3 else 0.85)
    t = times(count)
    cycles = [round(f * dur) / dur for f in (49.0, 51.9, 73.4)]
    drone = np.sin(2 * np.pi * cycles[0] * t) + 0.8 * np.sin(2 * np.pi * cycles[1] * t) + 0.35 * np.sin(2 * np.pi * cycles[2] * t)
    phase = (t % beat) / beat
    breathe = 0.7 + 0.3 * np.cos(2 * np.pi * phase)
    out += circular(lowpass, drone, 220) * breathe * 0.22
    gurgle(out, dur, 26, seed + 50, lo=160, hi=420, gain=0.12, wrap=True)
    out = reverb(out, 0.25, rt60=1.4, damp=1600, seed=seed, wrap=True)
    return normalize(circular(highpass, out, 25), 0.85)


def loop_fire():
    seed = 1900
    dur = 9.0
    count = n_of(dur)
    bed = lowpass(lowpass(noise(dur, seed), 280), 280)
    bed /= np.max(np.abs(bed))
    bed *= 0.55 + 0.45 * smooth_random(count, 1.6, seed + 1)
    roar = bandpass(noise(dur, seed + 2), 150, 600)
    roar /= np.max(np.abs(roar))
    roar *= smooth_random(count, 0.8, seed + 3) ** 2
    crackle = np.zeros(count)
    rng = np.random.default_rng(seed + 4)
    for g in range(220):
        place_wrap(crackle, burst(rng.uniform(0.0006, 0.004), seed * 23 + g, 1500, 9000), rng.uniform(0, dur), rng.uniform(0.1, 1.0) ** 3)
    pops = np.zeros(count)
    for g in range(26):
        place_wrap(pops, resonant_knock(rng.uniform(500, 1400), 3.0, rng.uniform(0.006, 0.015), seed * 29 + g, 0.04), rng.uniform(0, dur), rng.uniform(0.4, 1.0))
    out = bed * 0.6 + roar * 0.25 + crackle * 0.5 + pops * 0.35
    return normalize(circular(highpass, out, 35), 0.8)


SOUNDS = [
    ("swing_light", 4, lambda v: swing(v, False)),
    ("swing_heavy", 3, lambda v: swing(v, True)),
    ("swipe", 3, swipe),
    ("rasp", 3, rasp),
    ("flesh_light", 4, lambda v: flesh(v, False)),
    ("flesh_heavy", 3, lambda v: flesh(v, True)),
    ("armor", 4, armor),
    ("death_undead", 4, death_undead),
    ("death_soldier", 2, death_soldier),
    ("death_hero", 1, lambda v: death_hero()),
    ("step", 6, step),
    ("dash", 2, dash),
    ("groan", 5, groan),
    ("rise", 3, rise),
    ("mouth_hit", 3, mouth_hit),
    ("mouth_closed", 1, lambda v: mouth_closed()),
    ("bell", 1, lambda v: bell()),
    ("birds", 3, birds),
    ("loop_wind", 1, lambda v: loop_wind()),
    ("loop_pulse", 1, lambda v: loop_pulse()),
    ("loop_fire", 1, lambda v: loop_fire()),
]


def write_wav(path, x):
    rng = np.random.default_rng(len(x))
    dither = (rng.random(len(x)) - rng.random(len(x))) / 32768.0
    pcm = np.clip(np.round((x + dither) * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def stats(x):
    peak = np.max(np.abs(x))
    rms = np.sqrt(np.mean(x ** 2))
    win = n_of(0.1)
    loud = rms
    if len(x) >= win:
        loud = np.sqrt(np.max(np.convolve(x ** 2, np.ones(win) / win, mode="valid")))
    return peak, rms, loud


def db(a):
    return 20 * np.log10(max(a, 1e-9))


def sheet(rows, path):
    from PIL import Image, ImageDraw

    width, height, label = 900, 90, 200
    canvas = Image.new("L", (label + width, height * len(rows)), 0)
    draw = ImageDraw.Draw(canvas)
    for i, (name, x) in enumerate(rows):
        f, _, s = signal.spectrogram(x, SR, nperseg=1024, noverlap=768)
        s = 10 * np.log10(s[f <= 12000] + 1e-12)
        s = np.clip((s - (s.max() - 80)) / 80, 0, 1)
        img = Image.fromarray((s[::-1] * 255).astype(np.uint8)).resize((width, height - 4))
        canvas.paste(img, (label, i * height + 2))
        draw.text((6, i * height + 6), "%s  %.2fs" % (name, len(x) / SR), fill=255)
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    canvas.save(path)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--sheet")
    parser.add_argument("--only", help="comma-separated sound names")
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    only = set(args.only.split(",")) if args.only else None
    rows = []
    print("%-20s %6s %8s %8s %8s" % ("file", "sec", "peak", "rms", "loud"))
    for name, variants, make in SOUNDS:
        if only and name not in only:
            continue
        for v in range(variants):
            x = make(v)
            file = "%s_%02d" % (name, v + 1)
            write_wav(os.path.join(args.out, file + ".wav"), x)
            peak, rms, loud = stats(x)
            print("%-20s %6.2f %8.1f %8.1f %8.1f" % (file, len(x) / SR, db(peak), db(rms), db(loud)))
            rows.append((file, x))
    if args.sheet:
        sheet(rows, args.sheet)
        print("sheet " + args.sheet)


if __name__ == "__main__":
    main()
