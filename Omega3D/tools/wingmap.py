import json,sys
R='Assets/MXMortem/Resources/'
j=json.load(open(R+'mx_map.json')); ch=json.load(open(R+'mx_chapters.json'))
g=j['grid']; P=j['props']; th=j['theme']
imp={}
def mark(t,c):
    imp[(int(t[0]),int(t[1]))]=c
for c in ch:
    for d in c.get('doors',[]):
        for t in d['tiles']: mark(t,'+')
    for p in c.get('puzzles',[]): mark(p['tile'],'!')
    for it in c.get('items',[]): mark(it[1],'i')
    for e in c.get('enemies',[]): mark(e[1],'e')
    for s in c.get('steps',[]):
        for t in s.get('reach',[]): mark(t,'!')
    for k in ('start','exit'): 
        if k in c: mark(c[k],'S')
D=set()
for d in j.get('decks',[]):
    for y in range(min(d[1],d[3]),max(d[1],d[3])+1):
        for x in range(min(d[0],d[2]),max(d[0],d[2])+1): D.add((x,y))
for s in j.get('stairs',[]):
    for y in range(min(s[1],s[3]),max(s[1],s[3])+1):
        for x in range(min(s[0],s[2]),max(s[0],s[2])+1): imp[(x,y)]='/'
for h in j.get('hooks',[]): imp[(h[0],h[1])]='h'
name=sys.argv[1]; x,y,w,hh=j['areas'][name]
pad=2
print('    '+''.join(str(xx%10) for xx in range(x-pad,x+w+pad)))
for yy in range(y-pad,y+hh+pad):
    row=''
    for xx in range(x-pad,x+w+pad):
        if not(0<=xx<j['W'] and 0<=yy<j['H']): row+=' ';continue
        k=f"{xx},{yy}"
        if (xx,yy) in imp: c=imp[(xx,yy)]
        elif k in P: c=P[k][0].upper()
        elif g[yy][xx]==1: c='#'
        else: c=':' if (xx,yy) in D else '.'
        row+=c
    print(f'{yy:3d} '+row)
from collections import Counter
print(Counter(v for k,v in P.items() if x<=int(k.split(',')[0])<x+w and y<=int(k.split(',')[1])<y+hh))
