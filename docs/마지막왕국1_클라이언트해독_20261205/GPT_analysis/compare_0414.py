from pathlib import Path
import sys,json,hashlib,re,struct
sys.path.insert(0,'D:/게임제작/analysis')
sys.path.insert(0,'D:/게임제작/클라분석/libs')
from read_aux_forms import Reader,walk
import pefile
sys.stdout.reconfigure(encoding='utf-8')
out=Path('D:/게임제작/analysis/client-0414-comparison');out.mkdir(exist_ok=True)
paths=[Path('D:/게임제작/마지막왕국/client.exe'),Path('F:/바탕화면/0414/Client.exe')]
results=[]
for path in paths:
 b=path.read_bytes();pe=pefile.PE(data=b);forms={}
 for typ in pe.DIRECTORY_ENTRY_RESOURCE.entries:
  if typ.id!=10:continue
  for ent in typ.directory.entries:
   if not ent.name:continue
   name=str(ent.name)
   if not name.startswith('TFRM'):continue
   d=ent.directory.entries[0].data.struct
   raw=pe.get_data(d.OffsetToData,d.Size)
   try:forms[name]=Reader(raw).obj()
   except Exception as e:forms[name]={'error':str(e)}
 strings=set(x.decode('ascii') for x in re.findall(rb'[\x20-\x7e]{5,}',b))
 bmps=[]
 for m in re.finditer(b'BM',b):
  p=m.start()
  if p+54>len(b):continue
  size=struct.unpack_from('<I',b,p+2)[0]
  if 54<=size<=len(b)-p and b[p+14:p+18]==b'\x28\0\0\0':bmps.append(hashlib.sha256(b[p:p+size]).hexdigest())
 results.append(dict(path=str(path),size=len(b),sha256=hashlib.sha256(b).hexdigest(),sections=[dict(name=s.Name.rstrip(b'\0').decode(),bytes=s.SizeOfRawData,sha256=hashlib.sha256(s.get_data()).hexdigest()) for s in pe.sections],imports={d.dll.decode():[i.name.decode() if i.name else i.ordinal for i in d.imports] for d in pe.DIRECTORY_ENTRY_IMPORT},forms=forms,strings=sorted(strings),bmps=bmps))
(out/'comparison.json').write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding='utf-8')
for r in results:
 print(r['path'],r['sections'])
for n in ['TFRMLOGIN2','TFRMSELCHAR2']:
 print('\nNEW FORM',n)
 for x in walk(results[1]['forms'][n]):print(json.dumps(x,ensure_ascii=False))
print('IMPORT DIFFERENCES')
for dll in sorted(set(results[0]['imports'])|set(results[1]['imports'])):
 a=set(results[0]['imports'].get(dll,[]));b=set(results[1]['imports'].get(dll,[]))
 if a!=b:print(dll,'added',b-a,'removed',a-b)
print('BITMAPS',len(results[0]['bmps']),len(results[1]['bmps']),'identical',len(set(results[0]['bmps'])&set(results[1]['bmps'])))
print('ADDED STRINGS',json.dumps([s for s in set(results[1]['strings'])-set(results[0]['strings']) if re.search(r'char|login|logon|\.jpg|\.bmp|\.at[zdm]|version|kingdom',s,re.I)],ensure_ascii=False))
