"""송신 지점마다 버퍼를 채우는 명령(직전 30개 중 mov [buf..])만 추려 출력."""
import d, re
from d import x, names, fend, label
from capstone import x86

SEND = 0x46464c
for f in sorted(int(c, 16) for c in d.db['callers']['%x' % SEND]):
    ins = list(x.md.disasm(x.rd(f, fend(f) - f), f))
    for i, it in enumerate(ins):
        if it.mnemonic == 'call' and it.op_str == hex(SEND):
            print('--- %08x  %s' % (it.address, names.get(f, '%08x' % f)))
            back = ins[max(0, i - 45):i]
            for b in back:
                s = b.op_str
                if (b.mnemonic in ('mov', 'lea', 'call', 'push', 'movzx') and ('ptr [esp' in s or 'ptr [ebp - ' in s or b.mnemonic == 'call' or s.startswith('edx, ') or s.startswith('ecx, '))):
                    cm = ''
                    for op in b.operands:
                        if op.type == x86.X86_OP_IMM:
                            l = label(op.imm)
                            if l: cm = '  ; ' + l
                        elif op.type == x86.X86_OP_MEM and op.mem.base == 0:
                            l = label(op.mem.disp)
                            if l: cm = '  ; [' + l + ']'
                    print('   %08x %-6s %s%s' % (b.address, b.mnemonic, s, cm))
