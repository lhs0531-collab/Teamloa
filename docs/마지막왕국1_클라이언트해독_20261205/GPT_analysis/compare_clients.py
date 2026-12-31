import struct,hashlib,json,re,difflib,datetime
from pathlib import Path
paths=[Path('D:/게임제작/마지막왕국/client.exe'),Path('F:/바탕화면/lakin/client.exe')]
def pe(path):
 b=path.read_bytes();p=struct.unpack_from('<I',b,60)[0];o=p+24;count=struct.unpack_from('<H',b,p+6)[0];t=o+struct.unpack_from('<H',b,p+20)[0]
 secs=[]
 for i in range(count):
  q=t+i*40;name=b[q:q+8].split(b'\0')[0].decode();vs,va,n,r=struct.unpack_from('<IIII',b,q+8);raw=b[r:r+n]
  secs.append(dict(name=name,virtual_size=vs,rva=va,raw_size=n,offset=r,sha256=hashlib.sha256(raw).hexdigest()))
 strings={m.group().decode('ascii') for m in re.finditer(rb'[\x20-\x7e]{5,}',b)}
 return b,dict(path=str(path),size=len(b),sha256=hashlib.sha256(b).hexdigest(),machine=hex(struct.unpack_from('<H',b,p+4)[0]),timestamp=struct.unpack_from('<I',b,p+8)[0],entry=hex(struct.unpack_from('<I',b,o+16)[0]),image_base=hex(struct.unpack_from('<I',b,o+28)[0]),sections=secs),strings
a,ai,astr=pe(paths[0]);b,bi,bstr=pe(paths[1]);result={'existing':ai,'attached':bi,'sections':[],'ascii_only_existing':sorted(astr-bstr),'ascii_only_attached':sorted(bstr-astr)}
for x,y in zip(ai['sections'],bi['sections']):
 aa=a[x['offset']:x['offset']+x['raw_size']];bb=b[y['offset']:y['offset']+y['raw_size']]
 item={'left':x['name'],'right':y['name'],'identical':aa==bb,'positional_different_bytes':sum(c!=d for c,d in zip(aa,bb))+abs(len(aa)-len(bb))}
 if x['name']=='CODE':
  step=64;sm=difflib.SequenceMatcher(None,[aa[i:i+step] for i in range(0,len(aa),step)],[bb[i:i+step] for i in range(0,len(bb),step)],autojunk=True)
  blocks=sm.get_matching_blocks();item['aligned_64byte_matching_bytes']=sum(v.size*step for v in blocks);item['large_matching_blocks']=[{'left_va':hex(0x400000+x['rva']+v.a*step),'right_va':hex(0x400000+y['rva']+v.b*step),'length':v.size*step} for v in blocks if v.size*step>=1024]
 result['sections'].append(item)
out=Path(__file__).parent/'client-comparison.json';out.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
for k in ('existing','attached'):print(k,json.dumps({x:result[k][x] for x in ('size','sha256','timestamp','entry','image_base')},ensure_ascii=True))
print('sections',json.dumps(result['sections'],ensure_ascii=True))
print('only existing',json.dumps(result['ascii_only_existing'],ensure_ascii=True));print('only attached',json.dumps(result['ascii_only_attached'],ensure_ascii=True))
