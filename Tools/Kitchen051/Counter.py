from PIL import Image,ImageDraw,ImageFont
im=Image.new('RGB',(1080,640),'#f9f3e7')
d=ImageDraw.Draw(im)
def label(x,y,s,n,c='#143937'):
 d.text((x,y),s,font=ImageFont.truetype("msyhbd.ttc",n),anchor='lm',fill=c)
d.rectangle((0,0,1080,137),fill='#113f3d')
label(56,67,'米线大王    |    自助点单',48,'#fff3d3')
label(784,68,'堂食    /    打包',33,'#f0d7ac')
for i,(dish,taste,col) in enumerate([('土鸡汤米线','土鸡块','#975916'),('番茄肥牛米线','肥牛卷','#bd4121'),('麻辣火锅米线','午餐肉','#8e221a')]):
 y=160+i*132
 d.rounded_rectangle((50,y,1030,y+112),radius=22,fill='#ffffff')
 d.rounded_rectangle((70,y+18,157,y+94),radius=15,fill=col)
 label(90,y+55,'0'+str(i+1),36,'white')
 label(202,y+55,dish,45);label(685,y+55,taste,34,col);label(944,y+55,'+',50,col)
label(274,598,'按 E 选择米线    ·    前台及后厨自动出票',28)
im.save('Assets/Art/Kitchen051/Counter.png')
