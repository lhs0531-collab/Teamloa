import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'libs'))
import pefile

EXE = r'D:\게임제작\마지막왕국\client.exe'
pe = pefile.PE(EXE)
print('ImageBase %08x  Entry %08x' % (pe.OPTIONAL_HEADER.ImageBase, pe.OPTIONAL_HEADER.AddressOfEntryPoint + pe.OPTIONAL_HEADER.ImageBase))
print('TimeDateStamp', pe.FILE_HEADER.TimeDateStamp)
for s in pe.sections:
    print('%-8s va=%08x vsz=%08x raw=%08x rsz=%08x' % (s.Name.rstrip(b'\0').decode(), s.VirtualAddress + pe.OPTIONAL_HEADER.ImageBase, s.Misc_VirtualSize, s.PointerToRawData, s.SizeOfRawData))
for d in pe.DIRECTORY_ENTRY_IMPORT:
    names = [(i.name.decode() if i.name else '#%d' % i.ordinal) for i in d.imports]
    print('\n[%s] %d' % (d.dll.decode(), len(names)))
    print('  ' + ', '.join(names))
