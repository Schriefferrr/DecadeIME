using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: WinmdInspector <Windows.Win32.winmd> <type-name-regex>");
    return 2;
}

using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var md = pe.GetMetadataReader();
var requested = new System.Text.RegularExpressions.Regex(args[1], System.Text.RegularExpressions.RegexOptions.CultureInvariant);
var fieldFilter = args.Length >= 3
    ? new System.Text.RegularExpressions.Regex(args[2], System.Text.RegularExpressions.RegexOptions.CultureInvariant)
    : null;
var provider = new TypeNameProvider(md);
var output = new StringWriter();
var definitions = md.TypeDefinitions
    .Select(h => md.GetTypeDefinition(h))
    .Where(d => requested.IsMatch(md.GetString(d.Namespace) + "." + md.GetString(d.Name))
        || fieldFilter != null && d.GetFields().Any(f => fieldFilter.IsMatch(md.GetString(md.GetFieldDefinition(f).Name))))
    .OrderBy(d => md.GetString(d.Namespace) + "." + md.GetString(d.Name), StringComparer.Ordinal);

foreach (var type in definitions)
{
    var fullName = QualifiedName(md, type.Namespace, type.Name);
    output.WriteLine($"TYPE {fullName} [{DescribeTypeAttributes(type.Attributes)}]");
    foreach (var impl in type.GetInterfaceImplementations())
    {
        var iface = md.GetInterfaceImplementation(impl).Interface;
        output.WriteLine($"  IMPLEMENTS {EntityName(md, iface)}");
    }
    output.WriteLine($"  GUID {DescribeGuid(md, type.GetCustomAttributes())}");
    foreach (var data in type.GetCustomAttributes())
    {
        var attr = md.GetCustomAttribute(data);
        if (EntityName(md, attr.Constructor).Contains("GuidAttribute", StringComparison.Ordinal))
            continue;
        Console.Error.WriteLine($"{fullName} attribute {EntityName(md, attr.Constructor)} {Convert.ToHexString(md.GetBlobBytes(attr.Value))}");
    }
    foreach (var fieldHandle in type.GetFields())
    {
        var field = md.GetFieldDefinition(fieldHandle);
        var fieldName = md.GetString(field.Name);
        if (fieldFilter != null && !fieldFilter.IsMatch(fieldName))
            continue;
        if ((field.Attributes & FieldAttributes.Literal) == 0)
        {
            var fieldType = field.DecodeSignature(provider, genericContext: null);
            output.WriteLine($"  FIELD {fieldName} : {fieldType} [{field.Attributes}] {DescribeGuid(md, field.GetCustomAttributes())}");
            continue;
        }
        var constantHandle = field.GetDefaultValue();
        string value = "(no constant)";
        if (!constantHandle.IsNil)
        {
            var constant = md.GetConstant(constantHandle);
            var bytes = md.GetBlobBytes(constant.Value);
            value = constant.TypeCode switch
            {
                ConstantTypeCode.Int32 when bytes.Length == 4 => BitConverter.ToInt32(bytes).ToString(),
                ConstantTypeCode.UInt32 when bytes.Length == 4 => "0x" + BitConverter.ToUInt32(bytes).ToString("X8"),
                _ => Convert.ToHexString(bytes)
            };
        }
        output.WriteLine($"  CONST {fieldName} = {value}");
    }
    int index = 0;
    foreach (var methodHandle in type.GetMethods())
    {
        var method = md.GetMethodDefinition(methodHandle);
        if ((method.Attributes & MethodAttributes.RTSpecialName) != 0)
            continue;
        var signature = method.DecodeSignature(provider, genericContext: null);
        output.WriteLine($"  {index++:D2} {md.GetString(method.Name)}({string.Join(", ", signature.ParameterTypes)}) -> {signature.ReturnType}");
    }
    output.WriteLine();
}

Console.Write(output.ToString());
return definitions.Any() ? 0 : 1;

static string QualifiedName(MetadataReader md, StringHandle ns, StringHandle name) =>
    string.IsNullOrEmpty(md.GetString(ns)) ? md.GetString(name) : md.GetString(ns) + "." + md.GetString(name);

static string EntityName(MetadataReader md, EntityHandle handle) => handle.Kind switch
{
    HandleKind.TypeDefinition => QualifiedName(md, md.GetTypeDefinition((TypeDefinitionHandle)handle).Namespace, md.GetTypeDefinition((TypeDefinitionHandle)handle).Name),
    HandleKind.TypeReference => QualifiedName(md, md.GetTypeReference((TypeReferenceHandle)handle).Namespace, md.GetTypeReference((TypeReferenceHandle)handle).Name),
    HandleKind.TypeSpecification => "TypeSpec",
    HandleKind.MemberReference => EntityName(md, md.GetMemberReference((MemberReferenceHandle)handle).Parent) + "::" + md.GetString(md.GetMemberReference((MemberReferenceHandle)handle).Name),
    HandleKind.MethodDefinition => EntityName(md, md.GetMethodDefinition((MethodDefinitionHandle)handle).GetDeclaringType()) + "::" + md.GetString(md.GetMethodDefinition((MethodDefinitionHandle)handle).Name),
    _ => handle.Kind.ToString()
};

static string DescribeTypeAttributes(TypeAttributes attributes)
{
    var flags = new List<string>();
    if ((attributes & TypeAttributes.Interface) != 0) flags.Add("interface");
    if ((attributes & TypeAttributes.Abstract) != 0) flags.Add("abstract");
    if ((attributes & TypeAttributes.Sealed) != 0) flags.Add("sealed");
    flags.Add($"layout={(attributes & TypeAttributes.LayoutMask)}");
    flags.Add($"string={(attributes & TypeAttributes.StringFormatMask)}");
    return string.Join(",", flags);
}

static string DescribeGuid(MetadataReader md, CustomAttributeHandleCollection attributes)
{
    foreach (var handle in attributes)
    {
        var attribute = md.GetCustomAttribute(handle);
        var name = EntityName(md, attribute.Constructor);
        if (!name.Contains("GuidAttribute", StringComparison.Ordinal))
            continue;
        var bytes = md.GetBlobBytes(attribute.Value);
        if (bytes.Length >= 18 && bytes[0] == 1 && bytes[1] == 0)
            return new Guid(bytes.AsSpan(2, 16)).ToString().ToUpperInvariant();
        return $"{name} {Convert.ToHexString(bytes)}";
    }
    return "(none)";
}

sealed class TypeNameProvider(MetadataReader md) : ISignatureTypeProvider<string, object?>
{
    public string GetArrayType(string elementType, ArrayShape shape) => $"{elementType}[{new string(',', shape.Rank - 1)}]";
    public string GetByReferenceType(string elementType) => $"ref {elementType}";
    public string GetFunctionPointerType(MethodSignature<string> signature) =>
        $"{signature.ReturnType} (*)({string.Join(", ", signature.ParameterTypes)})";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) =>
        $"{genericType}<{string.Join(", ", typeArguments)}>";
    public string GetGenericMethodParameter(object? genericContext, int index) => $"!!{index}";
    public string GetGenericTypeParameter(object? genericContext, int index) => $"!{index}";
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) =>
        $"[{modifier}] {unmodifiedType}";
    public string GetPinnedType(string elementType) => $"pinned {elementType}";
    public string GetPointerType(string elementType) => $"{elementType}*";
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
    {
        PrimitiveTypeCode.Void => "void",
        PrimitiveTypeCode.Boolean => "byte",
        PrimitiveTypeCode.Char => "char16",
        PrimitiveTypeCode.SByte => "int8",
        PrimitiveTypeCode.Byte => "uint8",
        PrimitiveTypeCode.Int16 => "int16",
        PrimitiveTypeCode.UInt16 => "uint16",
        PrimitiveTypeCode.Int32 => "int32",
        PrimitiveTypeCode.UInt32 => "uint32",
        PrimitiveTypeCode.Int64 => "int64",
        PrimitiveTypeCode.UInt64 => "uint64",
        PrimitiveTypeCode.Single => "float32",
        PrimitiveTypeCode.Double => "float64",
        PrimitiveTypeCode.String => "string",
        PrimitiveTypeCode.IntPtr => "native int",
        PrimitiveTypeCode.UIntPtr => "native uint",
        PrimitiveTypeCode.Object => "object",
        _ => typeCode.ToString()
    };
    public string GetSZArrayType(string elementType) => $"{elementType}[]";
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeDefinition(handle);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeReference(handle);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
}
