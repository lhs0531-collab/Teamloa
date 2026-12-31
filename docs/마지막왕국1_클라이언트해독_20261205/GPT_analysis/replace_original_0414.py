from pathlib import Path
import hashlib,json,shutil,datetime
root=Path('D:/게임제작').resolve()
old=root/'마지막왕국';source=Path('F:/바탕화면/0414')
stamp=datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
backup=root/'원본클라_백업'/stamp/'마지막왕국'
stage=root/('원본클라_교체준비_'+stamp)
out=root/'analysis/client-0414-comparison'
def inventory(folder):
 result={}
 for p in folder.rglob('*'):
  if p.is_file():
   rel=p.relative_to(folder).as_posix()
   result[rel.lower()]={'path':rel,'bytes':p.stat().st_size,'sha256':hashlib.file_digest(p.open('rb'),'sha256').hexdigest()}
 return result
a=inventory(old);b=inventory(source)
added=[b[k] for k in sorted(b.keys()-a.keys())]
removed=[a[k] for k in sorted(a.keys()-b.keys())]
changed=[{'path':b[k]['path'],'old_bytes':a[k]['bytes'],'new_bytes':b[k]['bytes'],'delta':b[k]['bytes']-a[k]['bytes'],'same_size':a[k]['bytes']==b[k]['bytes']} for k in sorted(a.keys()&b.keys()) if a[k]['sha256']!=b[k]['sha256']]
report={'source':str(source),'destination':str(old),'backup':str(backup),'old_count':len(a),'new_count':len(b),'old_bytes':sum(x['bytes'] for x in a.values()),'new_bytes':sum(x['bytes'] for x in b.values()),'added':added,'removed':removed,'changed':changed}
out.mkdir(exist_ok=True)
(out/'folder-comparison.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
lines=['# 原本 클라이언트 폴더 교체 비교','',f'기존 원본 백업: {backup}',f'새 원본: {old}',f'교체 출처: {source}','','대소문자를 무시한 상대 경로와 SHA256으로 비교. 파일 내용 및 용량은 재귀적으로 조사했다. 기존에만 있는 파일은 백업에 보존하고 새 폴더에는 섞지 않았다.','','## 추가된 파일','','|파일|용량(byte)|','|---|---:|']
lines += [f"|{x['path']}|{x['bytes']:,}|" for x in added]
lines+=['','## 용량이 바뀐 파일','','|파일|기존(byte)|새 파일(byte)|증감(byte)|','|---|---:|---:|---:|']
lines += [f"|{x['path']}|{x['old_bytes']:,}|{x['new_bytes']:,}|{x['delta']:+,}|" for x in changed if not x['same_size']]
lines+=['','## 용량은 같고 내용이 바뀐 파일','']+[f"- {x['path']} ({x['new_bytes']:,} bytes)" for x in changed if x['same_size']]
lines+=['','## 기존에만 있는 파일','']+[f"- {x['path']} ({x['bytes']:,} bytes)" for x in removed]
shutil.copytree(source,stage)
if inventory(stage)!=b:raise RuntimeError('Staged copy verification failed')
for target in (old,backup,stage):
 if not target.resolve().is_relative_to(root):raise RuntimeError('Outside workspace')
backup.parent.mkdir(parents=True,exist_ok=False)
old.rename(backup)
try:stage.rename(old)
except Exception:
 backup.rename(old)
 raise
if inventory(old)!=b:raise RuntimeError('Final verification failed')
lines+=['','교체 완료: 새 원본 폴더 전체 파일의 SHA256/용량/상대 경로가 출처와 일치함. 게임 소스 수정 및 빌드 없음.']
(out/'폴더_교체_비교.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
import sys
sys.stdout.reconfigure(encoding='utf-8')
print(json.dumps(report,ensure_ascii=False,indent=2))
