// Công cụ cho ilcmp.sh (xem chú thích ở đó).
// ilcmp BEFORE.dll AFTER.dll: so IL từng method; tên định nghĩa trong assembly được thay bằng vị trí (kiểu thứ i, thành viên thứ j)
// nên đổi tên thuần không tạo khác biệt. In method khác nhau (theo tên bên AFTER), hằng số khác, số thành viên khác.
// ilcmp --ignore-namespace BEFORE.dll AFTER.dll: ghép kiểu theo tên đơn giản (kiểu lồng: Ngoài+Trong), bỏ namespace; thành viên theo
// tên + chữ ký; trong IL và chữ ký, kiểu của assembly cũng so theo tên đơn giản. Dùng khi dời file, đổi namespace (giai đoạn D):
// thứ tự kiểu, thứ tự file không còn quan trọng, nhưng đổi tên kiểu hay thành viên thì hiện ra là khác.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;

class Asm
{
    public PEReader Pe; public MetadataReader Md; public readonly bool ByName;
    public Dictionary<int, string> TypeKey = new(), MemberKey = new();
    public Asm(string path, bool byName = false)
    {
        Pe = new PEReader(File.OpenRead(path)); Md = Pe.GetMetadataReader(); ByName = byName;
        if (byName) { KeyByName(); return; }
        int ti = 0;
        foreach (var th in Md.TypeDefinitions)
        {
            var t = Md.GetTypeDefinition(th); string tk = "T" + (ti++);
            TypeKey[MetadataTokens.GetToken(th)] = tk;
            int mi = 0; foreach (var m in t.GetMethods()) MemberKey[MetadataTokens.GetToken(m)] = tk + ".m" + (mi++);
            int fi = 0; foreach (var f in t.GetFields()) MemberKey[MetadataTokens.GetToken(f)] = tk + ".f" + (fi++);
        }
    }
    // Khoá theo tên (--ignore-namespace): kiểu = tên đơn giản, kiểu lồng nối bằng "+"; hai kiểu cùng tên trong một assembly (khác
    // namespace) thì thêm "@namespace". Thành viên = khoá kiểu + tên + chữ ký (chữ ký đọc bằng Blob, sau khi mọi kiểu đã có khoá).
    void KeyByName()
    {
        var simple = Md.TypeDefinitions.ToDictionary(h => h, Simple);
        var dup = simple.Values.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        foreach (var (h, n) in simple) TypeKey[MetadataTokens.GetToken(h)] = dup.Contains(n) ? n + "@" + Ns(h) : n;
        foreach (var th in Md.TypeDefinitions)
        {
            var t = Md.GetTypeDefinition(th); string tk = TypeKey[MetadataTokens.GetToken(th)];
            foreach (var m in t.GetMethods()) { var d = Md.GetMethodDefinition(m); MemberKey[MetadataTokens.GetToken(m)] = tk + "::" + Md.GetString(d.Name) + ":" + Blob(d.Signature); }
            foreach (var f in t.GetFields()) MemberKey[MetadataTokens.GetToken(f)] = tk + "." + Md.GetString(Md.GetFieldDefinition(f).Name);
        }
    }
    string Simple(TypeDefinitionHandle h) { var t = Md.GetTypeDefinition(h); var d = t.GetDeclaringType(); return d.IsNil ? Md.GetString(t.Name) : Simple(d) + "+" + Md.GetString(t.Name); }
    string Ns(TypeDefinitionHandle h) { var t = Md.GetTypeDefinition(h); var d = t.GetDeclaringType(); return d.IsNil ? Md.GetString(t.Namespace) : Ns(d); }
    public string Name(TypeDefinitionHandle h) { var t = Md.GetTypeDefinition(h); var n = Md.GetString(t.Namespace) + "." + Md.GetString(t.Name); var d = t.GetDeclaringType(); return d.IsNil ? n : Name(d) + "+" + Md.GetString(t.Name); }
    public string Tok(int token)
    {
        if (TypeKey.TryGetValue(token, out var k)) return k;
        if (MemberKey.TryGetValue(token, out k)) return k;
        var h = MetadataTokens.EntityHandle(token);
        switch (h.Kind)
        {
            case HandleKind.TypeReference: { var r = Md.GetTypeReference((TypeReferenceHandle)h); return "TR:" + (ByName ? "" : Md.GetString(r.Namespace) + ".") + Md.GetString(r.Name); }
            case HandleKind.MemberReference:
            {
                var r = Md.GetMemberReference((MemberReferenceHandle)h);
                string name = Md.GetString(r.Name);
                // Thành viên của kiểu generic định nghĩa trong assembly (List<T> của mình…): đổi tên thành vị trí như MemberKey.
                if (r.Parent.Kind == HandleKind.TypeSpecification)
                {
                    var br = Md.GetBlobReader(Md.GetTypeSpecification((TypeSpecificationHandle)r.Parent).Signature);
                    if (br.ReadByte() == 0x15 && br.ReadByte() is byte kind && (kind == 0x11 || kind == 0x12) && br.ReadTypeHandle() is EntityHandle th && th.Kind == HandleKind.TypeDefinition)
                    {
                        var td = Md.GetTypeDefinition((TypeDefinitionHandle)th);
                        foreach (var f in td.GetFields()) if (Md.GetString(Md.GetFieldDefinition(f).Name) == name) { name = MemberKey[MetadataTokens.GetToken(f)]; break; }
                        foreach (var m in td.GetMethods()) if (Md.GetString(Md.GetMethodDefinition(m).Name) == name) { name = MemberKey[MetadataTokens.GetToken(m)]; break; }
                    }
                }
                return "MR:" + Tok(MetadataTokens.GetToken(r.Parent)) + "::" + name + ":" + Blob(r.Signature);
            }
            case HandleKind.TypeSpecification: return "TS:" + Blob(Md.GetTypeSpecification((TypeSpecificationHandle)h).Signature, true);
            case HandleKind.MethodSpecification: { var s = Md.GetMethodSpecification((MethodSpecificationHandle)h); return "MS:" + Tok(MetadataTokens.GetToken(s.Method)) + "<" + Blob(s.Signature) + ">"; }
            case HandleKind.StandaloneSignature: return "SS:" + Blob(Md.GetStandaloneSignature((StandaloneSignatureHandle)h).Signature);
        }
        return "?" + h.Kind;
    }
    // Blob chữ ký: thay coded index TypeDef/TypeRef bằng khoá ổn định (đọc thô, đủ cho so sánh theo vị trí). Chế độ theo tên đọc
    // đúng cấu trúc chữ ký (SigText): đọc thô có thể lấy nhầm một byte số đếm làm mã kiểu, mà số hàng của bảng kiểu đổi khi dời file.
    public string Blob(BlobHandle b, bool isType = false)
    {
        if (ByName) return SigText.Decode(this, b, isType);
        var r = Md.GetBlobReader(b); var sb = new StringBuilder();
        while (r.RemainingBytes > 0)
        {
            byte x = r.ReadByte(); sb.Append(x.ToString("x2"));
            if ((x == 0x11 || x == 0x12) && r.RemainingBytes > 0) // CLASS / VALUETYPE + TypeDefOrRef coded
            {
                var h = r.ReadTypeHandle(); sb.Append('[').Append(Tok(MetadataTokens.GetToken(h))).Append(']');
            }
        }
        return sb.ToString();
    }
}

// Chữ ký đọc theo cấu trúc (chế độ theo tên): kiểu của assembly thành khoá tên (Asm.Tok), kiểu ngoài thành TR:tên.
sealed class SigText : ISignatureTypeProvider<string, object>
{
    readonly Asm A;
    SigText(Asm a) => A = a;
    public static string Decode(Asm a, BlobHandle b, bool isType)
    {
        var d = new SignatureDecoder<string, object>(new SigText(a), a.Md, null);
        var r = a.Md.GetBlobReader(b);
        if (isType) return d.DecodeType(ref r);
        var h = r.ReadSignatureHeader(); r.Reset();
        switch (h.Kind)
        {
            case SignatureKind.Field: return "F " + d.DecodeFieldSignature(ref r);
            case SignatureKind.LocalVariables: return "L(" + string.Join(",", d.DecodeLocalSignature(ref r)) + ")";
            case SignatureKind.MethodSpecification: return "<" + string.Join(",", d.DecodeMethodSpecificationSignature(ref r)) + ">";
            case SignatureKind.Method: case SignatureKind.Property:
            {
                var m = d.DecodeMethodSignature(ref r);
                return h.RawValue.ToString("x2") + "`" + m.GenericParameterCount + "(" + string.Join(",", m.ParameterTypes) + "/" + m.RequiredParameterCount + ")" + m.ReturnType;
            }
        }
        return "?" + BitConverter.ToString(a.Md.GetBlobBytes(b));
    }
    public string GetArrayType(string e, ArrayShape s) => e + "[" + s.Rank + ":" + string.Join(",", s.Sizes) + ":" + string.Join(",", s.LowerBounds) + "]";
    public string GetByReferenceType(string e) => e + "&";
    public string GetFunctionPointerType(MethodSignature<string> s) => "fn(" + string.Join(",", s.ParameterTypes) + ")" + s.ReturnType;
    public string GetGenericInstantiation(string g, System.Collections.Immutable.ImmutableArray<string> a) => g + "<" + string.Join(",", a) + ">";
    public string GetGenericMethodParameter(object c, int i) => "!!" + i;
    public string GetGenericTypeParameter(object c, int i) => "!" + i;
    public string GetModifiedType(string m, string u, bool req) => u + (req ? " modreq " : " modopt ") + m;
    public string GetPinnedType(string e) => e + " pinned";
    public string GetPointerType(string e) => e + "*";
    public string GetPrimitiveType(PrimitiveTypeCode t) => t.ToString();
    public string GetSZArrayType(string e) => e + "[]";
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) => "[" + A.Tok(MetadataTokens.GetToken(h)) + "]";
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) => "[" + A.Tok(MetadataTokens.GetToken(h)) + "]";
    public string GetTypeFromSpecification(MetadataReader r, object c, TypeSpecificationHandle h, byte k) => A.Tok(MetadataTokens.GetToken(h));
}

static class P
{
    static readonly Dictionary<short, System.Reflection.Emit.OpCode> Ops = typeof(System.Reflection.Emit.OpCodes).GetFields()
        .Select(f => (System.Reflection.Emit.OpCode)f.GetValue(null)).ToDictionary(o => o.Value);

    static List<string> Il(Asm a, MethodDefinition m)
    {
        var res = new List<string>(); if (m.RelativeVirtualAddress == 0) return res;
        var body = a.Pe.GetMethodBody(m.RelativeVirtualAddress);
        if (!body.LocalSignature.IsNil) res.Add("locals " + a.Tok(MetadataTokens.GetToken(body.LocalSignature)));
        var r = body.GetILReader();
        while (r.RemainingBytes > 0)
        {
            int off = r.Offset; short v = r.ReadByte(); if (v == 0xfe) v = (short)(0xfe00 | r.ReadByte());
            var op = Ops[v];
            string arg = "";
            switch (op.OperandType)
            {
                case System.Reflection.Emit.OperandType.InlineNone: break;
                case System.Reflection.Emit.OperandType.ShortInlineBrTarget: arg = (r.ReadSByte()).ToString(); break;
                case System.Reflection.Emit.OperandType.ShortInlineI: arg = r.ReadSByte().ToString(); break;
                case System.Reflection.Emit.OperandType.ShortInlineVar: arg = r.ReadByte().ToString(); break;
                case System.Reflection.Emit.OperandType.InlineVar: arg = r.ReadUInt16().ToString(); break;
                case System.Reflection.Emit.OperandType.InlineBrTarget: arg = r.ReadInt32().ToString(); break;
                case System.Reflection.Emit.OperandType.InlineI: arg = r.ReadInt32().ToString(); break;
                case System.Reflection.Emit.OperandType.InlineI8: arg = r.ReadInt64().ToString(); break;
                case System.Reflection.Emit.OperandType.ShortInlineR: arg = r.ReadSingle().ToString("R"); break;
                case System.Reflection.Emit.OperandType.InlineR: arg = r.ReadDouble().ToString("R"); break;
                case System.Reflection.Emit.OperandType.InlineString: arg = "\"" + a.Md.GetUserString(MetadataTokens.UserStringHandle(r.ReadInt32() & 0xffffff)) + "\""; break;
                case System.Reflection.Emit.OperandType.InlineSwitch: { int n = r.ReadInt32(); var l = new List<int>(); for (int i = 0; i < n; i++) l.Add(r.ReadInt32()); arg = string.Join(",", l); break; }
                default: arg = a.Tok(r.ReadInt32()); break;
            }
            res.Add(op.Name + " " + arg);
        }
        return res;
    }

    static string Const(Asm a, FieldDefinition f)
    {
        var c = f.GetDefaultValue(); if (c.IsNil) return "";
        return "=" + BitConverter.ToString(a.Md.GetBlobBytes(a.Md.GetConstant(c).Value));
    }

    static bool SameField(Asm A, FieldDefinition p, Asm B, FieldDefinition q)
    {
        if (A.Blob(p.Signature) != B.Blob(q.Signature) || p.Attributes != q.Attributes || Const(A, p) != Const(B, q)) return false;
        if (p.GetRelativeVirtualAddress() == 0) return true;
        var da = A.Pe.GetSectionData(p.GetRelativeVirtualAddress()); var db = B.Pe.GetSectionData(q.GetRelativeVirtualAddress());
        int len = Math.Min(64, Math.Min(da.Length, db.Length));
        unsafe { return new ReadOnlySpan<byte>(da.Pointer, len).SequenceEqual(new ReadOnlySpan<byte>(db.Pointer, len)); }
    }

    static bool DiffIl(Asm A, MethodDefinition p, Asm B, MethodDefinition q, string n)
    {
        var ia = Il(A, p); var ib = Il(B, q);
        if (ia.SequenceEqual(ib)) return false;
        Console.WriteLine($"IL {n} ({A.Md.GetString(p.Name)})");
        int j = 0; while (j < Math.Min(ia.Count, ib.Count) && ia[j] == ib[j]) j++;
        for (int t = j; t < Math.Min(j + 4, Math.Max(ia.Count, ib.Count)); t++)
            Console.WriteLine($"   {(t < ia.Count ? ia[t] : "-"),-70} | {(t < ib.Count ? ib[t] : "-")}");
        return true;
    }

    // --ignore-namespace: ghép kiểu, trường, method theo khoá tên (Asm.KeyByName), không theo vị trí.
    static int ByName(string before, string after)
    {
        var A = new Asm(before, true); var B = new Asm(after, true);
        var ta = A.Md.TypeDefinitions.ToDictionary(h => A.TypeKey[MetadataTokens.GetToken(h)]);
        var tb = B.Md.TypeDefinitions.ToDictionary(h => B.TypeKey[MetadataTokens.GetToken(h)]);
        int bad = 0;
        foreach (var key in ta.Keys.Union(tb.Keys).OrderBy(k => k, StringComparer.Ordinal))
        {
            if (!tb.ContainsKey(key)) { Console.WriteLine($"TYPE ONLY BEFORE {A.Name(ta[key])}"); bad++; continue; }
            if (!ta.ContainsKey(key)) { Console.WriteLine($"TYPE ONLY AFTER {B.Name(tb[key])}"); bad++; continue; }
            var x = A.Md.GetTypeDefinition(ta[key]); var y = B.Md.GetTypeDefinition(tb[key]);
            string tn = B.Name(tb[key]);
            if (A.Name(ta[key]) != tn) Console.WriteLine($"move type {A.Name(ta[key])} -> {tn}");
            if (x.Attributes != y.Attributes) { Console.WriteLine($"ATTR {tn}"); bad++; }
            if (A.Tok(MetadataTokens.GetToken(x.BaseType.IsNil ? default : x.BaseType)) != B.Tok(MetadataTokens.GetToken(y.BaseType.IsNil ? default : y.BaseType)) && !x.BaseType.IsNil) { Console.WriteLine($"BASE {tn}"); bad++; }
            var fa = x.GetFields().ToDictionary(f => A.MemberKey[MetadataTokens.GetToken(f)]);
            var fb = y.GetFields().ToDictionary(f => B.MemberKey[MetadataTokens.GetToken(f)]);
            // Thứ tự trường quyết định bố cục struct: phải giữ nguyên.
            if (!fa.Keys.SequenceEqual(fb.Keys)) { Console.WriteLine($"FIELD ORDER {tn}"); bad++; }
            foreach (var k in fa.Keys.Union(fb.Keys))
            {
                if (!fa.ContainsKey(k) || !fb.ContainsKey(k)) { Console.WriteLine($"FIELD ONLY {(fa.ContainsKey(k) ? "BEFORE" : "AFTER")} {k}"); bad++; continue; }
                if (!SameField(A, A.Md.GetFieldDefinition(fa[k]), B, B.Md.GetFieldDefinition(fb[k]))) { Console.WriteLine($"FIELD {k}"); bad++; }
            }
            var ma = x.GetMethods().ToDictionary(m => A.MemberKey[MetadataTokens.GetToken(m)]);
            var mb = y.GetMethods().ToDictionary(m => B.MemberKey[MetadataTokens.GetToken(m)]);
            foreach (var k in ma.Keys.Union(mb.Keys))
            {
                if (!ma.ContainsKey(k) || !mb.ContainsKey(k)) { Console.WriteLine($"METHOD ONLY {(ma.ContainsKey(k) ? "BEFORE" : "AFTER")} {k}"); bad++; continue; }
                var p = A.Md.GetMethodDefinition(ma[k]); var q = B.Md.GetMethodDefinition(mb[k]);
                if (p.Attributes != q.Attributes || p.ImplAttributes != q.ImplAttributes) { Console.WriteLine($"SIG {tn}.{B.Md.GetString(q.Name)}"); bad++; }
                if (DiffIl(A, p, B, q, tn + "." + B.Md.GetString(q.Name))) bad++;
            }
        }
        Console.WriteLine($"types: {tb.Count}, differences: {bad}");
        return bad == 0 ? 0 : 1;
    }

    static int Main(string[] args)
    {
        if (args[0] == "--ignore-namespace") return ByName(args[1], args[2]);
        var A = new Asm(args[0]); var B = new Asm(args[1]);
        var ta = A.Md.TypeDefinitions.ToList(); var tb = B.Md.TypeDefinitions.ToList();
        int bad = 0;
        if (ta.Count != tb.Count) { Console.WriteLine($"TYPE COUNT {ta.Count} vs {tb.Count}"); bad++; }
        for (int i = 0; i < Math.Min(ta.Count, tb.Count); i++)
        {
            var x = A.Md.GetTypeDefinition(ta[i]); var y = B.Md.GetTypeDefinition(tb[i]);
            string tn = B.Name(tb[i]);
            if (A.Name(ta[i]) != tn) Console.WriteLine($"rename type {A.Name(ta[i])} -> {tn}");
            if (x.Attributes != y.Attributes) { Console.WriteLine($"ATTR {tn}"); bad++; }
            if (A.Tok(MetadataTokens.GetToken(x.BaseType.IsNil ? default : x.BaseType)) != B.Tok(MetadataTokens.GetToken(y.BaseType.IsNil ? default : y.BaseType)) && !x.BaseType.IsNil) { Console.WriteLine($"BASE {tn}"); bad++; }
            var fa = x.GetFields().ToList(); var fb = y.GetFields().ToList();
            if (fa.Count != fb.Count) { Console.WriteLine($"FIELD COUNT {tn}"); bad++; }
            else for (int k = 0; k < fa.Count; k++)
            {
                var p = A.Md.GetFieldDefinition(fa[k]); var q = B.Md.GetFieldDefinition(fb[k]);
                string n = tn + "." + B.Md.GetString(q.Name);
                if (A.Blob(p.Signature) != B.Blob(q.Signature) || p.Attributes != q.Attributes || Const(A, p) != Const(B, q)) { Console.WriteLine($"FIELD {n} ({A.Md.GetString(p.Name)})"); bad++; }
                if (p.GetRelativeVirtualAddress() != 0) { /* mảng hằng: so dữ liệu */
                    var da = A.Pe.GetSectionData(p.GetRelativeVirtualAddress()); var db = B.Pe.GetSectionData(q.GetRelativeVirtualAddress());
                    int len = Math.Min(64, Math.Min(da.Length, db.Length));
                    unsafe { if (!new ReadOnlySpan<byte>(da.Pointer, len).SequenceEqual(new ReadOnlySpan<byte>(db.Pointer, len))) { Console.WriteLine($"FIELD DATA {n}"); bad++; } }
                }
            }
            var ma = x.GetMethods().ToList(); var mb = y.GetMethods().ToList();
            if (ma.Count != mb.Count) { Console.WriteLine($"METHOD COUNT {tn} {ma.Count} vs {mb.Count}"); bad++; continue; }
            for (int k = 0; k < ma.Count; k++)
            {
                var p = A.Md.GetMethodDefinition(ma[k]); var q = B.Md.GetMethodDefinition(mb[k]);
                string n = tn + "." + B.Md.GetString(q.Name);
                if (A.Blob(p.Signature) != B.Blob(q.Signature) || p.Attributes != q.Attributes) { Console.WriteLine($"SIG {n} ({A.Md.GetString(p.Name)})"); bad++; }
                var ia = Il(A, p); var ib = Il(B, q);
                if (!ia.SequenceEqual(ib))
                {
                    bad++; Console.WriteLine($"IL {n} ({A.Md.GetString(p.Name)})");
                    int j = 0; while (j < Math.Min(ia.Count, ib.Count) && ia[j] == ib[j]) j++;
                    for (int t = j; t < Math.Min(j + 4, Math.Max(ia.Count, ib.Count)); t++)
                        Console.WriteLine($"   {(t < ia.Count ? ia[t] : "-"),-70} | {(t < ib.Count ? ib[t] : "-")}");
                }
            }
        }
        Console.WriteLine($"differences: {bad}");
        return bad == 0 ? 0 : 1;
    }
}
