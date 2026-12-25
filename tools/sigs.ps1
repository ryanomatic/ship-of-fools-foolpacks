# Lists every type, property and method of the game's main library in dev\sigs.txt. Search that file before writing a patch. Never commit it.
. "$PSScriptRoot\common.ps1"; $g = "$(Get-GameDir)\BepInEx"; $out = "$Root\dev\sigs.txt"; New-Item -ItemType Directory -Force "$Root\dev" | Out-Null; Add-Type -Path "$g\core\Mono.Cecil.dll"
$src = @"
using System; using System.IO; using System.Linq; using Mono.Cecil;
public static class Sig {
  static string T(TypeReference t){ var s=t.FullName; foreach(var p in new[]{"Il2CppInterop.Runtime.InteropTypes.Arrays.","Il2CppSystem.Collections.Generic.","UnityEngine.","System."}) s=s.Replace(p,""); return s; }
  public static void Dump(string dll,string o){
    using(var a=AssemblyDefinition.ReadAssembly(dll)) using(var w=new StreamWriter(o)){
      foreach(var t in a.MainModule.GetTypes()){
        w.WriteLine(); w.WriteLine("=== "+t.FullName+" : "+(t.BaseType==null?"":T(t.BaseType)));
        if(t.IsEnum){ w.WriteLine("  "+string.Join(", ",t.Fields.Where(f=>f.HasConstant).Select(f=>f.Name+"="+f.Constant))); continue; }
        foreach(var p in t.Properties) w.WriteLine("  P "+T(p.PropertyType)+" "+p.Name);
        foreach(var m in t.Methods){ if(m.IsGetter||m.IsSetter||m.Name.StartsWith("__rpc")||m.Name==".cctor") continue;
          w.WriteLine("  M "+(m.IsStatic?"static ":"")+(m.IsVirtual?"virtual ":"")+T(m.ReturnType)+" "+m.Name+"("+string.Join(", ",m.Parameters.Select(q=>T(q.ParameterType)+" "+q.Name))+")"); }
      } } } }
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies "$g\core\Mono.Cecil.dll", 'System.Core', 'netstandard'; [Sig]::Dump("$g\interop\Core.dll", $out); "written: $out"
