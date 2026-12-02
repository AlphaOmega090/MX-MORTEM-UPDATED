import json,sys,itertools
R='Assets/MXMortem/Resources/'
j=json.load(open(R+'mx_map.json')); ch=json.load(open(R+'mx_chapters.json'))
g=j['grid']; P=j['props']; W,H=j['W'],j['H']
bad=set()
for c in ch:
    for d in c.get('doors',[]):
        for t in d['tiles']:
            for dx in (-1,0,1):
                for dy in (-1,0,1): bad.add((t[0]+dx,t[1]+dy))
    for p in c.get('puzzles',[]): bad.add(tuple(p['tile']))
    for it in c.get('items',[]): bad.add(tuple(it[1]))
    for s in c.get('steps',[]):
        for t in s.get('reach',[]): bad.add(tuple(t))
    for k in ('start','exit'):
        if k in c: bad.add(tuple(c[k]))
for s in j.get('stairs',[]):
    for y in range(min(s[1],s[3])-1,max(s[1],s[3])+2):
        for x in range(min(s[0],s[2])-1,max(s[0],s[2])+2): bad.add((x,y))
for h in j.get('hooks',[]): bad.add((h[0],h[1])); bad.add((h[3],h[4]))
def free(x,y): return 0<=x<W and 0<=y<H and g[y][x]!=1 and f"{x},{y}" not in P and (x,y) not in bad
def wall(x,y): return not(0<=x<W and 0<=y<H) or (g[y][x]==1 and f"{x},{y}" not in P)
def find(rect,w,d,pref):
    x0,y0,ww,hh=rect; out=[]
    for side in 'NSWE':
        for y in range(y0,y0+hh):
            for x in range(x0,x0+ww):
                if side in 'NS': tw,td=w,d
                else: tw,td=d,w
                tiles=[(x+i,y+k) for i in range(tw) for k in range(td)]
                if not all(free(*t) for t in tiles): continue
                if side=='N': back=[(x+i,y-1) for i in range(tw)]; front=[(x+i,y+td) for i in range(tw)]
                if side=='S': back=[(x+i,y+td) for i in range(tw)]; front=[(x+i,y-1) for i in range(tw)]
                if side=='W': back=[(x-1,y+k) for k in range(td)]; front=[(x+tw,y+k) for k in range(td)]
                if side=='E': back=[(x+tw,y+k) for k in range(td)]; front=[(x-1,y+k) for k in range(td)]
                if not all(wall(*t) for t in back): continue
                if sum(free(*t) or (g[t[1]][t[0]]!=1) for t in front)<len(front)-1: continue
                cx=x+tw/2-0.5; cy=y+td/2-0.5
                dist=((cx-pref[0])**2+(cy-pref[1])**2)**0.5
                out.append((round(dist,1),side,x,y,tw,td))
    out.sort(); return out[:3]
specs=json.loads(sys.argv[1])
for k,(rect,w,d,pref) in specs.items():
    print(k, find(rect,w,d,pref))
