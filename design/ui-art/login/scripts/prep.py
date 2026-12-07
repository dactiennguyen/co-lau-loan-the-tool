"""Login/splash background redraw (design/ui-art/login): original 16:9 / 9:16 -> Codex canvas 1536x1024 / 1024x1536,
centred, magenta strips (Codex extends the scene into them; post.py crops them away again).
python3 prep.py   -> raw/<job>/in.png + prompt.txt"""
from PIL import Image
import os
ROOT = '/Volumes/D/TEST/co-lau-loan-the/'
X1 = ROOT + 'games/Assets/GameAssets/ui/x1/'
D = ROOT + 'design/ui-art/login/'
JOBS = {'splash': 'splash', 'splash_portrait': 'splash', 'bg_login': 'login', 'bg_login_portrait': 'login'}

def canvas(src):
    im = Image.open(X1 + src + '.jpg').convert('RGB')
    land = im.width > im.height
    W, H = (1536, 1024) if land else (1024, 1536)
    fit = im.resize((1536, 864) if land else (864, 1536), Image.LANCZOS)
    out = Image.new('RGB', (W, H), (255, 0, 255))
    out.paste(fit, ((W - fit.width) // 2, (H - fit.height) // 2))
    return out, land

common = open(D + 'prompts/common.txt').read()
for job, scene in JOBS.items():
    im, land = canvas(job)
    os.makedirs(D + 'raw/' + job, exist_ok=True)
    im.save(D + 'raw/' + job + '/in.png')
    strips = 'top and bottom' if land else 'left and right'
    text = common.replace('{STRIPS}', strips) + '\n' + open(D + 'prompts/' + scene + '.txt').read()
    open(D + 'raw/' + job + '/prompt.txt', 'w').write(text)
    print(job, im.size)
