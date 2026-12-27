W=1040; H=1040
MX=20; MY=20; MS=1000
S=MS/200.0
def u(x): return MX+(x+100)*S
def v(z): return MY+(100-z)*S
def P(x,z): return f"{u(x):.1f},{v(z):.1f}"
o=[]
o.append(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">')
o.append(f'<rect width="{W}" height="{H}" fill="#20303c"/>')
o.append(f'<rect x="{MX}" y="{MY}" width="{MS}" height="{MS}" fill="#eef3f8"/>')
# halves
o.append(f'<polygon points="{P(-100,-100)} {P(100,-100)} {P(-100,100)}" fill="#f1f7fd"/>')
o.append(f'<polygon points="{P(100,100)} {P(-100,100)} {P(100,-100)}" fill="#f5dcb4"/>')
# river
o.append(f'<line x1="{u(-100):.1f}" y1="{v(100):.1f}" x2="{u(100):.1f}" y2="{v(-100):.1f}" stroke="#8fd0ee" stroke-width="{14*S:.1f}"/>')
# lanes
def lane(pts,col,wd):
    d=" ".join(P(x,z) for x,z in pts)
    o.append(f'<polyline points="{d}" fill="none" stroke="{col}" stroke-width="{wd*S:.1f}" stroke-linejoin="round" stroke-linecap="round"/>')
L=[[(-90,-55),(-90,90),(60,90)],[(-55,-90),(90,-90),(90,60)],[(-55,-55),(55,55)]]
for pts in L: lane(pts,"#b3ab99",9)
for pts in L: lane(pts,"#f3ecda",7)
# bases
o.append(f'<rect x="{u(-100):.1f}" y="{v(-55):.1f}" width="{45*S:.1f}" height="{45*S:.1f}" fill="#bcd4f4" stroke="#2f6fdc" stroke-width="4"/>')
o.append(f'<rect x="{u(55):.1f}" y="{v(100):.1f}" width="{45*S:.1f}" height="{45*S:.1f}" fill="#f4c7c0" stroke="#d63a2f" stroke-width="4"/>')
BLUE="#2f6fdc"; RED="#d63a2f"; GOLD="#e0a92a"; GREY="#7d8a96"
def sq(x,z,s,fill,stroke="#ffffff",sw=2.5,rot=None):
    tr=f' transform="rotate({rot} {u(x):.1f} {v(z):.1f})"' if rot else ''
    o.append(f'<rect x="{u(x)-s/2:.1f}" y="{v(z)-s/2:.1f}" width="{s}" height="{s}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"{tr}/>')
def ci(x,z,r,fill,stroke="#ffffff",sw=2.5,dash=None):
    d=f' stroke-dasharray="{dash}"' if dash else ''
    o.append(f'<circle cx="{u(x):.1f}" cy="{v(z):.1f}" r="{r}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"{d}/>')
def di(x,z,r,fill,stroke="#ffffff",sw=2.5):
    pts=f"{u(x):.1f},{v(z)-r:.1f} {u(x)+r:.1f},{v(z):.1f} {u(x):.1f},{v(z)+r:.1f} {u(x)-r:.1f},{v(z):.1f}"
    o.append(f'<polygon points="{pts}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')
# nexus: rotated square (crystal)
sq(-78,-78,50,BLUE,sw=3,rot=45); sq(78,78,50,RED,sw=3,rot=45)
# inhibitors
for x,z in [(-80,-60),(-60,-60),(-60,-80)]: sq(x,z,26,BLUE)
for x,z in [(80,60),(60,60),(60,80)]: sq(x,z,26,RED)
# towers
bt=[(-90,-20),(-90,10),(-90,40),(-20,-90),(10,-90),(40,-90),(-15,-15),(-30,-30),(-45,-45),(-70,-86),(-86,-70)]
rt=[(90,20),(90,-10),(90,-40),(20,90),(-10,90),(-40,90),(15,15),(30,30),(45,45),(70,86),(86,70)]
for x,z in bt: ci(x,z,15,BLUE,sw=3)
for x,z in rt: ci(x,z,15,RED,sw=3)
# pits
ci(-48,24,40,"#9ad4ee","#2a7fa8",4,"10 7"); ci(48,-24,40,"#f2b7a4","#b4432f",4,"10 7")
# camps: buff = big gold dot, others = small gold dots
for x,z in [(-60,-30),(-40,0),(60,30),(40,0)]: ci(x,z,15,GOLD,"#7a5a12",3)
for x,z in [(-32,-64),(12,-40),(-66,40),(36,-64),(32,64),(-12,40),(66,-40),(-36,64)]: ci(x,z,11,GOLD,"#7a5a12",3)
# abandoned camps: small grey dots
for x,z in [(4,-68),(-4,68)]: ci(x,z,10,GREY,"#44525e",3)
# shops: gold squares
for x,z in [(-80,-92),(80,92),(-6,18),(6,-18)]: sq(x,z,24,"#ffe08a","#7a5a12",3)
o.append('</svg>')
open('map_shapes_only.svg','w').write("\n".join(o))
print('ok')
