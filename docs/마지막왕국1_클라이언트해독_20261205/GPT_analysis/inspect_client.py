"""Read-only PE helpers for supplementing REA's undefined Delphi method coverage."""
import sys, struct, pathlib, json, hashlib
sys.path.insert(0, str(pathlib.Path(__file__).parent / 'python-libs'))
from capstone import Cs, CS_ARCH_X86, CS_MODE_32
PATH = pathlib.Path(__file__).parent.parent / '마지막왕국' / 'client.exe'
data = PATH.read_bytes()
pe = struct.unpack_from('<I', data, 0x3c)[0]
count = struct.unpack_from('<H', data, pe+6)[0]
opts = struct.unpack_from('<H', data, pe+20)[0]
base = struct.unpack_from('<I', data, pe+24+28)[0]
sections=[]
for n in range(count):
    off=pe+24+opts+40*n
    name=data[off:off+8].split(b'\0')[0].decode('ascii')
    vs,va,size,raw=struct.unpack_from('<IIII',data,off+8)
    sections.append((name,base+va,size,raw))
def chunk(addr,size):
    for name,va,n,raw in sections:
        if va<=addr<va+n:
            return data[raw+addr-va:raw+addr-va+min(size,n-(addr-va))]
    raise ValueError(hex(addr))
def disasm(start,end):
    md=Cs(CS_ARCH_X86,CS_MODE_32)
    for ins in md.disasm(chunk(start,end-start),start):
        print(f'{ins.address:08x} {ins.bytes.hex():20} {ins.mnemonic:8} {ins.op_str}')
if __name__=='__main__':
    if sys.argv[1]=='disasm': disasm(int(sys.argv[2],0),int(sys.argv[3],0))
    elif sys.argv[1]=='text':
        start=int(sys.argv[2],0);size=int(sys.argv[3],0)
        print(chunk(start,size).decode('cp949',errors='replace'))
