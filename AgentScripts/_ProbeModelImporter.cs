using System;
using System.Linq;
using UnityEditor;

var t = typeof(ModelImporter);
var props = t.GetProperties()
    .Where(p => p.Name.IndexOf("ormal", StringComparison.OrdinalIgnoreCase) >= 0
             || p.Name.IndexOf("angent", StringComparison.OrdinalIgnoreCase) >= 0
             || p.Name.IndexOf("Anim", StringComparison.OrdinalIgnoreCase) >= 0)
    .Select(p => p.Name + ":" + p.PropertyType.FullName)
    .ToArray();

string EnumInfo(string name)
{
    var et = AppDomain.CurrentDomain.GetAssemblies()
        .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
        .FirstOrDefault(x => x.Name == name && x.IsEnum);
    if (et == null) return name + "=MISSING";
    return name + "=" + string.Join(",", Enum.GetNames(et));
}

return string.Join("\n", props)
    + "\n---\n"
    + EnumInfo("ModelImporterNormals")
    + "\n" + EnumInfo("ModelImporterNormalMode")
    + "\n" + EnumInfo("ModelImporterTangents")
    + "\n" + EnumInfo("ModelImporterTangentSpaceMode")
    + "\n" + EnumInfo("ModelImporterAnimationType");
