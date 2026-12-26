# strokes.py   Turns line icons (SVG, 24 x 24) into a few pen strokes each, which the game then draws with its own marker pen.
#   python3 -I strokes.py sheet <folder with svg> <picture.png>            every icon at once, to choose from
#   python3 -I strokes.py code <folder with svg> <FingerSigns.cs> Name=icon ...   the chosen ones, as code
# The icons are from Tabler Icons, https://github.com/tabler/tabler-icons, MIT licence, Copyright (c) 2020-2026 Pawel Kuna.
import math, re, sys, glob, os

def numbers(text):
    # Flags of an arc may be written without a space after them, so arcs are read by hand.
    return re.findall(r"[-+]?(?:\d*\.\d+|\d+)(?:[eE][-+]?\d+)?", text)

def arc(x1, y1, rx, ry, turn, large, sweep, x2, y2):
    if rx == 0 or ry == 0 or (x1 == x2 and y1 == y2): return [(x2, y2)]
    p = math.radians(turn); c, s = math.cos(p), math.sin(p)
    dx, dy = (x1 - x2) / 2, (y1 - y2) / 2
    a, b = c * dx + s * dy, -s * dx + c * dy
    rx, ry = abs(rx), abs(ry); over = a * a / rx ** 2 + b * b / ry ** 2
    if over > 1: rx *= math.sqrt(over); ry *= math.sqrt(over)
    k = max(0.0, (rx * ry) ** 2 - (rx * b) ** 2 - (ry * a) ** 2) / ((rx * b) ** 2 + (ry * a) ** 2)
    k = math.sqrt(k) * (-1 if large == sweep else 1)
    cx_, cy_ = k * rx * b / ry, -k * ry * a / rx
    cx, cy = c * cx_ - s * cy_ + (x1 + x2) / 2, s * cx_ + c * cy_ + (y1 + y2) / 2
    t1 = math.atan2((b - cy_) / ry, (a - cx_) / rx); t2 = math.atan2((-b - cy_) / ry, (-a - cx_) / rx)
    d = t2 - t1
    if sweep and d < 0: d += 2 * math.pi
    if not sweep and d > 0: d -= 2 * math.pi
    n = max(2, math.ceil(abs(d) / math.radians(30)))
    return [(cx + rx * math.cos(t1 + d * i / n) * c - ry * math.sin(t1 + d * i / n) * s, cy + rx * math.cos(t1 + d * i / n) * s + ry * math.sin(t1 + d * i / n) * c) for i in range(1, n + 1)]

def path(d):
    strokes, line, x, y, sx, sy, last = [], [], 0.0, 0.0, 0.0, 0.0, None
    for letter, rest in re.findall(r"([MmLlHhVvCcSsQqTtAaZz])([^MmLlHhVvCcSsQqTtAaZz]*)", d):
        up = letter.upper(); own = letter != up
        if up == "A":
            v, at = [], 0
            text = rest.replace(",", " ")
            while text[at:].strip():
                for i in range(7):
                    m = re.compile(r"\s*([01])" if i in (3, 4) else r"\s*([-+]?(?:\d*\.\d+|\d+)(?:[eE][-+]?\d+)?)").match(text, at)
                    v.append(float(m.group(1))); at = m.end()
        else: v = [float(n) for n in numbers(rest)]
        if up == "Z":
            if line: line.append((sx, sy)); strokes.append(line); line = [(sx, sy)]
            x, y = sx, sy; continue
        size = {"M": 2, "L": 2, "H": 1, "V": 1, "C": 6, "S": 4, "Q": 4, "T": 2, "A": 7}[up]
        for i in range(0, len(v), size):
            p = v[i:i + size]; ox, oy = (x, y) if own else (0.0, 0.0)
            if up == "M" and i == 0:
                if len(line) > 1: strokes.append(line)
                x, y = p[0] + ox, p[1] + oy; sx, sy = x, y; line = [(x, y)]
            elif up in "ML": x, y = p[0] + ox, p[1] + oy; line.append((x, y))
            elif up == "H": x = p[0] + ox; line.append((x, y))
            elif up == "V": y = p[0] + oy; line.append((x, y))
            elif up == "A":
                pts = arc(x, y, p[0], p[1], p[2], p[3] == 1, p[4] == 1, p[5] + ox, p[6] + oy); line += pts; x, y = p[5] + ox, p[6] + oy
            else:
                q = [(p[j] + ox, p[j + 1] + oy) for j in range(0, size, 2)]
                if up == "S": q = [(2 * x - last[0], 2 * y - last[1]) if last else (x, y)] + q
                if up == "Q": q = [(x + 2 / 3 * (q[0][0] - x), y + 2 / 3 * (q[0][1] - y)), (q[1][0] + 2 / 3 * (q[0][0] - q[1][0]), q[1][1] + 2 / 3 * (q[0][1] - q[1][1])), q[1]]
                for k in range(1, 6):
                    t = k / 5; u = 1 - t
                    line.append(tuple(u ** 3 * a + 3 * u * u * t * b + 3 * u * t * t * c + t ** 3 * e for a, b, c, e in zip((x, y), *q)))
                last = q[1]; x, y = q[2]; continue
            last = None
    if len(line) > 1: strokes.append(line)
    return strokes

def icon(file):
    text = open(file, encoding="utf-8").read(); out = []
    for d in re.findall(r'<path[^>]*\sd="([^"]+)"', text):
        if d.startswith("M0 0h24"): continue
        out += path(d)
    return [[(round(x, 1), round(24 - y, 1)) for x, y in s] for s in out]

if sys.argv[1] == "sheet":
    from PIL import Image, ImageDraw
    files = sorted(glob.glob(sys.argv[2] + "/*.svg")); wide = 12; cell = 130
    sheet = Image.new("RGB", (wide * cell, (len(files) + wide - 1) // wide * cell), (28, 34, 34)); pen = ImageDraw.Draw(sheet)
    for i, f in enumerate(files):
        ox, oy = i % wide * cell + 17, i // wide * cell + 8
        for s in icon(f): pen.line([(ox + x * 4, oy + (24 - y) * 4) for x, y in s], fill=(236, 226, 201), width=7, joint="curve")
        pen.text((ox - 12, oy + 102), os.path.basename(f)[:-4], fill=(232, 172, 62))
    sheet.save(sys.argv[3])
else:
    lines = []
    for one in sys.argv[4:]:
        name, file = one.split("=")
        strokes = " ".join(";".join("%g,%g" % p for p in s) for s in icon(f"{sys.argv[2]}/{file}.svg"))
        lines.append(f'            {{ FingerSign.{name}, "{strokes}" }}, // {file}')
    code = open(sys.argv[3], encoding="utf-8").read(); a = code.index("            // --- strokes.py writes from here"); b = code.index("            // --- to here")
    open(sys.argv[3], "w", encoding="utf-8").write(code[:code.index("\n", a) + 1] + "\n".join(lines) + "\n" + code[b:])
