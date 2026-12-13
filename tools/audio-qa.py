import argparse
import os
import sys
import wave

import numpy as np
from PIL import Image, ImageDraw

sys.stdout.reconfigure(encoding="utf-8")
FLOOR_DB = -60.0
WINDOW_S = 0.05


def load(path):
    with wave.open(path, "rb") as w:
        channels, width, rate, frames = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
        raw = w.readframes(frames)
    if width != 2:
        raise ValueError("only 16-bit PCM is supported, got %d-bit" % (width * 8))
    if len(raw) != frames * channels * width:
        raise ValueError("truncated: the header declares %d bytes of samples, the file holds %d" % (frames * channels * width, len(raw)))
    data = np.frombuffer(raw, dtype="<i2").astype(np.float64)
    if channels > 1:
        data = data[: len(data) - len(data) % channels].reshape(-1, channels)
    else:
        data = data.reshape(-1, 1)
    return data, rate


def db(x):
    return 20.0 * np.log10(np.maximum(x, 1e-6))


def windows_rms(mono, rate, seconds):
    n = max(1, int(rate * seconds))
    count = len(mono) // n
    if count == 0:
        return np.array([np.sqrt(np.mean(mono ** 2)) if len(mono) else 0.0])
    blocks = mono[: count * n].reshape(count, n)
    return np.sqrt(np.mean(blocks ** 2, axis=1))


def measure(data, rate):
    full = 32768.0
    flat = data.reshape(-1)
    mono = data.mean(axis=1) / full
    peak = np.abs(flat).max() / full if flat.size else 0.0
    rms = np.sqrt(np.mean((flat / full) ** 2)) if flat.size else 0.0
    second = windows_rms(mono, rate, 1.0)
    short = windows_rms(mono, rate, WINDOW_S)
    return {
        "seconds": len(data) / float(rate),
        "channels": data.shape[1],
        "rate": rate,
        "peak_db": float(db(peak)),
        "rms_db": float(db(rms)),
        "loudest_second_db": float(db(second.max())) if second.size else FLOOR_DB,
        "clipped": int(np.count_nonzero(np.abs(flat) >= 32767)),
        "dc_pct": float(abs(flat.mean()) / full * 100.0) if flat.size else 0.0,
        "silent_pct": float(np.mean(db(short) < FLOOR_DB) * 100.0) if short.size else 100.0,
    }, mono, short


def ember(v):
    v = np.clip(v, 0.0, 1.0)
    r = np.clip(v * 3.0, 0.0, 1.0)
    g = np.clip(v * 3.0 - 1.0, 0.0, 1.0)
    b = np.clip(v * 3.0 - 2.0, 0.0, 1.0)
    return (np.stack([r, g * 0.85, b * 0.7], axis=-1) * 255.0).astype(np.uint8)


def spectrogram(mono, rate, width, height):
    size, hop = 2048, 512
    if len(mono) < size:
        mono = np.pad(mono, (0, size - len(mono)))
    frames = 1 + (len(mono) - size) // hop
    idx = np.arange(size)[None, :] + hop * np.arange(frames)[:, None]
    spec = np.abs(np.fft.rfft(mono[idx] * np.hanning(size), axis=1))
    mag = db(spec / (size / 4.0))
    freqs = np.fft.rfftfreq(size, 1.0 / rate)
    rows = np.geomspace(30.0, rate / 2.0, height)
    bins = np.clip(np.searchsorted(freqs, rows), 0, len(freqs) - 1)
    cols = np.linspace(0, frames - 1, width).astype(int)
    img = mag[cols][:, bins].T[::-1]
    return ember((img + 90.0) / 90.0)


def picture(path, mono, short, rate, stats, max_peak):
    width, top, bottom = 1600, 220, 380
    im = Image.new("RGB", (width, top + bottom + 24), (14, 12, 10))
    draw = ImageDraw.Draw(im)
    levels = np.clip((db(short) - FLOOR_DB) / -FLOOR_DB, 0.0, 1.0)
    cols = np.linspace(0, len(levels) - 1, width).astype(int)
    for x, i in enumerate(cols):
        h = int(levels[i] * (top - 10))
        hot = db(short[i]) > max_peak - 3.0
        draw.line([(x, top - h), (x, top)], fill=(235, 90, 40) if hot else (200, 170, 120))
    for mark, label in ((-6.0, "-6 dB"), (-20.0, "-20 dB")):
        y = top - int((mark - FLOOR_DB) / -FLOOR_DB * (top - 10))
        draw.line([(0, y), (width, y)], fill=(90, 80, 70))
        draw.text((4, y - 12), label, fill=(160, 150, 140))
    im.paste(Image.fromarray(spectrogram(mono, rate, width, bottom)), (0, top + 4))
    text = "%s  %.1f s  peak %.1f dBFS  rms %.1f dBFS  loudest second %.1f dBFS  clipped %d  silent %.0f%%" % (
        os.path.basename(path), stats["seconds"], stats["peak_db"], stats["rms_db"],
        stats["loudest_second_db"], stats["clipped"], stats["silent_pct"])
    draw.text((6, top + bottom + 6), text, fill=(230, 220, 200))
    return im


def files(paths):
    for p in paths:
        if os.path.isdir(p):
            for n in sorted(os.listdir(p)):
                if n.lower().endswith(".wav"):
                    yield os.path.join(p, n)
        elif p.lower().endswith(".wav"):
            yield p


def main():
    ap = argparse.ArgumentParser(description="Check 16-bit PCM WAV files, such as the sound mix AudioCapture records with -autoaudio. Prints length, peak, RMS, the loudest second, clipped samples, DC offset and the share of silent 50 ms windows. A file fails when it clips, when its peak passes --max-peak dBFS, or when its RMS is under --min-rms dBFS. --png writes a level envelope and spectrogram per file into a folder. Exit 0 when all pass, 1 when one fails, 2 when no WAV was found or a path is neither a folder nor a WAV file. Needs numpy and Pillow.")
    ap.add_argument("paths", nargs="+")
    ap.add_argument("--max-peak", type=float, default=-0.3)
    ap.add_argument("--min-rms", type=float, default=-50.0)
    ap.add_argument("--png")
    a = ap.parse_args()
    for p in a.paths:
        if not os.path.isdir(p) and not (os.path.isfile(p) and p.lower().endswith(".wav")):
            print("no .wav at %s" % p)
            sys.exit(2)
    found = 0
    failed = 0
    for f in files(a.paths):
        found += 1
        try:
            data, rate = load(f)
        except (ValueError, wave.Error, EOFError) as e:
            print("fail   %s: %s" % (f, e))
            failed += 1
            continue
        stats, mono, short = measure(data, rate)
        reasons = []
        if stats["clipped"] > 0:
            reasons.append("%d clipped samples" % stats["clipped"])
        if stats["peak_db"] > a.max_peak:
            reasons.append("peak over %.1f dBFS" % a.max_peak)
        if stats["rms_db"] < a.min_rms:
            reasons.append("rms under %.1f dBFS" % a.min_rms)
        state = "fail" if reasons else "ok"
        failed += 1 if reasons else 0
        print("%-6s %6.1f s  %d ch  %5d Hz  peak %6.1f  rms %6.1f  loudest 1 s %6.1f  clipped %6d  dc %.2f%%  silent %5.1f%%  %s%s" % (
            state, stats["seconds"], stats["channels"], stats["rate"], stats["peak_db"], stats["rms_db"],
            stats["loudest_second_db"], stats["clipped"], stats["dc_pct"], stats["silent_pct"], f,
            ("  (" + ", ".join(reasons) + ")") if reasons else ""))
        if a.png:
            os.makedirs(a.png, exist_ok=True)
            out = os.path.join(a.png, os.path.splitext(os.path.basename(f))[0] + "-audio.png")
            picture(f, mono, short, rate, stats, a.max_peak).save(out)
            print("       picture " + out)
    if found == 0:
        print("no .wav files found")
        sys.exit(2)
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
