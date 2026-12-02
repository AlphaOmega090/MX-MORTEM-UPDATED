import json, sys
from collections import deque

R = 'Assets/MXMortem/Resources/'
src = open('Omega3D/tools/corridor.py').read()
ns = {}
exec(src, ns)
g = ns['g']; th = ns['th']; P = ns['P']; W = ns['W']; H = ns['H']; j = ns['j']
HARD = ns['HARDSET']; PROPSET = ns['PROPSET']
areas = j['areas']
spawn = tuple(j['spawn'])


def legal(x, y):
    """free to wall with 1-tile clearance around every protected tile"""
    if not (0 <= x < W and 0 <= y < H): return False
    if g[y][x] != 0 or (x, y) in PROPSET or (x, y) in HARD: return False
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            if (x + dx, y + dy) in HARD: return False
    return True


def walk(x, y):
    return 0 <= x < W and 0 <= y < H and g[y][x] != 1 and th[y][x] != 19


def bfs(seed, keep=None):
    if not walk(*seed): return set()
    seen = {seed}; q = deque([seed])
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (x + dx, y + dy)
            if n in seen or not walk(*n): continue
            if keep and n not in keep: continue
            seen.add(n); q.append(n)
    return seen


def room_floor(name):
    x0, y0, w, h = areas[name]
    return [(x, y) for y in range(y0, y0 + h) for x in range(x0, x0 + w) if walk(x, y)]


def single_cuts(name, tiles):
    """open tiles inside the room whose removal splits it: a corridor with only one way round"""
    ts = set(tiles)
    seed = next(iter(ts))
    total = len(bfs(seed, ts))
    out = []
    for t in tiles:
        if g[t[1]][t[0]] != 0: continue
        sub = ts - {t}
        if not sub: continue
        n = len(bfs(seed if seed != t else next(iter(sub)), sub))
        if n != total - 1: out.append(t)
    return out


added = []


def add_rect(x0, y0, w, h, base=None):
    cells = [(x, y) for y in range(y0, y0 + h) for x in range(x0, x0 + w)]
    for (x, y) in cells:
        if not legal(x, y): return 0
    # keep a 2-tile clear corridor all the way round the block: never hug an existing wall
    for y in range(y0 - 2, y0 + h + 2):
        for x in range(x0 - 2, x0 + w + 2):
            if not (0 <= x < W and 0 <= y < H): return 0
            if g[y][x] == 1 or th[y][x] == 19: return 0
    before = bfs(spawn)
    for (x, y) in cells: g[y][x] = 1
    now = bfs(spawn)
    keep = set(before) - set(cells)
    if keep - now:
        for (x, y) in cells: g[y][x] = 0
        return 0
    added.extend(cells)
    return len(cells)


def hashf(x, y, s):
    h = (x * 73856093) ^ (y * 19349663) ^ (s * 83492791)
    h &= 0x7fffffff
    h ^= h >> 13
    h = (h * 1274126177) & 0x7fffffff
    return h / 0x7fffffff


def islands(name, cap=120, moat=3):
    """free-standing wall blocks with a 4-tile moat, so every one of them has a route round both sides"""
    x0, y0, w, h = areas[name]
    base = bfs(spawn)
    reserv = set()
    made = 0
    cells = []
    spots = [(rx, ry) for ry in range(y0 + 2, y0 + h - 3) for rx in range(x0 + 2, x0 + w - 3)]
    spots.sort(key=lambda q: hashf(q[0], q[1], 3))
    start = len(added)
    for (rx, ry) in spots:
            if (rx, ry) in reserv: continue
            if len(added) - start >= cap: break
            hh = hashf(rx, ry, 7)
            bw = 2 + int(hh * 4) % 3
            bh = 2 + int(hashf(ry, rx, 11) * 4) % 3
            bw = min(bw, x0 + w - 2 - rx); bh = min(bh, y0 + h - 2 - ry)
            if bw < 2 or bh < 2: continue
            if rx + bw > x0 + w - 2 or ry + bh > y0 + h - 2: continue
            got = add_rect(rx, ry, bw, bh, base)
            if not got: continue
            made += 1
            cells.append((rx, ry, bw, bh))
            for yy in range(ry - moat - 1, ry + bh + moat):
                for xx in range(rx - moat - 1, rx + bw + moat):
                    reserv.add((xx, yy))
    return made, cells


def spurs(name, moat=2, cap=90):
    """walls grown inwards from an existing wall: they make the path wind without sealing anything"""
    x0, y0, w, h = areas[name]
    start = len(added)
    best = []
    for x in range(x0 + 1, x0 + w - 1):
        for (y, dy) in ((y0, 1), (y0 + h - 1, -1)):
            run = []
            y2 = y + dy
            while y0 <= y2 < y0 + h and legal(x, y2) and len(run) < 7:
                run.append((x, y2)); y2 += dy
            if len(run) >= 4: best.append((len(run), x, y, dy, run))
    for y in range(y0 + 1, y0 + h - 1):
        for (x, dx) in ((x0, 1), (x0 + w - 1, -1)):
            run = []
            x2 = x + dx
            while x0 <= x2 < x0 + w and legal(x2, y) and len(run) < 7:
                run.append((x2, y)); x2 += dx
            if len(run) >= 4: best.append((len(run), x, y, dx, run))
    best.sort(key=lambda q: -q[0])
    made = 0
    for (ln, x, y, d, run) in best:
        if len(added) - start >= cap: break
        take = run[:max(3, ln - 2)]
        cells = take
        # the side aisles must stay clear so a second route survives
        ok = True
        for (cx, cy) in cells:
            for (ax, ay) in ((1, 0), (-1, 0)) if run[0][0] == run[-1][0] else ((0, 1), (0, -1)):
                for k in (1, 2):
                    nx, ny = cx + ax * k, cy + ay * k
                    if not (0 <= nx < W and 0 <= ny < H): ok = False
                    elif g[ny][nx] == 1 or (nx, ny) in PROPSET: ok = False
        if not ok: continue
        for (cx, cy) in cells: g[cy][cx] = 1
        before = set(bfs(spawn))
        keep = before - set(cells)
        now = bfs(spawn)
        if keep - now:
            for (cx, cy) in cells: g[cy][cx] = 0
            continue
        added.extend(cells); made += 1
    return made


if __name__ == '__main__':
    write = '--write' in sys.argv
    def heal(name, base_cuts, limit=60):
        tiles = room_floor(name)
        cuts = single_cuts(name, tiles)
        for _ in range(limit):
            if len(cuts) <= base_cuts: break
            fixed = False
            for t in cuts:
                nb = [(t[0] + dx, t[1] + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
                cand = [q for q in nb if q in added]
                if not cand: continue
                g[t[1]][t[0]] = 0
                for (x, y) in [t]:
                    pass
                for q in cand:
                    g[q[1]][q[0]] = 0
                    if len(single_cuts(name, room_floor(name))) < len(cuts):
                        added.remove(q); fixed = True; break
                    g[q[1]][q[0]] = 1
                if fixed: break
                g[t[1]][t[0]] = 1
            if not fixed: break
            cuts = single_cuts(name, room_floor(name))
        return cuts
    report = {}
    base_cuts = {n: len(single_cuts(n, room_floor(n))) for n in ('production', 'genhall', 'coldstore')}
    print('baseline single-cut tiles:', base_cuts)
    for name in ('production', 'genhall', 'coldstore'):
        made, cells = islands(name, cap=int(len(room_floor(name)) * 0.26))
        sp = spurs(name)
        tiles = room_floor(name)
        cuts = single_cuts(name, tiles)
        if '--heal' in sys.argv:
            cuts = heal(name, base_cuts[name])
        report[name] = (made, len(added), len(tiles), len(cuts), cells)
        print(f'{name}: islands={made} spurs={sp} walls_so_far={len(added)} room_floor={len(tiles)} single_cut_tiles={len(cuts)} {sorted(cuts)[:6]}')
        for c in cells: print('   island', c)
    if write:
        print('writing', len(added), 'wall tiles')
        json.dump(j, open(R + 'mx_map.json', 'w'), separators=(',', ':'))
