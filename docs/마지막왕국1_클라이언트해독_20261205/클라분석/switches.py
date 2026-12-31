"""사용: python switches.py <함수주소> — 함수 안의 jmp [reg*4+tbl] 스위치를 풀어 case→주소를 출력."""
import d, re
from d import x, fend

f = int(d.sys.argv[1], 16)
end = fend(f)
ins = list(x.md.disasm(x.rd(f, end - f), f))
for i, it in enumerate(ins):
    m = re.match(r'dword ptr \[(\w+)\*4 \+ (0x[0-9a-f]+)\]', it.op_str)
    if it.mnemonic == 'jmp' and m:
        tbl = int(m.group(2), 16)
        # 앞쪽에서 bias(add/sub reg, imm), 상한(cmp reg, imm), 바이트 인덱스 테이블(mov al, [reg+tbl]) 찾기
        bias = 0; hi = None; btab = None
        for b in reversed(ins[max(0, i - 8):i]):
            mm = re.match(r'(\w+), (byte ptr )?\[(\w+) \+ (0x[0-9a-f]+)\]', b.op_str)
            if b.mnemonic in ('mov', 'movzx') and mm and mm.group(2):
                btab = int(mm.group(4), 16)
            if b.mnemonic == 'cmp' and hi is None:
                v = b.op_str.split(', ')[-1]
                if re.match(r'(0x)?[0-9a-f]+$', v): hi = int(v, 0)
            if b.mnemonic in ('add', 'sub') and re.search(r', (-?0x[0-9a-f]+|-?\d+)$', b.op_str):
                v = int(b.op_str.split(', ')[-1], 0)
                bias = -v if b.mnemonic == 'add' else v
                break
        n = (hi or 0) + 1
        print('switch @%08x table %08x bias %d n %d bytetab %s' % (it.address, tbl, bias, n, hex(btab) if btab else None))
        if btab:
            idx = x.rd(btab, n)
            for k, j in enumerate(idx):
                print('   case 0x%02x -> %08x' % (k + bias, x.u32(tbl + 4 * j)))
        else:
            for k in range(n):
                print('   case 0x%02x -> %08x' % (k + bias, x.u32(tbl + 4 * k)))
