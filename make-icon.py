"""Draw the app's original monitor/record icon at Windows icon sizes."""
from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parent
out = root / 'assets'
out.mkdir(exist_ok=True)
im = Image.new('RGBA', (1024, 1024))
d = ImageDraw.Draw(im)
d.rounded_rectangle((32, 32, 992, 992), radius=210, fill='#1557C0')
d.rounded_rectangle((150, 220, 866, 710), radius=60, fill='#FFFFFF')
d.rounded_rectangle((188, 258, 828, 650), radius=26, fill='#122540')
d.rounded_rectangle((452, 706, 572, 794), radius=12, fill='#FFFFFF')
d.rounded_rectangle((337, 783, 687, 825), radius=21, fill='#FFFFFF')
d.ellipse((574, 478, 886, 790), fill='#FFFFFF')
d.ellipse((599, 503, 861, 765), fill='#F44352')
d.ellipse((642, 535, 706, 599), fill='#FF7982')
im.save(out / 'screen-recorder.ico', sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
im.resize((256,256),Image.Resampling.LANCZOS).save(out / 'screen-recorder.png')
