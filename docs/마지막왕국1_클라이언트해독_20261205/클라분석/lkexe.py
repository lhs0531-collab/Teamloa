"""client.exe 분석 공용 도구: 주소 변환, 읽기, 디스어셈블, 델파이 VMT 복원."""
import sys, os, struct, json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'libs'))
import pefile
from capstone import Cs, CS_ARCH_X86, CS_MODE_32

EXE = r'D:\게임제작\마지막왕국\client.exe'


class Exe:
    def __init__(self, path=EXE):
        self.pe = pefile.PE(path, fast_load=False)
        self.base = self.pe.OPTIONAL_HEADER.ImageBase
        self.image = self.pe.get_memory_mapped_image()
        self.secs = []
        for s in self.pe.sections:
            self.secs.append((s.Name.rstrip(b'\0').decode(), self.base + s.VirtualAddress,
                              self.base + s.VirtualAddress + max(s.Misc_VirtualSize, s.SizeOfRawData)))
        code = [s for s in self.secs if s[0] == 'CODE'][0]
        self.code_lo, self.code_hi = code[1], code[2]
        self.md = Cs(CS_ARCH_X86, CS_MODE_32)
        self.md.detail = True
        self.imports = {}
        for d in self.pe.DIRECTORY_ENTRY_IMPORT:
            for i in d.imports:
                nm = i.name.decode() if i.name else '#%d' % i.ordinal
                self.imports[i.address] = d.dll.decode().lower().replace('.dll', '') + '.' + nm

    def ok(self, va):
        return self.base <= va < self.base + len(self.image)

    def rd(self, va, n):
        o = va - self.base
        return bytes(self.image[o:o + n])

    def u8(self, va): return self.image[va - self.base]
    def u16(self, va): return struct.unpack_from('<H', self.image, va - self.base)[0]
    def u32(self, va): return struct.unpack_from('<I', self.image, va - self.base)[0]
    def i32(self, va): return struct.unpack_from('<i', self.image, va - self.base)[0]

    def sstr(self, va):
        n = self.u8(va)
        return self.rd(va + 1, n).decode('cp949', 'replace')

    def cstr(self, va, maxlen=512):
        b = self.rd(va, maxlen)
        e = b.find(b'\0')
        return b[:e if e >= 0 else maxlen].decode('cp949', 'replace')

    def is_code(self, va):
        return self.code_lo <= va < self.code_hi

    def dis(self, va, n=None, end=None):
        size = (end - va) if end else (n or 0x200)
        return list(self.md.disasm(self.rd(va, size), va))


# ---------- 델파이 3~7 VMT ----------
# 이 EXE는 델파이 2 계열 배치(vmtSelfPtr=-64)다.
VMT = dict(self=-64, intf=-60, auto=-56, init=-52, typeinfo=-48, field=-44, method=-40,
           dynamic=-36, classname=-32, instsize=-28, parent=-24)


def find_vmts(x):
    """vmtSelfPtr가 자기 자신을 가리키는 구조를 찾는다."""
    res = {}
    img = x.image
    lo = x.code_lo - x.base
    hi = x.code_hi - x.base
    for o in range(lo, hi - 4, 4):
        v = struct.unpack_from('<I', img, o)[0]
        if v == x.base + o + 64:
            vmt = v
            try:
                cn = x.u32(vmt - 32)
                if not x.ok(cn):
                    continue
                name = x.sstr(cn)
                if not name or not all(c.isalnum() or c == '_' for c in name):
                    continue
                res[vmt] = name
            except Exception:
                pass
    return res


def vmt_info(x, vmt, names):
    d = {'vmt': vmt, 'name': names.get(vmt)}
    par = x.u32(vmt - 24)
    if par:
        pv = x.u32(par) if x.ok(par) else 0
        d['parent'] = names.get(pv, hex(pv))
        d['parent_vmt'] = pv
    d['instsize'] = x.u32(vmt - 28)
    # published methods
    mt = x.u32(vmt - 40)
    meths = []
    if mt and x.ok(mt):
        cnt = x.u16(mt)
        p = mt + 2
        for _ in range(cnt):
            sz = x.u16(p)
            addr = x.u32(p + 2)
            nm = x.sstr(p + 6)
            meths.append((addr, nm))
            p += sz
    d['methods'] = meths
    # published fields
    ft = x.u32(vmt - 44)
    fields = []
    if ft and x.ok(ft):
        cnt = x.u16(ft)
        p = ft + 6
        for _ in range(cnt):
            off = x.u32(p)
            idx = x.u16(p + 4)
            nm = x.sstr(p + 6)
            fields.append((off, nm, idx))
            p += 7 + x.u8(p + 6)
    d['fields'] = fields
    # dynamic methods (message handlers)
    dt = x.u32(vmt - 36)
    dyn = []
    if dt and x.ok(dt):
        cnt = x.u16(dt)
        ids = [x.u16(dt + 2 + 2 * i) for i in range(cnt)]
        adr = [x.u32(dt + 2 + 2 * cnt + 4 * i) for i in range(cnt)]
        dyn = list(zip(ids, adr))
    d['dynamic'] = dyn
    # virtual methods: from vmt until next structure (approx: read while code ptr)
    virt = []
    p = vmt
    while True:
        v = x.u32(p)
        if not x.is_code(v) or len(virt) > 400:
            break
        # stop if we run into another vmt's self ptr
        if x.u32(p) == p + 64:
            break
        virt.append(v)
        p += 4
    d['virtual'] = virt
    return d
