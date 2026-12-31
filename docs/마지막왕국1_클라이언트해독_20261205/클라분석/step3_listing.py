"""게임 고유 코드 전체 주석 디스어셈블(out/game.asm)과 함수 색인(out/game_index.txt)."""
import d, re
from d import x, names, starts, fend, label

REGIONS = [(0x434d00, 0x439600, 'game-lib (TAns2Image, TStringDb, TComDataList, THangul)'),
           (0x442700, 0x443b00, 'TMap / TObjectDataList / TTileDataList'),
           (0x445900, 0x446000, 'TEventButton/TGauge'),
           (0x446000, 0x447200, 'TBltBitmap / LZRW1KH / TILabel'),
           (0x460b00, 0x477200, 'game forms & objects')]

asm = open(d.os.path.join(d.HERE, 'out', 'game.asm'), 'w', encoding='utf-8')
idx = open(d.os.path.join(d.HERE, 'out', 'game_index.txt'), 'w', encoding='utf-8')
for lo, hi, title in REGIONS:
    asm.write('\n;;;;;;;; %s %08x-%08x\n' % (title, lo, hi))
    idx.write('\n## %s\n' % title)
    for s in starts:
        if not (lo <= s < hi):
            continue
        lines = []
        d.show(s, maxn=100000, out=lines.append)
        asm.write('\n'.join(lines) + '\n\n')
        refs = []
        for l in lines[1:]:
            for m in re.findall(r"[cs]?'[^']{2,60}'", l):
                if m not in refs: refs.append(m)
        callees = []
        for l in lines[1:]:
            if ' call ' in l or '  call ' in l:
                m = re.search(r';\s*(\S.*)$', l)
                if m and m.group(1) not in callees: callees.append(m.group(1))
        idx.write('%08x %5d %-36s %s %s\n' % (s, fend(s) - s, names.get(s, ''), ' '.join(refs)[:300],
                                               ('-> ' + ', '.join(c for c in callees if c[0] not in "cs'[")[:200]) if callees else ''))
asm.close(); idx.close()
print('ok')
