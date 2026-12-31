"""클라이언트 → 서버 송신 지점: SendPacket(0x46464c) 호출마다 opcode·길이를 추정한다."""
import d, re
from d import x, names, starts, fend

SEND = 0x46464c
db = d.db
res = []
for f in sorted(int(c, 16) for c in db['callers'][('%x' % SEND)]):
    ins = list(x.md.disasm(x.rd(f, fend(f) - f), f))
    for i, it in enumerate(ins):
        if it.mnemonic == 'call' and it.op_str == hex(SEND):
            back = ins[max(0, i - 60):i]
            buf = None; ln = None
            for b in reversed(back):
                if buf is None and b.mnemonic == 'lea' and b.op_str.startswith('ecx,'):
                    buf = b.op_str.split('[', 1)[1].rstrip(']')
                if buf is None and b.mnemonic == 'mov' and b.op_str == 'ecx, esp':
                    buf = 'esp'
                if ln is None and b.mnemonic == 'mov' and b.op_str.startswith('edx, ') and re.match(r'edx, (0x[0-9a-f]+|\d+)$', b.op_str):
                    ln = b.op_str.split(', ')[1]
            op = None
            if buf:
                for b in reversed(back):
                    if b.mnemonic == 'mov' and b.op_str.startswith('byte ptr [%s],' % buf):
                        op = b.op_str.split(', ')[1]; break
            res.append((it.address, f, names.get(f, ''), op, ln, buf))
for a, f, n, op, ln, buf in res:
    print('%08x in %08x %-34s opcode=%-6s len=%-6s buf=%s' % (a, f, n, op, ln, buf))
