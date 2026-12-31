import json,pathlib
from read_aux_forms import Reader,walk
p=pathlib.Path(r'D:\게임제작\analysis\client-exe-media')
e=json.loads((p/'rea-resources.json').read_text('utf-8'))
b=pathlib.Path(e['subject']['local_path']).read_bytes()
forms={}
for r in e['normalized_result']['resources']:
 loc=r['payload']['location'];v=b[loc['offset']:loc['offset']+loc['bytes']]
 if v.startswith(b'TPF0'):
  o=Reader(v).obj();forms[r['name']['name']]=o
  for x in walk(o):
   if any(k.startswith('On') or k in ('ShortCut','FileName') for k in x['props']) or any(z in x['cls'].lower() for z in ('sound','wave','image')):
    print(r['name']['name'],json.dumps(x,ensure_ascii=False))
(p/'forms.json').write_text(json.dumps(forms,ensure_ascii=False,indent=2),'utf-8')
for r in json.loads((p/'manifest.json').read_text('utf-8'))['files']:
 if r['kind']=='audio':
  off=r['offset'];print(r['file'],repr(b[max(0,off-120):off]))
for f in ['hotkey.att','Help.txt','ClientIni.ini','gstmenu.ini']:
 print('\nFILE',f);print((pathlib.Path(r'D:\게임제작\마지막왕국')/f).read_bytes().decode('cp949',errors='replace'))
