import argparse
import json
import os
import re
import subprocess
import sys

sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EDGE_PATHS = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
]
W, H = 1920, 1080

MEASURE = """
<script>
document.fonts.ready.then(function () {
  var safe = %d, sec = document.querySelector('section'), out = [];
  var all = sec.querySelectorAll('p,h1,h2,h3,li,td,th,img,.tile,.sw');
  for (var i = 0; i < all.length; i++) {
    var el = all[i], r = el.getBoundingClientRect();
    if (getComputedStyle(el).position === 'absolute' && el.tagName === 'IMG') { continue; }
    if (r.bottom > %d - safe + 0.5 || r.right > %d - safe + 0.5 || r.left < safe - 0.5 || r.top < safe - 0.5) {
      var t = (el.textContent || el.getAttribute('alt') || '').trim().slice(0, 40);
      out.push(el.tagName + ' [' + Math.round(r.left) + ',' + Math.round(r.top) + ',' + Math.round(r.right) + ',' + Math.round(r.bottom) + '] ' + t);
    }
  }
  var pre = document.createElement('pre');
  pre.id = 'measure';
  pre.textContent = JSON.stringify(out);
  document.body.appendChild(pre);
});
</script>
"""


def edge():
    for p in EDGE_PATHS:
        if os.path.exists(p):
            return p
    return None


def asset_problem(local):
    root = os.path.normcase(os.path.realpath(ROOT))
    path = os.path.normcase(os.path.realpath(os.path.join(ROOT, local)))
    try:
        inside = path != root and os.path.commonpath([root, path]) == root
    except ValueError:
        inside = False
    if not inside:
        return "points outside the repo"
    if not os.path.exists(path):
        return "is not in the repo"
    if not os.path.isfile(path):
        return "is not a file"
    if os.path.relpath(path, root).split(os.sep)[0] == "artifacts":
        return "sits in the ignored Artifacts folder"
    return None


def page(slide, css, faces, assets, script):
    def sub(m):
        local = assets.get(m.group(0))
        return "file:///" + os.path.join(ROOT, local).replace("\\", "/") if local else m.group(0)
    body = re.sub(r"/_blob/[0-9a-f]{32}", sub, slide)
    body = re.sub(r"<aside>.*?</aside>", "", body, flags=re.S)
    links = "".join('<link rel="stylesheet" href="%s">' % f["href"] for f in faces.values())
    frame = ("html,body{margin:0;background:#000;} section{position:relative;width:%dpx;height:%dpx;"
             "overflow:hidden;} #measure{position:absolute;left:0;top:%dpx;}" % (W, H, H + 20))
    return ("<!DOCTYPE html><html><head><meta charset='utf-8'>" + links + "<style>" + css + frame +
            "</style></head><body>" + body + script + "</body></html>")


def sheets(out, ids):
    from PIL import Image, ImageDraw
    tw, th, cols, per = 640, 360, 3, 9
    made = []
    for start in range(0, len(ids), per):
        chunk = ids[start:start + per]
        rows = (len(chunk) + cols - 1) // cols
        sheet = Image.new("RGB", (tw * cols, (th + 24) * rows), "white")
        draw = ImageDraw.Draw(sheet)
        for i, sid in enumerate(chunk):
            x, y = (i % cols) * tw, (i // cols) * (th + 24)
            draw.text((x + 6, y + 6), sid, fill="black")
            png = os.path.join(out, sid + ".png")
            if os.path.exists(png):
                with Image.open(png) as im:
                    sheet.paste(im.convert("RGB").resize((tw, th), Image.LANCZOS), (x, y + 24))
        dest = os.path.join(out, "sheet-%02d.jpg" % (start // per + 1))
        sheet.save(dest, "JPEG", quality=80)
        made.append(dest)
    return made


def main():
    ap = argparse.ArgumentParser(description="Render every slide of docs/deck in headless Edge, flag text outside the safe area and write contact sheets. Exit 0 when no slide overflows, 1 when one does or fails to render, 2 when Edge is missing or an asked slide id is not in the deck, 3 when a slide uses an image that assets.json does not map to a file in the repo. Needs Pillow and Microsoft Edge; asset paths come from <deck>/assets.json.")
    ap.add_argument("ids", nargs="*")
    ap.add_argument("--deck", default=os.path.join(ROOT, "docs", "deck"))
    ap.add_argument("--out", default=os.path.join(ROOT, "Artifacts", "deck"))
    ap.add_argument("--safe", type=int, default=128)
    ap.add_argument("--no-sheets", action="store_true")
    a = ap.parse_args()
    exe = edge()
    if not exe:
        print("Microsoft Edge not found")
        return 2
    deck = json.load(open(os.path.join(a.deck, "deck.json"), encoding="utf-8"))
    css = open(os.path.join(a.deck, "deck.css"), encoding="utf-8").read()
    ap_path = os.path.join(a.deck, "assets.json")
    assets = json.load(open(ap_path, encoding="utf-8")) if os.path.exists(ap_path) else {}
    os.makedirs(a.out, exist_ok=True)
    unknown = [s for s in a.ids if s not in deck["order"]]
    if unknown:
        print("not in deck.json order: " + ", ".join(unknown))
        return 2
    ids = [s for s in deck["order"] if not a.ids or s in a.ids]
    if not ids:
        print("no slides to check")
        return 2
    missing = []
    for sid in ids:
        text = open(os.path.join(a.deck, "slides", sid + ".html"), encoding="utf-8").read()
        for blob in sorted(set(re.findall(r"/_blob/[0-9a-f]{32}", text))):
            local = assets.get(blob)
            if not local:
                missing.append(sid + "  " + blob + "  has no entry in assets.json")
                continue
            problem = asset_problem(local)
            if problem:
                missing.append(sid + "  " + blob + "  " + local + " " + problem)
    for line in missing:
        print("MISSING  " + line)
    script = MEASURE % (a.safe, H, W)
    common = [exe, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files",
              "--user-data-dir=" + os.path.join(a.out, "edge-profile"), "--virtual-time-budget=6000"]
    bad = 0
    for sid in ids:
        slide = open(os.path.join(a.deck, "slides", sid + ".html"), encoding="utf-8").read()
        shot_html = os.path.join(a.out, sid + ".html")
        meas_html = os.path.join(a.out, sid + "-measure.html")
        open(shot_html, "w", encoding="utf-8").write(page(slide, css, deck["faces"], assets, ""))
        open(meas_html, "w", encoding="utf-8").write(page(slide, css, deck["faces"], assets, script))
        png = os.path.join(a.out, sid + ".png")
        if os.path.exists(png):
            os.remove(png)
        shot = subprocess.run(common + ["--window-size=%d,%d" % (W, H), "--screenshot=" + png,
                                        "file:///" + shot_html.replace("\\", "/")], capture_output=True, timeout=120)
        measured = subprocess.run(common + ["--dump-dom", "file:///" + meas_html.replace("\\", "/")],
                                  capture_output=True, timeout=120)
        dom = measured.stdout.decode("utf-8", "replace")
        m = re.search(r'<pre id="measure">(.*?)</pre>', dom, re.S)
        found = json.loads(m.group(1).replace("&quot;", '"').replace("&amp;", "&")) if m and measured.returncode == 0 else ["no measurement"]
        if shot.returncode != 0 or not os.path.exists(png) or os.path.getsize(png) == 0:
            found = found + ["no screenshot"]
        if found:
            bad += 1
        print(("OVER  " if found else "ok    ") + sid + ("  " + " | ".join(found) if found else ""))
    if not a.no_sheets:
        for s in sheets(a.out, ids):
            print("sheet " + s)
    print("%d of %d slides outside the safe area" % (bad, len(ids)))
    if missing:
        print("%d images without a file in the repo" % len(missing))
        return 3
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
