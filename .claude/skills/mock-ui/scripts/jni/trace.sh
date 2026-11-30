#!/bin/bash
# trace.sh ADDR SIZE CLASSKEY OUTNAME : JNI trace of one native method of libgdx-flashds.so (1.1.2).
#   ADDR/SIZE from `native.py methods SO com.x.y`; CLASSKEY like com_mh_sqht_205 (from the symbol __ngen_<key>::).
#   Writes OUTNAME.s (r2 listing), OUTNAME.trace (every JNI call with field/method names, class strings cs[n],
#   pool strings and float args) and OUTNAME.short (noise removed) next to this script's out dir ($OUT, default ./jni-out).
#   First run: python3 strref.py index  (builds strref.json, ~1 min).
H=$(cd "$(dirname "$0")" && pwd)
SO=${SO:-$(cd "$H/../../../../.." && pwd)/captures/apk-1.1.2-vc9/lib/libgdx-flashds.so}
OUT=${OUT:-$PWD/jni-out}; mkdir -p "$OUT"
[ -f "$H/strref.json" ] || /usr/bin/python3 "$H/strref.py" index
r2 -q -e scr.color=0 -e asm.lines=false -e asm.bytes=false -c "pD $2 @ $1" "$SO" 2>/dev/null > "$OUT/$4.s"
SO="$SO" /usr/bin/python3 "$H/jtrace.py" "$OUT/$4.s" "$3" > "$OUT/$4.trace"
grep -v "NullPointer\|cclasses', \|FatalError\|AllocObject\|<init>', '()V'\|ExceptionCheck\|ExceptionOccurred\|ExceptionClear\|0x39e4090 x2=cs\|bl 0x39e40[bcef]0  *$\|x3=-0x1 *$" "$OUT/$4.trace" | cut -c1-260 > "$OUT/$4.short"
wc -l "$OUT/$4.short"
