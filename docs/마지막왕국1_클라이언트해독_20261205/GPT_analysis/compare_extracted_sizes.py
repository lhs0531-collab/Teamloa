from pathlib import Path
import json,csv,hashlib
old=Path('D:/게임제작/마지막왕국')
new=Path('D:/게임제작/king1_3fc-전체추출/game')
out=Path('D:/게임제작/analysis')
mapping={'Group1':'','Group2':'Map','Group3':'Sprite','Group4':'wav','Group5':''}
existing={str(p.relative_to(old)).replace('\\','/').casefold():p for p in old.rglob('*') if p.is_file()}
changed=[];same=[];only_new=[];matched=set();content_changed=[]
for p in sorted(new.rglob('*')):
 if not p.is_file():continue
 rel=p.relative_to(new);expected=Path(mapping[rel.parts[0]])/Path(*rel.parts[1:]);key=expected.as_posix().casefold()
 q=existing.get(key)
 if q is None:
  only_new.append({'file':expected.as_posix(),'installer_bytes':p.stat().st_size,'archive_path':str(rel)});continue
 matched.add(key)
 a=q.stat().st_size;b=p.stat().st_size
 row={'file':str(q.relative_to(old)).replace('\\','/'),'current_bytes':a,'installer_bytes':b,'delta_current_minus_installer':a-b}
 if a!=b:changed.append(row)
 else:
  same.append(row)
  if hashlib.sha256(q.read_bytes()).digest()!=hashlib.sha256(p.read_bytes()).digest():content_changed.append(row)
only_old=[{'file':str(p.relative_to(old)).replace('\\','/'),'current_bytes':p.stat().st_size} for k,p in existing.items() if k not in matched]
result=dict(current_root=str(old),installer_root=str(new),mapping=mapping,matched=len(matched),size_changed=changed,same_size_count=len(same),same_size_different_content=content_changed,installer_only=only_new,current_only=only_old)
(out/'추출본-용량비교.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
with (out/'추출본-용량차이.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.DictWriter(f,fieldnames=['file','current_bytes','installer_bytes','delta_current_minus_installer']);w.writeheader();w.writerows(changed)
lines=['# 추출본과 기존 클라이언트 용량 비교','','기존: `D:\\게임제작\\마지막왕국` / 설치본: `king1_3fc.exe`의 게임 파일 431개.','',f'경로 대응: Group1=루트, Group2=Map, Group3=Sprite, Group4=wav, Group5=루트. 파일명 대소문자는 무시했다.', '',f'공통 {len(matched)}개, 용량 차이 {len(changed)}개, 같은 용량 {len(same)}개.','','## 용량이 다른 파일','','| 파일 | 기존(바이트) | 설치본(바이트) | 기존 − 설치본 |','|---|---:|---:|---:|']
lines += [f"| {r['file']} | {r['current_bytes']:,} | {r['installer_bytes']:,} | {r['delta_current_minus_installer']:+,} |" for r in changed]
for title,rows,field in [('설치본에만 있는 파일',only_new,'installer_bytes'),('기존에만 있는 파일',only_old,'current_bytes')]:
 lines+=['',f'## {title}','','| 파일 | 바이트 |','|---|---:|']+[f"| {r['file']} | {r[field]:,} |" for r in rows]
lines+=['','## 용량은 같지만 내용이 다른 파일','']+[f"- {r['file']} ({r['current_bytes']:,}바이트)" for r in content_changed]
(out/'추출본-용량비교.md').write_text('\n'.join(lines),encoding='utf-8')
print(json.dumps(result,ensure_ascii=True))
