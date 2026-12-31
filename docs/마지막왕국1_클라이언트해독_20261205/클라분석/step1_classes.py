from lkexe import *

x = Exe()
names = find_vmts(x)
print('VMT', len(names))
out = []
for vmt in sorted(names):
    out.append(vmt_info(x, vmt, names))
json.dump(out, open(os.path.join(HERE, 'out', 'classes.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
# 사람이 읽는 목록: 게임 고유 클래스(VCL/DelphiX 아닌 것 추정) 우선
for d in out:
    print('%08x %-28s <- %-22s size=%-5d meth=%d dyn=%d virt=%d' % (
        d['vmt'], d['name'], d.get('parent', '-'), d['instsize'], len(d['methods']), len(d['dynamic']), len(d['virtual'])))
