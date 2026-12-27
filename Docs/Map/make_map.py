W=1200; H=1360
MX=80; MY=90; MS=1040
S=MS/200.0
def u(x): return MX+(x+100)*S
def v(z): return MY+(100-z)*S
def P(x,z): return f"{u(x):.1f},{v(z):.1f}"
out=[]
out.append(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">')
out.append(f'<rect width="{W}" height="{H}" fill="#1f2a33"/>')
out.append(f'<text x="600" y="52" text-anchor="middle" font-family="DejaVu Sans, Arial" font-size="34" font-weight="bold" fill="#f2f6fa">Bainovia MOBA Map Blueprint</text>')
out.append(f'<text x="600" y="80" text-anchor="middle" font-family="DejaVu Sans, Arial" font-size="17" fill="#a9bccb">200 m x 200 m  |  snow half = sand half, mirror at (0,0)  |  coords from the doc</text>')
# map base
out.append(f'<rect x="{MX}" y="{MY}" width="{MS}" height="{MS}" fill="#eef3f8" stroke="#5d6b78" stroke-width="10"/>')
# half tints (x+z<0 blue triangle, x+z>0 red triangle)
out.append(f'<polygon points="{P(-100,-100)} {P(100,-100)} {P(-100,100)}" fill="#f3f8fd"/>')
out.append(f'<polygon points="{P(100,100)} {P(-100,100)} {P(100,-100)}" fill="#f7dfba"/>')
# river band (z=-x), 14 m wide
x1,z1=-100,100; x2,z2=100,-100
out.append(f'<line x1="{u(x1):.1f}" y1="{v(z1):.1f}" x2="{u(x2):.1f}" y2="{v(z2):.1f}" stroke="#9fd6ee" stroke-width="{14*S:.1f}" stroke-linecap="butt"/>')
out.append(f'<line x1="{u(x1):.1f}" y1="{v(z1):.1f}" x2="{u(x2):.1f}" y2="{v(z2):.1f}" stroke="#cfeefa" stroke-width="{3*S:.1f}" stroke-dasharray="14 22"/>')
# lanes
def lane(pts,col="#d8d0be",wd=8,op=1):
    d=" ".join(P(x,z) for x,z in pts)
    out.append(f'<polyline points="{d}" fill="none" stroke="{col}" stroke-width="{wd*S:.1f}" stroke-linejoin="round" stroke-linecap="round" stroke-opacity="{op}"/>')
for pts in [[(-90,-55),(-90,90),(60,90)],[(-55,-90),(90,-90),(90,60)],[(-55,-55),(55,55)]]:
    lane(pts, "#b9b1a0", 9)
for pts in [[(-90,-55),(-90,90),(60,90)],[(-55,-90),(90,-90),(90,60)],[(-55,-55),(55,55)]]:
    lane(pts, "#efe7d4", 7.4)
# bases
out.append(f'<rect x="{u(-100):.1f}" y="{v(-55):.1f}" width="{45*S:.1f}" height="{45*S:.1f}" fill="#cfe0f5" fill-opacity="0.85" stroke="#2f6fdc" stroke-width="5"/>')
out.append(f'<rect x="{u(55):.1f}" y="{v(100):.1f}" width="{45*S:.1f}" height="{45*S:.1f}" fill="#f5d6d2" fill-opacity="0.85" stroke="#d63a2f" stroke-width="5"/>')
BLUE="#2f6fdc"; RED="#d63a2f"; GOLD="#e0a92a"; GREY="#7d8a96"
def sq(x,z,s,fill,stroke="#ffffff",sw=3):
    out.append(f'<rect x="{u(x)-s/2:.1f}" y="{v(z)-s/2:.1f}" width="{s}" height="{s}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')
def ci(x,z,r,fill,stroke="#ffffff",sw=3,dash=None):
    d=f' stroke-dasharray="{dash}"' if dash else ''
    out.append(f'<circle cx="{u(x):.1f}" cy="{v(z):.1f}" r="{r}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"{d}/>')
def di(x,z,r,fill,stroke="#ffffff",sw=3):
    pts=f"{u(x):.1f},{v(z)-r:.1f} {u(x)+r:.1f},{v(z):.1f} {u(x):.1f},{v(z)+r:.1f} {u(x)-r:.1f},{v(z):.1f}"
    out.append(f'<polygon points="{pts}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')
# nexus crystals (big square)
sq(-78,-78,54,BLUE,sw=4); sq(78,78,54,RED,sw=4)
# inhibitor (small squares)
for x,z in [(-80,-60),(-60,-60),(-60,-80)]: sq(x,z,30,BLUE)
for x,z in [(80,60),(60,60),(60,80)]: sq(x,z,30,RED)
# towers (dots)
bt=[(-90,-20),(-90,10),(-90,40),(-20,-90),(10,-90),(40,-90),(-15,-15),(-30,-30),(-45,-45),(-70,-86),(-86,-70)]
rt=[(90,20),(90,-10),(90,-40),(20,90),(-10,90),(-40,90),(15,15),(30,30),(45,45),(70,86),(86,70)]
for x,z in bt: ci(x,z,15,BLUE,sw=3)
for x,z in rt: ci(x,z,15,RED,sw=3)
# pits
ci(-48,24,38,"#bfe4f5","#2a7fa8",4,"8 6"); ci(48,-24,38,"#f7c7b6","#b4432f",4,"8 6")
# camps (buff = gold circle, others diams)
ci(-60,-30,16,GOLD,"#7a5a12",3); ci(-40,0,16,GOLD,"#7a5a12",3)
ci(60,30,16,GOLD,"#7a5a12",3); ci(40,0,16,GOLD,"#7a5a12",3)
di(-32,-64,17,"#f0c86a","#7a5a12",3); di(12,-40,17,"#f0c86a","#7a5a12",3)
di(-66,40,17,"#f0c86a","#7a5a12",3); di(36,-64,17,"#f0c86a","#7a5a12",3)
di(32,64,17,"#f0c86a","#7a5a12",3); di(-12,40,17,"#f0c86a","#7a5a12",3)
di(66,-40,17,"#f0c86a","#7a5a12",3); di(-36,64,17,"#f0c86a","#7a5a12",3)
# abandoned camps: grey cross
def cross(x,z,s=15):
    out.append(f'<line x1="{u(x)-s:.1f}" y1="{v(z)-s:.1f}" x2="{u(x)+s:.1f}" y2="{v(z)+s:.1f}" stroke="{GREY}" stroke-width="6" stroke-linecap="round"/>')
    out.append(f'<line x1="{u(x)-s:.1f}" y1="{v(z)+s:.1f}" x2="{u(x)+s:.1f}" y2="{v(z)-s:.1f}" stroke="{GREY}" stroke-width="6" stroke-linecap="round"/>')
cross(4,-68); cross(-4,68)
# shops: gold squares with $ dot
for x,z in [(-80,-92),(80,92),(-6,18),(6,-18)]:
    sq(x,z,30,"#ffe08a","#7a5a12",3); ci(x,z,4,"#7a5a12",sw=0)
# labels for key spots
def lab(x,z,t,col="#22303c",dx=0,dz=0,size=15,anchor="middle",weight="normal"):
    out.append(f'<text x="{u(x)+dx:.1f}" y="{v(z)+dz:.1f}" text-anchor="{anchor}" font-family="DejaVu Sans, Arial" font-size="{size}" font-weight="{weight}" fill="{col}">{t}</text>')
lab(-78,-78,"NEXUS", "#ffffff",0,6,16,weight="bold")
lab(78,78,"NEXUS", "#ffffff",0,6,16,weight="bold")
lab(-48,24,"Ancient Spirit", "#1b5f80",0,4,13)
lab(48,-24,"Alpha Wolf", "#8a2f1f",0,4,13)
lab(-60,-30,"Thunder Wolf", "#5c4508",34,-16,13)
lab(-40,0,"Rune Stalker", "#5c4508",34,-14,13)
lab(60,30,"Rune Stalker", "#5c4508",34,24,13)
lab(40,0,"Thunder Wolf", "#5c4508",34,26,13)
lab(-32,-64,"Frost Brute", "#5c4508",-4,32,13)
lab(12,-40,"Frost Brute", "#5c4508",0,30,13)
lab(-66,40,"Spiks", "#5c4508",32,14,13)
lab(36,-64,"Spiks", "#5c4508",30,6,13)
lab(32,64,"Frost Brute", "#5c4508",6,-20,13)
lab(-12,40,"Frost Brute", "#5c4508",0,-22,13)
lab(66,-40,"Spiks", "#5c4508",-30,12,13)
lab(-36,64,"Spiks", "#5c4508",-30,2,13)
lab(4,-68,"abandoned", "#44525e",-28,8,12)
lab(-4,68,"abandoned", "#44525e",28,-8,12)
lab(-55,-55,"mid", "#4d5a66",34,-6,13,weight="bold")
lab(-90,90,"top", "#4d5a66",26,-6,13,weight="bold")
lab(90,-90,"bottom", "#4d5a66",-30,22,13,weight="bold")
# axis hints
out.append(f'<text x="{MX}" y="{MY+MS+24}" font-family="DejaVu Sans, Arial" font-size="14" fill="#a9bccb">x: -100 to +100 m (left to right)</text>')
out.append(f'<text x="{MX+MS}" y="{MY+MS+24}" text-anchor="end" font-family="DejaVu Sans, Arial" font-size="14" fill="#a9bccb">z: -100 to +100 m (bottom to top)  |  one square = 10 m</text>')
# legend
ly=MY+MS+60
items=[("Lane","#efe7d4","#b9b1a0"),("Frozen river","#9fd6ee","#9fd6ee"),("Snow half / Sand half","#f3f8fd","#f7dfba"),
       ("Blue tower","#2f6fdc","#2f6fdc"),("Red tower","#d63a2f","#d63a2f"),("Nexus","#2f6fdc","#d63a2f"),
       ("Inhibitor","#2f6fdc","#d63a2f"),("Boss pit","#bfe4f5","#f7c7b6"),("Camp","#e0a92a","#e0a92a"),
       ("Abandoned camp","#7d8a96","#7d8a96"),("Shopkeeper","#ffe08a","#ffe08a")]
x0=MX+10
out.append(f'<rect x="{MX}" y="{ly-34}" width="{MS}" height="150" fill="#263440" stroke="#3c4d5c" rx="10"/>')
cx=x0
row=0
for i,(name,c1,c2) in enumerate(items):
    col=i%4; r=i//4
    xx=x0+col*255; yy=ly+r*36
    if name in ("Snow half / Sand half","Nexus","Inhibitor","Boss pit"):
        out.append(f'<rect x="{xx}" y="{yy-16}" width="26" height="22" fill="{c1}" stroke="#ffffff" stroke-width="2"/>')
        out.append(f'<rect x="{xx+26}" y="{yy-16}" width="26" height="22" fill="{c2}" stroke="#ffffff" stroke-width="2"/>')
    else:
        out.append(f'<rect x="{xx}" y="{yy-12}" width="52" height="16" rx="6" fill="{c1}" stroke="#b9b1a0" stroke-width="2"/>')
    out.append(f'<text x="{xx+62}" y="{yy+2}" font-family="DejaVu Sans, Arial" font-size="15" fill="#e8eff5">{name}</text>')
out.append(f'<text x="600" y="{H-16}" text-anchor="middle" font-family="DejaVu Sans, Arial" font-size="14" fill="#8fa4b5">Freebuff  |  drafted from Map_Concepts data, 2026-12-26</text>')
out.append('</svg>')
open('/mnt/archil/buffy/work/bainovia-dreamloop/map_diagram.svg','w').write("\n".join(out))
print("svg written")
