# Kullanım: python3 tools/ui/sprites.py (Pillow). Çıktı Resources/UI/Theme (+Icons).
# Menü teması şekil ve ikonları (beyaz, renk Image.color ile verilir). Çizim 4 kat büyük, sonra küçültülür.
from PIL import Image, ImageDraw
import math
import os
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/_Project/Resources/UI/Theme/')
SS=4
def canvas(w,h): return Image.new('RGBA',(w*SS,h*SS),(255,255,255,0))
def save(img,name,w,h): img.resize((w,h),Image.LANCZOS).save(OUT+name)
W=(255,255,255,255)
# Yuvarlak köşeli dikdörtgen (9-slice, kenar 32): r=32 @128
img=canvas(128,128); d=ImageDraw.Draw(img); d.rounded_rectangle([0,0,128*SS-1,128*SS-1],radius=32*SS,fill=W); save(img,'Round.png',128,128)
img=canvas(256,256); d=ImageDraw.Draw(img); d.ellipse([0,0,256*SS-1,256*SS-1],fill=W); save(img,'Circle.png',256,256)
img=canvas(128,128); d=ImageDraw.Draw(img); d.polygon([(0,128*SS),(64*SS,0),(128*SS,128*SS)],fill=W); save(img,'Triangle.png',128,128)
img=canvas(256,128); d=ImageDraw.Draw(img); d.ellipse([4*SS,4*SS,252*SS,124*SS],outline=W,width=14*SS); save(img,'Ring.png',256,128)
# Bulut
img=canvas(200,100); d=ImageDraw.Draw(img); s=SS*2
d.rounded_rectangle([6*s,22*s,94*s,44*s],radius=11*s,fill=W); d.ellipse([(38-17)*s,(22-17)*s,(38+17)*s,(22+17)*s],fill=W); d.ellipse([(64-13)*s,(26-13)*s,(64+13)*s,(26+13)*s],fill=W)
save(img,'Cloud.png',200,100)
# --- ikonlar: 24'lük ızgarada çizilip 128'e ölçeklenir
N=128; k=N*SS/24
def P(x,y): return (x*k,y*k)
def ic(): 
    im=canvas(N,N); return im, ImageDraw.Draw(im)
SW=2.5
def line(d,pts,w=SW): 
    pts=[P(*p) for p in pts]; d.line(pts,fill=W,width=int(w*k),joint='curve')
    for p in (pts[0],pts[-1]): r=w*k/2; d.ellipse([p[0]-r,p[1]-r,p[0]+r,p[1]+r],fill=W)
def circ(d,cx,cy,r,w=SW,fill=False):
    b=[P(cx-r,cy-r),P(cx+r,cy+r)]; b=[b[0][0],b[0][1],b[1][0],b[1][1]]
    d.ellipse(b,fill=W) if fill else d.ellipse(b,outline=W,width=int(w*k))
def poly(d,pts,w=SW,fill=False):
    pts=[P(*p) for p in pts]
    if fill: d.polygon(pts,fill=W)
    else:
        d.line(pts+[pts[0]],fill=W,width=int(w*k),joint='curve')
        for p in pts: r=w*k/2; d.ellipse([p[0]-r,p[1]-r,p[0]+r,p[1]+r],fill=W)
def rrect(d,x0,y0,x1,y1,r,w=SW,fill=False):
    b=[*P(x0,y0),*P(x1,y1)]
    d.rounded_rectangle(b,radius=r*k,fill=W) if fill else d.rounded_rectangle(b,radius=r*k,outline=W,width=int(w*k))
def arc(d,cx,cy,r,a0,a1,w=SW):
    d.arc([*P(cx-r,cy-r),*P(cx+r,cy+r)],a0,a1,fill=W,width=int(w*k))
icons={}
def reg(name):
    def f(fn): icons[name]=fn; return fn
    return f
@reg('Home')
def _(d): poly(d,[(3,11),(12,4),(21,11),(21,20),(3,20)])
@reg('Character')
def _(d): circ(d,12,13,8); circ(d,9.5,12,1.2,fill=True); circ(d,14.5,12,1.2,fill=True)
@reg('Bag')
def _(d): poly(d,[(4,9),(20,9),(19,20),(5,20)]); arc(d,12,9,4,180,360)
@reg('Medal')
def _(d): circ(d,12,9,6); line(d,[(8.5,14),(6.5,21),(12,18),(17.5,21),(15.5,14)])
@reg('Book')
def _(d): line(d,[(12,7),(12,20)]); poly(d,[(3,5),(10,5),(12,7),(12,20),(10,18),(3,18)]); poly(d,[(21,5),(14,5),(12,7),(12,20),(14,18),(21,18)])
CLEAR=(0,0,0,0)
def hole(d,cx,cy,r): d.ellipse([*P(cx-r,cy-r),*P(cx+r,cy+r)],fill=CLEAR)
@reg('Gear')
def _(d):
    circ(d,12,12,6.8,fill=True)
    for a in range(0,360,45):
        r=math.radians(a); line(d,[(12+5*math.cos(r),12+5*math.sin(r)),(12+9*math.cos(r),12+9*math.sin(r))],3.6)
    hole(d,12,12,2.8)
@reg('Lock')
def _(d): rrect(d,5,11,19,21,2,fill=True); arc(d,12,8,4,180,360,3); line(d,[(8,8),(8,11)],3); line(d,[(16,8),(16,11)],3)
@reg('Back')
def _(d): line(d,[(15,4),(7,12),(15,20)],3.5)
@reg('Forward')
def _(d): line(d,[(9,4),(17,12),(9,20)],3.5)
@reg('Plus')
def _(d): line(d,[(12,5),(12,19)],3.5); line(d,[(5,12),(19,12)],3.5)
@reg('Map')
def _(d): poly(d,[(3,7),(9,4),(15,7),(21,4),(21,17),(15,20),(9,17),(3,20)]); line(d,[(9,4),(9,17)]); line(d,[(15,7),(15,20)])
@reg('Heart')
def _(d):
    pts=[]
    for t in range(0,360,6):
        a=math.radians(t); x=16*math.sin(a)**3; y=13*math.cos(a)-5*math.cos(2*a)-2*math.cos(3*a)-math.cos(4*a)
        pts.append((12+x*0.52,11.5-y*0.52))
    poly(d,pts)
@reg('HeartFill')
def _(d):
    pts=[]
    for t in range(0,360,6):
        a=math.radians(t); x=16*math.sin(a)**3; y=13*math.cos(a)-5*math.cos(2*a)-2*math.cos(3*a)-math.cos(4*a)
        pts.append((12+x*0.62,11.5-y*0.62))
    poly(d,pts,fill=True)
@reg('Shield')
def _(d): poly(d,[(12,3),(19,6),(19,12),(17,17),(12,21),(7,17),(5,12),(5,6)])
@reg('Bolt')
def _(d): poly(d,[(13,3),(5,14),(11,14),(10,21),(18,10),(12,10)])
@reg('Mouth')
def _(d): line(d,[(4,10),(20,10)]); arc(d,12,10,8,0,180)
@reg('Coins')
def _(d): circ(d,12,12,8); line(d,[(12,8),(12,16)])
@reg('Magnet')
def _(d): line(d,[(7,4),(7,12)],4); line(d,[(17,4),(17,12)],4); arc(d,12,12,5,0,180,4); line(d,[(5,7),(9,7)],2); line(d,[(15,7),(19,7)],2)
@reg('Skull')
def _(d): circ(d,12,10,8,fill=True); rrect(d,8,14,16,21,1.5,fill=True); hole(d,8.8,10,2.2); hole(d,15.2,10,2.2)
@reg('Search')
def _(d): circ(d,11,11,6); line(d,[(16,16),(20,20)],3)
@reg('Check')
def _(d): line(d,[(5,12.5),(10,17),(19,7)],3.5)
@reg('Star')
def _(d):
    pts=[]
    for i in range(10):
        a=math.radians(-90+i*36); r=9.5 if i%2==0 else 4.2; pts.append((12+r*math.cos(a),12.5+r*math.sin(a)))
    poly(d,pts,fill=True)
@reg('Close')
def _(d): line(d,[(6,6),(18,18)],3.5); line(d,[(18,6),(6,18)],3.5)
@reg('Friends')
def _(d): circ(d,9,9,3.5); arc(d,9,20,6.5,180,360); circ(d,17,8,2.8); arc(d,17,18,5,200,340)
@reg('Podium')
def _(d): rrect(d,9,6,15,20,1); rrect(d,3,11,9,20,1); rrect(d,15,13,21,20,1)
@reg('Question')
def _(d): arc(d,12,8.5,4.5,180,420,3.2); line(d,[(14.2,12.4),(12,14),(12,15.5)],3.2); circ(d,12,19.5,1.8,fill=True)
@reg('Sad')
def _(d): circ(d,12,12,9); circ(d,9,10,1.2,fill=True); circ(d,15,10,1.2,fill=True); arc(d,12,18,4,200,340)
for n,fn in icons.items():
    im,d=ic(); fn(d); save(im,'Icons/'+n+'.png',N,N)
print(len(icons),'ikon')
