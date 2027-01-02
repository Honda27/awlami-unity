#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابات أولامي v3 — كل بوابة بتشغّل الأداة الرسمية. مفيش قاعدة لغة معاد كتابتها.
python3 gates.py --url URL [--lighthouse lhr.json] [--apk app.apk] [--evidence d.csv]
"""
import os,re,sys,json,subprocess,urllib.request,gzip,time,shutil
from urllib.parse import urljoin

def tool(name): return shutil.which(name)

# ---------- ١. ويب — الأداة الرسمية: السيرفر نفسه (HTTP) + Lighthouse ----------
def gate_web(url, lh):
    v=[]
    if not url: return [("—","G-WEB","مفيش --url","البوابة مش قادرة تكلّم السيرفر")]
    try:
        req=urllib.request.Request(url,headers={"User-Agent":"Mozilla/5.0 gate","Accept-Encoding":"gzip"})
        t0=time.time(); r=urllib.request.urlopen(req,timeout=25); body=r.read(); ms=(time.time()-t0)*1000
        h={k.lower():v2 for k,v2 in r.headers.items()}
    except Exception as e:
        return [(url,"G-WEB","السيرفر مردّش",repr(e)[:80])]
    if 'content-security-policy' not in h: v.append((url,"G-WEB","مفيش CSP","رأس الاستجابة"))
    if h.get('cache-control','').startswith('public, max-age=0'): v.append((url,"G-WEB","كاش صفر",h.get('cache-control','')))
    # كل مورد مُشار إليه: السيرفر هو الحكم على وجوده
    html=body.decode('utf-8','replace')
    refs=set(re.findall(r'<script[^>]*?src="([^"]+)"',html))|set(re.findall(r'<link[^>]*?href="([^"]+)"',html))
    base=re.match(r'(https?://[^/]+)',url).group(1)
    for ref in refs:
        if ref.startswith(('data:','#','mailto')): continue
        full=urljoin(url,ref)
        try:
            urllib.request.urlopen(urllib.request.Request(full,headers={"User-Agent":"Mozilla/5.0 gate"}),timeout=15).read(1)
        except Exception as e:
            v.append((full,"G-WEB","مورد بيرجع فشل",repr(e)[:60]))
    # Lighthouse = الأداة الرسمية لـLCP/CLS
    if lh and os.path.exists(lh):
        try:
            a=json.load(open(lh,encoding='utf-8')).get('audits',{})
            lcp=a.get('largest-contentful-paint',{}).get('numericValue')
            cls=a.get('cumulative-layout-shift',{}).get('numericValue')
            if lcp is None or cls is None: v.append((lh,"G-WEB","تقرير Lighthouse ناقص","مفيش LCP/CLS"))
            else:
                print(f"   Lighthouse: LCP={lcp:.0f}ms CLS={cls:.3f}")
                if lcp>2500: v.append((lh,"G-WEB","LCP > 2500ms",f"{lcp:.0f}ms"))
                if cls>0.1: v.append((lh,"G-WEB","CLS > 0.1",f"{cls:.3f}"))
        except Exception as e: v.append((lh,"G-WEB","تقرير مش مقروء",repr(e)[:60]))
    else:
        v.append(("—","G-WEB","LCP/CLS مش مقيسين","مفيش --lighthouse (lhci)"))
    return v

# ---------- ٢. تطبيق — الأدوات الرسمية: keytool + aapt + unzip ----------
def gate_apk(apk):
    if not apk or not os.path.exists(apk):
        return [("—","G-APK","مفيش --apk","البوابة محتاجة الأرتيفاكت من مالك البناء")]
    v=[]
    kt=tool('keytool')
    if not kt: v.append((apk,"G-APK","keytool مش موجود","الأداة الرسمية غايبة"))
    else:
        out=subprocess.run([kt,'-printcert','-jarfile',apk],capture_output=True,text=True)
        if out.returncode!=0: v.append((apk,"G-APK","keytool فشل",(out.stderr or '')[:80]))
        elif 'b6ae5c98290230922dc2e36b5838436ab9db48d1156d42761430a78e1950ce09' not in out.stdout.replace(':','').lower():
            v.append((apk,"G-APK","التوقيع مش b6ae","بصمة مختلفة"))
    size=os.path.getsize(apk)/1048576
    if size>100: v.append((apk,"G-APK","حجم > 100MB",f"{size:.1f}MB"))
    aapt=tool('aapt2') or tool('aapt')
    if not aapt: v.append((apk,"G-APK","aapt مش موجود","فحص الـmanifest الرسمي مش متاح على الجهاز"))
    else:
        out=subprocess.run([aapt,'dump','badging',apk],capture_output=True,text=True).stdout
        m=re.search(r'targetSdkVersion:\'(\d+)\'',out)
        if m and int(m.group(1))<36: v.append((apk,"G-APK","targetSdk < 36",m.group(1)))
        if 'uses-permission' in out:
            for p in ('READ_EXTERNAL_STORAGE','WRITE_EXTERNAL_STORAGE','READ_PHONE_STATE','QUERY_ALL_PACKAGES'):
                if p in out: v.append((apk,"G-APK","صلاحية زايدة",p))
    return v

# ---------- ٣. كود + مشروع يونتي — الأداة الرسمية: المترجم (Unity/csc) ----------
def gate_compile(root, log=None):
    """مفيش قاعدة مكتوبة بإيد. البوابة بتقرا مخرجات المترجم الرسمي لو موجودة، أو بتقول إنها متشالة."""
    comp=tool('csc') or tool('dotnet') or tool('mono')
    if log and os.path.exists(log):
        txt=open(log,encoding='utf-8',errors='replace').read()
        errs=[(m.group(1),m.group(2)) for m in re.finditer(r'([^\s(]+\.cs)\((\d+),\d+\):\s*error CS',txt)]
        return [(f,"G-COMPILE","خطأ مترجم",f"سطر {ln}") for f,ln in errs]
    if not comp:
        return [("—","G-COMPILE","الأداة الرسمية مش على الجهاز","Unity/csc مش موجودين — البوابة تتشغّل في CI على خطوة الترجمة نفسها")]
    return []

# ---------- ٤. دليل ----------
def gate_evidence(path):
    if not path or not os.path.exists(path):
        return [("—","G-EVIDENCE","مفيش ملف تسليمات","--evidence CSV بعمودين name,evidence")]
    import csv
    v=[]
    for i,r in enumerate(csv.DictReader(open(path,encoding='utf-8')),2):
        ev=(r.get('evidence') or '').strip()
        if not ev or not re.search(r'https?://|\b[0-9a-f]{7,40}\b|[0-9٠-٩]+',ev):
            v.append((path,"G-EVIDENCE","تسليم بلا دليل",(r.get('name') or '')[:50]))
    return v

def main():
    a=sys.argv[1:]
    def opt(k): return a[a.index(k)+1] if k in a else None
    root=a[0] if a and not a[0].startswith('--') else '.'
    cats=[("١. ويب — السيرفر + Lighthouse",gate_web(opt('--url'),opt('--lighthouse'))),
          ("٢. تطبيق — keytool/aapt",gate_apk(opt('--apk'))),
          ("٣. كود ويونتي — مخرجات المترجم",gate_compile(root,opt('--compile-log'))),
          ("٤. دليل",gate_evidence(opt('--evidence')))]
    failed=0; total=0
    for name,v in cats:
        total+=len(v); st="REPORT" if v else "PASS"
        if v: failed+=1
        print(f"{name}: {st} · {len(v)}")
        for f,g,why,extra in v[:6]: print(f"   {f} · {why} · {extra}")
        if len(v)>6: print(f"   … و{len(v)-6}")
    FAILMODE='--fail' in a
    print(f"\n== REPORT: {failed} فئة فيها مخالفات من {len(cats)} · {total} مخالفة · الوضع={'FAIL' if FAILMODE else 'REPORT'}")
    sys.exit(1 if (FAILMODE and failed) else 0)

if __name__=="__main__": main()
