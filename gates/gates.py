#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابات أولامي — ٥ فئات، رقم واحد لكل بوابة، خروج ٠/١.
python3 gates.py <جذر المشروع> [--url https://...] [--apk path.apk] [--evidence path]
مفيش SKIP: أي بوابة مش قادرة تقيس = FAIL بسببه.
"""
import os,re,sys,json,subprocess

def walk(root,exts):
    for r,d,fs in os.walk(root):
        d[:]=[x for x in d if x not in ('.git','Library','Temp','obj','bin','node_modules','Vendor~')]
        for f in fs:
            if f.lower().endswith(exts): yield os.path.join(r,f)

def rel(p,root): return os.path.relpath(p,root)

# ---------- helpers ----------
def methods(lines):
    out=[]
    for i,l in enumerate(lines):
        m=re.search(r'\b(?:void|IEnumerator|async\s+Task|async\s+void)\s+(\w+)\s*\(', l)
        if not m: continue
        depth=0; started=False; end=i
        for j in range(i,min(i+300,len(lines))):
            depth+=lines[j].count('{')-lines[j].count('}')
            if '{' in lines[j]: started=True
            if started and depth<=0: end=j; break
        out.append((m.group(1),i,end))
    return out

def bad_literal(line):
    in_s=False; esc=False; started=False; i=0
    while i<len(line):
        ch=line[i]
        if in_s:
            if esc: esc=False
            elif ch=='\\': esc=True
            elif ch=='"':
                in_s=False
                nxt=line[i+1] if i+1<len(line) else ''
                if started and (nxt.isalpha() or nxt=='"'): return True
        else:
            if ch=='"':
                in_s=True; started=not (i+1<len(line) and line[i+1]=='"')
                if not started: i+=1
        i+=1
    return False

# ---------- ١. كود ----------
OURS=('_Project','Awlamy','Scripts','Editor')
def _ours(f):
    parts=set(f.split(os.sep))
    return bool(parts & set(OURS)) and 'Vendor' not in f and 'Photon' not in f and 'PlayFabSDK' not in f and 'Mirror' not in f and 'TextMesh Pro' not in f

def gate_code(root):
    v=[]; vendor=0
    for f in walk(root,('.cs',)):
        if not _ours(f):
            vendor+=1
            continue
        lines=open(f,encoding='utf-8',errors='replace').read().splitlines()
        txt="\n".join(lines)
        phys=bool(re.search(r'\bRigidbody\b|\bCharacterController\b|MovePosition|AddForce',txt))
        for i,l in enumerate(lines,1):
            s=l.strip()
            if s.startswith(('//','///','*')) or '$"' in l or '@"' in l: continue
            if bad_literal(l): v.append((rel(f,root),i,"G1 تنصيص غير مهرّب",s[:70]))
        for i,l in enumerate(lines,1):
            if re.search(r'\basync\s+void\b',l): v.append((rel(f,root),i,"G7 async void",l.strip()[:70]))
        for name,a,b in methods(lines):
            if name not in ('Update','LateUpdate'): continue
            body=lines[a:b+1]
            for k,l in enumerate(body,a+1):
                if 'Camera.main' in l: v.append((rel(f,root),k,"G5 Camera.main في Update",l.strip()[:70]))
                if 'GetComponent<' in l: v.append((rel(f,root),k,"G8 GetComponent في Update",l.strip()[:70]))
                if re.search(r'\bnew\s+[A-Z]\w*\s*[(<\[]',l): v.append((rel(f,root),k,"G9 new في Update",l.strip()[:70]))
                if phys and re.search(r'\btransform\.(position|rotation)\s*[+-]?=|MovePosition|AddForce',l):
                    v.append((rel(f,root),k,"G4 حركة في Update",l.strip()[:70]))
    return v, vendor

# ---------- ٢. مشروع يونتي ----------
def gate_unity(root):
    v=[]
    assets=[p for p in [os.path.join(root,'Assets')] if os.path.isdir(p)]
    if not assets: return [("Assets/","0","G2 مفيش مجلد Assets","الجذر غلط")]
    for f in walk(os.path.join(root,'Assets'),('.cs','.png','.jpg','.jpeg','.fbx','.wav','.ogg','.unity','.asset','.prefab','.mat','.anim','.controller','.ttf','.otf','.shader','.json','.txt')):
        if not os.path.exists(f+'.meta'): v.append((rel(f,root),0,"G3 ملف بلا .meta",""))
    # مراجع مكسورة = Missing Script فقط (GUID الحزم مش موجود في الريبو فمش دليل)
    for f in walk(os.path.join(root,'Assets'),('.unity','.prefab')):
        if 'Vendor' in f: continue
        try: t=open(f,encoding='utf-8',errors='replace').read()
        except Exception: continue
        for i,l in enumerate(t.splitlines(),1):
            if re.search(r'm_Script:\s*\{fileID:\s*0\}', l):
                v.append((rel(f,root),i,"G2 Missing Script","m_Script: {fileID: 0}"))
    return v

# ---------- ٣. ويب ----------
def gate_web(root,url=None):
    v=[]
    for f in walk(root,('.html','.htm')):
        t=open(f,encoding='utf-8',errors='replace').read()
        for i,l in enumerate(t.splitlines(),1):
            for m in re.finditer(r'<script[^>]*?src="([^"]+)"',l):
                s=m.group(1)
                if not s.startswith(('http','//','/')): v.append((rel(f,root),i,"G2 مسار سكربت نسبي",s))
            for m in re.finditer(r'<link[^>]*?href="([^"]+)"',l):
                s=m.group(1)
                if not s.startswith(('http','//','/','#','data:')): v.append((rel(f,root),i,"G2 مسار ستايل نسبي",s))
    if not url:
        v.append(("—",0,"G3 ويب بلا رابط حي","مفيش --url فالبوابة مش قادرة تقيس LCP/CLS"))
        return v
    try:
        import urllib.request,gzip,time
        req=urllib.request.Request(url,headers={"User-Agent":"Mozilla/5.0 gate","Accept-Encoding":"gzip"})
        t0=time.time(); r=urllib.request.urlopen(req,timeout=25); b=r.read(); dt=(time.time()-t0)*1000
        h=dict(r.headers)
        if h.get('Content-Encoding')=='gzip':
            try: b=gzip.decompress(b)
            except Exception: pass
        if dt>2500: v.append((url,0,"G3 زمن الاستجابة > 2500ms",f"{dt:.0f}ms"))
        csp=h.get('Content-Security-Policy')
        if not csp: v.append((url,0,"G3 مفيش CSP","رأس Content-Security-Policy غايب"))
        if h.get('Cache-Control','').startswith('public, max-age=0'):
            v.append((url,0,"G3 كاش صفر","Cache-Control="+h.get('Cache-Control','')))
        html=b.decode('utf-8','replace')
        imgs=re.findall(r'<img[^>]*>',html)
        nodim=[i for i in imgs if not (re.search(r'width=',i) and re.search(r'height=',i))]
        if imgs and len(nodim)>0: v.append((url,0,"G3 صور بلا أبعاد (خطر CLS)",f"{len(nodim)} من {len(imgs)}"))
    except Exception as e:
        v.append((url,0,"G3 الويب مش مقيس",repr(e)[:80]))
    return v

# ---------- ٤. تطبيق ----------
def gate_app(root,apk=None):
    v=[]
    ps=os.path.join(root,'ProjectSettings','ProjectSettings.asset')
    if not os.path.exists(ps): ps=None
    if ps:
        t=open(ps,encoding='utf-8',errors='replace').read()
        m=re.search(r'AndroidTargetSdkVersion:\s*(\d+)',t)
        if m:
            n=int(m.group(1))
            if n==0: v.append((rel(ps,root),0,"G4 targetSdk تلقائي مش محدد",'AndroidTargetSdkVersion=0 (auto) — Play تطلب 36 صراحة'))
            elif n<36: v.append((rel(ps,root),0,"G4 targetSdk أقل من 36",f"القيمة {n} — Play تطلب 36 لتطبيق جديد"))
        else: v.append((rel(ps,root),0,"G4 targetSdk مش موجود","مفيش AndroidTargetSdkVersion"))
    else: v.append(("ProjectSettings","0","G4 مفيش ProjectSettings.asset","البوابة مش قادرة تقيس"))
    mans=list(walk(root,('AndroidManifest.xml',)))
    for mf in mans:
        t=open(mf,encoding='utf-8',errors='replace').read()
        if re.search(r'usesCleartextTraffic="true"',t): v.append((rel(mf,root),0,"G4 cleartext مسموح","usesCleartextTraffic=true"))
        for perm in re.findall(r'android:name="android\.permission\.([A-Z_]+)"',t):
            if perm in ('READ_EXTERNAL_STORAGE','WRITE_EXTERNAL_STORAGE','READ_PHONE_STATE','RECORD_AUDIO','CAMERA','ACCESS_FINE_LOCATION','QUERY_ALL_PACKAGES'):
                v.append((rel(mf,root),0,"G4 صلاحية زايدة",perm))
    if not mans: v.append(("Assets/Plugins/Android","0","G4 مفيش AndroidManifest","مفيش ملف مانيفست في الريبو"))
    if apk:
        try:
            sz=os.path.getsize(apk)/1048576
            if sz>100: v.append((apk,0,"G4 حجم APK > 100MB",f"{sz:.1f}MB"))
            out=subprocess.run(['keytool','-printcert','-jarfile',apk],capture_output=True,text=True).stdout
            if 'b6ae5c98290230922dc2e36b5838436ab9db48d1156d42761430a78e1950ce09' not in out.replace(':','').lower():
                v.append((apk,0,"G4 التوقيع مش b6ae","بصمة الشهادة مختلفة أو مش مقروءة"))
        except Exception as e: v.append((apk,0,"G4 APK مش مقروء",repr(e)[:60]))
    else:
        v.append(("—",0,"G4 الحجم والتوقيع مش مقيسين","مفيش --apk"))
    return v

# ---------- ٥. دليل ----------
def gate_evidence(path):
    """ملف التسليمات: CSV بعمودين name,evidence — كل صف لازم دليل برقم أو رابط أو هاش."""
    if not path or not os.path.exists(path):
        return [("—",0,"G5 مفيش ملف تسليمات","مفيش --evidence (CSV بعمودين name,evidence)")]
    import csv as _csv
    v=[]; rows=list(_csv.DictReader(open(path,encoding='utf-8')))
    if not rows: return [(path,0,"G5 ملف التسليمات فاضي","مفيش صفوف")]
    for i,r in enumerate(rows,2):
        ev=(r.get('evidence') or '').strip()
        if not ev or not re.search(r'https?://|\b[0-9a-f]{7,40}\b|[0-9٠-٩]+', ev):
            v.append((path,i,"G5 تسليم بلا دليل",(r.get('name','') or '')[:50]))
    return v

def main():
    a=sys.argv[1:]
    root=a[0] if a and not a[0].startswith('--') else '.'
    def opt(k):
        return a[a.index(k)+1] if k in a else None
    url=opt('--url'); apk=opt('--apk'); ev=opt('--evidence')
    codev,vendor=gate_code(root)
    cats=[("١. كود (كودنا فقط)",codev),("٢. مشروع يونتي",gate_unity(root)),
          ("٣. ويب",gate_web(root,url)),("٤. تطبيق",gate_app(root,apk)),("٥. دليل",gate_evidence(ev))]
    total=0; failed=0
    print(f"# البوابات على: {root}\n")
    for name,v in cats:
        total+=len(v)
        st="FAIL" if v else "PASS"
        if v: failed+=1
        print(f"{name}: {st} · {len(v)} مخالفة")
        for f,i,why,extra in v[:5]:
            print(f"   {f}:{i}  {why}  {extra}")
        if len(v)>5: print(f"   … و{len(v)-5} كمان")
    print(f"\n== {failed} بوابة فاشلة من {len(cats)} · {total} مخالفة · ملفات طرف تالت مستثناة من بوابة الكود: {vendor}")
    sys.exit(1 if failed else 0)

if __name__=="__main__": main()
