from pathlib import Path
import struct,sys
import inspect_client as c
def select(name):
 c.data=Path('D:/게임제작/마지막왕국/'+name+'.exe').read_bytes()
 p=struct.unpack_from('<I',c.data,60)[0];t=p+24+struct.unpack_from('<H',c.data,p+20)[0];c.sections=[]
 for i in range(struct.unpack_from('<H',c.data,p+6)[0]):
  q=t+40*i;vs,va,n,r=struct.unpack_from('<IIII',c.data,q+8);c.sections.append(('',0x400000+va,n,r))
if __name__=='__main__':
 select(sys.argv[1]);c.disasm(int(sys.argv[2],0),int(sys.argv[3],0))
