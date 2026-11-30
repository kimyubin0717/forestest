from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).parent
sheet = Image.new('RGB', (1280, 776), '#172130')
draw = ImageDraw.Draw(sheet)
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 18)
for index, (name, label) in enumerate([
    ('tool-0-rest', 'AXE / REST'), ('tool-0-swing', 'AXE / MANUAL SWING'),
    ('tool-1-rest', 'PICKAXE / REST'), ('tool-1-swing', 'PICKAXE / MANUAL SWING'),
]):
    image = Image.open(root / (name + '.png'))
    assert image.size == (1280, 720)
    image = image.resize((640, 360), Image.Resampling.LANCZOS)
    x, y = (index % 2) * 640, (index // 2) * 388
    draw.text((x + 14, y + 4), label, fill='white', font=font)
    sheet.paste(image, (x, y + 28))
sheet.save(root / 'first-person-poses.png')
print('Saved first-person-poses.png')
