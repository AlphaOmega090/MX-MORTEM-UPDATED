import json, sys
from collections import deque
R='Assets/MXMortem/Resources/'
j=json.load(open(R+'mx_map.json')); ch=json.load(open(R+'mx_chapters.json'))
g=j['grid']; P=j['props']; th=j['theme']; W,H=j['W'],j['H']
def tiles_protected():
    s=set()
    for c in ch:
        for d in c.get('doors',[]):
            for t in d['tiles']: s.add(tuple(t))
        for p in c.get('puzzles',[]): s.add(tuple(p['tile']))
        for it in c.get('items',[]): s.add(tuple(it[1]))
        for t in c.get('tapes',[]):
            for q in t[1:]: s.add(tuple(q))
        for q in c.get('batteries',[]): s.add(tuple(q))
        for st in c.get('steps',[]):
            if 'at' in st: s.add(tuple(st['at']))
            for q in st.get('reach',[]): s.add(tuple(q))
        for k in ('start','exit'):
            if k in c: s.add(tuple(c[k]))
    for k in ('spawn','exit'): s.add(tuple(j[k]))
    for q in j.get('hooks',[]): s.add((q[0],q[1]))
    for q in j.get('ballpit',[]): s.add(tuple(q))
    for q in j.get('steam',[]): s.add(tuple(q))
    for q in j.get('statues',{}): s.add(tuple(int(v) for v in q.split(',')))
    for q in P: s.add(tuple(int(v) for v in q.split(',')))
    for y in range(H):
        for x in range(W):
            if th[y][x]==19: s.add((x,y))          # vents
            if g[y][x] in (3,4): s.add((x,y))      # doorways
    for d in j.get('decks',[]):
        for y in range(min(d[1],d[3]),max(d[1],d[3])+1):
            for x in range(min(d[0],d[2]),max(d[0],d[2])+1): s.add((x,y))
    for s0 in j.get('stairs',[]):
        for y in range(min(s0[1],s0[3]),max(s0[1],s0[3])+1):
            for x in range(min(s0[0],s0[2]),max(s0[0],s0[2])+1): s.add((x,y))
    return s
PROT=tiles_protected()
def near_prot(x,y,r=2):
    for dy in range(-r,r+1):
        for dx in range(-r,r+1):
            if (x+dx,y+dy) in PROT: return True
    return False
def walkable(x,y):
    if not(0<=x<W and 0<=y<H): return False
    return g[y][x]!=1 and th[y][x]!=19
def bfs(start, blocked=()):
    if not walkable(*start): return set()
    seen={start}; q=deque([start])
    bl=set(blocked)
    while q:
        x,y=q.popleft()
        for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)):
            n=(x+dx,y+dy)
            if n in seen or n in bl: continue
            if not walkable(*n): continue
            seen.add(n); q.append(n)
    return seen
def show(area, title=''):
    x0,y0,w,h=j['areas'][area]
    print(f'--- {area} {x0},{y0} {w}x{h} {title}')
    print('     '+''.join(str(x%10) for x in range(x0,x0+w)))
    for y in range(y0,y0+h):
        row=''
        for x in range(x0,x0+w):
            k=f'{x},{y}'
            if g[y][x]==1: c='#'
            elif k in P: c=P[k][0].upper()
            elif th[y][x]==19: c='v'
            elif (x,y) in PROT: c='!'
            elif near_prot(x,y): c='?'
            else: c='.'
            row+=c
        print(f'{y:4d} '+row)
if __name__=='__main__':
    mode=sys.argv[1] if len(sys.argv)>1 else 'show'
    if mode=='show':
        for a in sys.argv[2:]: show(a); print()

# ---------------------------------------------------------------- shared helpers for the corridor carving
def hard_tiles():
    s=set()
    for c in ch:
        for d in c.get('doors',[]):
            for t in d['tiles']: s.add(tuple(t))
        for p in c.get('puzzles',[]): s.add(tuple(p['tile']))
        for it in c.get('items',[]): s.add(tuple(it[1]))
        for t in c.get('tapes',[]):
            for q in t[1:]: s.add(tuple(q))
        for q in c.get('batteries',[]): s.add(tuple(q))
        for st in c.get('steps',[]):
            if 'at' in st: s.add(tuple(st['at']))
            for q in st.get('reach',[]): s.add(tuple(q))
        for k in ('start','exit'):
            if k in c: s.add(tuple(c[k]))
    for k in ('spawn','exit'): s.add(tuple(j[k]))
    for q in j.get('hooks',[]): s.add((q[0],q[1]))
    for q in j.get('ballpit',[]): s.add(tuple(q))
    for q in j.get('steam',[]): s.add(tuple(q))
    for q in j.get('statues',{}): s.add(tuple(int(v) for v in q.split(',')))
    for y in range(H):
        for x in range(W):
            if th[y][x]==19: s.add((x,y))
            if g[y][x] in (3,4): s.add((x,y))
    for d in j.get('decks',[]):
        for y in range(min(d[1],d[3]),max(d[1],d[3])+1):
            for x in range(min(d[0],d[2]),max(d[0],d[2])+1): s.add((x,y))
    for s0 in j.get('stairs',[]):
        for y in range(min(s0[1],s0[3]),max(s0[1],s0[3])+1):
            for x in range(min(s0[0],s0[2]),max(s0[0],s0[2])+1): s.add((x,y))
    return s
HARDSET=hard_tiles()
PROPSET={tuple(int(v) for v in k.split(',')) for k in P}
def clear_for_wall(x,y):
    if not(0<=x<W and 0<=y<H): return False
    if g[y][x]!=0: return False
    if (x,y) in PROPSET or (x,y) in HARDSET: return False
    for dy in range(-2,3):
        for dx in range(-2,3):
            if (x+dx,y+dy) in HARDSET: return False
    return True
def carve(area, segs, verbose=True):
    x0,y0,w,h=j['areas'][area]
    before=bfs(tuple(j['spawn']))
    added=[]; refused=[]
    for (sx,sy,ex,ey) in segs:
        sx2,ex2=sorted((sx,ex)); sy2,ey2=sorted((sy,ey))
        for y in range(sy2,ey2+1):
            for x in range(sx2,ex2+1):
                if not(x0<=x<x0+w and y0<=y<y0+h): refused.append((x,y,'outside')); continue
                if not clear_for_wall(x,y): refused.append((x,y,'protected')); continue
                g[y][x]=1
                now=bfs(tuple(j['spawn']))
                if any(t not in now for t in before if g[t[1]][t[0]]!=1):
                    g[y][x]=0; refused.append((x,y,'route')); continue
                added.append((x,y)); before=now
    if verbose:
        print(f'{area}: added {len(added)} walls, refused {len(refused)} -> {refused[:12]}')
    return added,refused
