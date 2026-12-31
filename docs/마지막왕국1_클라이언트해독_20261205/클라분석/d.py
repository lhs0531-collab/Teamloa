"""사용: python d.py <주소> [주소...]  — 함수 하나를 이름·문자열 주석과 함께 출력."""
from lkexe import *
from capstone import x86
import bisect

x = Exe()
db = json.load(open(os.path.join(HERE, 'out', 'db.json'), encoding='utf-8'))
names = {int(k, 16): v for k, v in db['names'].items()}
extra = os.path.join(HERE, 'names.txt')
if os.path.exists(extra):
    for line in open(extra, encoding='utf-8'):
        line = line.split('#')[0].strip()
        if line:
            a, n = line.split(None, 1)
            names[int(a, 16)] = n.strip()
strs = {int(k, 16): v for k, v in db['strings'].items()}
starts = sorted(int(s, 16) for s in db['starts'])


def fend(s):
    i = bisect.bisect_right(starts, s)
    return starts[i] if i < len(starts) else x.code_hi


BSS_LO, BSS_HI = 0x47a000, 0x57d000
DATA_LO, DATA_HI = 0x478000, 0x47a000


def label(v):
    v &= 0xffffffff
    if v in names: return names[v]
    if v in strs: return repr(strs[v][:80])
    if BSS_LO <= v < BSS_HI:
        return 'g_%06x' % v
    if DATA_LO <= v < DATA_HI:
        t = x.u32(v)
        if BSS_LO <= t < BSS_HI or t in names:
            return '&' + (names.get(t) or 'g_%06x' % t)
    if x.ok(v) and not x.is_code(v):
        try:
            b = x.rd(v, 64)
            e = b.find(b'\0')
            if e >= 3 and all(32 <= c < 127 or c >= 0xa1 for c in b[:e]):
                return 'c' + repr(b[:e].decode('cp949', 'replace'))
            n = b[0]
            if 2 <= n < 60 and all(32 <= c < 127 or c >= 0xa1 for c in b[1:1 + n]):
                return 's' + repr(b[1:1 + n].decode('cp949', 'replace'))
        except Exception:
            pass
    return None


def show(s, maxn=4000, out=print):
    e = fend(s)
    out('; ==== %08x %s  (size %d)' % (s, names.get(s, ''), e - s))
    n = 0
    for ins in x.md.disasm(x.rd(s, e - s), s):
        cm = []
        for op in ins.operands:
            if op.type == x86.X86_OP_IMM:
                l = label(op.imm)
                if l: cm.append(l)
            elif op.type == x86.X86_OP_MEM and op.mem.base == 0 and op.mem.index == 0:
                l = label(op.mem.disp)
                if l: cm.append('[' + l + ']')
        out('%08x  %-7s %-44s %s' % (ins.address, ins.mnemonic, ins.op_str, ('; ' + ' | '.join(cm)) if cm else ''))
        n += 1
        if n > maxn: break


if __name__ == '__main__':
    for a in sys.argv[1:]:
        show(int(a, 16))
        print()
