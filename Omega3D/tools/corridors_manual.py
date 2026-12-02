import json, sys
from collections import deque
ns = {'__name__': 'lib'}
exec(open('Omega3D/tools/carve2.py').read(), ns)
g = ns['g']; th = ns['th']; P = ns['P']; W = ns['W']; H = ns['H']; j = ns['j']
areas = ns['areas']; spawn = ns['spawn']; legal = ns['legal']; walk = ns['walk']
bfs = ns['bfs']; room_floor = ns['room_floor']; single_cuts = ns['single_cuts']
added = ns['added']


def segs_of(pts):
    return pts

def h(y, x0, x1, gaps=()):
    out = []
    for x in range(min(x0, x1), max(x0, x1) + 1):
        if any(a <= x <= b for (a, b) in gaps): continue
        out.append((x, y))
    return out

def v(x, y0, y1, gaps=()):
    out = []
    for y in range(min(y0, y1), max(y0, y1) + 1):
        if any(a <= y <= b for (a, b) in gaps): continue
        out.append((x, y))
    return out

PLAN = {
 'production': [
    h(22, 27, 44, [(33, 35), (41, 43)]),
    h(27, 26, 50, [(30, 32), (45, 47)]),
    v(38, 24, 26),
    v(48, 24, 26),
    v(29, 29, 31),
    v(43, 29, 31),
    v(53, 24, 26),
 ],
 'genhall': [
    h(81, 63, 104, [(70, 72), (87, 89), (97, 99)]),
    v(76, 77, 80),
    v(95, 82, 86),
    v(68, 82, 85),
    v(84, 75, 76),
 ],
 'coldstore': [
    v(138, 76, 79),
    v(126, 81, 84),
    v(146, 81, 86),
    h(83, 120, 133, [(127, 129)]),
    v(155, 71, 74),
    h(72, 143, 148),
 ],
}

def carve(name, plan, heal_limit=40):
    x0, y0, w, hh = areas[name]
    for cells in plan:
        cells = [c for c in cells if x0 <= c[0] < x0 + w and y0 <= c[1] < y0 + hh]
        if not cells: continue
        ok = all(legal(*c) for c in cells)
        if not ok:
            cells = [c for c in cells if legal(*c)]
            if not cells: continue
        before = set(bfs(spawn))
        for (x, y) in cells: g[y][x] = 1
        keep = before - set(cells)
        now = bfs(spawn)
        if keep - now:
            for (x, y) in cells: g[y][x] = 0
            print(f'  {name}: refused seg at {cells[0]}..{cells[-1]} (cuts the route)')
            continue
        added.extend(cells)
    cuts = single_cuts(name, room_floor(name))
    return cuts


def heal_new(name, before_cuts, limit=12):
    """remove the walls that create NEW single-corridor tiles (pre-existing ones stay as they were)"""
    cuts = single_cuts(name, room_floor(name))
    for _ in range(limit):
        new = [t for t in cuts if t not in before_cuts]
        if not new: break
        fixed = False
        for t in new:
            for (dx, dy) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (t[0] + dx, t[1] + dy)
                if q not in added: continue
                g[q[1]][q[0]] = 0
                now = single_cuts(name, room_floor(name))
                if len(now) < len(cuts):
                    added.remove(q); cuts = now; fixed = True; break
                g[q[1]][q[0]] = 1
            if fixed: break
        if not fixed: break
    return cuts


def heal(name, base_cuts, limit=8):
    """drop the walls that turn a 2-route room into a single corridor"""
    cuts = single_cuts(name, room_floor(name))
    for _ in range(limit):
        if len(cuts) <= base_cuts: break
        fixed = False
        for t in cuts:
            for (dx, dy) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (t[0] + dx, t[1] + dy)
                if q not in added: continue
                g[q[1]][q[0]] = 0
                now = single_cuts(name, room_floor(name))
                if len(now) < len(cuts):
                    added.remove(q); cuts = now; fixed = True; break
                g[q[1]][q[0]] = 1
            if fixed: break
        if not fixed: break
    return cuts

if __name__ == '__main__':
    write = '--write' in sys.argv
    base_cuts = {}
    for n in PLAN:
        base_cuts[n] = len(single_cuts(n, room_floor(n)))
    print('baseline cuts', base_cuts)
    out = {}
    for n, plan in PLAN.items():
        before = set(single_cuts(n, room_floor(n)))
        cuts = carve(n, plan)
        cuts = heal_new(n, before)
        out[n] = (len(added), len(room_floor(n)), len(cuts))
        print(f'{n}: walls_total={len(added)} floor={len(room_floor(n))} single_cut_tiles={len(cuts)} (baseline {base_cuts[n]})')
    if write:
        json.dump(j, open('Assets/MXMortem/Resources/mx_map.json', 'w'), separators=(',', ':'))
        print('written')
