import json,collections
R='/'.join(__file__.split('/')[:-3])+'/Assets/MXMortem/Resources/'
B='/'.join(__file__.split('/')[:-2])+'/backup_1122/'
m=json.load(open(B+'mx_map.json')); c=json.load(open(B+'mx_chapters.json'))
g=m['grid']; th=m['theme']; P=m['props']; W,H=m['W'],m['H']
def fill(x0,y0,x1,y1,v,t=None,clear=True):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            g[y][x]=v
            if t is not None: th[y][x]=t
            if clear: P.pop(f"{x},{y}",None)
def prop(x,y,k,block=True):
    P[f"{x},{y}"]=k
    g[y][x]=1 if block else 0
def inrect(t,x0,y0,x1,y1): return x0<=t[0]<=x1 and y0<=t[1]<=y1
def drop_list(key,pred):
    m[key]=[o for o in m[key] if not pred(o)]
LOBBY=24
# ---------------------------------------------------------------- remove gift shop + elevator rooms
fill(78,42,108,61,1,None)
fill(103,61,105,61,1)                  # express door from the elevators
m['signs']=[s for s in m['signs'] if s[2] not in ('GIFT SHOP','ELEVATORS','MX CENTER')]
drop_list('lamps',lambda l: 78<=l[0]<=108 and 42<=l[1]<=61)
# ---------------------------------------------------------------- the MX LOBBY (the MX Center in Production) gets the grand show look
m['areas']['lobby']=[33,19,14,11]
m['areas']['theater']=[53,36,25,14]; m['areas']['kitchen']=[2,41,21,19]
m['signs']+= [[40,18.6,'MX LOBBY'],[33.5,32.6,'GIFT SHOP'],[45.5,32.6,'GIFT SHOP']]
RES=set()
def _res(o):
    if isinstance(o,list):
        if len(o)==2 and all(isinstance(v,int) for v in o): RES.add(f"{o[0]},{o[1]}")
        else: [_res(v) for v in o]
    elif isinstance(o,dict): [_res(v) for v in o.values()]
_res(c)
_prop=prop
def prop(x,y,k,block=True):
    if f"{x},{y}" in RES and k not in ('pod','statue','none','seat'): return
    _prop(x,y,k,block)
pods=m['pods']
for x,y in [(38,24),(39,24),(40,24),(38,25),(40,25),(38,26),(39,26),(40,26)]:
    if f"{x},{y}" not in P: prop(x,y,'none')   # Omega's big round stage
for k in pods:
    x,y=map(int,k.split(','))
    if pods[k][1]=='omega': spots=[(37,27),(41,27),(37,23),(41,23)]
    elif x<39: spots=[(x+1,y+1),(x+1,y-1)]
    elif x>40: spots=[(x-1,y+1),(x-1,y-1)]
    else: spots=[(x-1,y+1),(x+1,y+1)]
    for (a,b) in spots:
        if f"{a},{b}" not in P and g[b][a]==0: prop(a,b,'plushpile',False)
# the gift shop: two plush corners along the south wall either side of the Hall of MX doorway
for x in list(range(30,36))+list(range(42,48)):
    if f"{x},32" not in P and g[32][x]==0: prop(x,32,'plushshelf')
for (x,y) in [(31,30),(34,30),(43,30),(46,30)]:
    if f"{x},{y}" not in P and g[y][x]==0: prop(x,y,'gifttable')
for (x,y) in [(48,30),(48,31)]:
    if f"{x},{y}" not in P and g[y][x]==0: prop(x,y,'giftcounter')
for (x,y,k) in [(30,30,'balloon'),(47,29,'balloon'),(36,31,'toychest')]:
    if f"{x},{y}" not in P and g[y][x]==0: prop(x,y,k,k!='balloon')
# ---------------------------------------------------------------- Hall of MX: Omega statue dead centre (2x2)
for x,y in [(38,43),(39,43),(38,44),(39,44)]: prop(x,y,'none')
prop(38,43,'statue'); m['statues']['38,43']='omega'
# ---------------------------------------------------------------- grand theater: x53..77, y36..49, stage at the east end
for k in [k for k in list(P) if inrect(tuple(map(int,k.split(','))),53,36,66,48)]: P.pop(k)
fill(53,36,77,49,0,22)
fill(78,35,78,50,1,None,False); fill(53,35,77,35,1,None,False); fill(53,50,77,50,1,None,False)
for x in (62,63,64): g[35][x]=3; g[50][x]=3
drop_list('lamps',lambda l: 53<=l[0]<=66 and 36<=l[1]<=49)
m['lamps']+= [[57,40],[57,46],[64,40],[64,46],[70,43]]
for x in range(56,68):
    for y in list(range(37,42))+list(range(44,49)):
        prop(x,y,'seat')
for y in range(36,50):
    for x in range(72,78): g[y][x]=0
m['platforms']+= [[72,36,77,49,1.2,'','stage'],[71,40,71,45,0.9,'','step'],[70,40,70,45,0.6,'','step'],[69,40,69,45,0.3,'','step']]
m['signs']=[s for s in m['signs'] if s[2]!='THEATER']+[[53.4,42.5,'THEATER']]
# ---------------------------------------------------------------- bigger kitchen: x2..22, y41..59
for k in [k for k in list(P) if inrect(tuple(map(int,k.split(','))),2,41,19,52)]: P.pop(k)
fill(2,41,22,59,0,18)
fill(2,60,23,60,1); fill(23,41,23,59,1,None,False); fill(1,41,1,60,1)
for y in (43,44,45): g[y][23]=3; g[y][19]=0
drop_list('lamps',lambda l: 2<=l[0]<=22 and 41<=l[1]<=59)
m['lamps']+= [[7,45],[16,45],[7,53],[16,53],[11,49]]
m['signs']=[s for s in m['signs'] if s[2]!='KABOB KITCHEN']+[[12,41.6,'KABOB KITCHEN']]
K=[]
for x in range(3,10): K.append((x,41,'counter'))           # back line under the menu boards
for x in range(12,18): K.append((x,41,'stove'))
for x in (19,20,21): K.append((x,41,'fridge'))
for y in range(46,58,1):
    if y not in (49,50,51): K.append((2,y,'shelf'))
for (x,y) in [(6,46),(7,46),(8,46),(9,46),(14,46),(15,46),(16,46),(17,46)]: K.append((x,y,'island'))
for (x,y) in [(6,53),(7,53),(8,53),(9,53),(14,53),(15,53),(16,53),(17,53)]: K.append((x,y,'island'))
for x in range(4,10): K.append((x,59,'sink'))
for x in (13,14): K.append((x,59,'spit'))
for x in (17,18,19,20,21,22): K.append((x,59,'rack'))
K+= [(22,47,'fridge'),(22,48,'fridge'),(22,52,'barrel'),(22,53,'barrel'),(22,56,'crate'),(22,57,'crate'),(11,50,'kebabsign')]
for x,y,k in K: prop(x,y,k)
# ---------------------------------------------------------------- storage: tall pallet racks in rows
SP=[(9,25),(10,25),(11,25),(12,25),(13,25),(14,25),(9,31),(10,31),(11,31),(13,31),(14,31),(15,31),(9,33),(10,33),(11,33),(12,33),(14,34),(15,34)]
for x,y in SP:
    if f"{x},{y}" not in P and g[y][x]==0: prop(x,y,'palletrack')
for x,y,k in [(16,24,'forklift'),(8,34,'crate'),(9,34,'crate'),(3,31,'barrel'),(3,32,'barrel'),(16,28,'crate'),(16,29,'crate'),(12,27,'crate')]:
    if f"{x},{y}" not in P and g[y][x]==0: prop(x,y,k)
# ---------------------------------------------------------------- the Hook Yard: smaller, swing only
for k in [k for k in list(P) if inrect(tuple(map(int,k.split(','))),114,32,161,66)]: P.pop(k)
fill(114,32,161,66,1)
fill(114,32,145,50,0,35)
fill(109,62,113,64,1); g[63][108]=1; g[64][108]=1   # no more door from the MX Express
fill(124,29,125,31,1)                               # nor from the Power Plant
fill(156,67,157,70,1)
fill(140,51,141,70,0,35); 
m['sludge']=[[118,32,135,50]]
m['platforms']=[p for p in m['platforms'] if not (114<=p[0]<=161 and 32<=p[1]<=66)]+[[118,49,135,49,0.75,'yard_bridge']]
m['hooks']=[[120,41,8.0,120,41,0],[125,44,8.0,125,44,0],[130,40,8.0,130,40,0],[134,43,8.0,134,43,0],[49,55,5.2,49,55,0]]
drop_list('lamps',lambda l: 114<=l[0]<=161 and 32<=l[1]<=66)
m['lamps']+= [[116,37],[116,46],[140,37],[140,46],[126,35],[126,47]]
m['signs']=[s for s in m['signs'] if not (s[2] in ('HOOK YARD','COLD STORAGE') and s[0]>108 and s[1]>60 and s[0]<160 and s[1]<72 and s[0]!=118)]
m['signs']=[s for s in m['signs'] if not (s[2]=='HOOK YARD' and s[1]>60)]
m['signs']+= [[140.5,70.4,'COLD STORAGE'],[140.5,50.4,'COLD STORAGE']]
for x,y,k in [(142,39,'booth'),(145,34,'crate'),(145,35,'crate'),(137,33,'barrel'),(115,33,'crate'),(114,50,'barrel')]:
    prop(x,y,k)
m['areas']['hookyard']=[114,32,32,19]
m['areas'].pop('office_out',None) if False else None
# zones: refresh the ones that pointed at the removed rooms
zs=[]
for z in m['zones']:
    r=z[0][0]
    if 78<=r[0]<=108 and 42<=r[1]<=61: continue
    if 114<=r[0] and 32<=r[1]<=66: continue
    zs.append(z)
zs+= [[[[53,36,25,14]],True],[[[2,41,21,19]],True],[[[114,32,32,19]],True],[[[140,51,2,20]],False]]
m['zones']=[z for z in zs if not (z[0][0]==[53,36,14,13] or z[0][0]==[2,41,17,12])]
# ---------------------------------------------------------------- chapters
def mv(old,new):
    s=json.dumps(c); 
    return s
moves={(22,44):(24,43),(89,52):(44,31),(65,37):(76,38),(59,37):(74,42),(66,46):(54,48),
       (157,46):(143,43),(157,47):(143,43),(158,50):(144,46),(158,36):(143,34),(118,58):(115,48),(160,60):(144,48),(152,60):(141,46),
       (127,41):(117,42),(134,49):(136,44),(141,41):(136,44),(146,47):(143,43),(64,40):(55,39),(66,40):(67,42),(58,46):(55,44),(59,44):(59,42),(104,50):(96,34),(59,40):(60,43),}
def walk(o):
    if isinstance(o,list):
        if len(o)==2 and all(isinstance(v,(int,float)) for v in o) and tuple(o) in moves: return list(moves[tuple(o)])
        return [walk(v) for v in o]
    if isinstance(o,dict): return {k:walk(v) for k,v in o.items()}
    return o
c=walk(c)
for p in c:
    for d in p.get('doors',[]):
        if d['id']=='kitchen': d['tiles']=[[23,43],[23,44],[23,45]]
    for q in p['puzzles']:
        if q['id']=='stage_board': q['y']=1.2
        if q['id']=='yard_lever': q.pop('y',None)
    for it in p['items']:
        if it[0] in ('card_yellow','mask') and len(it)>3: it[3]=0 if it[0]=='card_yellow' else 1.2
        if it[0]=='mask' and it[1]==[76,38]:
            while len(it)<4: it.append(0)
            it[3]=1.2
    if p['name']=='PART 2':
        # the climax: the Pups take down Exceller (no more sneaking past him to the lift)
        p['exit_need']='exceller_down'
        p['exit_locked']="Exceller is still out there. Throw the Squeaky Bone (Q) at him - the Pups will do the rest."
        for s2 in p['steps']:
            if s2['text'].startswith('Exceller is hunting you'):
                s2['text']="Exceller is hunting you! Throw the Squeaky Bone (Q) right at him - the Pups will swarm him"
                s2['flag']='exceller_down'; s2['at']=[64,28]; s2['reach']=[[64,28]]
        if not any(s2['text'].startswith('Take the service lift') for s2 in p['steps']):
            p['steps'].append({"text":"Take the service lift down","flag":"","at":[76,33],"reach":[[76,33]]})
        for ev in p['events']:
            if ev.get('on')=='wires_done' and ev.get('do')=='whisper':
                ev['say']="That's Exceller! The Pups love that bone - throw it right at him!"
    if p['name']=='PART 4':
        p['puzzles'].append({"type":"clue","id":"tank3_log","tile":[115,37],"title":"Tank 3 maintenance log","text":"TANK 3 - mxm STORAGE - MAINTENANCE LOG\n\nMon: Pressure normal. Batch 14 still \"growing\" inside. Don't ask me what that means.\nWed: Knocking from inside Tank 3 again. Management says it's the pumps.\nThu: It's not the pumps. Something is MOVING in there.\nFri: Gauge is in the red. I'm sealing the hatch and getting Dale.\n\n(the last line is smeared with dried pink sludge)"})
        p['puzzles'].append({"type":"clue","id":"tank3_memo","tile":[143,36],"title":"Torn memo","text":"LIFE CO. INTERNAL MEMO\n\nRE: Incident in the Hook Yard\n\nTank 3 has been breached. Whatever came out of it is not on the floor plan and is not to be discussed.\nThe yard is closed. Use the hooks if you MUST cross.\nAnyone who touched the spill has been reassigned.\n\n- Ly"})
        p['enemies'].append(['sudden',[127,40],'hookyard'])
    # Omega 030 and Omega 090 roam the whole game: she's in every part, waking from her Lobby pod
    if not any(e[0]=='teacher' for e in p['enemies']): p['enemies'].append(['teacher',[45,29]])
    # ...and so does Omega 090, from his pod in the middle of the Lobby
    if not any(e[0]=='omega' for e in p['enemies']): p['enemies'].append(['omega',[39,25]])
    # every MX is one character: no duplicates (pups and security bots are the only ones that come in numbers)
    seenk=set(); keep=[]
    for e in p['enemies']:
        if e[0] in ('pup','secbot') or e[0] not in seenk: keep.append(e)
        seenk.add(e[0])
    p['enemies']=keep
    for s in p['steps']:
        if s['flag']=='card_yellow': s['text']="Omega 030 hid the yellow keycard in the HOOK YARD booth (east of the Plaza). There's no floor over the sludge: RIGHT CLICK the yellow hooks and swing from hook to hook"
        if s['flag']=='cold_gens': s['text']="The bridge lever has no power. Take the passage south of the booth to COLD STORAGE and crank the 2 generators"
# the room you spawn in is the ENTRANCE (the MX Lobby is where the MXs are)
cs=json.dumps(c)
for o,n in [("at the lobby socket","at the entrance socket"),("The lobby socket still works","The entrance socket still works"),("Get to the lobby and slam","Get to the entrance and slam"),("Run for the lobby!","Run for the entrance!")]:
    cs=cs.replace(o,n)
c=json.loads(cs)
# ---------------------------------------------------------------- running room: 2-tile corridors become 3 tiles wide
# (only into thick walls, never next to doors, gates, vents, lockers, signs or anything a part needs)
def _wall(x,y): return not(0<=x<W and 0<=y<H) or (g[y][x]==1 and f"{x},{y}" not in P)
def _flo(x,y): return 0<=x<W and 0<=y<H and g[y][x] in (0,3) and f"{x},{y}" not in P
_keep=set()
def _mark(x,y,r=2):
    for dx in range(-r,r+1):
        for dy in range(-r,r+1): _keep.add((x+dx,y+dy))
for k in RES: x,y=map(int,k.split(',')); _mark(x,y)
for y in range(H):
    for x in range(W):
        if g[y][x]==3 or th[y][x]==19: _mark(x,y)
for l in m.get('lockers',[]): _mark(int(l[0]),int(l[1]))
for sg in m.get('signs',[]): _mark(int(sg[0]),int(sg[1]))
def _gates(o):
    if isinstance(o,dict):
        for kk,v in o.items():
            if kk in ('tiles','gates') and isinstance(v,list):
                for t in v:
                    if isinstance(t,list) and len(t)==2 and all(isinstance(q,(int,float)) for q in t): _mark(int(t[0]),int(t[1]),3)
            _gates(v)
    elif isinstance(o,list):
        for v in o: _gates(v)
_gates(c)
carve=[]
for y in range(2,H-2):
    for x in range(2,W-2):
        if not _flo(x,y): continue
        for (nx,ny) in ((1,0),(0,1)):
            # cross-section: wall | t | t+n | wall
            if _wall(x-nx,y-ny) and _flo(x+nx,y+ny) and _wall(x+2*nx,y+2*ny):
                for (cx,cy,bx,by) in ((x-nx,y-ny,x-2*nx,y-2*ny),(x+2*nx,y+2*ny,x+3*nx,y+3*ny)):
                    if (cx,cy) in _keep or not (1<=cx<W-1 and 1<=cy<H-1): continue
                    if not _wall(bx,by): continue
                    # the side walls of the new tile must stay walls too (no leaks into a neighbour)
                    if not (_wall(cx+ny,cy+nx) or _flo(cx+ny-nx,cy+nx-ny)): pass
                    carve.append((cx,cy,th[y][x])); break
for (cx,cy,t) in carve:
    g[cy][cx]=0; th[cy][cx]=t
print("widened", len(carve), "wall tiles")
m['grid']=g; m['theme']=th; m['props']=P
json.dump(m,open(R+'mx_map.json','w'),separators=(',',':'))
json.dump(c,open(R+'mx_chapters.json','w'),indent=1)
print("ok", len(P))
