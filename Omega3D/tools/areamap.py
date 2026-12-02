# ASCII map of a tile rect with props, puzzle objects (P), items (I), doors (D), decks (=), stairs (/), hooks (h)
import json,sys
R='Assets/MXMortem/Resources/'
j=json.load(open(R+'mx_map.json')); ch=json.load(open(R+'mx_chapters.json'))
g=j['grid']; th=j['theme']; P=j['props']
x0,y0,x1,y1=map(int,sys.argv[1:5])
mark={}
for ci,c in enumerate(ch):
    for p in c.get('puzzles',[]):
        t=p.get('tile') or p.get('pos')
        if t: mark[(t[0],t[1])]='P'
    for it in c.get('items',[]):
        t=it.get('tile') if isinstance(it,dict) else None
        if t: mark[(t[0],t[1])]='I'
    for d in c.get('doors',[]):
        for t in d.get('tiles',[]): mark[(t[0],t[1])]='D'
for d in j.get('decks',[]):
    for y in range(min(d[1],d[3]),max(d[1],d[3])+1):
        for x in range(min(d[0],d[2]),max(d[0],d[2])+1): mark.setdefault((x,y),'=')
for s in j.get('stairs',[]):
    for y in range(min(s[1],s[3]),max(s[1],s[3])+1):
        for x in range(min(s[0],s[2]),max(s[0],s[2])+1): mark[(x,y)]='/'
for h in j.get('hooks',[]): mark[(h[0],h[1])]='h'
print('    '+''.join(str(x%10) for x in range(x0,x1+1)))
for y in range(y0,y1+1):
    row=''
    for x in range(x0,x1+1):
        k=(x,y); ps=P.get(f"{x},{y}")
        if k in mark and mark[k] in 'PIDh/': ch_=mark[k]
        elif ps: ch_=ps[0].upper() if g[y][x]==1 else ps[0]
        elif g[y][x]==1: ch_='#'
        elif th[y][x]==19: ch_='v'
        elif k in mark: ch_=mark[k]
        else: ch_='.'
        row+=ch_
    print(f'{y:3d} '+row)
