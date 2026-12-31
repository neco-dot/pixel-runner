from PIL import Image, ImageDraw
import io, os

art = r'C:\Users\neco_\Documents\deepseek-harness\default-workspace\pixel-runner\UnityProject\Assets\Resources\Art'
out = r'C:\Users\neco_\Documents\deepseek-harness\default-workspace\pixel-runner\lava-bubbles-preview.png'
sh = Image.new('RGB', (4 * 170, 180), (70, 80, 95))
d = ImageDraw.Draw(sh)
for i in range(4):
    raw = open(os.path.join(art, 'lava_%d.bytes' % i), 'rb').read()
    im = Image.open(io.BytesIO(raw)).convert('RGBA').resize((144, 144), Image.NEAREST)
    sh.paste(im, (i * 170 + 13, 28), im)
    d.text((i * 170 + 8, 8), 'lava_%d (frame %d)' % (i, i), fill=(255, 255, 255))
sh.save(out)
print(out)
