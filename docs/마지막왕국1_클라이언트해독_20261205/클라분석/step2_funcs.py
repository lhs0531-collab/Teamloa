"""함수 경계·이름·문자열·호출 그래프 데이터베이스를 만든다 (out/db.json)."""
from lkexe import *
import re, collections
from capstone import x86

x = Exe()
cl = json.load(open(os.path.join(HERE, 'out', 'classes.json'), encoding='utf-8'))
names = {}      # va -> name
starts = set()
entry = x.base + x.pe.OPTIONAL_HEADER.AddressOfEntryPoint
starts.add(entry); names[entry] = 'EntryPoint'

NEG = {-20: 'Dispatch?', -16: 'DefaultHandler', -12: 'NewInstance', -8: 'FreeInstance', -4: 'Destroy'}
vmt_of = {}
for d in cl:
    cn = d['name']
    vmt_of[d['vmt']] = cn
    for a, n in d['methods']:
        names.setdefault(a, '%s.%s' % (cn, n)); starts.add(a)
    for i, a in d['dynamic']:
        nm = 'WM_%x' % i if i < 0xC000 else 'dyn%d' % (i - 0x10000)
        names.setdefault(a, '%s.%s' % (cn, nm)); starts.add(a)
    for k, nm in NEG.items():
        a = x.u32(d['vmt'] + k)
        if x.is_code(a):
            starts.add(a)
    for idx, a in enumerate(d['virtual']):
        starts.add(a)
# 부모와 다른 가상함수는 이 클래스의 재정의
byname = {d['vmt']: d for d in cl}
for d in cl:
    pv = d.get('parent_vmt')
    par = byname.get(pv)
    for k, nm in NEG.items():
        a = x.u32(d['vmt'] + k)
        if x.is_code(a) and (not par or x.u32(pv + k) != a):
            names.setdefault(a, '%s.%s' % (d['name'], nm))
    for idx, a in enumerate(d['virtual']):
        pa = par['virtual'][idx] if par and idx < len(par['virtual']) else None
        if pa != a:
            names.setdefault(a, '%s.v%02d' % (d['name'], idx))

for a, n in x.imports.items():
    names[a] = n

# 1차: 상대 call 대상 수집 (바이트 스캔 후 디스어셈블로 확인)
img = x.image
lo, hi = x.code_lo, x.code_hi
for o in range(lo - x.base, hi - x.base - 5):
    if img[o] == 0xE8:
        t = x.base + o + 5 + struct.unpack_from('<i', img, o + 1)[0]
        if lo <= t < hi:
            starts.add(t)
# 코드 영역 안 코드 포인터(이벤트 테이블, 초기화 테이블 등)
for o in range(x.base + 0x77000 - x.base, 0):
    pass

# 디스어셈블해서 실제 명령 경계에 있는 call만 남기며 반복
def linear(start, end):
    return x.md.disasm(x.rd(start, end - start), start)

callers = collections.defaultdict(set)
strs = {}
# Delphi long string 상수: FFFFFFFF len data 00
for m in re.finditer(rb'\xff\xff\xff\xff(....)', bytes(img[lo - x.base:hi - x.base])):
    ln = struct.unpack('<I', m.group(1))[0]
    if 0 < ln < 400:
        va = lo + m.start() + 8
        b = x.rd(va, ln + 1)
        if b[-1] == 0:
            strs[va] = b[:-1].decode('cp949', 'replace')

ss = sorted(s for s in starts if lo <= s < hi)
# 함수 끝: 다음 시작
real = set()
xref_str = collections.defaultdict(set)
code_ptrs = set()
fn_calls = {}
for i, s in enumerate(ss):
    e = ss[i + 1] if i + 1 < len(ss) else hi
    if e - s > 0x8000:
        e = s + 0x8000
    calls = []
    try:
        for ins in x.md.disasm(x.rd(s, e - s), s):
            if ins.mnemonic == 'call':
                op = ins.operands[0]
                if op.type == x86.X86_OP_IMM:
                    calls.append(op.imm); callers[op.imm].add(s)
                elif op.type == x86.X86_OP_MEM and op.mem.base == 0 and op.mem.index == 0:
                    calls.append(op.mem.disp & 0xffffffff)
            for op in ins.operands:
                if op.type == x86.X86_OP_IMM:
                    v = op.imm & 0xffffffff
                    if v in strs:
                        xref_str[v].add(s)
                    elif lo <= v < hi and ins.mnemonic in ('mov', 'push', 'lea'):
                        code_ptrs.add(v)
    except Exception as ex:
        pass
    fn_calls[s] = calls

db = dict(names={'%x' % k: v for k, v in names.items()},
          starts=['%x' % s for s in ss],
          strings={'%x' % k: v for k, v in strs.items()},
          xref_str={'%x' % k: ['%x' % f for f in v] for k, v in xref_str.items()},
          callers={'%x' % k: ['%x' % f for f in v] for k, v in callers.items()},
          calls={'%x' % k: ['%x' % c for c in v] for k, v in fn_calls.items()},
          code_ptrs=['%x' % c for c in sorted(code_ptrs)])
json.dump(db, open(os.path.join(HERE, 'out', 'db.json'), 'w', encoding='utf-8'), ensure_ascii=False)
print('functions', len(ss), 'named', sum(1 for s in ss if s in names), 'strings', len(strs))
top = sorted(callers.items(), key=lambda kv: -len(kv[1]))[:60]
for t, c in top:
    print('%08x %4d %s' % (t, len(c), names.get(t, '')))
