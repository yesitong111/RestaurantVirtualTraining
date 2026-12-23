from PIL import Image,ImageDraw,ImageFont
for i,(name,col) in enumerate([('土鸡汤','#9d6220'),('番茄','#b4321b'),('麻辣火锅','#601818')]):
 im=Image.new('RGB',(400,510),col);d=ImageDraw.Draw(im)
 for y in [16,477]:d.rectangle((12,y,388,y+8),fill='#efd999')
 for txt,y,size in [('米 线 大 王',76,33),(name,218,78),('浓 缩 汤 料',328,48),('01  ·  单份装',426,28)]:
  d.text((200,y),txt,font=ImageFont.truetype("msyhbd.ttc",size),anchor='mm',fill='#fff4db')
 im.save(f'Assets/Art/Kitchen051/Label{i}.png')
