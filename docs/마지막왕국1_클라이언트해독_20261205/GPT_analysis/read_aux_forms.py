from pathlib import Path
import struct,json
class Reader:
 def __init__(self,b):self.b=b;self.p=4
 def take(self,n):v=self.b[self.p:self.p+n];self.p+=n;return v
 def num(self,fmt):return struct.unpack(fmt,self.take(struct.calcsize(fmt)))[0]
 def s(self):return self.take(self.num('<B')).decode('cp949',errors='replace')
 def val(self,t=None):
  t=self.num('<B') if t is None else t
  if t in (0,13):return None
  if t in (8,9):return t==9
  if t in (2,3,4,15,16,17,19,21):return self.num({2:'<b',3:'<h',4:'<i',15:'<f',16:'<q',17:'<d',19:'<q',21:'<d'}[t])
  if t==5:return self.take(10).hex()
  if t in (6,7):return self.s()
  if t in (10,12,18,20):
   n=self.num('<I');b=self.take(n*(2 if t==18 else 1))
   return {'binary_bytes':len(b)} if t==10 else b.decode('utf-16le' if t==18 else 'utf-8' if t==20 else 'cp949',errors='replace')
  if t==11:
   a=[]
   while (s:=self.s()):a.append(s)
   return a
  if t==1:
   a=[]
   while (v:=self.num('<B')):a.append(self.val(v))
   return a
  if t==14:
   a=[]
   while (v:=self.num('<B')):
    if v!=1:raise ValueError(v)
    a.append(self.props())
   return a
  raise ValueError(('type',t,self.p))
 def props(self):
  d={}
  while (k:=self.s()):d[k]=self.val()
  return d
 def obj(self):
  if self.b[self.p]>=240:self.take(1)
  c=self.s();n=self.s();d=self.props();children=[]
  while self.b[self.p]:children.append(self.obj())
  self.take(1);return dict(cls=c,name=n,props=d,children=children)
def walk(o):
 yield {k:v for k,v in o.items() if k!='children'}
 for c in o['children']:yield from walk(c)
if __name__=='__main__':
 import sys
 sys.stdout.reconfigure(encoding='utf-8')
 m=json.loads(Path('D:/게임제작/analysis/aux-resources.json').read_text(encoding='utf-8'));out={}
 for name,e in m.items():
  b=Path(e['subject']['local_path']).read_bytes();forms={}
  for r in e['normalized_result']['resources']:
   if r['type'].get('id')==10 and r['name'].get('name','').startswith('T'):
    loc=r['payload']['location'];o=Reader(b[loc['offset']:loc['offset']+loc['bytes']]).obj();forms[r['name']['name']]=o
    print(name,r['name']['name'])
    for x in walk(o):
     ps={k:v for k,v in x['props'].items() if k in ['Caption','Text','Items.Strings','FileName','Address'] or k.startswith('On')}
     if ps:print(x['cls'],x['name'],json.dumps(ps,ensure_ascii=False))
  out[name]=forms
 Path('D:/게임제작/analysis/aux-forms.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),encoding='utf-8')
