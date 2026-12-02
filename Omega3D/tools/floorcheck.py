# checks decks/stairs in mx_map.json (or a candidate file) against the grid, and draws them
import json,sys
p=sys.argv[1] if len(sys.argv)>1 else 'Assets/MXMortem/Resources/mx_map.json'
j=json.load(open(p)); g=j['grid']; P=j['props']
def wall(x,y): return g[y][x]==1 and f"{x},{y}" not in P
def walk(x,y): return g[y][x]!=1
decks=j.get('decks',[]); stairs=j.get('stairs',[])
D={}
for i,d in enumerate(decks):
    x0,y0,x1,y1=min(d[0],d[2]),min(d[1],d[3]),max(d[0],d[2]),max(d[1],d[3])
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            if not wall(x,y): D[(x,y)]=i
ok=True
for s in stairs:
    x0,y0,x1,y1=min(s[0],s[2]),min(s[1],s[3]),max(s[0],s[2]),max(s[1],s[3]); dr=s[4]
    ax=dr[1]=='x'; up={'+x':(1,0),'-x':(-1,0),'+y':(0,1),'-y':(0,-1)}[dr]
    my=(y0+y1)//2; mx=(x0+x1)//2
    if dr=='+x': lo,hi=(x0,my),(x1,my)
    elif dr=='-x': lo,hi=(x1,my),(x0,my)
    elif dr=='+y': lo,hi=(mx,y0),(mx,y1)
    else: lo,hi=(mx,y1),(mx,y0)
    bot=(lo[0]-up[0],lo[1]-up[1]); top=(hi[0]+up[0],hi[1]+up[1])
    bw=walk(*bot); td=top in D
    fp=[(x,y) for y in range(y0,y1+1) for x in range(x0,x1+1)]
    ondeck=[t for t in fp if t in D]
    print('stair',s,'bottom',bot,'walkable' if bw else 'BLOCKED','top',top,'on deck' if td else 'NOT ON DECK', 'footprint over deck!' if ondeck else '')
    ok&=bw and td and not ondeck
print('decks',[(i,sum(1 for v in D.values() if v==i)) for i in range(len(decks))],'OK' if ok else 'PROBLEMS')
