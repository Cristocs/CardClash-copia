import math
import os
W, H = 1100, 1010
FILL = "#ffffc4"
F = "font-family='Arial, Helvetica, sans-serif'"
out = []
def add(s): out.append(s)

CX, RX, RY = 520, 95, 30
rows = [
    ("Create Account", ["P"], None),
    ("Create Deck", ["P"], ["Build a deck from cards.", "Check if the deck is legal", "in a format."]),
    ("Register for Tournament", ["P"], ["Browse open tournaments.", "Sign up with a legal deck.", "Withdraw from a tournament."]),
    ("Manage Tournaments", ["A"], ["Create tournaments.", "End a tournament and", "show the final standings."]),
    ("Start Round", ["A"], ["Generate Swiss pairings", "for the next round."]),
    ("Report Match Result", ["P", "A"], None),
    ("Manage Trade Listings", ["P"], ["Publish, edit and close", "listings.", "Browse open listings."]),
    ("Trade a Card", ["P"], ["Make an offer on a listing.", "Accept or decline offers.", "Confirm or cancel a swap."]),
]
Y0, DY = 95, 112
actors = {"A": (85, 640, "Admin"), "P": (250, 430, "Player")}

# frame
add(f"<rect x='14' y='14' width='{W-28}' height='{H-28}' fill='white' stroke='black' stroke-width='1'/>")
add("<path d='M14 14 H64 V34 L54 44 H14 Z' fill='white' stroke='black' stroke-width='1'/>")
add(f"<text x='24' y='35' {F} font-size='15' font-weight='bold'>uc</text>")

def edge_pt(cx, cy, tx, ty):
    a = math.atan2(ty - cy, tx - cx)
    return cx + RX * math.cos(a), cy + RY * math.sin(a)

lines, shapes = [], []
for i, (name, who, note) in enumerate(rows):
    cy = Y0 + i * DY
    for k in who:
        ax, ay, _ = actors[k]
        sx, sy = ax + 26, ay - 18
        ex, ey = edge_pt(CX, cy, sx, sy)
        lines.append(f"<line x1='{sx}' y1='{sy}' x2='{ex:.1f}' y2='{ey:.1f}' stroke='black' stroke-width='1'/>")
    shapes.append(f"<ellipse cx='{CX}' cy='{cy}' rx='{RX}' ry='{RY}' fill='{FILL}' stroke='black' stroke-width='1.6'/>")
    words = name.split()
    if len(name) > 14:
        # split into two lines as balanced as possible
        best = min(range(1, len(words)), key=lambda j: abs(len(' '.join(words[:j])) - len(' '.join(words[j:]))))
        ls = [' '.join(words[:best]), ' '.join(words[best:])]
    else:
        ls = [name]
    for j, l in enumerate(ls):
        ty = cy + 5 + (j - (len(ls) - 1) / 2) * 19
        shapes.append(f"<text x='{CX}' y='{ty:.1f}' {F} text-anchor='middle' font-size='15' font-weight='bold'>{l}</text>")
    if note:
        nx, nw = 860, 200
        nh = 14 + 19 * len(note)
        ny = cy - nh / 2
        lines.append(f"<line x1='{CX+RX}' y1='{cy}' x2='{nx}' y2='{cy}' stroke='black' stroke-width='1' stroke-dasharray='6,5'/>")
        shapes.append(f"<path d='M{nx} {ny} H{nx+nw-12} L{nx+nw} {ny+12} V{ny+nh} H{nx} Z' fill='{FILL}' stroke='black' stroke-width='1'/>")
        shapes.append(f"<path d='M{nx+nw-12} {ny} V{ny+12} H{nx+nw}' fill='none' stroke='black' stroke-width='1'/>")
        for j, l in enumerate(note):
            shapes.append(f"<text x='{nx+6}' y='{ny+20+19*j}' {F} font-size='14'>{l}</text>")

# admin note (VIA: admin acts in the role of player)
an = ["Admin takes part in", "tournaments and trades", "in the role of Player."]
ax, ay, _ = actors["A"]
nx, ny, nw, nh = 30, 800, 185, 14 + 19 * 3
lines.append(f"<line x1='{ax}' y1='{ay+70}' x2='{nx+90}' y2='{ny}' stroke='black' stroke-width='1' stroke-dasharray='6,5'/>")
shapes.append(f"<path d='M{nx} {ny} H{nx+nw-12} L{nx+nw} {ny+12} V{ny+nh} H{nx} Z' fill='{FILL}' stroke='black' stroke-width='1'/>")
shapes.append(f"<path d='M{nx+nw-12} {ny} V{ny+12} H{nx+nw}' fill='none' stroke='black' stroke-width='1'/>")
for j, l in enumerate(an):
    shapes.append(f"<text x='{nx+6}' y='{ny+20+19*j}' {F} font-size='14'>{l}</text>")

def actor(x, y, label):
    s = []
    s.append(f"<circle cx='{x}' cy='{y-42}' r='12' fill='{FILL}' stroke='black' stroke-width='2.2'/>")
    s.append(f"<line x1='{x}' y1='{y-30}' x2='{x}' y2='{y+8}' stroke='black' stroke-width='2.2'/>")
    s.append(f"<line x1='{x-20}' y1='{y-16}' x2='{x+20}' y2='{y-16}' stroke='black' stroke-width='2.2'/>")
    s.append(f"<line x1='{x}' y1='{y+8}' x2='{x-18}' y2='{y+34}' stroke='black' stroke-width='2.2'/>")
    s.append(f"<line x1='{x}' y1='{y+8}' x2='{x+18}' y2='{y+34}' stroke='black' stroke-width='2.2'/>")
    s.append(f"<text x='{x}' y='{y+54}' {F} font-size='15' font-weight='bold' text-anchor='middle'>{label}</text>")
    return s

for k, (x, y, l) in actors.items():
    shapes += actor(x, y, l)

svg = f"<svg xmlns='http://www.w3.org/2000/svg' width=\"{W}\" height=\"{H}\" viewBox='0 0 {W} {H}'><rect width='{W}' height='{H}' fill='white'/>" + "".join(out + lines + shapes) + "</svg>"
open(os.path.join(os.path.dirname(__file__), 'usecase.svg'), 'w').write(svg)
