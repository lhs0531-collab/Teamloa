"""원본 그림자 규칙 점검: dec 표의 성질과 ATZ0 파일별 (1,1,1) 팔레트 번호."""
import struct, os, glob, collections
C = r'D:\게임제작\마지막왕국'


def ch(v):
    q = v >> 3
    return 1 if (v and not q) else q


# 1) dec 표: 채널별 비율이 일정한가
for n in range(1, 8):
    t = struct.unpack('<65536H', open(os.path.join(C, 'dec%d.tbl' % n), 'rb').read())
    ratios = collections.Counter(); mism = 0
    for c in range(0, 32768):
        r, g, b = (c >> 10) & 31, (c >> 5) & 31, c & 31
        d = t[c]
        dr, dg, db = (d >> 10) & 31, (d >> 5) & 31, d & 31
        for s, o in ((r, dr), (g, dg), (b, db)):
            if s: ratios[round(o / s, 2)] += 1
    best = ratios.most_common(4)
    # 31에서의 값, 16에서의 값
    print('dec%d' % n, 'top ratios', best, '| 31->', (t[0x7fff] >> 10) & 31, ' 16->', (t[16 << 10] >> 10) & 31, ' 1->', (t[0x0421] >> 10) & 31, ' hi bit', hex(t[0x8000]))

# 2) ATZ0 파일별 (1,1,1)이 되는 팔레트 번호와 픽셀 수
rows = []
for f in sorted(glob.glob(os.path.join(C, '**', '*.atz'), recursive=True)):
    b = open(f, 'rb').read()
    if b[:4] != b'ATZ0': continue
    cnt = struct.unpack_from('<I', b, 4)[0]
    pal = [b[12 + i * 4:12 + i * 4 + 3] for i in range(256)]
    idx = [i for i in range(1, 256) if tuple(ch(v) for v in pal[i]) == (1, 1, 1)]
    zero = [i for i in range(256) if tuple(ch(v) for v in pal[i]) == (0, 0, 0)]
    p = 1036; use = collections.Counter()
    for k in range(cnt):
        w, h, ox, oy, ptr = struct.unpack_from('<5i', b, p); p += 20
        px = b[p:p + w * h]; p += w * h
        for i in idx: use[i] += px.count(bytes([i]))
    rows.append((os.path.relpath(f, C), idx, dict(use), zero[:5]))
multi = sum(1 for r in rows if len(r[1]) > 1)
none = sum(1 for r in rows if not r[1])
print('ATZ0 files', len(rows), 'no (1,1,1) entry', none, 'several entries', multi)
for r in rows[:400]:
    print(r[0], r[1], r[2], 'black idx', r[3])
