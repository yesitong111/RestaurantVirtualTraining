"""Draw original fictional shop typography, till mock-up and tile/veneer maps."""
from PIL import Image, ImageDraw, ImageFont
import numpy as np
from pathlib import Path
root=Path(__file__).resolve().parents[2]/'Assets/Art/Store050'
root.mkdir(parents=True,exist_ok=True)
def canvas(w,h,c):
 global im,d
 im=Image.new('RGB',(w,h),c);d=ImageDraw.Draw(im)
def save(n):im.save(root/(n+'.png'))
def title(x,y,s,size,color):
 d.text((x,y),s,font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',size),fill=color,anchor="mm")
cream='#fff2d4'
gold='#edb061'
green='#13483f'
canvas(2048,448,'#34383a')
d.ellipse((121,45,479,403),fill=green,outline=gold,width=10)
d.chord((178,111,422,329),0,180,fill=cream)
d.rounded_rectangle((243,325,357,342),8,fill=gold)
for x in [249,300,351]:
 d.line([(x,193),(x+14,166),(x-5,130),(x+8,102)],gold,13,joint='curve')
title(1235,185,'米 线 大 王',262,cream)
title(1235,371,'R I C E    N O O D L E S      /      汤 鲜 · 米 香',48,gold)
save('Fascia')
canvas(640,940,green)
d.rounded_rectangle((17,17,622,922),25,outline=gold,width=6)
title(320,162,'每日鲜煮',116,cream)
title(320,310,'招 牌 米 线',70,gold)
d.arc((146,333,494,673),0,180,cream,18)
for y in [490,528]:d.line((147,y,492,y),cream,10)
for x in [255,320,385]:d.arc((x-26,392,x+26,470),80,275,gold,11)
title(320,780,'欢迎光临  →',72,cream)
save('Board')
canvas(1200,720,'#edf3f1')
d.rectangle((0,0,1199,95),fill=green)
title(184,44,'米线大王  /  收银',34,cream);title(1051,44,'培训模式   01',30,cream)
for i,t in enumerate(['番茄肥牛','三鲜米线','酸菜肉末','香辣牛肉','原味鸡汤','鲜蔬米线']):
 x=i%3*256+22;y=i//3*285+128
 d.rounded_rectangle((x,y,x+230,y+252),14,fill='white')
 d.ellipse((x+61,y+25,x+169,y+133),fill=['#bd4931','#d5a151','#89934e'][i%3])
 title(x+115,y+182,t,34,green)
d.rectangle((800,100,1200,720),fill='white')
title(1000,160,'当前订单',38,green);title(1000,376,'等待点餐',35,'#647879')
d.rounded_rectangle((829,594,1172,690),14,fill=green);title(1000,640,'确认订单',36,cream)
save('Ordering')
for i,t in enumerate(['番茄肥牛米线','三鲜鸡汤米线','酸菜肉末米线','香辣牛肉米线','现 熬 鸡 汤   ·   每 日 鲜 煮','员工通道','后厨专用   ·   洗手区','欢迎光临']):
 canvas(1536,210,green if i>=4 else '#35271f')
 title(768,97,t,124,cream);save('Text'+str(i))
rng=np.random.default_rng(503)
n=2048
y,x=np.indices((n,n))
noise=rng.normal(0,8,(n,n))
tile=166+noise+np.where((x%512<5)|(y%512<5),-61,0)+np.where((x%512==6)|(y%512==6),20,0)
grain=7*np.sin(x*.23+2*np.sin(y*.004+x*.026))+rng.normal(0,5,n)[None,:]+noise*.36+4*np.sin(x*.055+.9*np.sin(y*.006))
for a,rgb,name in [(tile-166,[165,161,154],'Stone'),(grain,[113,73,48],'Walnut'),(grain,[193,146,85],'Oak')]:
 Image.fromarray(np.clip(a[:,:,None]+rgb,0,255).astype('uint8')).save(root/(name+'.jpg'),quality=94)
