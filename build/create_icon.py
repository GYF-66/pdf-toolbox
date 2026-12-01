from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parent.parent
im=Image.new('RGBA',(1024,1024),(0,0,0,0))
d=ImageDraw.Draw(im)
d.rounded_rectangle((32,32,992,992),radius=216,fill='#dc2626')
d.rounded_rectangle((264,180,760,800),radius=36,fill='#fafafa')
d.polygon([(616,180),(760,324),(616,324)],fill='#fca5a5')
d.polygon([(616,180),(760,180),(760,324)],fill='#dc2626')
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',132)
d.text((512,438),'PDF',font=font,anchor='mm',fill='#dc2626')
d.rounded_rectangle((352,572,672,600),radius=14,fill='#dc2626')
d.rounded_rectangle((352,656,584,684),radius=14,fill='#dc2626')
icon=im.resize((256,256),Image.Resampling.LANCZOS)
icon.save(ROOT/'App/PDFPatcher.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
icon.save(ROOT/'App/Resources/pdf-toolbox-icon.png')
print('Created multi-resolution product icon: 16-256 px')

