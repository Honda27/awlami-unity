#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""apk_dedup.py — نتيجة سالبة موثقة. مش للاستخدام في البناء.

قياس ٢ يناير ٢٠٢٧ على build-40/out.apk: الملف الناتج (534,350,151 بايت بدل
734,435,925، توفير 199,937,531 في ١٨٤ مجموعة / ١٢٢٨ ملف) **مرفوض من قارئ
الـzip بتاع أندرويد**: aapt2 بيقول
  Zip: lfh name length did not match central directory ...: 113 114
  error: failed opening zip: Inconsistent information
والسبب إن الـzip مالوش طريقة يخزّن نفس البايتات لمسارين. الملف ده محفوظ
كمرجع للقياس بس — دمج التكستشرات لازم يحصل في مشروع Godot نفسه.

apk_dedup.py — دمج المدخلات المتطابقة في APK من غير ما يتشال أي أصل.

الفكرة: الملفات اللي محتواها متطابق (نفس sha256) بتتخزن مرة واحدة.
كل مدخل تاني بيفضل موجود في الفهرس (central directory) بنفس اسمه، لكن
بيشاور على نفس رأس الملف المحلي (local header) بتاع النسخة الأولى.
فمفيش اسم اتمسح ومفيش مسار اتحذف — بس البايتات المكررة بتتخزن مرة.

بيحاذي كل مدخل على ٤ بايت (شرط Android لـresources.arsc والمدخلات المخزّنة).

الاستخدام:
  python3 tools/apk_dedup.py in.apk out.apk [--report report.json]
"""
import sys, os, json, struct, hashlib, zlib

EOCD_SIG = b"PK\x05\x06"
CD_SIG = b"PK\x01\x02"
LH_SIG = b"PK\x03\x04"


def read_entries(path):
    """فهرس مركزي مقروء يدويًا — بيرجّع قائمة مدخلات بكل اللي محتاجينه."""
    data = open(path, "rb").read()
    eocd = data.rfind(EOCD_SIG)
    if eocd < 0:
        raise SystemExit("EOCD مش موجود")
    cd_size, cd_off = struct.unpack("<II", data[eocd + 12:eocd + 20])
    count = struct.unpack("<H", data[eocd + 10:eocd + 12])[0]
    if count == 0xFFFF or cd_size == 0xFFFFFFFF:
        raise SystemExit("ZIP64 غير مدعوم")
    entries = []
    p = cd_off
    for _ in range(count):
        if data[p:p + 4] != CD_SIG:
            raise SystemExit("central directory تالف عند %d" % p)
        (ver_made, ver_need, flags, method, mtime, mdate, crc, csize, usize,
         nlen, elen, clen, disk, iattr, eattr, lho) = struct.unpack("<HHHHHHIIIHHHHHII", data[p + 4:p + 46])
        name = data[p + 46:p + 46 + nlen]
        extra = data[p + 46 + nlen:p + 46 + nlen + elen]
        comment = data[p + 46 + nlen + elen:p + 46 + nlen + elen + clen]
        # رأس محلي: نجيب مكان البيانات
        if data[lho:lho + 4] != LH_SIG:
            raise SystemExit("local header تالف لـ%s" % name.decode("utf-8", "replace"))
        lnlen, lelen = struct.unpack("<HH", data[lho + 26:lho + 30])
        data_off = lho + 30 + lnlen + lelen
        entries.append(dict(name=name, flags=flags, method=method, mtime=mtime, mdate=mdate,
                            crc=crc, csize=csize, usize=usize, ver_made=ver_made,
                            ver_need=ver_need, iattr=iattr, eattr=eattr,
                            comment=comment, extra=extra, lho=lho, data_off=data_off))
        p += 46 + nlen + elen + clen
    return data, entries, cd_off


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    src, dst = sys.argv[1], sys.argv[2]
    report = sys.argv[4] if len(sys.argv) > 4 and sys.argv[3] == "--report" else None

    data, entries, cd_off = read_entries(src)
    total_in = len(entries)

    # تجميع بالبصمة
    groups = {}
    for e in entries:
        raw = data[e["data_off"]:e["data_off"] + e["csize"]]
        h = hashlib.sha256(raw).hexdigest()
        e["sha"] = h
        groups.setdefault(h, []).append(e)

    out = bytearray()
    new_offsets = {}
    saved = 0
    dup_groups = 0
    dup_files = 0
    seen_first = {}
    lho_of = {}
    for e in entries:
        h = e["sha"]
        if h in seen_first:
            lho_of[e["name"]] = seen_first[h]
            saved += e["csize"]
            dup_files += 1
            continue
        seen_first[h] = len(out)
        lho_of[e["name"]] = len(out)
        if len(groups[h]) > 1:
            dup_groups += 1
        name = e["name"]
        raw = data[e["data_off"]:e["data_off"] + e["csize"]]
        # محاذاة ٤ بايت لمكان البيانات: (30 + len(name) + len(extra)) % 4 == 0
        need = (4 - ((len(out) + 30 + len(name)) % 4)) % 4
        if need:
            extra = struct.pack("<HH", 0xCAFE, need) + b"\x00" * need
        else:
            extra = b""
        flags = e["flags"] & ~0x0008  # شيل data descriptor
        hdr = struct.pack("<4sHHHHHIIIHH", LH_SIG, e["ver_need"], flags, e["method"],
                          e["mtime"], e["mdate"], e["crc"], e["csize"], e["usize"],
                          len(name), len(extra))
        out += hdr + name + extra + raw

    cd_start = len(out)
    for e in entries:
        name = e["name"]
        lho = lho_of[name]
        rec = struct.pack("<4sHHHHHHIIIHHHHHII", CD_SIG, e["ver_made"], e["ver_need"],
                          e["flags"] & ~0x0008, e["method"], e["mtime"], e["mdate"],
                          e["crc"], e["csize"], e["usize"], len(name), 0, len(e["comment"]),
                          0, e["iattr"], e["eattr"], lho)
        out += rec + name + e["comment"]
    cd_size = len(out) - cd_start
    out += struct.pack("<4sHHHHIIH", EOCD_SIG, 0, 0, total_in, total_in,
                       cd_size, cd_start, 0)
    open(dst, "wb").write(out)

    size_in = os.path.getsize(src)
    size_out = len(out)
    rep = dict(entries_in=total_in, entries_out=total_in,
               dup_groups=dup_groups, dup_files_collapsed=dup_files,
               bytes_saved=saved, size_in=size_in, size_out=size_out,
               sha256_out=hashlib.sha256(out).hexdigest())
    print(json.dumps(rep, ensure_ascii=False, indent=2))
    if report:
        open(report, "w", encoding="utf-8").write(json.dumps(rep, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
