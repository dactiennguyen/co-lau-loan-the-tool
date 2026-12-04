// Công cụ cho ilcmp.sh (xem chú thích ở đó).
// ilcmp BEFORE.dll AFTER.dll: so IL từng method; tên định nghĩa trong assembly được thay bằng vị trí (kiểu thứ i, thành viên thứ j)
// nên đổi tên thuần không tạo khác biệt. In method khác nhau (theo tên bên AFTER), hằng số khác, số thành viên khác.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;

class Asm
{
    public PEReader Pe; public MetadataReader Md;
    public Dictionary<int, string> TypeKey = new(), MemberKey = new();
    public Asm(string path)
    {
        Pe = new PEReader(File.OpenRead(path)); Md = Pe.GetMetadataReader();
        int ti = 0;
        foreach (var th in Md.TypeDefinitions)
        {
            var t = Md.GetTypeDefinition(th); string tk = "T" + (ti++);
            TypeKey[MetadataTokens.GetToken(th)] = tk;
            int mi = 0; foreach (var m in t.GetMethods()) MemberKey[MetadataTokens.GetToken(m)] = tk + ".m" + (mi++);
            int fi = 0; foreach (var f in t.GetFields()) MemberKey[MetadataTokens.GetToken(f)] = tk + ".f" + (fi++);
        }
    }
    public string Name(TypeDefinitionHandle h) { var t = Md.GetTypeDefinition(h); var n = Md.GetString(t.Namespace) + "." + Md.GetString(t.Name); var d = t.GetDeclaringType(); return d.IsNil ? n : Name(d) + "+" + Md.GetString(t.Name); }
    public string Tok(int token)
    {
        if (TypeKey.TryGetValue(token, out var k)) return k;
        if (MemberKey.TryGetValue(token, out k)) return k;
        var h = MetadataTokens.EntityHandle(token);
        switch (h.Kind)
        {
            case HandleKind.TypeReference: { var r = Md.GetTypeReference((TypeReferenceHandle)h); return "TR:" + Md.GetString(r.Namespace) + "." + Md.GetString(r.Name); }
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
            case HandleKind.TypeSpecification: return "TS:" + Blob(Md.GetTypeSpecification((TypeSpecificationHandle)h).Signature);
            case HandleKind.MethodSpecification: { var s = Md.GetMethodSpecification((MethodSpecificationHandle)h); return "MS:" + Tok(MetadataTokens.GetToken(s.Method)) + "<" + Blob(s.Signature) + ">"; }
            case HandleKind.StandaloneSignature: return "SS:" + Blob(Md.GetStandaloneSignature((StandaloneSignatureHandle)h).Signature);
        }
        return "?" + h.Kind;
    }
    // Blob chữ ký: thay coded index TypeDef/TypeRef bằng khoá ổn định (đọc thô, đủ cho so sánh).
    public string Blob(BlobHandle b)
    {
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

    static int Main(string[] args)
    {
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
