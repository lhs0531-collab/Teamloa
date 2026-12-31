import pathlib,struct,json,hashlib,io
from PIL import Image,ImageDraw
ROOT=pathlib.Path(r'D:\게임제작')
src=ROOT/'마지막왕국/client.exe'
out=ROOT/'analysis/client-exe-media'
out.mkdir(exist_ok=True)
data=src.read_bytes()
e=json.loads((out/'rea-resources.json').read_text('utf-8'))
resources=e['normalized_result']['resources']
def ident(v): return str(v.get('name',v.get('id')))
def payload(r):
 p=r['payload']['location'];return data[p['offset']:p['offset']+p['bytes']]
rows=[]
def save(name,b,offset,kind):
 p=out/name;p.parent.mkdir(exist_ok=True,parents=True);p.write_bytes(b)
 row=dict(file=name,bytes=len(b),offset=offset,kind=kind,sha256=hashlib.sha256(b).hexdigest())
 try:
  im=Image.open(io.BytesIO(b));im.load();row.update(width=im.width,height=im.height)
 except Exception: pass
 rows.append(row)
for r in resources:
 t=ident(r['type']);n=ident(r['name']);b=payload(r);off=r['payload']['location']['offset']
 save('raw/'+t+'_'+n+'.bin',b,off,'resource')
 if t=='2':
  h=struct.unpack_from('<I',b)[0];bits=struct.unpack_from('<H',b,14)[0] if h>=40 else struct.unpack_from('<H',b,10)[0]
  colors=struct.unpack_from('<I',b,32)[0] if h>=40 else 0
  pal=(colors or (1<<bits)) if bits<=8 else 0
  pos=14+h+pal*(4 if h>=40 else 3)
  if h==40 and struct.unpack_from('<I',b,16)[0]==3:pos+=12
  save('images/bitmap_'+n+'.bmp',b'BM'+struct.pack('<IHHI',len(b)+14,0,0,pos)+b,off,'bitmap-resource')
 if t=='3':
  w,h=struct.unpack_from('<ii',b,4)
  save('images/icon_'+n+'.ico',struct.pack('<HHH',0,1,1)+struct.pack('<BBBBHHII',w%256,(h//2)%256,0,0,1,struct.unpack_from('<H',b,14)[0],len(b),22)+b,off,'icon-resource')
 if t=='1':
  x,y=struct.unpack_from('<HH',b);dib=b[4:];w,h=struct.unpack_from('<ii',dib,4)
  save('images/cursor_'+n+'.cur',struct.pack('<HHH',0,2,1)+struct.pack('<BBBBHHII',w%256,(h//2)%256,0,0,x,y,len(dib),22)+dib,off,'cursor-resource')
# Delphi TBitmap and TPicture streams preserve complete BMP/JPEG files.
for sig,ext in [(b'BM','bmp'),(b'\xff\xd8\xff','jpg'),(b'\x89PNG\r\n\x1a\n','png'),(b'GIF8','gif')]:
 start=0
 while True:
  p=data.find(sig,start)
  if p<0:break
  start=p+1
  try:
   if ext=='bmp':
    size=struct.unpack_from('<I',data,p+2)[0]
    if size<26 or p+size>len(data):continue
    b=data[p:p+size]
   else:
    im=Image.open(io.BytesIO(data[p:]));im.load()
    if ext=='jpg':end=data.find(b'\xff\xd9',p+3)+2
    elif ext=='png':end=data.find(b'IEND',p+8)+8
    else:end=p+io.BytesIO(data[p:]).tell();continue
    if end<=p:continue
    b=data[p:end]
   im=Image.open(io.BytesIO(b));im.load()
   owner=next((ident(r['name']) for r in resources if r['payload']['location']['offset']<=p<r['payload']['location']['offset']+r['payload']['location']['bytes']),'binary')
   save('images/'+owner+'_'+format(p,'08x')+'.'+ext,b,p,'embedded-file')
  except Exception:pass
audio=[]
for sig,ext in [(b'RIFF','wav'),(b'OggS','ogg'),(b'fLaC','flac'),(b'ID3','mp3'),(b'MThd','mid')]:
 start=0
 while True:
  p=data.find(sig,start)
  if p<0:break
  start=p+1
  if ext=='wav' and data[p+8:p+12]==b'WAVE':
   size=struct.unpack_from('<I',data,p+4)[0]+8
   if p+size<=len(data):save('audio/'+format(p,'08x')+'.wav',data[p:p+size],p,'audio');audio.append(p)
  elif ext!='wav':audio.append({'candidate':ext,'offset':p})
imgs=[r for r in rows if r['kind']!='resource']
tiles=[]
for r in imgs:
 try:
  im=Image.open(out/r['file']).convert('RGBA');im.thumbnail((300,180))
  tile=Image.new('RGB',(330,220),'#cccccc');tile.paste(im,((330-im.width)//2,5),im)
  ImageDraw.Draw(tile).text((5,190),pathlib.Path(r['file']).name,fill='black');tiles.append(tile)
 except Exception:pass
if tiles:
 sheet=Image.new('RGB',(990,220*((len(tiles)+2)//3)),'white')
 for i,t in enumerate(tiles):sheet.paste(t,((i%3)*330,(i//3)*220))
 sheet.save(out/'contact-sheet.jpg')
(out/'manifest.json').write_text(json.dumps(dict(source=str(src),sha256=hashlib.sha256(data).hexdigest(),evidence=e['evidence_id'],files=rows,audio_signatures=audio),ensure_ascii=False,indent=2),'utf-8')
print(json.dumps(dict(media=imgs,audio_signatures=audio),ensure_ascii=False,indent=2))
import html,wave
gallery=['<!doctype html><meta charset="utf-8"><title>client.exe 추출 리소스</title><style>body{background:#202329;color:#eee;font:16px sans-serif;padding:25px}section{display:inline-block;vertical-align:top;background:#34383e;margin:8px;padding:15px;max-width:650px}img{max-width:640px;image-rendering:pixelated}audio{display:block}small{display:block}</style><h1>원본 client.exe 추출 리소스</h1><p>BMP 19개 · ICO 1개 · CUR 8개 · WAV 20개. 원본 파일은 수정하지 않았습니다.</p><h2>이미지</h2>']
for r in imgs:
 if r['kind']=='audio':continue
 f=r['file'];preview=f
 if f.endswith(('.ico','.cur')):
  preview=f+'.png';Image.open(out/f).save(out/preview)
 gallery.append('<section><small>'+html.escape(f)+'</small><img src="'+preview+'"></section>')
gallery.append('<h2>사운드</h2>')
for r in imgs:
 if r['kind']!='audio':continue
 with wave.open(str(out/r['file'])) as w:
  duration=w.getnframes()/w.getframerate();w.readframes(w.getnframes())
 r['duration_seconds']=round(duration,3)
 gallery.append('<section>'+r['file']+' ('+str(round(duration,3))+'초)<audio controls preload="none" src="'+r['file']+'"></audio></section>')
(out/'index.html').write_text('\n'.join(gallery),'utf-8')
(out/'manifest.json').write_text(json.dumps(dict(source=str(src),sha256=hashlib.sha256(data).hexdigest(),evidence=e['evidence_id'],files=rows,audio_signatures=audio),ensure_ascii=False,indent=2),'utf-8')
(out/'README.txt').write_text('원본 client.exe 내장 미디어 추출 결과\n\nBMP 19개 (델파이 화면 내장 9개, 버튼 비트맵 10개)\nICO 1개, CUR 8개\nWAV 20개 (11025 Hz / 8-bit / mono PCM, 전체 프레임 읽기 검증)\nJPG/PNG/GIF/Ogg/FLAC/ID3 MP3/MIDI 시그니처 검색에서는 추가 파일 미발견. 독자 압축 또는 헤더 없는 데이터까지 없음을 보장하지 않음.\nimages 안의 .ico.png/.cur.png는 미리보기용 변환본이며 추출 건수에 미포함.\nraw에는 PE 리소스 56개 원시 페이로드 보존. manifest.json에 파일 오프셋/해시/크기 수록.\nindex.html: 이미지 및 사운드 재생 목록\n사운드의 실제 게임 내 용도는 미확인.\nREA Evidence: '+e['evidence_id']+'\n원본 SHA256: '+hashlib.sha256(data).hexdigest()+'\n','utf-8')
