"""重畫全部的美術圖：python3 Tools/art/build.py（大約 3 分鐘）。
改了哪一批就只跑那一批：python3 Tools/art/build.py food beasts
每一批自己記得哪些圖是 高解析度，寫進 Resources/art_hd.txt，遊戲照那份清單換算大小。"""
import sys, os
import px
ALL = ['people', 'portraits', 'food', 'beasts', 'tiles', 'props', 'town', 'misc', 'rooms', 'scenes', 'backdrop']
def main(names):
    p = os.path.join(px.RES, 'art_hd.txt'); keep = set(open(p, encoding='utf8').read().split()) if os.path.exists(p) and names else set()
    for n in names or ALL:
        m = __import__(n); m.build(); print(n)
        if n == 'food': m.build2()
    open(p, 'w', encoding='utf8').write('\n'.join(sorted(keep | set(px.HD))) + '\n'); print(len(keep | set(px.HD)), '張高解析度的圖')
def pack():
    """把 Resources 裡的圖包成 ArtPack.zip（放到 Unity 專案最外層，再按選單 Mars Diner → Import Art Pack）。"""
    import zipfile
    out = os.path.join(px.HERE, '..', '..', '..', '..', 'ArtPack.zip')
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_STORED) as z:
        for d in ('Art', 'World'):
            for r, _, fs in os.walk(os.path.join(px.RES, d)):
                for f in fs:
                    if f.endswith('.png'): p = os.path.join(r, f); z.write(p, os.path.relpath(p, px.RES).replace(os.sep, '/'))
        z.write(os.path.join(px.RES, 'art_hd.txt'), 'art_hd.txt')
        z.writestr('remove.txt', '\n'.join('Art/%s.png' % n for n in OLD))
    print(os.path.abspath(out))
# v0.79 起不用的舊圖（sky_bg、mesa 是 v0.83）
OLD = ['edge_%s_%d' % (a, i) for a in ('bottom', 'left', 'right', 'top') for i in range(3)] + ['farm_ground', 'habitat', 'heart_core', 'kitchen', 'mesa_0', 'mesa_1', 'mesa_2', 'pot', 'rock_0', 'rock_1', 'rock_2', 'sky', 'sky_bg', 'soil_0', 'soil_1', 'soil_2', 'soil_3', 'solar', 'table', 'wall_0', 'wall_1', 'wall_2', 'wall_3']
if __name__ == '__main__':
    if sys.argv[1:] == ['--pack']: pack()
    else: main(sys.argv[1:])
