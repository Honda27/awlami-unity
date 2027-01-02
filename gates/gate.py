#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابات أولامي — ٣ فحوص تمنع أعطال حقيقية حصلت.
G1: نص عربي/اسم فيه تنصيص غير مهرّب جوه سلسلة C#  → أسقط رن 53233601189 و53235079674 (٩٢ خطأ CS).
G2: مسار سكربت نسبي في HTML                          → ٥ مراجع بترجع 404 على أي مسار فرعي.
G3: ملف تحت Assets/ بلا .meta                        → مرجع مكسور بعد أي نقل.
الاستخدام:  python3 gate.py <مسار الجذر>
المخرجات: PASS / FAIL / REPORT / SKIP  +  عدد الملفات المقروءة (لازم ١٠٠٪).
"""
import os,re,sys,json

def walk(root,exts):
    for r,d,fs in os.walk(root):
        d[:]=[x for x in d if x not in ('.git','Library','Temp','obj','bin','node_modules')]
        for f in fs:
            if f.lower().endswith(exts): yield os.path.join(r,f)

def _bad_literal(line):
    """يرجع True لو فيه سلسلة اتقفلت بدري: بعد إغلاق سلسلة غير فاضية ييجي حرف أو تنصيص تاني."""
    # 2027-01-02: القاعدة القديمة كانت بتعدي "" و\" كأخطاء.
    # القاعدة الصح: سلسلة بتقفل وبعدها حرف/رقم/underscore ملزوق فيها من غير مسافة
    # = تنصيص داخلي غير مهرّب. `""` و`\"` و`$"..."` مش بتتلمس.
    if '$"' in line or '@"' in line:
        return False
    i = 0
    n = len(line)
    while i < n:
        if line[i] != '"':
            i += 1
            continue
        # بداية سلسلة عادية
        i += 1
        closed = False
        while i < n:
            ch = line[i]
            if ch == '\\':
                i += 2
                continue
            if ch == '"':
                closed = True
                i += 1
                break
            i += 1
        if not closed:
            return False
        if i < n and (line[i].isalnum() or line[i] == '_'):
            return True
    return False


def g1_cs_quotes(root):
    """سلسلة C# فيها تنصيص داخلي غير مهرّب (عطل LootTable.cs الحقيقي)."""
    files=list(walk(root,('.cs',))); hits=[]
    for f in files:
        for i,l in enumerate(open(f,encoding='utf-8',errors='replace'),1):
            s=l.strip()
            if s.startswith('//') or s.startswith('///') or s.startswith('*'): continue
            if '$\"' in l or '@\"' in l: continue   # سلسلة مُدخَلة أو حرفية — تنصيصها الداخلي شغال
            if _bad_literal(l): hits.append((f,i,s[:90]))
    return {"gate":"G1_CS_QUOTES","files_read":len(files),"hits":len(hits),"sample":hits[:5]}

def g2_html_relative(root):
    files=list(walk(root,('.html','.htm'))); hits=[]
    for f in files:
        t=open(f,encoding='utf-8',errors='replace').read()
        for m in re.finditer(r'<script[^>]*?src="([^"]+)"',t):
            src=m.group(1)
            if src.startswith(('http','//','/')): continue
            hits.append((f,src))
        for m in re.finditer(r'<link[^>]*?href="([^"]+)"',t):
            h=m.group(1)
            if h.startswith(('http','//','/','#','data:')): continue
            hits.append((f,h))
    return {"gate":"G2_HTML_RELATIVE","files_read":len(files),"hits":len(hits),"sample":hits[:5]}

def g3_meta(root):
    assets=os.path.join(root,'Assets')
    if not os.path.isdir(assets): return {"gate":"G3_META","files_read":0,"hits":0,"state":"SKIP","reason":"مفيش Assets/"}
    files=[f for f in walk(assets,('.cs','.png','.jpg','.jpeg','.fbx','.wav','.ogg','.unity','.asset','.prefab','.mat','.anim','.controller','.ttf','.otf'))
           if not f.endswith('.meta')]
    hits=[f for f in files if not os.path.exists(f+'.meta')]
    return {"gate":"G3_META","files_read":len(files),"hits":len(hits),"sample":hits[:5]}

def run(root):
    res=[g1_cs_quotes(root),g2_html_relative(root),g3_meta(root)]
    out=[]
    for r in res:
        if r.get("state")=="SKIP": r["state"]="SKIP"
        elif r["hits"]==0: r["state"]="PASS"
        else: r["state"]="FAIL"
        out.append(r)
    return out

if __name__=="__main__":
    root=sys.argv[1] if len(sys.argv)>1 else "."
    res=run(root)
    print(json.dumps(res,ensure_ascii=False,indent=1))
    bad=sum(1 for r in res if r["state"]=="FAIL")
    print(f"\n== النتيجة: {bad} بوابة فاشلة من {len(res)}")
    sys.exit(1 if bad else 0)
