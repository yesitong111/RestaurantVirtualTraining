"""Generate local training table codes. No live merchant URL or payment link."""
import qrcode
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
p=Path('Assets/Art/Kitchen051')
p.mkdir(parents=True,exist_ok=True)
for i in range(1,10):
    im=Image.new('RGB',(512,720),'#12483d')
    draw=ImageDraw.Draw(im)
    draw.text((256,69),f'{i:02} 桌  ·  扫码点单',font=ImageFont.truetype('msyhbd.ttc',51),fill='white',anchor='mm')
    code=qrcode.make('training-table:%02d'%i).convert('RGB')
    im.paste(code.resize((448,448),Image.Resampling.NEAREST),(32,143))
    draw.text((256,650),'米线大王   /   模拟训练',font=ImageFont.truetype('msyhbd.ttc',33),fill='#ffdba0',anchor='mm')
    im.save(p/f'Table{i}.png')
