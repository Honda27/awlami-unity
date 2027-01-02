#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابات ٤–٩: كل واحدة بتحوّل رقم مقاس في كودنا لفحص بيمنع تكراره.
G4 Update بدل FixedUpdate في حركة · G5 Camera.main في Update · G6 Resources.Load
G7 async void · G8 GetComponent في Update · G9 تخصيصات new في Update
كلها REPORT اليوم (المشروع فيه العطل فعلًا) — تتحول FAIL بعد الإصلاح.
"""
import os,re,sys,json

def walk(root):
    for r,d,fs in os.walk(root):
        d[:]=[x for x in d if x not in ('.git','Library','Temp','obj','bin','node_modules')]
        for f in fs:
            if f.endswith('.cs'): yield os.path.join(r,f)

def methods(lines):
    """يرجع [(اسم, بداية, نهاية)] لكل method."""
    out=[]
    for i,l in enumerate(lines):
        m=re.search(r'\b(?:void|IEnumerator|async\s+Task|async\s+void)\s+(\w+)\s*\(', l)
        if not m: continue
        depth=0; started=False; end=i
        for j in range(i, min(i+300, len(lines))):
            depth+=lines[j].count('{')-lines[j].count('}')
            if '{' in lines[j]: started=True
            if started and depth<=0: end=j; break
        out.append((m.group(1), i, end))
    return out

def scan(root):
    files=list(walk(root))
    res={k:{"files_read":len(files),"hits":0,"sample":[]} for k in
         ("G4_UPDATE_MOVEMENT","G5_CAMERA_MAIN_UPDATE","G6_RESOURCES_LOAD","G7_ASYNC_VOID","G8_GETCOMPONENT_UPDATE","G9_NEW_IN_UPDATE")}
    def add(k,f,i,s):
        r=res[k]; r["hits"]+=1
        if len(r["sample"])<5: r["sample"].append([f,i,s.strip()[:90]])
    for f in files:
        lines=open(f,encoding='utf-8',errors='replace').read().splitlines()
        txt="\n".join(lines)
        ms=methods(lines)
        upd=[m for m in ms if m[0] in ('Update','LateUpdate')]
        phys=bool(re.search(r'\bRigidbody\b|\bCharacterController\b|MovePosition|AddForce|velocity', txt))
        for name,a,b in upd:
            body="\n".join(lines[a:b+1])
            if phys and re.search(r'\btransform\.(position|rotation)\s*[+-]?=|MovePosition|AddForce|velocity\s*=', body):
                add("G4_UPDATE_MOVEMENT",f,a+1,lines[a])
            for i in range(a,b+1):
                l=lines[i]
                if 'Camera.main' in l: add("G5_CAMERA_MAIN_UPDATE",f,i+1,l)
                if 'GetComponent<' in l: add("G8_GETCOMPONENT_UPDATE",f,i+1,l)
                if re.search(r'\bnew\s+[A-Z]\w*\s*[(<\[]', l): add("G9_NEW_IN_UPDATE",f,i+1,l)
        for i,l in enumerate(lines,1):
            if 'Resources.Load' in l: add("G6_RESOURCES_LOAD",f,i,l)
            if re.search(r'\basync\s+void\b', l): add("G7_ASYNC_VOID",f,i,l)
    return res

if __name__=="__main__":
    root=sys.argv[1] if len(sys.argv)>1 else "."
    res=scan(root)
    for k,v in res.items():
        v["gate"]=k; v["state"]="REPORT" if v["hits"] else "PASS"
    print(json.dumps(list(res.values()),ensure_ascii=False,indent=1))
    print("\n== REPORT دائمًا لحد ما العطل يتصلح (exit 0)")
